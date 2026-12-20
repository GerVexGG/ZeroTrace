import {chromium} from 'playwright-core'
import assert from 'node:assert/strict'
import {pathToFileURL} from 'node:url'
import {mkdirSync} from 'node:fs'

const browser=await chromium.launch({channel:'chrome',headless:true})
const page=await browser.newPage({viewport:{width:1440,height:900},reducedMotion:'reduce',offline:true})
const errors=[]
page.on('pageerror',e=>errors.push(String(e)))
page.on('request',r=>{if(/^https?:/.test(r.url()))errors.push(r.url())})
page.setDefaultTimeout(4000)
const out='../artifacts/screenshots'
mkdirSync(out,{recursive:true})
try{
  const url=pathToFileURL('dist/index.html').href
  await page.goto(url)
  await page.getByText(/Откройте приложение/).waitFor()
  await page.addInitScript(()=>{
    const listeners=new Set()
    const emit=data=>listeners.forEach(fn=>fn({data:{v:1,...data}}))
    let jobId,mode='normal'
    window.testMode=m=>mode=m
    window.chrome=window.chrome||{}
    window.chrome.webview={
      addEventListener:(_,cb)=>listeners.add(cb),removeEventListener:(_,cb)=>listeners.delete(cb),
      postMessage({requestId,type}){
        if(type==='inventory.cancel'){
          emit({type:'finished',jobId,seq:2,payload:{status:'Cancelled',count:0,coverage:[],error:null}})
          return
        }
        if(type!=='inventory.start')throw Error('Лишняя команда')
        jobId=crypto.randomUUID().replaceAll('-','')
        emit({type:'accepted',jobId,requestId})
        if(mode==='wait')return
        if(mode==='error'){emit({type:'finished',jobId,seq:1,payload:{status:'Failed',error:'ReadError',count:0,coverage:[]}});return}
        const sample=[
          ['Blender','Blender Foundation'],['Adobe Photoshop 2024','Adobe Inc.'],['Figma','Figma, Inc.'],
          ['Discord','Discord Inc.'],['Google Chrome','Google LLC'],['Mozilla Firefox','Mozilla'],
          ['Visual Studio Code','Microsoft Corporation'],['Notion','Notion Labs'],['VLC media player','VideoLAN'],
          ['Steam','Valve'],['Киностудия','Студия'],['Редактор аудио','Лаборатория']]
        if(mode==='long'){
          const title='Издатель и длинное название программы '.repeat(24)
          sample[0]=[title,'Пример']
          sample[1]=[title,'Пример']
        }
        const length=mode==='empty'||mode==='denied'?0:mode==='large'?10000:144
        const rows=Array.from({length},(_,i)=>{
          const [name,publisher]=sample[i]||['Utility '+i,'Издатель '+i]
          return {id:i.toString(16).padStart(32,'0'),name,publisher,scope:i%3?'HKCU':'HKLM',source:'Registry',
            registryView:i%4?'64':'32',kind:i%2?'Win32':'MSI',estimatedBytes:String((1140+i*607)%5500*1048576),
            sizeSource:'Registry',version:i===0?'4.3.2':'2.'+i+'.0',installDate:'2026-12-'+String(i%18+1).padStart(2,'0'),
            installLocation:'C:\\Program Files\\'+name,flags:{msiVerified:i%2===0,protected:i%7===3,system:i%6===4,update:false},warnings:[]}
        })
        let seq=1
        for(let i=0;i<length;i+=100)emit({type:'items',jobId,seq:seq++,payload:{entries:rows.slice(i,i+100)}})
        emit({type:'finished',jobId,seq,payload:{status:['partial','denied'].includes(mode)?'Partial':'Succeeded',count:length,coverage:['partial','denied'].includes(mode)?['MSI:partial','HKLM:64:denied']:['MSI:ok','HKLM:64:ok'],error:null}})
      }
    }
  })
  await page.reload()
  await page.locator('.entry').first().waitFor()
  await page.evaluate(()=>document.fonts.ready)
  await page.getByText('Blender',{exact:true}).first().click()
  await page.evaluate(()=>{document.querySelector('.tape .signal').textContent='ТЕСТОВЫЕ ДАННЫЕ'})
  const shot=async i=>page.screenshot({path:out+'/0'+i+'.png',animations:'disabled'})
  await shot(1)
  async function checkSize(){
    const bad=await page.evaluate(()=>[...document.querySelectorAll('body,main,.workspace,.gridLine,.demo,.demoBody,.dossier,.tools,.intro,.timer,.hunter,.stream,.triptych,.demoTitle')]
      .filter(e=>e.offsetWidth && e.scrollWidth>e.clientWidth+3).map(e=>[e.className,e.clientWidth,e.scrollWidth]))
    assert.deepEqual(bad,[])
  }
  for (const [width,height] of [[1440,900],[1280,720],[1920,1080],[960,640],[720,540],[640,440]]){
    await page.setViewportSize({width,height})
    for(let i=0;i<7;i++){
      await page.locator('nav button').nth(i).click()
      await checkSize()
      if(i) {
        assert.match(await page.locator('.signal').innerText(),/ДЕМО/)
        if(i===1&&width>=960) assert.ok(await page.locator('.timeline button').evaluate(el=>el.getBoundingClientRect().bottom<=innerHeight))
        if(width===1440)await shot(i+1)
        await page.locator('.demo button').first().click()
      }
    }
    console.log('7 экранов',width,height)
  }
  await page.locator('nav button').first().click()
  await page.locator('.entry').first().click()
  await page.locator('.back').click()
  await page.waitForFunction(()=>document.activeElement.matches('.scroller'))
  await page.keyboard.press('Enter')
  await page.locator('.back').waitFor()
  await page.keyboard.press('Control+f')
  await page.waitForFunction(()=>document.activeElement.matches('input[type=search]'))
  await page.setViewportSize({width:1440,height:900})
  const mode=async next=>{await page.evaluate(m=>window.testMode(m),next);await page.keyboard.press('F5')}
  await mode('wait')
  await page.locator('.refresh').click()
  await page.getByText(/Обновление отменено/).waitFor()
  await mode('error')
  await page.getByText(/Не удалось прочитать/).waitFor()
  assert.ok(await page.locator('.entry').count())
  await mode('empty')
  await page.getByText('Регистраций не найдено').waitFor()
  await mode('denied')
  await page.getByText(/Не удалось проверить все ветки/).waitFor()
  await mode('partial')
  await page.getByText(/Неполный список/).waitFor()
  await page.getByText('Adobe Photoshop 2024',{exact:true}).first().click()
  await page.getByText('Сверка неполная').waitFor()
  await mode('error')
  await page.getByText(/Неполный список/).waitFor()
  await mode('long')
  const longTitle='Издатель и длинное название программы'
  const longRows=page.locator('.entry .name b[title]').filter({hasText:longTitle})
  await longRows.first().click()
  assert.equal(await longRows.count(),2)
  assert.equal(await page.locator('.data h2').textContent(),(longTitle+' ').repeat(24))
  await checkSize()
  await page.emulateMedia({forcedColors:'active',reducedMotion:'reduce'})
  await page.locator('.scroller').focus()
  await page.keyboard.press('ArrowDown')
  await page.keyboard.press('Space')
  assert.equal(await page.locator('.entry[aria-selected=true]').count(),1)
  await checkSize()
  await page.emulateMedia({forcedColors:'none',reducedMotion:'reduce'})
  await mode('large')
  await page.locator('.scroller').focus()
  await page.keyboard.press('End')
  await page.locator('#r9999').waitFor()
  await page.keyboard.press('Space')
  await page.keyboard.press('Control+f')
  const input=page.getByRole('searchbox')
  await input.fill('Blender')
  await page.getByText('Скрыто · 1').waitFor()
  await input.fill('НетТакойПрограммы')
  await page.getByText('Совпадений нет').waitFor()
  await page.getByText('Сбросить фильтры').click()
  assert.ok(await page.locator('.entry').count()<50)
  const times=await page.evaluate(async()=>{
    const times=[],input=document.querySelector('input[type=search]')
    const setter=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set
    for(let i=0;i<35;i++){
      const t=performance.now()
      setter.call(input,i%2?'Utility 9':'')
      input.dispatchEvent(new Event('input',{bubbles:true}))
      await new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve)))
      if(i>=5)times.push(performance.now()-t)
    }
    return times
  })
  console.log('30 вводов, p95 (мс)',times.sort((a,b)=>a-b)[28])
  for (const scale of [1,1.25,1.5,2]) {
    const scaled=await browser.newPage({viewport:{width:Math.round(1440/scale),height:Math.round(900/scale)},deviceScaleFactor:scale,offline:true})
    await scaled.goto(url)
    await scaled.getByText(/Откройте приложение/).waitFor()
    await scaled.locator('nav button').nth(1).click()
    await scaled.locator('.timeline button').click()
    assert.equal(await scaled.evaluate(()=>devicePixelRatio),scale)
    assert.ok(await scaled.evaluate(()=>document.documentElement.scrollWidth<=innerWidth))
    await scaled.close()
  }
  console.log('Контраст, длинные названия, эмуляция DPR 1/1.25/1.5/2 — OK')
  assert.deepEqual(errors,[])
  console.log('OK')
}finally{await browser.close()}
