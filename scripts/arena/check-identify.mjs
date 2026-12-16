// Run after album.mjs. The only export goes into this test's own temp directory.
import { chromium, firefox, webkit } from '@playwright/test'
import { readFileSync, existsSync, mkdtempSync, rmSync } from 'node:fs'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createRequire } from 'node:module'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import assert from 'node:assert/strict'

const dir=resolve(process.argv[2]||fileURLToPath(new URL('../../arena/out/guide',import.meta.url)))
const engine=process.env.GUIDE_BROWSER||'chromium'
const executablePath=engine==='chromium' ? [
  process.env.MEME_CHROMIUM,chromium.executablePath(),'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
].find(x=>x&&existsSync(x)):undefined
const temp=mkdtempSync(join(tmpdir(),'md-evidence-'))
const browser=await ({chromium,firefox,webkit})[engine].launch({headless:true,downloadsPath:temp,executablePath})
const axe=readFileSync(createRequire(import.meta.url).resolve('axe-core/axe.min.js'),'utf8')
try {
  const page=await browser.newPage({viewport:{width:1420,height:884},locale:'vi-VN',reducedMotion:'reduce'})
  const issues=[]
  page.setDefaultTimeout(6400)
  page.on('pageerror',e=>issues.push(e.message))
  page.on('request',r=>{if(/^https?:/.test(r.url()))issues.push(r.url())})
  page.on('dialog',d=>d.accept())
  await page.context().setOffline(true)
  const url=pathToFileURL(join(dir,'Doi-chieu-meme.html')).href
  const load=async(code)=>{
    await page.goto(url+'#'+code)
    await page.evaluate(axe)
    await page.waitForFunction(k=>document.querySelector('#code')?.textContent.startsWith(k+'　'),code)
  }
  const click=selector=>page.locator(selector).first().click()
  async function a11y(info) {
    const results=await page.evaluate(async()=> (await window.axe.run(document,{
      runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa']}
    })).violations.map(r=>[r.id,r.nodes.slice(0,4).map(n=>n.target)]))
    if(results.length)issues.push([info,results])
  }
  await load('X1')
  const pairs=await page.evaluate(()=>library.groups.flatMap(g=>g.flatMap((a,i)=>g.slice(i+1).map(b=>[a,b]))))
  if(pairs.length){
    const [a,b]=pairs[Math.min(1,pairs.length-1)]
    await load(a)
    assert.ok((await page.textContent('#pair')).includes(b))
    await click('#pair')
    await a11y('Đối chiếu hai bản in')
    for(const [width,height] of [[1440,920],[1024,700],[375,760],[320,640]]){
      await page.setViewportSize({width,height})
      assert(await page.evaluate(async()=>{
        const d=document.querySelector('#compare')
        await document.fonts.ready
        const pics=[...d.querySelectorAll('img')]
        await Promise.all(pics.map(img=>img.decode()))
        return pics.length===2 && pics.every(i=>i.naturalWidth>0) && d.scrollWidth<=d.clientWidth+1 &&
          document.documentElement.scrollWidth<=innerWidth+1 && (innerHeight<700 || d.scrollHeight<=d.clientHeight+2)
      }), 'Compare at '+width)
    }
    await a11y('So ảnh trên điện thoại')
    if(pairs.length>1) {
      await page.keyboard.press('ArrowLeft')
      await page.keyboard.press('ArrowRight')
    }
    await click('#twins button:text-is("Xem '+b+'")')
    assert.ok((await page.title()).startsWith(b+' '))
    await page.setViewportSize({width:1420,height:884})
    await click('#reset')
    await click('#filters button:has-text("Cùng hình")')
    assert.equal(Number.parseInt(await page.textContent('#total')),new Set(pairs.flat()).size)
    await click('#pair')
    const count=pairs.length
    assert.equal(await page.textContent('#pair-position'),'Cặp 1 / '+count)
    for(let i=0;i<count;i++) {
      await page.evaluate(async()=>{
        const imgs=[...document.querySelectorAll('#twins img')]
        await Promise.all(imgs.map(img=>img.decode()))
        if(!imgs.every(i=>i.naturalWidth>0))throw Error('Missing comparison print')
      })
      if(i!==count-1)await click('#pair-next')
    }
    assert(await page.isDisabled('#pair-next'))
    await page.keyboard.press('Escape')
    await click('#reset')
  }
  await load('X1')
  assert(await page.isHidden('#pair'))
  await a11y('Bàn làm việc')
  await click('#comment')
  await a11y('Ghi chú')
  await page.selectOption('#kind','source')
  await page.fill('#body','Xem lại trước khi duyệt. <b>Không tạo liên kết.</b>')
  await page.fill('#url','https://user@example.org/trang')
  await click('#input button')
  assert(await page.locator('#write').isVisible())
  await page.fill('#url','https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s')
  await click('#input button')
  await page.keyboard.press('ArrowRight')
  assert.match(await page.title(),/^X2 /)
  await click('#comment')
  await page.selectOption('#kind','keep')
  await click('#input button')
  await click('#notes')
  await a11y('Danh sách')
  assert.equal(await page.locator('#list button').count(),2)
  const result=page.waitForEvent('download',{timeout:25000})
  await click('#save')
  const saved=await result
  assert.equal(saved.suggestedFilename(),'Gop-y-meme.json')
  const path=join(temp,'report.json')
  await saved.saveAs(path)
  const obj=JSON.parse(readFileSync(path,'utf8'))
  assert.deepEqual(obj.rows.map(r=>r.code),['X1','X2'])
  assert.deepEqual(obj.rows.map(r=>r.kind),['source','keep'])
  assert.equal(obj.rows[1].url,'')
  assert.equal(obj.rows[0].url,'https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s')
  await page.reload()
  await page.evaluate(axe)
  await click('#notes')
  for(const patch of [{code:'GHOST'},{sha256:'f'.repeat(64)},{url:'data:text/html,x'},{name:'Tên cũ'},{kind:'bad'}]) {
    const broken=structuredClone(obj)
    Object.assign(broken.rows[1],patch)
    await page.locator('#file').setInputFiles({name:'bad.json',mimeType:'application/json',buffer:Buffer.from(JSON.stringify(broken))})
    await page.locator('#report').filter({hasText:'Chưa thêm'}).waitFor()
    assert.equal(await page.locator('#list button').count(),0)
    await page.evaluate(()=>document.querySelector('#report').textContent='')
  }
  await page.locator('#file').setInputFiles(path)
  await page.locator('#report').filter({hasText:'Đã đọc 2'}).waitFor()
  await click('#list button')
  assert.equal(await page.inputValue('#body'),obj.rows[0].body)
  await page.fill('#body','Bản này ưu tiên')
  await click('#input button')
  await click('#notes')
  await page.locator('#file').setInputFiles(path)
  await page.locator('#report').filter({hasText:'Giữ lại 2'}).waitFor()
  await click('#list button')
  assert.equal(await page.inputValue('#body'),'Bản này ưu tiên')
  await click('#remove')
  assert.equal(await page.textContent('#n'),'1')
  await page.setViewportSize({width:360,height:780})
  await a11y('Điện thoại')
  await click('#reopen')
  await page.fill('#find','132')
  await a11y('Số ảnh')
  await click('#result button')
  assert.match(await page.textContent('#ticket'),/132/)
  await click('#comment')
  await a11y('Sửa trên điện thoại')
  assert.deepEqual(issues,[])
  console.log('OK · '+engine+' · kiểm tra axe · so '+pairs.length+' cặp ảnh · xuất, nạp, giữ ghi chú mới · từ chối 5 tệp · ngoại tuyến')
} finally {
  await browser.close()
  rmSync(temp,{recursive:true,force:true,maxRetries:3})
}
