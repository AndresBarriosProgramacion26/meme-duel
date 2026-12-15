// Chạy từ thư mục chứa tệp này bằng node probe.mjs [đường-dẫn-tới-experiments/rooms].
// Cần các phụ thuộc đã cài cùng build/rules.wasm và build/manifest.mjs của bản thử.
// Chỉ thêm bộ đếm vào bản mã trong RAM, giữ hai ghế, bộ bài và luật như phòng cục bộ.
import assert from 'node:assert/strict'
import {createHash} from 'node:crypto'
import {existsSync, mkdirSync, readFileSync} from 'node:fs'
import {createRequire} from 'node:module'
import {join, resolve} from 'node:path'
import {setTimeout as wait} from 'node:timers/promises'
import {fileURLToPath, pathToFileURL} from 'node:url'
import vm from 'node:vm'

const here=fileURLToPath(new URL('.',import.meta.url))
const root=process.argv[2]?resolve(process.argv[2]):resolve(here,'..')
const path=file=>join(root,file)
assert(['worker.mjs','players.mjs','build/rules.wasm','build/manifest.mjs'].every(file=>existsSync(path(file))),
  'Hãy trỏ tới bản thử đã biên dịch bằng node probe.mjs [đường-dẫn-tới-experiments/rooms].')
const tmp=process.argv[2]?join(here,'temp'):path('build')
mkdirSync(tmp,{recursive:true})
process.env.TMPDIR=process.env.TEMP=process.env.TMP=tmp
process.env.WRANGLER_SEND_METRICS='false'
const {Miniflare, Log, LogLevel, convertV4MiniflareOptions}=createRequire(path('package.json'))('miniflare')
const {Client,openRoom,stop,readViews,choice}=await import(pathToFileURL(path('players.mjs')))
const {edition}=await import(pathToFileURL(path('build/manifest.mjs')))
assert.equal(createHash('sha256').update(readFileSync(path('build/rules.wasm'))).digest('hex'),edition)
const raw=readFileSync(join(here,'Phong-ban.html'),'utf8')
const model=raw.match(/<script id="model">([\s\S]*?)<\/script>/)[1]
const cost=vm.runInNewContext(model+'\nCOST',{}, {timeout:1500})
const ttl=4500

// Mỗi điểm gắn phải khớp đúng một lần. Không ghi lại câu truy vấn đầy đủ,
// tham số, mã phòng, thông tin ghế, nước đi hoặc nội dung bộ bài.
function instrument(text){
  const inject=(before,after)=>{
    assert.equal(text.split(before).length,2,'Mã nguồn phòng đã thay đổi, cần kiểm lại bộ đếm.')
    text=text.replace(before,()=>after)
  }
  inject('seed: hex(characters(8)), first: characters(1)[0] & 1','seed: this.env.PROBE_SEED, first: 0')
  inject('this.sql = ctx.storage.sql;',[
    'const db=ctx.storage.sql;',
    'const m=this.meter={fetch:0,ws:0,close:0,alarm:0,setAlarm:0,deleteAll:0,rowsRead:0,rowsWritten:0,peakBytes:0,sql:{}};',
    'this.sql={exec:(query,...args)=>{',
    '  const c=db.exec(query,...args), records=c.toArray();',
    '  const key=query.split(" ",2).join(" ");',
    '  const t=m.sql[key]??={calls:0,read:0,written:0};',
    '  t.calls++;t.read+=c.rowsRead;t.written+=c.rowsWritten;',
    '  m.rowsRead+=c.rowsRead;m.rowsWritten+=c.rowsWritten;',
    '  m.peakBytes=Math.max(m.peakBytes,db.databaseSize);',
    '  return {toArray:()=>records,rowsWritten:c.rowsWritten};',
    '}};'
  ].join('\n'))
  for(const [method,k] of [['async fetch(request)','fetch'],['webSocketMessage(socket, raw)','ws'],
    ['webSocketClose(socket, code)','close'],['async alarm()','alarm']]){
    inject(method+' {',method+' {this.meter.'+k+'++;')
  }
  const schema=text.match(/this\.sql\.exec\(("SELECT 1 FROM sqlite_master [^"]+")\)/)
  assert(schema,'Không tìm thấy truy vấn cấu trúc phòng.')
  // Truy vấn đối chứng trên ván thứ hai đi thẳng tới SQL, tách khỏi số đọc của ván.
  const schedule='await this.ctx.storage.setAlarm(state.deadline);'
  inject(schedule,[schedule,'this.meter.setAlarm++;',
    'this.meter.afterAlarmBytes=this.ctx.storage.sql.databaseSize;',
    'if(this.env.CHECK_SCHEMA==="yes"){',
    ' const c=this.ctx.storage.sql.exec('+schema[1]+');c.toArray();',
    ' this.meter.extraSchemaReads=c.rowsRead;',
    '}'
  ].join('\n'))
  const cleanup='await this.ctx.storage.deleteAll();'
  // TRACE chỉ là hàm JavaScript trong cùng tiến trình Node, sau khi việc dọn kết thúc.
  inject(cleanup,cleanup+'this.meter.deleteAll++;await this.env.TRACE.fetch("http://127.0.0.1/trace",{method:"POST",body:JSON.stringify(this.meter)});')
  return text
}
const worker=instrument(readFileSync(path('worker.mjs'),'utf8'))
const modules=['worker.mjs','engine.mjs','build/manifest.mjs','build/rules.wasm'].map(file=>({
  type:file.endsWith('.wasm')?'CompiledWasm':'ESModule',path:path(file),...(file==='worker.mjs'?{contents:worker}:{})
}))

async function sample(seed,expectedMoves,expectedBytes,checkSchema){
  let report
  const mf=new Miniflare(convertV4MiniflareOptions({
    modules,modulesRoot:root,host:'127.0.0.1',port:0,compatibilityDate:'2026-10-15',
    log:new Log(LogLevel.ERROR),cf:false,telemetry:{enabled:false},
    durableObjects:{DUELS:{className:'DuelRoom',useSQLite:true}},
    bindings:{LAB:'loopback',ROOM_TTL:String(ttl),RATE_LIMIT:'5000',PROBE_SEED:seed.toString(16).padStart(16,'0'),CHECK_SCHEMA:checkSchema?'yes':'no'},
    serviceBindings:{TRACE:async request=>{report=await request.json();return new Response(null,{status:204})}},
    outboundService:()=>new Response('Offline lab',{status:403})
  }))
  try{
    const url=await mf.ready
    assert.equal(url.hostname,'127.0.0.1')
    let {clients,views,keys}=await openRoom(url.origin,'meo','ai-hoi')
    let moves=0
    try{
      while(views[0].state.winner===-2){
        assert(moves<3000)
        if(moves===2){
          await clients[0].close()
          await clients[1].read('paused')
          clients[0]=new Client(url.origin,keys[0])
          views=await readViews(clients,{bothPresent:true})
        }
        const [seat,request]=choice(views)
        clients[seat].send(request)
        views=await readViews(clients,{afterRev:request.rev})
        assert.equal(views[seat].receipt,'accepted')
        assert.equal(views[0].state.rev,++moves)
      }
    }finally{await stop(clients)}
    for(let j=0;!report&&j<100;j++)await wait(100)
    assert(report,'Không nhận được bộ đếm sau khi dọn phòng.')
    assert.equal(moves,expectedMoves,'Ván mẫu đã đổi. Cần kiểm tra lại số liệu trên trang.')
    assert.equal(report.peakBytes,expectedBytes,'Dung lượng đỉnh đã đổi. Cần đo lại mẫu.')
    assert.equal(report.afterAlarmBytes,12288,'Dung lượng sau khi đặt lịch đã đổi.')
    const {per}=cost.evaluate({...cost.defaults,games:1,moves})
    assert.equal(report.fetch,per.worker)
    assert.equal(report.ws,per.incoming)
    assert.equal(report.close,per.closes)
    assert.equal(report.alarm,1)
    assert.equal(report.setAlarm,1)
    assert.equal(report.deleteAll,1)
    assert.equal(report.rowsRead,per.readsWarm)
    assert.equal(report.rowsWritten,per.writesSQL)
    assert.equal(report.sql['CREATE TABLE'].written,2)
    assert.equal(report.sql['SELECT body'].read,per.readDirect)
    assert.equal(report.sql['UPDATE match'].written,per.updates)
    if(checkSchema)assert.equal(report.extraSchemaReads,2)
    console.log(JSON.stringify({moves,...report}))
  }finally{await mf.dispose()}
}
await sample(5,54,20480,false)
await sample(148,100,24576,true)
console.log('PASS · Đã đối chiếu truy vấn SQL và sự kiện của hai ván cục bộ. Không đo hóa đơn Cloudflare.')
