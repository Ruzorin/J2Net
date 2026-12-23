import itertools
def jhash(s):
    h=0
    for ch in s: h=(31*h+ord(ch)) & 0xffffffff
    return h-(1<<32) if h>=1<<31 else h
def mix(h):
    h&=0xffffffff
    h ^= (h>>20) ^ (h>>12)
    return (h ^ (h>>7) ^ (h>>4)) & 0xffffffff
def p2(c):
    n=1
    while n<c: n<<=1
    return n
def run(lf,c,pre,s,growGE,revert,tgt):
    cap=p2(max(c,1)); tab=[[] for _ in range(cap)]; thr=int(cap*lf); size=0
    def spill(src,dst):
        for b in range(len(src)):
            for e in src[b]:
                dst[e[1]&(len(dst)-1)].insert(0,e)
            src[b]=[]
    def regrow(nc):
        nonlocal tab,thr
        old=tab; new=[[] for _ in range(nc)]; spill(old,new); tab=new
        if revert(size,thr): spill(new,old); tab=old
        else: thr=int(nc*lf)
    def put(k):
        nonlocal size
        h=mix(k); b=tab[h&(len(tab)-1)]
        if any(e[0]==k for e in b): return
        b.insert(0,(k,h)); size+=1
        if (size>=thr if growGE else size>thr): regrow(len(tab)*2)
    for i in range(pre): put(1+i*16)
    n=s
    if n>0 and n>thr:
        want=tgt(n,lf); nc=len(tab)
        while nc<want: nc<<=1
        if nc>len(tab): regrow(nc)
    for i in range(s): put(1000+i*7)
    keys=[e[0] for b in reversed(tab) for e in b]
    return jhash('['+', '.join(map(str,keys))+']')
rows=[l.split() for l in open('j.txt')]
revs={'none':lambda sz,t:False,'lt_half':lambda sz,t:sz<t//2,'le_half':lambda sz,t:sz<=t//2,'lt_thr':lambda sz,t:sz<t}
tgts={'n/lf+1':lambda n,lf:int(n/lf+1),'n/lf':lambda n,lf:int(n/lf)}
for growGE in (False,True):
  for rn,rv in revs.items():
    for tn,tg in tgts.items():
      bad=sum(1 for r in rows if run(float(r[0]),int(r[1]),int(r[2]),int(r[3]),growGE,rv,tg)!=int(r[5]))
      print(growGE,rn,tn,bad,'/',len(rows))
