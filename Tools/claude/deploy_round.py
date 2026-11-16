#!/usr/bin/env python3
"""deploy_round.py <worktree> <base-commit> <tag>
Build a deploy bundle for the Mac from the files that differ between <base-commit> (what the Mac has) and the worktree's HEAD:
  /mnt/user-data/outputs/st-<tag>-<HHMMSS>/
    <tag>.tar      the added/modified files, paths relative to the repo root
    files.txt      one line per changed file: "A|M|D <path>"
    md5.txt        "md5  path" for every added/modified file (the new content)
    basemd5.txt    "md5  path" for every modified/deleted file as it is at <base-commit> (what the Mac should hold now)
    apply.sh       the script to run on the Mac side (from the repo root) to extract, delete and verify
Prints the bundle directory on the last line; read it back from there, never guess it.
"""
import sys, os, subprocess, hashlib, tarfile, time

wt, base, tag = sys.argv[1], sys.argv[2], sys.argv[3]
T = time.strftime('%H%M%S')
out = f'/mnt/user-data/outputs/st-{tag}-{T}'
os.makedirs(out, exist_ok=True)

def git(*a):
    return subprocess.check_output(['git', '-C', wt] + list(a), text=True)

status = git('diff', '--name-status', '-M', base, 'HEAD').splitlines()
changed = []  # (status, path)
for line in status:
    parts = line.split('\t')
    st = parts[0]
    if st.startswith('R'):
        # a rename: delete the old, add the new
        changed.append(('D', parts[1])); changed.append(('A', parts[2]))
    else:
        changed.append((st[0], parts[1]))

am = [p for s, p in changed if s in 'AM']
dl = [p for s, p in changed if s == 'D']
md = [p for s, p in changed if s in 'MD']

with tarfile.open(f'{out}/{tag}.tar', 'w') as tf:
    for p in am:
        tf.add(os.path.join(wt, p), arcname=p)

with open(f'{out}/files.txt', 'w') as f:
    for s, p in changed:
        f.write(f'{s} {p}\n')

with open(f'{out}/md5.txt', 'w') as f:
    for p in am:
        h = hashlib.md5(open(os.path.join(wt, p), 'rb').read()).hexdigest()
        f.write(f'{h}  {p}\n')

with open(f'{out}/basemd5.txt', 'w') as f:
    for p in md:
        blob = subprocess.check_output(['git', '-C', wt, 'show', f'{base}:{p}'])
        f.write(f'{hashlib.md5(blob).hexdigest()}  {p}\n')

apply_sh = f'''#!/bin/bash
# Run from the repo root on the Mac side: bash Logs/_claude/{tag}/apply.sh
set -u
B=Logs/_claude/{tag}
echo "== base check (files the Mac should hold at the base commit)"
md5sum -c --quiet $B/basemd5.txt 2>&1 | grep -v ': OK$' | head -20 || true
echo "== extract"
n=0
while read -r st p; do
  case "$st" in
    A|M) mkdir -p "$(dirname "$p")"; tar -xOf $B/{tag}.tar "$p" > "$p" && n=$((n+1)) ;;
    D) rm -f "$p" && echo "deleted $p" ;;
  esac
done < $B/files.txt
echo "extracted $n"
echo "== verify"
md5sum -c --quiet $B/md5.txt && echo "ALL MD5 OK"
'''
open(f'{out}/apply.sh', 'w').write(apply_sh)
print(f'{len(am)} added/modified, {len(dl)} deleted; tar {os.path.getsize(f"{out}/{tag}.tar")//1024} KB')
print(out)
