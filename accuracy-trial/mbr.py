import sys,math
from score import *
def lists(p,n):
    H={}
    for l in open(p,encoding='utf-8'):
        k,s,t=l.rstrip('\n').split('\t'); k=k[:-4]
        if len(H.get(k,[]))>=n: continue
        tx=' '.join(w.rsplit('|',2)[0] for w in t.split(' ') if w); u=norm(tx)
        if any(u==x[1] for x in H.get(k,[])): continue
        H.setdefault(k,[]).append((float(s),u,tx))
    return H
if __name__=='__main__':
    A,B=lists('out/nbest_fa.tsv',40),lists('out/nbest_en-fa.tsv',40)
    K={s:[l.strip()[4:-4] for l in open(s+'.lst')] for s in('coll','radio','fleurs')}
    def post(h,T):
        if not h: return []
        m=max(x[0] for x in h); p=[(math.exp((x[0]-m)/T),x[1],x[2]) for x in h]; z=sum(x[0] for x in p); return [(a/z,b,c) for a,b,c in p]
    for T in(1,2,4):
        for wa in(1,.6,.5):
            r=[];txt={}
            for s in K:
                E=N=0
                for k in K[s]:
                    c=[(p*wa,u,t) for p,u,t in post(A.get(k,[])[:12],T)]+[(p*(1-wa),u,t) for p,u,t in post(B.get(k,[])[:12],T) if wa<1]
                    best=min(c,key=lambda x:sum(p*dist(x[1],u) for p,u,_ in c)) if c else (0,[],'')
                    txt[k]=best[2]; E+=dist(norm(refs[k]),best[1]); N+=len(norm(refs[k]))
                r.append('%s %.1f'%(s,100*E/N))
            print('T',T,'weight fa',wa,' '.join(r))
            if T==2 and wa==.5: open('out/mbr.txt','w',encoding='utf-8').writelines(f'{k}\t{t}\n' for k,t in txt.items())
    # disagreement of the two models as a warning
    a,b=load('out/fa4.txt'),load('out/base4.txt'); tot=wrong=mk=hit=0
    for s in K:
        t=w=m=h=0
        for k in K[s]:
            x,y=norm(a.get(k,'')),norm(b.get(k,'')); R={j:p for p,q,j in align(norm(refs[k]),x) if q}; Y={j:p for p,q,j in align(y,x) if q}
            for j,g in enumerate(x):
                bad=R[j]!=g; sus=Y[j]!=g; t+=1;w+=bad;m+=sus;h+=bad and sus
        print(s,f'words {t} wrong {w}; two models differ on {m/t:.0%} of words, catching {h/w:.0%} of wrong words; {h/m:.0%} of marked are wrong')
