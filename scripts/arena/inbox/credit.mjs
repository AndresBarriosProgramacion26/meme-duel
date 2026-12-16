// Optional, untrusted notes travel with an image, even when its number changes.
// The picker never navigates to, fetches or renders a link entered here.
// Windows “Copy as path” includes quotes. Check pasted paths inside prose too.
export function hasPrivateCredit(source) {
    return /(?:^|[\s"'‘’“”«»(\[<{:=])(?:[a-z]:[\\/]|\\\\|file:|data:|javascript:)|https?:\/\/[^/?#\s]+@|[?&](?:access_token|token|auth|password|signature|api_key)=/iu.test(source);
}

export function readCredit(value, time) {
    const source=value.normalize('NFC').trim();
    const credit={};
    if (/[\u0000-\u001f\u007f-\u009f\u2028-\u202e\u2066-\u2069\ud800-\udfff]/u.test(value)) throw Error('Dùng một dòng chữ thông thường cho nguồn ảnh.');
    if (source) {
        if (new TextEncoder().encode(source).length>512)
            throw Error('Nguồn dài hơn 512 byte. Hãy rút gọn về tên tác giả hoặc liên kết bài gốc.');
        if (hasPrivateCredit(source))
            throw Error('Bỏ đường dẫn máy, thông tin đăng nhập hoặc mã chia sẻ riêng trước khi gửi.');
        credit.source=source;
    }
    const stamp=time.trim().replace(',','.');
    if (stamp) {
        const tokens=stamp.split(':');
        const tail=tokens.pop();
        if (tokens.length>2 || !/^\d{1,6}(?:\.\d{1,3})?$/u.test(tail) ||
            tokens.some(k=>!/^\d{1,2}$/u.test(k)) ||
            (tokens.length>0 && (+tail>=60 || +tokens.at(-1)>=60)))
            throw Error('Dùng phút và giây như 05:01 hoặc giờ, phút và giây như 01:05:01,250.');
        const seconds=tokens.reduce((total,n)=>60*total+Number(n),0)*60+Number(tail);
        if (seconds>=360000)throw Error('Mốc cuối cùng là 99:59:59,999.');
        credit.atMs=Math.round(seconds*1000);
    }
    return Object.keys(credit).length?credit:undefined;
}

export function printMark(ms) {
    if (!Number.isInteger(ms))return '';
    const pad=n=>String(n).padStart(2,'0');
    const hour=Math.floor(ms/3600000);
    const fraction=ms%1000;
    return (hour?pad(hour)+':':'')+pad(Math.floor(ms/60000)%60)+':'+pad(Math.floor(ms/1000)%60)+
        (fraction?','+String(fraction).padStart(3,'0'):'');
}
