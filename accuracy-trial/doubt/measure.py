# measure.py <doubts.tsv> <shown.txt>, run where refs.tsv is and with score.py on the path: is a doubt right, and is the other reading right
import sys
from score import *
D={}
for l in open(sys.argv[1],encoding='utf-8'):
    k,s,e,x,y=l.rstrip('\n').split('\t'); D.setdefault(k,[]).append((int(s),int(e),y))
T=load(sys.argv[2]); n=sum(map(len,D.values())); fix=wrong=worse=0; E0=E1=N=0
def d(k,t): return dist(norm(refs[k]),norm(t))
for k,t in T.items():
    b=d(k,t); E0+=b; N+=len(norm(refs[k])); best=t
    for s,e,y in sorted(D.get(k,[]),reverse=True):   # all in the basic plane here, so units are characters
        c=d(k,t[:s]+y+t[e:]); hidden=d(k,t[:s]+' '.join('□'*len(norm(t[s:e])))+t[e:])
        fix+=c<b; worse+=c>b; wrong+=hidden==b    # hiding a wrong word costs nothing
        if d(k,best[:s]+y+best[e:])<d(k,best): best=best[:s]+y+best[e:]
    E1+=d(k,best)
print(f'{n} doubts in {N} words, 1 in {N/n:.0f}; the shown words are wrong in {wrong/n:.0%}, the other reading is better in {fix/n:.0%} and worse in {worse/n:.0%}; word errors {100*E0/N:.1f}% -> {100*E1/N:.1f}% when a person picks well')
