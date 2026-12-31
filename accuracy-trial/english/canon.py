import re,sys
from score import *
import score
M=[]
for f in('/e/apps/TinyASR/accuracy-trial/english/more.tsv','/e/apps/TinyASR/engine/core/src/english.tsv'):
    for l in open(f.replace('/e/','E:/',1),encoding='utf-8'):
        if '\t' in l and l[0]!='#':
            c=l.rstrip('\n').split('\t'); 
            for s in c[1].split(',')+[c[0]]: M.append((' '.join(norm(s)),re.sub(r'\W','',c[0]).lower()))
M.sort(key=lambda x:-len(x[0])); D=dict(reversed(M)); R=re.compile(r'(?<!\w)('+'|'.join(re.escape(a) for a,_ in M)+r')(?!\w)')
can=lambda t:R.sub(lambda m:D[m[1]],' '.join(norm(t))).split()
def report(files):
    for f in files:
        h=load(f); r=[]
        for s in('coll','radio','fleurs'):
            E=N=0
            for l in open(s+'.lst'):
                k=l.strip()[4:-4]; a=can(refs[k]); E+=dist(a,can(h.get(k,''))); N+=len(a)
            r.append(f'{s} {100*E/N:.1f}')
        print(f'{f:22}',' '.join(r))
        new={v for _,v in M}
        import collections
        bad=collections.Counter()
        for k in h:
            c=collections.Counter(w for w in can(h[k]) if w in new); c.subtract(w for w in can(refs[k]) if w in new)
            for w,n in c.items():
                if n>0: bad[w]+=n
        print('   list words nobody said:',sum(bad.values()),dict(bad))
report(sys.argv[1:])
