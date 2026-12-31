"""check.py [english.tsv]: after words are added. Spellings (with their joined endings) that are ordinary Persian words, and doubles.
Persian words: those the translation model knows (engine/models/faen.spm), which has loanwords too: look at what it prints."""
import re,sys,os
D=os.path.dirname(os.path.abspath(__file__)); f=sys.argv[1] if len(sys.argv)>1 else D+'/../../engine/core/src/english.tsv'
key=lambda w:re.sub('[\u200c\u064b-\u0652]','',w.translate(str.maketrans('آأإئيك','اااییک')))
V={}
for m in('faen','enfa'):
    for w in re.findall('▁([\u0600-\u06ff]{2,})',open(f'{D}/../../engine/models/{m}.spm','rb').read().decode('utf-8','ignore')): V[key(w)]=w
stay=set(); seen={}; n=0
E='ها های هایی هام هات هاش هامون هاتون هاشون مون تون شون م ش ت و ه ی'.split()
for l in open(f,encoding='utf-8'):
    l=l.rstrip('\n')
    if not l or l[0]=='#': continue
    a=l.split('\t')
    if len(a)!=2: print('not two columns:',l); continue
    if a[0]=='!': stay|={key(x) for x in a[1].split(',')}; continue
    n+=1
    for p in a[1].split(','):
        k=key(p)
        if k in seen and ' ' not in p: print('double:',p,a[0],seen[k])
        seen[k]=a[0]
        if k in stay or ' ' in p: continue
        if k in V: print('Persian word?',p,a[0],sep='\t')
        for e in E:
            if len(k)>=(3 if len(e)>1 else 4) and k+e in V and k+e not in stay and k not in V: print('with an ending?',V[k+e],a[0],sep='\t')
print(n,'words')
