import json,urllib.request,os,sys,concurrent.futures as cf
H='https://huggingface.co/'
def ls(ds,p):
    o=[];u=f'{H}api/datasets/{ds}/tree/main/{p}?recursive=1&limit=1000'
    while u:
        r=urllib.request.urlopen(u,timeout=60);o+=json.load(r)
        l=r.headers.get('Link') or '';u=l[l.find('<')+1:l.find('>')] if 'rel="next"' in l else None
    return [f['path'] for f in o if f['type']=='file']
def get(ds,p,out):
    f=os.path.join(out,os.path.basename(p))
    if os.path.exists(f) and os.path.getsize(f): return
    for k in range(4):
        try:
            b=urllib.request.urlopen(f'{H}datasets/{ds}/resolve/main/{p}',timeout=90).read();open(f,'wb').write(b);return
        except Exception as e: err=e
    print('FAIL',p,err)
for ds,p,out in(('shenasa/persian-colloquial-read-speech','read','data/coll'),('shenasa/persian-radio-verified-asr','test300','data/radio')):
    fs=ls(ds,p);print(ds,len(fs),flush=True)
    with cf.ThreadPoolExecutor(8) as ex: list(ex.map(lambda x:get(ds,x,out),fs))
