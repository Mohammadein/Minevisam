# where the two shipped models differ, a text model picks one of the two readings
import json,urllib.request,math,sys,concurrent.futures as cf
from score import *
a,b=load('out/fa4.txt'),load('out/base4.txt')
K={s:[l.strip()[4:-4] for l in open(s+'.lst')] for s in('coll','radio','fleurs')}
SYS='Two speech recognizers heard the same Persian recording. Decide which transcript is what the speaker more likely said: the one that makes more sense and is natural Persian. Answer with one letter, A or B.'
def lp(x,y):
    q={'messages':[{'role':'system','content':SYS},{'role':'user','content':f'A: {x}\nB: {y}\n\nWhich one, A or B?'}],'temperature':0,'max_tokens':1,'logprobs':True,'top_logprobs':20,'chat_template_kwargs':{'enable_thinking':False}}
    r=json.load(urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:18431/v1/chat/completions',json.dumps(q).encode(),{'Content-Type':'application/json'}),timeout=300))
    t={e['token'].strip():e['logprob'] for e in reversed(r['choices'][0]['logprobs']['content'][0]['top_logprobs'])}
    return t.get('A',-20)-t.get('B',-20)
def groups(x,y):
    g=[];cur=None
    for p,q,_ in align(x,y):
        if p==q: g.append(([p],[p]))if cur is None else (g.append(cur),g.append(([p],[p])));cur=None
        else:
            cur=cur or ([],[]); p and cur[0].append(p); q and cur[1].append(q)
    if cur: g.append(cur)
    return g
def one(k):
    x,y=norm(a.get(k,'')),norm(b.get(k,'')); g=groups(x,y); o=[]
    for i,(p,q) in enumerate(g):
        if p==q: continue
        l=[w for u,_ in g[max(0,i-12):i] for w in u]; r=[w for u,_ in g[i+1:i+13] for w in u]
        A,B=' '.join(l+p+r),' '.join(l+q+r)
        o.append((i,(lp(A,B)-lp(B,A))/2))
    return k,g,o
with cf.ThreadPoolExecutor(4) as ex: R=list(ex.map(one,[k for s in K for k in K[s]]))
R={k:(g,o) for k,g,o in R}
for th in(-99,0,1,2,3):   # switch to the other model's word only if the text model prefers it by this much
    r=[]
    for s in K:
        E=N=0
        for k in K[s]:
            g,o=R[k]; o=dict(o); h=[w for i,(p,q) in enumerate(g) for w in (q if i in o and o[i]<-th and th!=-99 else p)]
            E+=dist(norm(refs[k]),h);N+=len(norm(refs[k]))
        r.append(f'{s} {100*E/N:.1f}')
    print('fa alone' if th==-99 else f'switch if sure by {th}',' '.join(r))
r=[]
for s in K:   # upper limit: always the right one of the two
    E=N=0
    for k in K[s]:
        g,_=R[k]; h=[]
        idx=[i for i,(p,q) in enumerate(g) if p!=q]; pick=set()
        cur=dist(norm(refs[k]),[w for p,_ in g for w in p])
        for i in idx:
            t=[w for j,(p,q) in enumerate(g) for w in (q if j in pick|{i} else p)]; d=dist(norm(refs[k]),t)
            if d<cur: cur=d;pick.add(i)
        E+=cur;N+=len(norm(refs[k]))
    r.append(f'{s} {100*E/N:.1f}')
print('perfect choice of the two',' '.join(r))
