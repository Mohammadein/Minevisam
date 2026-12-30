import csv,os,subprocess,tarfile,random,concurrent.futures as cf
os.makedirs('wav',exist_ok=True); refs={}; jobs=[]
for r in csv.DictReader(open('data/coll/metadata.csv',encoding='utf-8-sig')):
    b=os.path.basename(r['file_name']); k='coll_'+b.rsplit('.',1)[0]
    refs[k]=(r.get('verified_text') or r['prompt_text']); jobs.append(('data/coll/'+b,k))
for r in csv.DictReader(open('data/radio/metadata.csv',encoding='utf-8-sig')):
    b=os.path.basename(r['file_name']); k='radio_'+b.rsplit('.',1)[0]; refs[k]=r['gold']; jobs.append(('data/radio/'+b,k))
fl={}
for l in open('data/fleurs/test.tsv',encoding='utf-8'):
    c=l.rstrip('\n').split('\t'); fl[c[1]]=c[2]
os.makedirs('data/fleurs/w',exist_ok=True)
t=tarfile.open('data/fleurs/part.tgz','r|gz'); n=0
try:
    for m in t:
        b=os.path.basename(m.name)
        if m.isfile() and b in fl and n<120:
            d=t.extractfile(m).read()
            if len(d)==m.size:
                open('data/fleurs/w/'+b,'wb').write(d); k='fleurs_'+b[:-4]; refs[k]=fl[b]; jobs.append(('data/fleurs/w/'+b,k)); n+=1
except Exception as e: print('end',type(e).__name__)
def conv(j):
    subprocess.run(['ffmpeg','-v','error','-y','-i',j[0],'-ac','1','-ar','16000','-c:a','pcm_s16le',f'wav/{j[1]}.wav'],check=False)
with cf.ThreadPoolExecutor(6) as ex: list(ex.map(conv,jobs))
with open('refs.tsv','w',encoding='utf-8') as f:
    for k,v in refs.items(): f.write(f"{k}\t{' '.join(v.split())}\n")
for s in('coll','radio','fleurs'):
    ks=[k for k in refs if k.startswith(s) and os.path.getsize(f'wav/{k}.wav')>10000]
    open(s+'.lst','w').write('\n'.join(f'wav/{k}.wav' for k in ks)); print(s,len(ks),sum(os.path.getsize(f'wav/{k}.wav') for k in ks)/32000/60,'min')
