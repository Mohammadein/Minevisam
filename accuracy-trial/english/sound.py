"""English words written in Persian letters, found by their sound with the help of the offline translator.
sound.py <texts, one a line> <their translations into English> : prints what would be changed."""
import re,sys
FA=str.maketrans({'آ':'ا','أ':'ا','إ':'ا','ي':'ی','ئ':'ی','ك':'ک','ث':'س','ص':'س','ذ':'ز','ض':'ز','ظ':'ز','ط':'ت','ق':'ک','غ':'گ','ح':'ه','ژ':'ج'})
OUT={'ب':'b','پ':'p','ت':'t','س':'s','ج':'j','چ':'C','ه':'h','خ':'K','د':'d','ر':'r','ز':'s','ش':'S','ک':'k','گ':'g','ل':'l','م':'m','ن':'n','ف':'f','و':'v','ی':'i','ا':'a','ع':'a'}
END='هامون هاشون هاتون هایی هاش هام هات های ها هاست مون شون تون یی ای ام ات اش تر ترین رو و م ش ت ی ه ا است'.split()
def fa(w):
    """Consonants; و and ی between them are vowels."""
    s=''.join(OUT.get(c,'') for c in w.translate(FA).replace('\u200c',''))
    return re.sub(r'(?<=.)[aiv]','',s) if s else ''
def en(w):
    w=w.lower()
    for a,b in(('tion','Sn'),('sion','Sn'),('ture','Cr'),('tch','C'),('ch','C'),('sh','S'),('ph','f'),('ck','k'),('gh',''),('wh','v'),('th','t'),('kn','n'),('wr','r'),('qu','kv'),('x','ks'),('dge','j')): w=w.replace(a,b)
    w=re.sub('c(?=[eiy])','s',w).replace('c','k').replace('q','k').replace('z','s').replace('w','v')
    w=re.sub('g(?=[ey])','j',w); w=re.sub('y','i',w)
    w=re.sub(r'(.)\1',r'\1',w)
    if w[:1] in 'eou': w='a'+w[1:]
    return re.sub(r'(?<=.)[aeiouv]','',w)
def far(a,b):
    p=list(range(len(b)+1))
    for i,x in enumerate(a,1):
        q=[i]
        for j,y in enumerate(b,1): q.append(min(p[j]+1,q[-1]+1,p[j-1]+(x!=y)))
        p=q
    return p[-1]
def forms(w):
    yield w,''
    for e in END:
        if w.endswith(e) and len(w)-len(e)>=3: yield w[:-len(e)].rstrip('\u200c'),w[len(w[:-len(e)].rstrip('\u200c')):]
def find(text,tr):
    es={}
    for e in re.findall(r"[A-Za-z]{3,}",tr): es.setdefault(en(e),e)
    o=[]
    for w in re.findall(r'[\u0621-\u06cc\u200c]{3,}',text):
        for s,end in forms(w):
            k=fa(s)
            if len(k)>=2 and k in es and (len(k)>=3 or abs(len(s)-len(es[k]))<=2): o.append((w,es[k],end)); break
    return o
if __name__=='__main__':
    for t,e in zip(open(sys.argv[1],encoding='utf-8'),open(sys.argv[2],encoding='utf-8')):
        f=find(t,e)
        if f: print(' '.join(f'{w}>{x}{y}' for w,x,y in f))
