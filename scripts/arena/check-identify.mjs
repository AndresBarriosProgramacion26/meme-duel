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
  console.log('OK · '+engine+' · 6 màn hình axe · xuất, nạp, giữ ghi chú mới · từ chối 5 tệp · ngoại tuyến')
} finally {
  await browser.close()
  rmSync(temp,{recursive:true,force:true,maxRetries:3})
}
