# rep.py: exact-match replacements with a count check. Usage in python: from rep import rep
import io,sys
def rep(path, old, new, count=1):
    s=io.open(path,encoding='utf-8').read()
    n=s.count(old)
    if n!=count:
        raise SystemExit(f"{path}: expected {count} of {old[:70]!r}, found {n}")
    io.open(path,'w',encoding='utf-8',newline='').write(s.replace(old,new))
    print("ok",path.split('/')[-1],old[:50].replace('\n',' '))
