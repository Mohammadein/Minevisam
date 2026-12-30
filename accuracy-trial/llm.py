import sys,json,urllib.request,concurrent.futures as cf,time
from score import *
src,out,mode=sys.argv[1:4]; keys=[l.strip()[4:-4] for l in open(sys.argv[4])] if len(sys.argv)>4 else None
P={'fix':"""متن زیر خروجی خودکار تبدیل گفتار فارسی به نوشته است و شاید چند کلمه‌اش اشتباه شنیده شده باشد. فقط کلمه‌هایی را که معلوم است اشتباه شنیده شده‌اند با کلمه‌ای که تلفظ خیلی نزدیکی دارد و به جمله می‌خورد عوض کن. لحن خودمانی را رسمی نکن، چیزی کم یا زیاد نکن، جمله‌ها را بازنویسی نکن. اگر مطمئن نیستی، همان متن را دست‌نخورده بنویس. فقط متن نهایی را بنویس.

متن: خدا را شکر حال همه خوب است و فردا به سمت شمال حرکت می‌کنیم.
نتیجه: خدا را شکر حال همه خوب است و فردا به سمت شمال حرکت می‌کنیم.

متن: دیروز رفتم نون وایی دو تا نون سنگ خریدم.
نتیجه: دیروز رفتم نونوایی دو تا نون سنگک خریدم.

متن: """}
SYS='You correct Persian speech recognition output. Each user message is a transcript. Replace only words that were clearly misheard with the similar-sounding word that fits the sentence. Keep colloquial wording, word order and everything else exactly as it is. If nothing is clearly wrong, repeat the transcript unchanged. Reply with the corrected transcript only.'
EX=[('خدا رو شکر حال همه خوبه، فردا میریم شمال.','خدا رو شکر حال همه خوبه، فردا میریم شمال.'),('دیروز رفتم نون وایی دو تا نون سنگ خریدم.','دیروز رفتم نونوایی دو تا نون سنگک خریدم.'),('این هفته خیلی سرم شلوغ بود نتونستم بهت زنگ بزنم.','این هفته خیلی سرم شلوغ بود نتونستم بهت زنگ بزنم.'),('باید برای امتهان فردا درست بخونم.','باید برای امتحان فردا درس بخونم.')]
MSG=[{'role':'system','content':SYS}]+[{'role':r,'content':c} for a,b in EX for r,c in(('user',a),('assistant',b))]
h=load(src); keys=keys or list(h)
def ask(k):
    t=h.get(k,'')
    if not t.strip(): return k,t,0
    b=json.dumps({'messages':MSG+[{'role':'user','content':t}],'temperature':0,'max_tokens':400,'chat_template_kwargs':{'enable_thinking':False}}).encode()
    s=time.time()
    r=json.load(urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:18431/v1/chat/completions',b,{'Content-Type':'application/json'}),timeout=300))
    return k,' '.join((r['choices'][0]['message']['content'] or '').split()).removeprefix('نتیجه:').strip(),time.time()-s
with cf.ThreadPoolExecutor(4) as ex, open(out,'w',encoding='utf-8') as f:
    for k,t,s in ex.map(ask,keys): f.write(f'{k}\t{t}\n')
