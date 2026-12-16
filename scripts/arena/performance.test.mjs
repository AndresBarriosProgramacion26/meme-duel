import assert from 'node:assert/strict';
import {test} from 'node:test';
import {summarize} from './performance.mjs';

function trial(name, ms = 20) {
    const phases = ['home_warm', 'library_open', 'library_next', 'library_previous',
        'library_read', 'library_reread', 'library_return', 'archive_open'].map(name => {
        const frames = name.endsWith('_open') ? 1 : 2;
        return {name, frames, loaded: 1, over20Ms: 1, over33Ms: 0, metrics: [
            {name:'frame_ms', samples: frames, p95: ms, max: ms + 1},
            {name:'texture_bytes', max: 4 * 1024 * 1024},
            {name:'gpu_ms', samples: 1},
        ]};
    });
    return {name, record: {schema: 1, unity:'6000', cpu:'A', gpu:'B', driver:'C', width:1600, height:900,
        antiAliasing:4, vsync:1, targetFps:60, frameTimingEnabled:true, development:false, pages:3,
        forwardCards:40, returnCards:40, processToHomeMs:2300, phases}};
}

test('reports per-run medians, distinguishes startup, and counts full print loads from open through return', () => {
    const {median} = summarize([trial('a', 12), trial('b', 38), trial('c', 23)]);
    assert.equal(median.next, 23);
    assert.equal(median.warmMax, 24);
    assert.equal(median.textureMiB, 4);
    assert.equal(median.loads, 6);
    assert.equal(median.over20, 5);
    assert.equal(median.gpuCoverage, 50);
    assert.equal(summarize([trial('a', 15), trial('b', 21)]).median.read, 18);
});

test('rejects incomplete runs or comparisons across different settings', () => {
    const a = trial('a');
    assert.throws(() => summarize([]), /ít nhất/);
    assert.throws(() => summarize([a, a]), /một lần/);
    for (const change of [
        r => { r.height = 1080; }, r => { delete r.driver; }, r => { r.frameTimingEnabled = false; },
        r => { r.returnCards--; }, r => { r.phases.pop(); }, r => { r.phases.push(r.phases[0]); },
        r => { r.phases[2].frames++; }, r => { r.phases[3].metrics[0].samples--; },
        r => { r.phases[4].over33Ms = 2; }, r => { r.phases[4].metrics[2].samples = 4; },
        r => { r.phases[0].metrics[0].max = NaN; },
    ]) {
        const b = trial('b');
        change(b.record);
        assert.throws(() => summarize([a, b]));
    }
    const incomplete = trial('c');
    delete incomplete.record.driver;
    assert.throws(() => summarize([incomplete]), /driver/);
});

test('does not invent GPU samples when the display driver supplies none', () => {
    const a = trial('a');
    for (const p of a.record.phases) p.metrics.pop();
    assert.equal(summarize([a]).median.gpuCoverage, 0);
});
