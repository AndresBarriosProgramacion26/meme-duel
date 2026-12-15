import {by,catalog} from './dom.mjs';

// The engine and its glue are bundled at build time. Proposals carry no
// JavaScript or WebAssembly. Use independent queues for typing and bot games.
const code = JSON.parse(by('worker').textContent);
const engine = (async()=>{
    const bytes=Uint8Array.from(atob(by('bytes').textContent),c=>c.charCodeAt(0));
    const sha=await crypto.subtle.digest('SHA-256',bytes);
    const hex=Array.from(new Uint8Array(sha),b=>b.toString(16).padStart(2,'0')).join('');
    if (hex!==catalog.engine) throw Error('Tệp Studio không toàn vẹn. Hãy mở lại bản gốc.');
    return WebAssembly.compile(bytes);
})();
by('worker').remove();
by('bytes').remove();
export function queue() {
    let worker, id=0, pending, timer;
    const stop = message => {
        clearTimeout(timer);
        worker?.terminate();
        worker=null;
        if (pending) {
            const reply=pending;
            pending=null;
            if (message) reply.fail(Error(message));
            else reply.done(null);
        }
    };
    async function request(request) {
        const ticket=++id;
        const module=await engine;
        if (ticket!==id) return null;
        if (pending) pending.done(null);
        clearTimeout(timer);
        const created=!worker;
        if (created) {
            const url=URL.createObjectURL(new Blob([code],{type:'text/javascript'}));
            try { worker=new Worker(url); } finally { URL.revokeObjectURL(url); }
            worker.onerror=()=>stop('Không mở được bộ thử. Hãy kiểm tra quyền chạy WebAssembly.');
            worker.onmessage=({data})=>{
                if (data.id!==id || !pending) return;
                clearTimeout(timer);
                pending.done(data.result);
                pending=null;
            };
        }
        return new Promise((done,fail)=>{
            pending={done,fail};
            timer=setTimeout(()=>stop('Bộ thử hết thời gian. Hãy thử ít cặp hơn.'),30000);
            try { worker.postMessage({id,request,...(created && {engine:module})}); }
            catch { stop('Trình duyệt không chuyển được bộ luật cho tác vụ nền.'); }
        });
    }
    return {request, cancel(){id++;stop();}};
}
