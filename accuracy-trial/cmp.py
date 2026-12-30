import sys
from score import *
a,b=load(sys.argv[1]),load(sys.argv[2]); L=sys.argv[3] if len(sys.argv)>3 else 'sub/'
for s in('coll','radio','fleurs'):
    ks=[l.strip()[4:-4] for l in open(f'{L}{s}.lst')]; A=[dist(norm(refs[k]),norm(a.get(k,''))) for k in ks]; B=[dist(norm(refs[k]),norm(b.get(k,''))) for k in ks]; N=sum(len(norm(refs[k])) for k in ks)
    print(f'{s}: before {100*sum(A)/N:.1f} after {100*sum(B)/N:.1f} | clips better {sum(y<x for x,y in zip(A,B))} worse {sum(y>x for x,y in zip(A,B))} same {sum(y==x for x,y in zip(A,B))}')
