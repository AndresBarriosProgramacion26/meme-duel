// Kiểm thử cục bộ tùy chọn bằng bản Playwright và Chromium đã có sẵn.
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'
import {chromium} from '@playwright/test'
import {mkdirSync} from 'node:fs'
import {join} from 'node:path'
const scratch=fileURLToPath(new URL('../build/previews/',import.meta.url))
mkdirSync(scratch,{recursive:true})
const executablePath=process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH
const browser=await chromium.launch({headless:true,executablePath,args:['--disable-background-networking','--disable-sync','--disable-breakpad','--disable-crash-reporter','--no-first-run','--disk-cache-size=1']})
try{
 for(const width of [360,1280,320,640,641,880,881,912,1024]){
  const context=await browser.newContext({viewport:{width,height:width>=1024?800:825},offline:true,locale:'vi-VN',serviceWorkers:'block'})
  const page=await context.newPage()
  const broken=[]
  page.on('pageerror',err=>broken.push(err.message))
  page.on('request',req=>{if(/^https?:/.test(req.url()))broken.push('external request')})
  await page.goto(new URL('../../../arena/out/guide/Phong-ban.html',import.meta.url).href)
  await page.evaluate(()=>Promise.all([...document.images].map(img=>img.decode())))
  const check=async label=>{
    const bad=await page.evaluate(()=>Array.from(document.querySelectorAll('html,body,section,div,button,strong,label,footer,p,.sumrow span')).filter(x=>x.scrollWidth>x.clientWidth+1&&x.clientWidth>0).map(x=>[x.className,x.id,x.scrollWidth,x.clientWidth]))
    assert.deepEqual(bad,[],String(width)+' '+label+' '+JSON.stringify(bad))
    assert.deepEqual(broken,[])
  }
  await check('default')
  assert.match(await page.locator('#monthLabel').innerText(),/600/)
  assert.equal(await page.locator('#usage .metric').count(),7)
  assert.match(await page.locator('#threshold').innerText(),/943 trận/)
  assert.match(await page.locator('#storageMath').textContent(),/106 dòng\/trận/)
  assert.match(await page.locator('#storageMath').textContent(),/425 dòng\/trận/)
  if(width===360||width===1280)await page.screenshot({path:join(scratch,'view-'+width+'.png'),fullPage:true})
  await page.locator('[data-mode=ttl]').click()
  assert.match(await page.locator('#paid').textContent(),/17,50/)
  assert.match(await page.locator('#free').textContent(),/Vượt/)
  await check('ttl')
  await page.locator('[data-preset="1000"]').click()
  assert.match(await page.locator('#free').textContent(),/Vượt/)
  assert.match(await page.locator('#paid').textContent(),/5,00/)
  await page.locator('#games').fill('')
  assert(await page.locator('#error').isVisible())
  assert(!(await page.locator('#results').isVisible()))
  await page.locator('#reset').click()
  await page.locator('#advanced summary').click()
  await page.locator('#kB').fill('12')
  assert.match(await page.locator('#error').innerText(),/13/)
  await page.locator('#kB').fill('128')
  await page.locator('#moves').fill('54')
  assert.match(await page.locator('#storageMath').textContent(),/117 dòng/)
  assert.match(await page.locator('#storageMath').textContent(),/58 dòng SQL/)
  assert.match(await page.locator('#storageMath').textContent(),/60 dòng\/trận/)
  await page.locator('#moves').fill('100')
  await page.locator('#extra').fill('20')
  await page.locator('#reconnects').fill('0')
  await page.locator('#games').fill('0')
  assert.match(await page.locator('#status').innerText(),/Chưa có lượt/)
  await page.locator('#games').fill('1000000')
  for(const id of ['operations','sql','sample','runtime','breakdown'])await page.locator('#'+id+' summary').click()
  assert.match(await page.locator('#sample').innerText(),/20\.480 byte/)
  await check('million')
  await page.locator('#kB').fill('1000000')
  await page.locator('#work').fill('30000')
  await page.locator('#cpu').fill('1000')
  await page.locator('#reconnects').fill('300')
  await page.locator('#moves').fill('3000')
  await page.locator('#minutes').fill('119')
  await page.locator('[data-mode=ttl]').click()
  await check('largest')
  if(width===360||width===1280){
    await page.locator('#reset').click()
    await page.locator('[data-preset="100"]').click()
    await page.locator('[data-mode=play]').click()
    await page.screenshot({path:join(scratch,'group-'+width+'.png'),fullPage:true})
  }
  console.log('PASS · '+width)
  await context.close()
 }
}finally{await browser.close()}
