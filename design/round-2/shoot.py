"""Pictures of every state for comparing with the real app: python shoot.py  (headless, opens no window)"""
import pathlib
from playwright.sync_api import sync_playwright
H=pathlib.Path(__file__).parent
with sync_playwright() as p:
    b=p.chromium.launch(); er=[]
    for th in('light','dark'):
        c=b.new_context(viewport={'width':390,'height':800},device_scale_factor=2,color_scheme=th); g=c.new_page(); g.on('pageerror',lambda e:er.append(str(e)))
        g.goto((H/'index.html').as_uri()); g.add_style_tag(content='.demo{display:none}.phone{border-radius:0}'); g.wait_for_timeout(1200)
        shot=lambda k:g.screenshot(path=str(H/'ref'/f'{k}-{th}.png'))
        click=lambda q,ms=500:(g.click(q+' >> visible=true'),g.wait_for_timeout(ms))
        tab=lambda t:(g.evaluate(f"document.querySelector('[data-tab={t}]').click()"),g.wait_for_timeout(500))
        shot('setup-1'); click('[data-do=mic]',1200); shot('setup-2'); click('[data-do=why]'); shot('setup-2-sheet'); click('[data-do=notnow]'); shot('setup-2-refused'); click('[data-do=denied]'); shot('setup-2-help'); click('[data-do=agree]',1500)
        shot('setup-3'); click('[data-talk=setup]',2600); shot('setup-3-recording'); click('[data-talk=setup]',1300); shot('setup-3-done')
        click('[data-do=done]'); shot('home'); click('[data-talk=home]',2300); shot('home-recording'); click('[data-talk=home]',1200); click('[data-do=lang]'); shot('home-language'); g.keyboard.press('Escape'); g.wait_for_timeout(400); click('[data-do=words]'); shot('words')
        tab('chat'); shot('button'); click('#chat .fab',1500); shot('button-recording'); click('#chat .fab',300); shot('button-busy'); g.wait_for_timeout(1000); click('#chat .fab',200); click('#chat .fab',900); shot('button-message')
        tab('keyboard'); shot('keyboard'); click('[data-talk=chat]',1700); shot('keyboard-recording')
        c=b.new_context(viewport={'width':1100,'height':640},device_scale_factor=2,color_scheme=th); g=c.new_page(); g.goto((H/'index.html').as_uri()+'#windows'); g.add_style_tag(content='.demo{display:none}'); g.wait_for_timeout(1000); shot('windows'); click('#note .fab',1500); shot('windows-recording')
    # the button opening, 1/15 speed, one picture every 30 ms of real time
    s=(H/'index.html').read_text(encoding='utf8').replace('dt/4','dt/60'); t=H/'slow.html'; t.write_text(s,encoding='utf8')
    c=b.new_context(viewport={'width':390,'height':800},device_scale_factor=4); g=c.new_page(); g.goto(t.as_uri()+'#chat'); g.wait_for_timeout(1200); r=g.locator('#chat .fab').bounding_box(); g.click('#chat .fab')
    for i in range(6): g.wait_for_timeout(330); g.screenshot(path=str(H/'ref'/f'opening-{i+1}.png'),clip={'x':230,'y':r['y']-10,'width':160,'height':64})
    t.unlink(); print(er); b.close()
