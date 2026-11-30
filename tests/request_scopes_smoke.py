"""Scope-aware requests and in-place support, independent of catalog theme."""
import os
from pathlib import Path
from playwright.sync_api import sync_playwright

root=Path(__file__).resolve().parents[1]
with sync_playwright()as p:
 browser=p.chromium.launch(**({'channel':os.environ['WUN_BROWSER_CHANNEL']}if os.environ.get('WUN_BROWSER_CHANNEL')else{}),headless=True)
 for language in ['en-us','pt-br']:
  page=browser.new_page(viewport={'width':390,'height':844});errors=[];page.on('pageerror',lambda e:errors.append(str(e)))
  page.set_content('<html lang="'+language+'"><section id="wun-app" class="wun" data-wun-requests></section></html>');page.add_style_tag(path=str(root/'src/Wun.Web/style.css'))
  page.evaluate("""()=>{
   location.hash='/userpluginsettings.html?pageUrl=%2FWUN%2Fweb%2Frequests.html';
   window.scopes=[{id:1,season:1,episode:null,decision:0,supportCount:1,supporting:false},{id:2,season:2,episode:null,decision:0,supportCount:1,supporting:false}];
   window.posts=[];window.ApiClient={getCurrentUserId:()=> 'fixture',getUrl:p=>p,getItems:async()=>({Items:[]}),ajax:async r=>{
    if(r.url.endsWith('/me'))return {administrator:false};
    if(r.url.includes('/search?'))return [{kind:'Series',tmdbId:'42',title:'Loki',requests:scopes,catalog:{obtained:false}}];
    if(r.url.includes('/request-scopes?'))return structuredClone(scopes);
    if(r.url.includes('/details?')){const season=Number(new URL(r.url,'http://fixture').searchParams.get('season')||1);return {kind:'Series',title:'Loki',providerKnown:true,ended:true,owned:0,released:12,selectedSeason:season,catalog:{obtained:false},seasons:[{number:1,expected:6},{number:2,expected:6}],episodes:[{number:1,title:'One',available:false,released:true}]};}
    if(r.url.includes('/support?')){const id=Number(r.url.match(/requests\/(\d+)/)[1]);const s=scopes.find(s=>s.id===id);s.supporting=r.url.includes('enabled=true');s.supportCount=s.supporting?2:1;return s;}
    if(r.type==='POST'&&r.url.endsWith('/requests')){const body=JSON.parse(r.data);posts.push(body);const s={id:3,season:body.season,episode:body.episode,decision:0,supportCount:1,supporting:true};scopes.push(s);return {...s,selection:body,existingRequest:false};}
    return {items:[],hasMore:false};
   }};
  }""")
  page.add_script_tag(path=str(root/'src/Wun.Web/app.js'));page.evaluate('WunUI.mount(document.querySelector("#wun-app"))')
  page.locator('#wun-app nav button').nth(1).click();page.locator('input[type=search]').fill('Loki');page.locator('input[type=search]').press('Enter')
  page.locator('.wun-result-body button').first.click();modal=page.locator('.wun-details');modal.locator('.wun-season-option').first.wait_for()
  pt=language.startswith('pt');season='Temporada'if pt else'Season';support='Quero também'if pt else'Want this too';supported='Apoiado'if pt else'Supported'
  modal.get_by_role('button',name=support+' · '+season+' 1 (1)',exact=True).first.click()
  modal.get_by_role('button',name=supported+' · '+season+' 1 (2)',exact=True).first.wait_for()
  modal.locator('.wun-season-option').nth(1).click();modal.get_by_role('button',name=support+' · '+season+' 2 (1)',exact=True).first.wait_for()
  assert page.evaluate('scopes[0].supporting&&!scopes[1].supporting&&posts.length===0')
  modal.get_by_role('button',name='Solicitar série inteira'if pt else'Request entire series',exact=True).click()
  confirm=page.locator('dialog').last;assert confirm.locator('select').input_value()=='series';assert confirm.locator('input:visible').count()==0
  confirm.get_by_role('button',name='Salvar'if pt else'Save',exact=True).click();page.locator('dialog:not(.wun-details)').wait_for(state='detached')
  modal.get_by_role('button',name=supported+' · '+('Série inteira'if pt else'Entire series')+' (1)',exact=True).first.wait_for()
  assert page.evaluate('posts.length===1&&posts[0].season===null&&posts[0].episode===null')
  assert modal.is_visible();assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
  modal.get_by_role('button',name='Fechar'if pt else'Close',exact=True).click();page.locator('.wun-search-results').wait_for();assert 'Loki'in page.locator('.wun-search-results').inner_text()
  assert not errors,errors;page.close()
 browser.close()
print('PASS: season-only requests, independent support, whole-series choice, retained modal, PT/EN and mobile')
