#!/usr/bin/env python3
"""mac_stage.py <repo> <list.txt> [--dry]: stage a round's files in his Mac's repo from the device bridge's Linux VM, where
git-lfs can't run. list.txt holds `git diff --name-status <mac-base>..<head>` lines from the cloud (A/M/D/Rxxx).

- A file the repo's .gitattributes marks `lfs` (png, jpg, wav, fbx, ttf, ...) is staged as an LFS POINTER written by hand: its
  sha256 and size, the pointer blob hashed into git, the index entry set with update-index --cacheinfo, and the file itself copied
  to .git/lfs/objects/<2>/<2>/<oid> so his push (with his own git-lfs) uploads it.
- Any other file is staged with `git add` (text: .cs, .meta, .shader, .asset, ...).
- D (and the old side of a rename) is removed from the index with `git rm --cached` (the working file is left alone).
- After every git call a leftover .git/index.lock (the bridge may not delete) is moved aside to .git/stale-index.lock-<n>.
Prints one line per file and a summary; exits 1 on any failure. --dry prints what it would do.
"""
import fnmatch, hashlib, os, shutil, subprocess, sys, time

repo, listfile = sys.argv[1], sys.argv[2]
dry = '--dry' in sys.argv
os.chdir(repo)

def lfs_patterns():
    pats = []
    for line in open('.gitattributes', encoding='utf-8'):
        parts = line.split()
        if len(parts) >= 2 and not parts[0].startswith('[') and not parts[0].startswith('#') and 'lfs' in parts[1:]:
            pats.append(parts[0])
    return pats

PATS = lfs_patterns()

def is_lfs(path):
    name = os.path.basename(path)
    return any(fnmatch.fnmatch(name, p) or fnmatch.fnmatch(name.lower(), p.lower()) for p in PATS)

n_stale = [0]
def unlock():
    for lock in ('.git/index.lock',):
        if os.path.exists(lock):
            n_stale[0] += 1
            os.rename(lock, f'.git/stale-index.lock-{int(time.time())}-{n_stale[0]}')

def git(*args, data=None):
    unlock()
    r = subprocess.run(['git', *args], input=data, capture_output=True)
    unlock()
    if r.returncode != 0:
        raise RuntimeError(f"git {' '.join(args)}: {r.stderr.decode(errors='replace').strip()}")
    return r.stdout

def stage_lfs(path):
    data = open(path, 'rb').read()
    oid = hashlib.sha256(data).hexdigest()
    pointer = f"version https://git-lfs.github.com/spec/v1\noid sha256:{oid}\nsize {len(data)}\n".encode()
    if dry:
        return f"LFS {oid[:12]} {len(data)} B"
    blob = git('hash-object', '-w', '--stdin', data=pointer).decode().strip()
    git('update-index', '--add', '--cacheinfo', f'100644,{blob},{path}')
    dst = os.path.join('.git', 'lfs', 'objects', oid[:2], oid[2:4], oid)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    if not os.path.exists(dst):
        shutil.copyfile(path, dst)
    return f"LFS {oid[:12]} {len(data)} B -> pointer {blob[:10]}"

def stage_text(path):
    if dry:
        return "add"
    git('add', '--', path)
    return "add"

def unstage(path):
    if dry:
        return "rm --cached"
    try:
        git('rm', '--cached', '-q', '--ignore-unmatch', '--', path)
    except RuntimeError as e:
        return f"rm --cached FAILED {e}"
    return "rm --cached"

def stage_meta(path):
    """Unity's .meta beside an asset (the cloud tracks none; the Mac's are made by Unity): staged when it exists."""
    meta = path + '.meta'
    if os.path.exists(meta):
        return stage_text(meta)
    return None

def tracked(path):
    try:
        return bool(git('ls-files', '--', path).strip())
    except RuntimeError:
        return False

new_dirs = set()
ok = bad = 0
for line in open(listfile, encoding='utf-8'):
    parts = line.rstrip('\n').split('\t')
    if len(parts) < 2:
        continue
    st = parts[0]
    try:
        if st.startswith('R') or st.startswith('C'):
            old, new = parts[1], parts[2]
            if st.startswith('R'):
                print(f"{unstage(old):>14}  {old}")
                print(f"{unstage(old + '.meta'):>14}  {old}.meta")
            todo = [new]
        elif st == 'D':
            print(f"{unstage(parts[1]):>14}  {parts[1]}")
            print(f"{unstage(parts[1] + '.meta'):>14}  {parts[1]}.meta")
            ok += 1
            continue
        else:
            todo = [parts[1]]
        for path in todo:
            if not os.path.exists(path):
                print(f"{'MISSING':>14}  {path}")
                bad += 1
                continue
            what = stage_lfs(path) if is_lfs(path) else stage_text(path)
            print(f"{what:>14}  {path}")
            ok += 1
            if path.startswith('Assets/'):
                m = stage_meta(path)
                if m:
                    print(f"{m:>14}  {path}.meta")
                d = os.path.dirname(path)
                while d.startswith('Assets/') and d not in new_dirs:
                    new_dirs.add(d)
                    d = os.path.dirname(d)
    except Exception as e:  # say it and go on: the summary fails the run
        print(f"{'FAILED':>14}  {line.strip()}  {e}")
        bad += 1
# A folder made this round has its own .meta (Unity's): staged when it isn't tracked yet.
for d in sorted(new_dirs):
    meta = d + '.meta'
    if os.path.exists(meta) and not tracked(meta):
        print(f"{stage_text(meta):>14}  {meta}  (new folder)")
print(f"staged {ok}, failed {bad}, stale locks moved {n_stale[0]}{' (dry run)' if dry else ''}")
sys.exit(1 if bad else 0)
