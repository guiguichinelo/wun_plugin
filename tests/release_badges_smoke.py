"""Compact release badges, series lifecycle, localization and native themes."""
import os
from pathlib import Path
from playwright.sync_api import sync_playwright
root=Path(__file__).resolve().parents[1]
with sync_playwright() as p:
 b=p.chromium.launch(channel=os.environ.get('WUN_BROWSER_CHANNEL','msedge'),headless=True)
 for lang in ['pt-BR','en']:
  for theme in ['#fff','#151515']:
   page=b.new_page(viewport={'width':390,'height':844})
   page.set_content('<html lang="'+lang+'"><body style="background:'+theme+';color:'+('#111' if theme=='#fff' else '#fff')+'"><section id="wun-app" class="wun"></section></body></html>')
   page.add_style_tag(path=str(root/'src/Wun.Web/style.css'))
   page.evaluate("""()=>{
    location.hash='/userpluginsettings.html?pageUrl=%2FWUN%2Fweb%2Frequests.html';
    window.ApiClient={getCurrentUserId:()=> 'fixture',getUrl:p=>p,getItems:async()=>({Items:[]}),ajax:async r=>r.url.endsWith('/me')?{Administrator:false}:r.url.includes('/requests?')?{Items:['Upcoming','Airing','AwaitingEpisodes','Released','Undated','InProduction','ProductionCanceled','Ended','Planned','PostProduction','DigitalUpcoming','Unavailable'].map((state,i)=>({Id:i+1,Selection:{Kind:i?'Series':'Movie',Title:'Title '+i,TmdbId:String(i+1)},Decision:1,Availability:1,Release:{State:state,Next:state==='AwaitingEpisodes'?null:{Date:'2099-11-26',Type:i?'Episode':'Cinema',Country:i?null:'BR',Season:i?1:null,Episode:i?2:null},Events:[]}})),HasMore:false}:[]};
   }""")
   page.add_script_tag(path=str(root/'src/Wun.Web/app.js'));page.evaluate('WunUI.mount(document.querySelector("#wun-app"))')
   page.locator('.wun-release-badge').first.wait_for()
   badges=page.locator('.wun-release-badge');assert badges.count()==11
   labels=badges.all_text_contents();assert ('Em breve' if lang=='pt-BR' else 'Coming soon') in labels[0]
   assert '2099' not in labels[0] and '2099' in badges.first.get_attribute('title')
   assert ('Em lan' if lang=='pt-BR' else 'New episodes') in labels[1]
   assert ('Aguardando novos' if lang=='pt-BR' else 'Awaiting new') in labels[2]
   assert ('Em produ' if lang=='pt-BR' else 'In production') in labels[4]
   assert ('cancelada' if lang=='pt-BR' else 'canceled') in labels[5]
   assert ('Digital em breve' if lang=='pt-BR' else 'Digital release soon') in labels[9]
   assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
   page.close()
 b.close()
print('PASS compact badges: upcoming movie, airing series/anime, hiatus, ended, PT/EN, light/dark and mobile')
