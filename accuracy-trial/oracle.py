import sys
from score import *
H={}
for l in open(sys.argv[1],encoding='utf-8'):
    k,s,t=l.rstrip('\n').split('\t')
    if len(H.get(k[:-4],[]))>=16: continue
    H.setdefault(k[:-4],[]).append((float(s),[(w.rsplit('|',2)[0],*map(float,w.rsplit('|',2)[1:])) for w in t.split(' ') if w]))
if __name__=='__main__':
    for s in('coll','radio','fleurs'):
        ks=[l.strip()[4:-4] for l in open(s+'.lst')]; E=O=N=0
        for k in ks:
            a=norm(refs[k]); c=[dist(a,norm(' '.join(w[0] for w in h[1]))) for h in H.get(k,[(0,[])])]
            E+=c[0];O+=min(c);N+=len(a)
        print(s,'whole clip best %.1f, best of 16 if chosen perfectly %.1f'%(100*E/N,100*O/N))
    # does the model know when it is unsure? word level
    pts=[]
    for k,h in H.items():
        ws=h[0][1]
        for w,sm,mn in ws:
            pass
        flat=[(x,min(mn,0)) for w,sm,mn in ws for x in norm(w)]
        hy=norm(' '.join(w[0] for w in ws))
        if [f[0] for f in flat]!=hy: continue
        for a,b,j in align(norm(refs[k]),hy):
            if b: pts.append((flat[j][1],a!=b))
    pts.sort(); T=sum(p[1] for p in pts); print('words',len(pts),'wrong',T)
    for q in(.03,.05,.1,.15,.2): 
        n=int(len(pts)*q); e=sum(p[1] for p in pts[:n]); print(f'mark least sure {q:.0%} (logp<{pts[n][0]:.2f}): catches {e/T:.0%} of wrong words, {e/n:.0%} of the marked are wrong')
