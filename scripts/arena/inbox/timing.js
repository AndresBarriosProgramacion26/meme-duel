// A cue describes an instant in the original native movie. Do not trim,
// re-encode, draw or upload the video here. Open the decoder on demand only.
function filmTiming($, refresh) {
    const toggle = $('show-timing'), box = $('timing'), monitor = $('monitor');
    const slider = $('time-film'), note = $('clock-note'), play = $('toggle-film');
    const seconds = ms => (ms / 1000).toFixed(3).replace('.', ',') + ' s';
    let source = null, url = '', video = null, length = 0, stopAt = 0, raf = 0;
    function close() {
        if (!video) return;
        cancelAnimationFrame(raf);
        const old = video;
        video = null;
        source = null;
        old.pause();
        old.removeAttribute('src');
        old.load();
        monitor.replaceChildren();
        URL.revokeObjectURL(url);
        length = stopAt = 0;
        toggle.setAttribute('aria-expanded', 'false');
        toggle.textContent = 'Căn nhịp ra đòn';
        box.hidden = true;
        $('adjust').hidden = true;
    }
    function clock(ms) {
        const at = Math.min(length, Math.max(0, ms));
        slider.value = at;
        slider.setAttribute('aria-valuetext', seconds(at));
        $('clock').textContent = seconds(at);
        $('mark-film').disabled = at < 300;
        $('back-film').disabled = at <= 0;
        $('next-film').disabled = at >= length;
    }
    function range() {
        const marked = source.impactMs;
        const first = marked ? Math.max(0, marked - 5200) : 0;
        const end = Math.min(length, (marked || 5200) + 140);
        return {first, end};
    }
    function describe() {
        const {first, end} = range();
        const hit = source.impactMs;
        note.textContent = (hit ? 'Đã đánh dấu ' + seconds(hit) + '. ' : 'Chưa đặt mốc. ') +
            'Phát từ ' + seconds(first) + ' đến ' + seconds(end) +
            (hit && hit < 5200 ? '. Lá X1 giữ trên màn hình đến giây ' + seconds(8000 - hit) + ' của cảnh.' : '.') +
            (hit && length + 1 - hit < 140 ?
                ' Mốc sát cuối clip. Nếu có thể, chừa 0,14 giây sau cú đánh để chuyển cảnh tự nhiên hơn.' : '') +
            (video.videoWidth * video.videoHeight > 1920 * 1080 || Math.max(video.videoWidth,video.videoHeight) > 1920 ?
                ' Clip lớn hơn giới hạn 1080p của game. Vẫn có thể gửi nguyên tệp để duyệt.' : '');
        $('reset-film').disabled = !hit;
    }
    function seek(ms) {
        video.pause();
        stopAt = 0;
        const at = Math.max(0, Math.min(ms, length));
        video.currentTime = at / 1000;
        clock(at);
    }
    function follow() {
        if (!video || video.paused) return;
        const ms = Math.round(video.currentTime * 1000);
        if (stopAt && ms >= stopAt) { seek(stopAt); return; }
        clock(ms);
        raf = requestAnimationFrame(follow);
    }
    function run() {
        const current = video;
        current.play().catch(() => {
            if (current === video && current.error)
                note.textContent = 'Không đọc được đoạn này. Bạn vẫn có thể gửi nguyên tệp.';
        });
    }
    slider.oninput = () => seek(Number(slider.value));
    $('back-film').onclick = () => seek(Number(slider.value) - 33);
    $('next-film').onclick = () => seek(Number(slider.value) + 33);
    $('mark-film').onclick = () => {
        seek(Number(slider.value));
        source.impactMs = Number(slider.value);
        describe();
        refresh();
    };
    $('reset-film').onclick = () => {
        delete source.impactMs;
        seek(0);
        describe();
        refresh();
    };
    $('test-film').onclick = () => {
        const {first,end} = range();
        seek(first);
        stopAt = end;
        run();
    };
    play.onclick = () => {
        if (!video.paused) { video.pause(); return; }
        stopAt = 0;
        if (video.ended || Number(slider.value) >= length) seek(0);
        run();
    };
    function open(film) {
        if (video) { close(); return; }
        source = film;
        video = document.createElement('video');
        const current = video;
        current.preload = 'auto';
        current.playsInline = true;
        current.muted = current.defaultMuted = true;
        current.disablePictureInPicture = true;
        current.setAttribute('aria-label','Xem thử đoạn phim X1 đã tắt tiếng');
        toggle.setAttribute('aria-expanded','true');
        toggle.textContent = 'Đóng khung căn nhịp';
        box.hidden = false;
        note.textContent = 'Đang đọc thời lượng clip trên máy…';
        play.textContent = 'Phát';
        monitor.replaceChildren(current);
        current.onloadedmetadata = () => {
            if (video !== current) return;
            length = Math.floor(current.duration * 1000) - 1;
            if (!Number.isSafeInteger(length) || length < 300 || length > 86400000) {
                note.textContent = 'Clip cần dài ít nhất 0,301 giây và tối đa một ngày để căn nhịp.';
                return;
            }
            slider.max = length;
            $('adjust').hidden = false;
            describe();
            seek(source.impactMs || 0);
        };
        current.onerror = () => {
            if (video !== current) return;
            $('adjust').hidden = true;
            note.textContent = 'Trình duyệt không đọc được hình. Bạn vẫn có thể gửi clip gốc để kiểm tra.';
        };
        current.onplay = () => {
            if (video !== current) return;
            play.textContent = 'Tạm dừng';
            cancelAnimationFrame(raf);
            follow();
        };
        current.onpause = () => {
            if (video !== current) return;
            play.textContent = 'Phát';
            cancelAnimationFrame(raf);
            clock(Math.round(current.currentTime * 1000));
        };
        url = URL.createObjectURL(film.blob);
        current.src = url;
    }
    return {toggle: open, close, time: seconds};
}
