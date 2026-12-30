import sys,re,json
D=str.maketrans('۰۱۲۳۴۵۶۷۸۹٠١٢٣٤٥٦٧٨٩','01234567890123456789')
L=str.maketrans({'ي':'ی','ى':'ی','ئ':'ی','ك':'ک','آ':'ا','أ':'ا','إ':'ا','ؤ':'و','ة':'ه','ۀ':'ه'})
SUF='ها|های|هایی|هام|هات|هاش|هاشون|هامون|هاتون|هارو|تر|ترین|ام|ای|اند|ایم|اید|مون|شون|تون|اش|ات'
ONES='صفر یک دو سه چهار پنج شش هفت هشت نه ده یازده دوازده سیزده چهارده پانزده شانزده هفده هجده نوزده'.split()
TENS=',,بیست,سی,چهل,پنجاه,شصت,هفتاد,هشتاد,نود'.split(',')
HUN=',صد,دویست,سیصد,چهارصد,پانصد,ششصد,هفتصد,هشتصد,نهصد'.split(',')
NUMW=set(ONES[3:])|set(TENS[2:])|set(HUN[1:])|{'هزار','میلیون','میلیارد'}
def say(n):
    if n<20: return [ONES[n]]
    if n<100: return [TENS[n//10]]+(say(n%10) if n%10 else [])
    if n<1000: return [HUN[n//100]]+(say(n%100) if n%100 else [])
    for v,w in((10**9,'میلیارد'),(10**6,'میلیون'),(1000,'هزار')):
        if n>=v: return ([] if n//v==1 and v==1000 else say(n//v))+[w]+(say(n%v) if n%v else [])
VAR={'پونزده':'پانزده','شونزده':'شانزده','هیفده':'هفده','هیجده':'هجده','هژده':'هجده','پونصد':'پانصد','شیش':'شش','شیشصد':'ششصد','انشالله':'انشاالله','انشاءالله':'انشاالله'}
def norm(s):
    s=re.sub('ان[ \u200c]?شا[ءا]?[ \u200c]?ا?لل?ه','انشاالله',s)
    o=norm0(s); r=[]
    for w in o:
        m=re.fullmatch(r'(\d{1,12})(\D*)',w)
        if m: r+=say(int(m[1])); r+=[m[2]] if m[2] else []
        else: r.append(VAR.get(w,w))
    return [w for i,w in enumerate(r) if not(w=='و' and 0<i<len(r)-1 and r[i-1] in NUMW and r[i+1].rstrip('می') in NUMW|set(ONES))]
def norm0(s):
    s=s.translate(D).translate(L).lower(); s=re.sub('[\u064b-\u0655\u0670\u0640]','',s)
    s=s.replace('\u200c',' '); s=re.sub(r'[^\w ]',' ',s); s=' '.join(s.split())
    s=re.sub(r'\b(ن?می|بی) (?=\w)',r'\1',s); s=re.sub(rf'(?<=\w) ({SUF})\b',r'\1',s)
    return s.split()
def align(a,b):
    n,m=len(a),len(b); d=[[0]*(m+1) for _ in range(n+1)]
    for i in range(n+1): d[i][0]=i
    for j in range(m+1): d[0][j]=j
    for i in range(1,n+1):
        for j in range(1,m+1): d[i][j]=min(d[i-1][j]+1,d[i][j-1]+1,d[i-1][j-1]+(a[i-1]!=b[j-1]))
    i,j,o=n,m,[]
    while i or j:
        if i and j and d[i][j]==d[i-1][j-1]+(a[i-1]!=b[j-1]): i-=1;j-=1;o.append((a[i],b[j],j))
        elif j and d[i][j]==d[i][j-1]+1: j-=1;o.append((None,b[j],j))
        else: i-=1;o.append((a[i],None,None))
    return o[::-1]
def dist(a,b):
    p=list(range(len(b)+1))
    for i,x in enumerate(a,1):
        q=[i]
        for j,y in enumerate(b,1): q.append(min(p[j]+1,q[-1]+1,p[j-1]+(x!=y)))
        p=q
    return p[-1]
refs=dict(l.rstrip('\n').split('\t') for l in open('refs.tsv',encoding='utf-8'))
def load(f): 
    o={}
    for l in open(f,encoding='utf-8'):
        c=l.rstrip('\n').split('\t')
        if len(c)>=2: o[c[0].replace('.wav','')]=c[1]
    return o
def wer(h,keys):
    E=N=ce=cn=0
    for k in keys:
        a,b=norm(refs[k]),norm(h.get(k,'')); E+=dist(a,b); N+=len(a)
        x,y=''.join(a),''.join(b); ce+=dist(x,y); cn+=len(x)
    return 100*E/N,100*ce/cn
def table(h,name):
    r=[]
    for s in('coll','radio','fleurs'):
        ks=[l.strip()[4:-4] for l in open(s+'.lst')]; r.append('%s WER %.1f CER %.1f'%((s,)+wer(h,ks)))
    print(f'{name:28}',' | '.join(r))
if __name__=='__main__':
    for f in sys.argv[1:]: table(load(f),f)
