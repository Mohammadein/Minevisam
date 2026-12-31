"""trial.py <texts, one a line> <faen.spm>: what the present list, the longer list, endings and sound add. Prints every change."""
import re,sys,collections
from sound import fa,far
NL=dict(zip('آأإئيك','ااایىک')); key=lambda w:''.join({'آ':'ا','أ':'ا','إ':'ا','ئ':'ی','ي':'ی','ك':'ک'}.get(c,c) for c in w if c!='\u200c' and not '\u064b'<=c<='\u0652')
def lst(f):
    d={}
    for l in open(f,encoding='utf-8'):
        if '\t' in l and l[0]!='#':
            e,p=l.rstrip('\n').split('\t')[:2]
            for s in p.split(','): d[tuple(map(key,s.split(' ')))]=e
    return d
OLD=lst('../../engine/core/src/english.tsv'); NEW={**lst('more.tsv'),**OLD}
W={key(w) for w in re.findall('▁([\u0600-\u06ff]{2,})',open(sys.argv[2],'rb').read().decode('utf-8','ignore'))}
JOINED='هامون هاشون هاتون هایی هاش هام هات های ها مون شون تون م ش ت و ه ی'.split()   # without a half space
HALF='ها های هایی هایم هایت هایش هام هاش ای ام ات اش مان شان تر'.split()
def run(ws,D,joined,sound):
    o=[];i=0;L=max(map(len,D)); S={}
    if sound:
        for k,e in D.items():
            if len(k)==1 and len(fa(k[0]))>=3: S.setdefault(fa(k[0]),[]).append((k[0],e))
    def one(w):
        k=key(w)
        if (k,) in D: return D[(k,)],''
        for j in range(len(w)-1,0,-1):
            if w[j]=='\u200c' and key(w[j+1:]) in HALF and (key(w[:j]),) in D: return D[(key(w[:j]),)],w[j:]
        if joined and k not in W:
            for e in JOINED:
                if k.endswith(e) and len(k)-len(e)>=3 and (k[:-len(e)],) in D: return D[(k[:-len(e)],)],'\u200c'+e
        if sound and k not in W:
            for e in ['']+JOINED:
                b=k[:len(k)-len(e)] if e else k
                if k.endswith(e) and len(b)>=4 and b not in W:
                    for s,x in S.get(fa(b),[]):
                        if far(b,s)<=1: return x,('\u200c'+e if e else '')
    while i<len(ws):
        for n in range(min(L,len(ws)-i),0,-1):
            t=tuple(key(w) for w in ws[i:i+n])
            h=(D[t],'') if n>1 and t in D else one(ws[i]) if n==1 else None
            if h: o.append((' '.join(ws[i:i+n]),h[0]+h[1])); i+=n; break
        else: i+=1
    return o
T=[re.findall(r'[\w\u200c]+',l) for l in open(sys.argv[1],encoding='utf-8')]
b=None
for n,a in(('present',(OLD,0,0)),('+longer list',(NEW,0,0)),('+joined endings',(NEW,1,0)),('+by sound',(NEW,1,1))):
    c=collections.Counter(x for t in T for x in run(t,*a)); print(f'\n{n}: {sum(c.values())} places'); 
    print('  '.join(f'{x}>{y}×{v}' for (x,y),v in ((c-b) if b is not None else c).most_common(140))); b=c
