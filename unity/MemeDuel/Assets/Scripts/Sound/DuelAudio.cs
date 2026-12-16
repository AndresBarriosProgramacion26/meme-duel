using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MemeDuel
{
    /// <summary>Original music and cues rendered into stereo PCM. Owns only its child sources.</summary>
    [DisallowMultipleComponent]
    public sealed partial class DuelAudio : MonoBehaviour
    {
        const int Rate = 24000;
        const int Voices = 7;
        const double DownbeatDelay = .10;
        const float DuckGain = .36f;
        static readonly int[] LinkPitches = { 67, 69, 71, 74, 76, 79 }; // G major pentatonic
        readonly Dictionary<(string, int), AudioClip> clips = new Dictionary<(string, int), AudioClip>();
        readonly AudioSource[] effects = new AudioSource[Voices];
        // Three short sounds can overlap at the tap limit. The pond and prize
        // machine have their own voices so other taps cannot truncate their tails.
        // Keep the cursor separate, as the card draw pitch depends on the effects cursor.
        const int ShortPropVoices = 3, PoolProp = 7, PrizeProp = 20;
        readonly AudioSource[] props = new AudioSource[ShortPropVoices + 2];
        int nextPropVoice;
        float nextProp;
        readonly ConcurrentQueue<(string kind, int variant, float[] pcm)> prepared =
            new ConcurrentQueue<(string, int, float[])>();
        GameObject bus;
        AudioSource lobby, duel, charge, impact, accent, body, meter;
        CancellationTokenSource lifetime;
        Task<float[][]> music;
        int next;
        float mix, fade, duck = 1f, musicGain = .55f, fxGain = .8f;
        float duckUntil, nextHover, nextTap;
        bool inBattle, started;

        void Awake()
        {
            bus = new GameObject("Duel audio");
            bus.transform.SetParent(transform, false);
            lobby = Source(true);
            duel = Source(true);
            charge = Source();
            impact = Source();
            accent = Source();
            body = Source();
            meter = Source();
            for (int i = 0; i < effects.Length; ++i) effects[i] = Source();
            for (int i = 0; i < props.Length; ++i)
            {
                props[i] = Source();
                props[i].priority = 160;
            }
            TimelineSources();

            // DSP calculations run off the main thread. Unity objects are touched only on the main thread.
            lifetime = new CancellationTokenSource();
            var token = lifetime.Token;
            var ready = prepared;
            music = Task.Run(() =>
            {
                // Keep long effects and tightly timed chain cues off the animation frame.
                foreach (var kind in new[] {
                    "impact", "charge", "win", "lose", "tie", "quake", "directHit", "finishHit",
                    "coil", "rush", "tick", "stop", "empty", "drop", "parade", "cadence", "companion",
                    "linkup", "resolve", "succeed", "negated", "lost", "prop", "mate", "stand" })
                {
                    int variants = Variants(kind);
                    for (int v = 0; v < variants; ++v)
                    {
                        token.ThrowIfCancellationRequested();
                        ready.Enqueue((kind, v, Score.Sound(kind, v)));
                    }
                }
                return new[] { Score.Track(false, token), Score.Track(true, token) };
            }, token);
            ApplyVolumes();
        }

        AudioSource Source(bool loop = false)
        {
            var s = bus.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.priority = loop ? 72 : 96;
            return s;
        }

        public float ClipGain=>capture==null?fxGain:0;
        public void SetVolume(float music, float effects)
        {
            musicGain = Mathf.Clamp01(music);
            fxGain = Mathf.Clamp01(effects);
            if (bus == null) return;
            if (fxGain == 0f && !performing) StopEffects();
            if (capture == null) ApplyVolumes();
        }

        public void SetBattle(bool battle)
        {
            inBattle = battle;
            if (!started) mix = battle ? 1f : 0f;
            if (!battle && bus != null)
            {
                DropAction();
            }
        }

        void ApplyVolumes()
        {
            var gain = musicGain * duck * fade;
            lobby.volume = gain * (1f - mix);
            duel.volume = gain * mix;
            foreach (var s in effects) s.volume = fxGain;
            foreach (var s in props) s.volume = fxGain;
            body.volume = meter.volume = accent.volume = charge.volume = impact.volume = fxGain;
            companion.volume = parade.volume = fxGain;
            cadence.volume = musicGain;
        }

        static AudioClip Clip(string name, float[] pcm)
        {
            var clip = AudioClip.Create(name, pcm.Length / 2, 2, Rate, false);
            clip.SetData(pcm, 0);
            return clip;
        }

        void Update()
        {
            if (capture != null) return;
            if (prepared.TryDequeue(out var sound) && !clips.ContainsKey((sound.kind, sound.variant)))
                clips.Add((sound.kind, sound.variant), Clip(sound.kind + " " + sound.variant, sound.pcm));
            if (music != null && music.IsCompleted)
            {
                var done = music;
                music = null;
                if (done.IsFaulted) Debug.LogException(done.Exception, this);
                else if (!done.IsCanceled)
                {
                    lobby.clip = Clip("Open Tabs • Menu", done.Result[0]);
                    duel.clip = Clip("Open Tabs • Duel", done.Result[1]);
                }
            }
            if (!started && lobby.clip != null && duel.clip != null)
            {
                // Keep both arrangements sample-aligned so switching screens never restarts the phrase.
                double downbeat = AudioSettings.dspTime + DownbeatDelay;
                lobby.PlayScheduled(downbeat);
                duel.PlayScheduled(downbeat);
                started = true;
            }
            float dt = Time.unscaledDeltaTime;
            var goal = inBattle ? 1f : 0f;
            var damp = Underscore(Time.unscaledTime);
            if (started && fade >= 1f && mix == goal && duck == damp) return;
            AdvanceMix(dt, goal, damp);
            ApplyVolumes();
        }

        void AdvanceMix(float dt, float goal, float damp)
        {
            mix = Mathf.MoveTowards(mix, goal, dt * 1.7f);
            if (started) fade = Mathf.MoveTowards(fade, 1f, dt * 1.9f);
            duck = Mathf.MoveTowards(duck, damp, dt * (duck > damp ? 12f : 2.4f));
        }

        // "draw" is reserved for drawing a card, including the opening deal.
        internal static string ResultCue(int winner) => winner == 0 ? "win" : winner == 1 ? "lose" : "tie";

        static int Variants(string name)
        {
            switch(name){
                case "charge":case "impact":case "summon":return 7;
                case "tick":case "chain":return 6;
                case "linkup":return LinkPitches.Length;
                case "rush":return 2;
                case "directHit":return 3;
                case "companion":case "mate":return MateLengths.Length;
                case "stand":return StandLengths.Length;
                case "prop":return PropLengths.Length;
                default:return 1;
            }
        }
        /// <summary>Summon variants run from Fusion through high-level summons. Linkup takes the zero-based chain index.</summary>
        public void Cue(string kind, int variant = 0)=>PlayCue(kind,variant,0);
        public void SceneryCue(int id,float x)=>PlayCue("prop",id,x);
        public void MateCue(int index,float x)=>PlayCue("mate",index,x);
        public void StandCue(int style,float x)=>PlayCue("stand",style,x);
        public void EndProps()
        {
            if (bus == null) return;
            foreach (var source in props) StopVoice(source);
            nextPropVoice=0;
            nextProp=0;
        }
        void PlayCue(string kind,int variant,float pan)
        {
            if (!isActiveAndEnabled || bus == null || string.IsNullOrEmpty(kind)) return;
            if (fxGain <= 0f && kind!="cadence" && kind!="parade") return;
            var now = capture == null ? Time.unscaledTime : capture.Seconds;
            if (kind == "hover")
            {
                if (now < nextHover) return;
                nextHover = now + .095f;
            }
            if (kind == "tap")
            {
                if (now < nextTap) return;
                nextTap = now + .035f;
            }
            bool scenery = kind == "prop" || kind == "mate" || kind == "stand";
            if (scenery)
            {
                if (performing || now < nextProp || (uint)variant >= Variants(kind)) return;
                // Both the hardware mixer and recorded takes use this same limit.
                nextProp = now + .165f;
            }
            int v = Mathf.Clamp(variant, 0, Variants(kind)-1);
            AudioClip clip = null;
            float[] pcm = null;
            if (capture != null)
            {
                pcm = capture.Sound(kind, v);
                if (pcm == null) return;
            }
            else if (!clips.TryGetValue((kind, v), out clip))
            {
                var samples = Score.Sound(kind, v);
                if (samples == null) return;
                clip = Clip(kind + " " + v, samples);
                clips.Add((kind, v), clip);
            }

            AudioSource s;
            switch (kind)
            {
                case "cadence": s=cadence;break;
                case "parade": s=parade;break;
                case "companion": s=companion;break;
                case "prop" when v == PoolProp: s = props[ShortPropVoices]; break;
                case "prop" when v == PrizeProp: s = props[ShortPropVoices + 1]; break;
                case "prop": case "mate": case "stand":
                    s = props[nextPropVoice];
                    nextPropVoice = (nextPropVoice + 1) % ShortPropVoices;
                    break;
                case "linkup": case "resolve": case "succeed": case "negated": case "lost":
                    // BoardBeats defers the summon charge until replies end. Reuse its
                    // timed voice so a seek cancels the chain and fast steps never stack.
                    s = charge;
                    break;
                case "charge":
                    StopVoice(impact);
                    s = charge;
                    duckUntil = now + 1.25f;
                    break;
                case "impact":
                    s = impact;
                    duckUntil = now + 1.25f;
                    break;
                case "quake": case "directHit": case "finishHit": case "drop":
                case "coil": case "rush":
                    s = body;
                    duckUntil = Mathf.Max(duckUntil, now + (kind == "finishHit" ? .95f : .52f));
                    break;
                case "tick": case "stop": case "empty":
                    s = meter;
                    break;
                case "start": case "win": case "lose": case "tie":
                    StopVoice(charge);
                    StopVoice(impact);
                    s = accent;
                    duckUntil = now + (pcm == null ? clip.length : pcm.Length / (2f * Rate)) * .82f;
                    break;
                case "skip":
                    StopVoice(charge);
                    StopVoice(impact);
                    duckUntil = now;
                    s = effects[next++ % Voices];
                    break;
                default:
                    s = effects[next++ % Voices];
                    break;
            }
            if (scenery) s.panStereo = float.IsNaN(pan) ? 0f : Mathf.Clamp(pan, -1f, 1f) * .55f;
            float pitch = kind == "draw" || kind == "flip" ? 1f + (next % 5 - 2) * .014f : 1f;
            if (capture != null)
            {
                capture.Play(s, pcm, pitch);
                return;
            }
            bool follows=Array.IndexOf(timed,s)>=0;
            s.pitch = follows?speed:pitch;
            s.clip = clip;
            s.Play();
            if(paused&&follows)s.Pause();
        }

        void StopVoice(AudioSource source)
        {
            if (capture == null) source.Stop();
            else capture.Stop(source);
        }

        void StopEffects()
        {
            foreach (var s in effects) StopVoice(s);
            EndProps();
            StopVoice(charge);
            StopVoice(impact);
            StopVoice(accent);
            StopVoice(body);
            StopVoice(meter);
            StopVoice(companion);
            EndSealScore();
            duckUntil = 0f;
        }

        void OnDisable()
        {
            if (bus == null) return;
            capture?.Rewind();
            started = false;
            fade = 0f;
            lobby.Stop();
            duel.Stop();
            StopEffects();
            ApplyVolumes();
        }

        void OnDestroy()
        {
            capture = null;
            lifetime?.Cancel();
            lifetime?.Dispose();
            foreach (var pair in clips) Destroy(pair.Value);
            if (lobby != null && lobby.clip != null) Destroy(lobby.clip);
            if (duel != null && duel.clip != null) Destroy(duel.clip);
            if (bus != null) Destroy(bus);
        }

        // The score and the effects share a small, deterministic stereo synthesizer.
        // Times are in seconds. Pitches are MIDI note numbers unless explicitly in Hz.
        internal sealed partial class Score
        {
            const double Beat = .60; // 100 BPM, four beats per bar
            const int Bars = 24;
            enum Voice { Keys, Bass, Chime, Lead, Air }
            static readonly float[] Sine = MakeSine();
            readonly float[] pcm;
            readonly int frames;
            readonly bool loop;
            uint random = 0x918273u;

            Score(double length, bool repeat = false)
            {
                frames = (int)Math.Round(length * Rate);
                pcm = new float[frames * 2];
                loop = repeat;
            }

            static float[] MakeSine()
            {
                var wave = new float[16384];
                for (int i = 0; i < wave.Length; ++i) wave[i] = (float)Math.Sin(2 * Math.PI * i / wave.Length);
                return wave;
            }

            static float Sin(double turns) => Sine[(int)(turns * 16384) & 16383];
            static double Hz(int note) => 440.0 * Math.Pow(2, (note - 69) / 12.0);

            float Noise()
            {
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                return unchecked((int)random) / 2147483648f;
            }

            // Samples ringing across bar 24 are mixed into bar 1, including delayed notes.
            void Mix(int frame, float value, float pan)
            {
                if (frame >= frames)
                {
                    if (!loop) return;
                    frame -= frames;
                }
                pcm[2 * frame] += value * (1f - pan * .68f);
                pcm[2 * frame + 1] += value * (1f + pan * .68f);
            }

            static float Gate(int i, int n, int attack, int release)
            {
                float a = i < attack ? i / (float)attack : 1f;
                return i >= n - release ? a * (n - 1 - i) / release : a;
            }

            void Note(Voice voice, double at, int key, double length, float gain, float pan = 0f)
            {
                int n = (int)(length * Rate), start = (int)(at * Rate);
                int rise = voice == Voice.Air ? n / 5 : voice == Voice.Keys ? 150 : 66;
                int fall = voice == Voice.Bass ? Math.Min(640, n / 3) : n / 3;
                double step = Hz(key) / Rate;
                float decay = (float)Math.Exp(-(voice == Voice.Chime ? 4.5 : voice == Voice.Keys ? 2.4 : .95) / n);
                float envelope = 1f;
                for (int i = 0; i < n; ++i)
                {
                    double p = i * step;
                    float wave;
                    switch (voice)
                    {
                        case Voice.Bass:
                            wave = Sin(p) + .31f * Sin(2 * p) + .14f * envelope * Sin(3 * p);
                            break;
                        case Voice.Keys:
                            wave = Sin(p + .095 * envelope * Sin(p * 2.002)) + .16f * Sin(p * 1.005);
                            break;
                        case Voice.Chime:
                            wave = Sin(p) + envelope * (.36f * Sin(p * 2.012) + .12f * Sin(p * 3.995));
                            break;
                        case Voice.Lead:
                            double vibrato = .035 * Sin(i * 5.2 / Rate);
                            wave = .73f * Sin(p + vibrato) + .30f * Sin(.996 * p) + .13f * Sin(3 * p);
                            break;
                        default:
                            wave = (Sin(.996 * p) + Sin(1.004 * p)) * .62f;
                            break;
                    }
                    Mix(start + i, wave * envelope * Gate(i, n, rise, fall) * gain, pan);
                    envelope *= decay;
                }
            }

            void Glide(double at, double length, double fromHz, double toHz, float gain, float pan = 0f, bool swell = false)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                double phase = 0;
                for (int i = 0; i < n; ++i)
                {
                    float t = i / (float)n;
                    float left = 1f - t;
                    double pitch = swell ? fromHz + (toHz - fromHz) * t * t :
                        toHz + (fromHz - toHz) * left * left * left * left;
                    phase += pitch / Rate;
                    float amplitude = swell ? t : left * left;
                    Mix(start + i, gain * amplitude * Gate(i, n, 32, n / 8) * Sin(phase), pan);
                }
            }

            // Band-limited noise with independently moving cutoffs for hats, paper and transition sweeps.
            void Brush(double at, double length, float gain, float tone, float pan = 0f, bool rise = false)
            {
                int start = (int)(at * Rate), n = (int)(length * Rate);
                float low = 0f, high = 0f;
                for (int i = 0; i < n; ++i)
                {
                    float t = i / (float)n;
                    float filter = tone * (rise ? .12f + .88f * t : 1f - .6f * t);
                    low += (Noise() - low) * filter;
                    high += (low - high) * filter * .42f;
                    float amplitude = rise ? t * t : (1f - t) * (1f - t);
                    Mix(start + i, (low - high) * gain * amplitude * Gate(i, n, 25, n / 5), pan);
                }
            }

            void Kick(double at, float gain)
            {
                Glide(at, .245, 122, 42, gain);
                Glide(at, .075, 180, 75, gain * .27f);
                Brush(at, .027, gain * .42f, .5f);
            }

            void Clap(double at, float gain)
            {
                Glide(at, .11, 222, 168, gain * .40f);
                Brush(at, .066, gain, .77f, -.20f);
                Brush(at + .013, .055, gain * .76f, .83f, .32f);
                Brush(at + .026, .18, gain * .67f, .60f);
            }

            float[] Finish(float trim)
            {
                // Soft compression leaves room for a second cue on top of the music.
                for (int i = 0; i < pcm.Length; ++i)
                {
                    float x = pcm[i] * trim;
                    pcm[i] = x / (1f + Math.Abs(x) * 1.4f);
                }
                return pcm;
            }

            // Open Tabs. Each row contains a bass note followed by a close four-note voicing.
            static readonly int[,] Changes =
            {
                { 36, 55, 59, 62, 64 }, // Cmaj9
                { 38, 54, 57, 59, 64 }, // D6/9
                { 35, 54, 57, 62, 66 }, // Bm7
                { 40, 55, 59, 62, 66 }, // Em9
                { 33, 55, 59, 60, 64 }, // Am9
                { 38, 54, 60, 64, 69 }, // D9
                { 31, 54, 57, 59, 62 }, // Gmaj9
                { 35, 54, 57, 63, 66 }  // B7
            };
            static readonly int[] Chart = {
                0, 1, 2, 3, 0, 1, 3, 3,
                4, 5, 6, 3, 4, 5, 2, 7,
                3, 1, 0, 2, 4, 5, 6, 7
            };
            // Syncopated calls and answers. Each note is [sixteenth, key, length in sixteenths].
            static readonly int[][] Hook = {
                new[] { 2,76,3, 6,74,2, 9,71,2, 12,67,4 },
                new[] { 3,69,2, 6,71,4, 12,66,2 },
                new[] { 0,71,5, 7,69,2, 10,66,2, 14,62,2 },
                new[] { 2,64,5, 10,67,2, 12,71,4 },
                new[] { 1,72,2, 4,71,2, 7,69,3, 12,64,3 },
                new[] { 3,66,2, 6,69,3, 11,76,4 },
                new[] { 2,74,4, 8,71,2, 10,69,2, 13,67,3 },
                new[] { 3,66,3, 7,69,3, 12,63,3 }
            };

            static double Swing(double bar, int slot) => bar + Beat * slot / 4 + ((slot & 1) == 1 ? .015 : 0);

            internal static float[] Track(bool battle, CancellationToken cancel)
            {
                var song = new Score(Beat * 4 * Bars, true);
                for (int bar = 0; bar < Bars; ++bar)
                {
                    cancel.ThrowIfCancellationRequested();
                    song.Bar(bar, battle);
                }
                return song.Finish(.78f);
            }

            void Bar(int bar, bool battle)
            {
                double at = bar * Beat * 4;
                int chord = Chart[bar], root = Changes[chord, 0];
                bool fill = bar % 4 == 3;
                bool breakDown = bar >= 8 && bar < 12;
                float hit = battle ? .33f : .25f;
                Kick(at, hit);
                if (!breakDown)
                {
                    Kick(Swing(at, battle ? 8 : 10), hit * .84f);
                    if (battle) Kick(Swing(at, fill ? 14 : 11), hit * .65f);
                }
                if (battle && bar % 2 == 1) Kick(Swing(at, 6), hit * .67f);
                if (!breakDown || battle) Clap(at + Beat + .012, battle ? .19f : .125f);
                Clap(at + Beat * 3 + .011, battle ? .205f : .145f);
                for (int j = 0; j < 16; j += 2)
                {
                    bool open = j % 4 == 2;
                    if (!battle && (!open || breakDown && j == 10)) continue;
                    Brush(Swing(at, j), open ? .106 : .049, open ? .081f : .044f, .94f, open ? .5f : -.35f);
                }
                if (fill)
                {
                    Brush(Swing(at, 13), .12, .073f, .85f, -.62f);
                    if (battle) Clap(Swing(at, 15), .094f);
                    if (bar % 8 == 7) Brush(at + 2 * Beat, 2 * Beat, .12f, .76f, .33f, true);
                }

                // The bass anticipates the next chord by one sixteenth every two bars.
                Note(Voice.Bass, at + .035, root, .49, .23f);
                if (!breakDown || battle)
                {
                    Note(Voice.Bass, Swing(at, 5), root + 7, .23, .115f);
                    Note(Voice.Bass, Swing(at, 7), root + 12, .19, .132f);
                }
                Note(Voice.Bass, Swing(at, 9), root, battle ? .38 : .66, .195f);
                if (battle) Note(Voice.Bass, Swing(at, 12), root + (fill ? 7 : 12), .28, .124f);
                if (bar % 2 == 1)
                    Note(Voice.Bass, Swing(at, 15), Changes[Chart[(bar + 1) % Bars], 0], .155, .11f);

                for (int j = 1; j <= 4; ++j)
                {
                    int key = Changes[chord, j];
                    float pan = (j - 2.5f) * .34f;
                    Note(Voice.Keys, at + .048 + .007 * j, key, breakDown ? 1.42 : .75, .078f, pan);
                    Note(Voice.Keys, Swing(at, 10) + .005 * j, key, .57, .054f, -pan);
                    if (battle && !breakDown)
                        Note(Voice.Keys, Swing(at, 6) + .004 * j, key, .23, .053f, -pan);
                    if (j == 2 || j == 4)
                        Note(Voice.Air, at, key, 2.65, breakDown ? .033f : .019f, pan * 1.5f);
                }

                bool call = bar < 4 || bar >= 12 && bar < 16 || bar >= 20;
                if (call || battle && bar % 2 == 0)
                {
                    int[] line = Hook[chord];
                    for (int j = 0; j < line.Length; j += 3)
                    {
                        var t = Swing(at, line[j]);
                        int pitch = line[j + 1];
                        double duration = line[j + 2] * .15;
                        float level = call ? .087f : .053f;
                        Note(battle ? Voice.Lead : Voice.Chime, t, pitch, duration, level, -.16f);
                        Note(Voice.Chime, t + .45, pitch, duration + .13, level * .31f, .74f);
                    }
                }
                else if (bar % 2 == 1)
                {
                    Note(Voice.Chime, Swing(at, 3), Changes[chord, 3] + 12, .71, .051f, .56f);
                    Note(Voice.Chime, Swing(at, 9), Changes[chord, 2] + 12, .79, .046f, -.49f);
                }
            }

            // A shared tonal signature follows each summon from the first ring into the reveal.
            static readonly int[,] Colour = {
                { 52, 59, 64, 67 }, { 55, 62, 69, 71 }, { 47, 54, 59, 62 },
                { 45, 52, 60, 64 }, { 50, 57, 64, 66 }, { 48, 55, 59, 64 }, { 40, 52, 59, 64 }
            };

            void Charge(int v)
            {
                Brush(0, 1.25, .35f, .57f, 0f, true);
                Glide(.05, 1.19, 43, Hz(Colour[v, 0]), .23f, 0f, true);
                switch (v)
                {
                    case 0: // Fusion: converge from either side.
                        Glide(.06, 1.15, 206, 494, .10f, -.87f, true);
                        Glide(.06, 1.15, 740, 494, .10f, .87f, true);
                        break;
                    case 1: // Synchro: clock ticks line up.
                        for (int i = 0; i < 8; ++i)
                            Note(Voice.Chime, .125 * i, Colour[v, i % 4] + i / 4 * 12, .26, .103f, (i - 3.5f) * .2f);
                        break;
                    case 2: // Xyz: stack heavy rings.
                        for (int i = 0; i < 3; ++i)
                        {
                            Kick(.37 * i, .235f);
                            Note(Voice.Bass, .37 * i + .02, Colour[v, i], .48, .145f);
                        }
                        break;
                    case 3: // Ritual: a sustained breath under the chime.
                        for (int i = 0; i < 4; ++i)
                            Note(Voice.Air, .12 * i, Colour[v, i], 1.24 - .12 * i, .12f, (i - 1.5f) * .4f);
                        break;
                    case 4: // Link: zip between nodes.
                        for (int i = 0; i < 5; ++i)
                        {
                            float pan = i % 2 == 0 ? -.66f : .66f;
                            Glide(i * .215, .18, 390, 690 + 72 * i, .138f, pan, true);
                            Brush(.16 + i * .215, .07, .17f, .89f, -pan);
                        }
                        break;
                    case 6:
                        // Slow, wide brass-like lift for the highest arrivals.
                        Note(Voice.Lead, .03, 40, 1.08, .147f, -.32f);
                        Note(Voice.Lead, .14, 47, 1.03, .125f, .32f);
                        Glide(.22, .87, 31, 128, .226f, 0, true);
                        Plate(.38, 212, .116f, -.37f);
                        Plate(.77, 313, .119f, .41f);
                        break;
                    default: // Pendulum: two tones swing in contrary motion.
                        for (int i = 0; i < 4; ++i)
                        {
                            var pan = i % 2 == 0 ? -.92f : .92f;
                            Note(Voice.Keys, i * .27, Colour[v, i] + 12, .41, .165f, pan);
                            Note(Voice.Keys, i * .27 + .08, Colour[v, 3 - i], .34, .12f, -pan);
                        }
                        break;
                }
                for (int i = 0; i < 4; ++i)
                    Note(Voice.Chime, .69 + .11 * i, Colour[v, i] + 12, .23, .092f, (i - 1.5f) * .3f);
            }

            void Impact(int v)
            {
                Kick(0, .48f);
                Clap(.012, .34f);
                Glide(.03, .93, 102, 38, .35f);
                Brush(.018, 1.13, .32f, .68f, -.32f);
                Brush(.058, .84, .23f, .65f, .67f);
                for (int i = 0; i < 4; ++i)
                {
                    int key = Colour[v, i];
                    float pan = (i - 1.5f) * .43f;
                    Note(Voice.Air, .03, key, 1.79, .087f, pan);
                    Note(Voice.Keys, .016 * i, key, 1.5, .102f, -pan);
                    Note(Voice.Chime, .15 + i * .092, key + 12, 1.12, .105f, pan);
                    Note(Voice.Chime, .49 + i * .092, key + 12, .94, .037f, -pan);
                }
            }

            void Stinger(bool win)
            {
                int[] notes = win ? new[] { 67, 71, 74, 76, 79 } : new[] { 71, 67, 66, 64, 59 };
                int[] chord = win ? new[] { 55, 62, 66, 71 } : new[] { 52, 59, 62, 67 };
                Kick(0, .29f);
                for (int i = 0; i < notes.Length; ++i)
                {
                    double start = i * (win ? .125 : .202);
                    Note(win ? Voice.Lead : Voice.Keys, start, notes[i], i == 4 ? .86 : .34, .175f);
                    Note(Voice.Chime, start + .18, notes[i], .7, .063f, i % 2 == 0 ? .58f : -.58f);
                }
                for (int i = 0; i < chord.Length; ++i)
                    Note(Voice.Air, .35, chord[i], 1.66, .085f, (i - 1.5f) * .4f);
                Note(Voice.Bass, win ? .50 : .808, chord[0] - 12, 1.05, .23f);
                if (win)
                {
                    Clap(.51, .23f);
                    Brush(.54, .91, .12f, .83f);
                }
            }

            internal static float[] Sound(string kind, int variant)
            {
                int v = Math.Min(Variants(kind)-1, Math.Max(0, variant));
                double duration;
                switch (kind)
                {
                    case "parade": case "cadence": duration = 9.65; break;
                    case "companion": duration=.46;break;
                    case "mate": duration=MateLengths[v];break;
                    case "stand": duration=StandLengths[v];break;
                    case "prop": duration=PropLengths[v];break;
                    case "tick": duration = .034; break;
                    case "stop": duration = .19; break;
                    case "empty": duration = .49; break;
                    case "drop": case "rush": duration = .27; break;
                    case "coil": duration = .53; break;
                    case "quake": case "directHit": duration = .84; break;
                    case "finishHit": duration = 1.17; break;
                    case "hover": duration = .074; break;
                    case "tap": case "skip": duration = .13; break;
                    case "draw": case "move": case "flip": duration = .26; break;
                    case "attack": case "turn": case "damage": duration = .40; break;
                    case "linkup": duration = .165; break;
                    case "resolve": duration = .24; break;
                    case "succeed": duration = .18; break;
                    case "negated": duration = .225; break;
                    case "lost": duration = .238; break;
                    case "trap": case "chain": case "summon": duration = .55; break;
                    case "slam": case "land": duration = .61; break;
                    case "heal": duration = .82; break;
                    case "start": duration = 1.05; break;
                    case "charge": duration = 1.25; break;
                    case "impact": duration = 1.85; break;
                    case "win": case "lose": duration = 2.05; break;
                    case "tie": duration = 1.50; break;
                    default: return null;
                }
                var s = new Score(duration);
                switch (kind)
                {
                    case "cadence":s.ParadeMusic();break;
                    case "parade":s.Unlock();break;
                    case "companion":s.Companion(v);break;
                    case "mate":s.MateTap(v);break;
                    case "stand":s.StandTap(v);break;
                    case "prop":s.FieldSound(v);break;
                    case "quake": case "directHit": case "finishHit":
                        s.GroundHit(kind=="finishHit",kind!="quake",v);
                        break;
                    case "coil":
                        s.Brush(.015,.472,.46f,.54f,.11f,true);
                        s.Glide(0,.45,89,299,.136f,0,true);
                        s.Plate(.013,462,.097f,-.18f);
                        break;
                    case "drop":
                        s.Glide(.0,.19,113,486,.214f,0,true);
                        s.Brush(.0,.218,.58f,.64f,-.44f,true);
                        s.Brush(.0,.232,.58f,.52f,.51f,true);
                        break;
                    case "rush":
                        s.Sweep(v);
                        break;
                    case "tick":
                        s.Detent(v);
                        break;
                    case "stop":
                        s.Glide(.0,.072,660,375,.19f);
                        s.Plate(.003,175,.135f,.15f);
                        break;
                    case "empty":
                        s.Glide(.0,.252,554,184,.205f);
                        s.Glide(.135,.342,196,46,.233f);
                        s.Note(Voice.Lead,.02,47,.39,.115f);
                        break;
                    case "hover":
                        s.Note(Voice.Keys, 0, 76, .07, .082f);
                        break;
                    case "tap":
                        s.Glide(0, .083, 550, 320, .17f);
                        s.Note(Voice.Chime, .021, 83, .105, .115f);
                        break;
                    case "skip":
                        s.Brush(0, .105, .26f, .62f);
                        s.Glide(0, .118, 470, 248, .15f);
                        break;
                    case "draw": case "move": case "flip":
                        s.Brush(.001, .114, .37f, .75f, -.62f, true);
                        s.Brush(.093, .144, .40f, .64f, .48f);
                        s.Glide(.106, .073, 183, 94, .19f);
                        if (kind == "flip") s.Note(Voice.Keys, .106, 79, .146, .143f);
                        if (kind == "draw") s.Note(Voice.Keys, .098, 71, .154, .095f);
                        break;
                    case "attack":
                        s.Brush(0, .102, .47f, .47f, -.69f, true);
                        s.Brush(.086, .28, .57f, .67f, .64f);
                        s.Glide(.065, .27, 208, 50, .23f);
                        break;
                    case "slam": case "land":
                        float power = kind == "slam" ? 1f : .56f;
                        s.Kick(.003, .58f * power);
                        s.Glide(.001,.25,159,39,.22f * power);
                        s.Brush(.008,.12,.36f * power,.52f);
                        s.Brush(.074,.23,.14f * power,.36f,-.58f);
                        s.Brush(.106,.31,.11f * power,.30f,.55f);
                        s.Note(Voice.Bass, .054, 28, .47, .20f * power);
                        break;
                    case "damage":
                        s.Kick(.02, .45f);
                        s.Clap(.003, .37f);
                        s.Glide(.025, .329, 187, 47, .20f);
                        break;
                    case "heal":
                        for (int i = 0; i < 3; ++i)
                            s.Note(Voice.Chime, i * .103, Colour[5, i + 1] + 12, .58, .162f, (i - 1) * .5f);
                        s.Note(Voice.Air, .054, 64, .72, .105f);
                        break;
                    case "linkup":
                        // A latch and its octave ring. Each new link climbs one step.
                        int link = LinkPitches[v];
                        s.Brush(0, .034, .32f, .78f);
                        s.Glide(0, .041, 1140, 325, .13f);
                        s.Note(Voice.Chime, .009, link, .155, .228f, -.12f);
                        s.Note(Voice.Keys, .027, link + 12, .125, .108f, .22f);
                        break;
                    case "resolve":
                        // Pull the sweep back into three falling notes before the first result.
                        s.Brush(0, .107, .38f, .66f, -.26f, true);
                        s.Glide(0, .105, 265, 865, .17f, -.15f, true);
                        s.Note(Voice.Chime, .084, 83, .096, .164f, -.33f);
                        s.Note(Voice.Chime, .121, 79, .10, .177f);
                        s.Note(Voice.Keys, .158, 74, .082, .193f, .33f);
                        break;
                    case "succeed":
                        s.Note(Voice.Keys, 0, 76, .106, .184f, -.13f);
                        s.Note(Voice.Chime, .054, 83, .126, .219f, .13f);
                        s.Note(Voice.Air, .054, 71, .116, .094f);
                        break;
                    case "lost":
                        // An empty slot gets a fading, airy release, without the
                        // double impact of an effect stopped by another card.
                        s.Note(Voice.Chime, 0, 84, .115, .116f, -.23f);
                        s.Note(Voice.Air, .028, 72, .205, .096f, .23f);
                        s.Glide(.024, .174, 924, 408, .078f);
                        break;
                    case "negated":
                        // Two dry, separated cuts drop a tritone. Keep the bite in the
                        // midrange so the rejection still reads through a phone speaker.
                        for (int i = 0; i < 2; i++)
                        {
                            double at = i * .099;
                            int note = 62 - 6 * i;
                            s.Brush(at, .063, .36f, .69f);
                            s.Glide(at, .081, Hz(note + 12), Hz(note), .134f);
                            s.Note(Voice.Bass, at, note, .078 + .045 * i, .176f);
                            s.Note(Voice.Lead, at, note + 1, .067, .09f);
                        }
                        break;
                    case "chain":
                        int key = 69 + v * 2;
                        s.Brush(0, .043, .23f, .85f);
                        s.Note(Voice.Chime, 0, key, .44, .19f);
                        s.Note(Voice.Chime, .045, key + 7, .47, .125f, .35f);
                        break;
                    case "trap":
                        s.Glide(0, .147, 155, 512, .23f, -.38f, true);
                        s.Clap(.115, .24f);
                        s.Note(Voice.Lead, .119, 63, .29, .163f, .38f);
                        s.Note(Voice.Bass, .12, 39, .38, .21f);
                        break;
                    case "turn":
                        s.Note(Voice.Keys, 0, 64, .25, .15f, -.25f);
                        s.Note(Voice.Keys, .096, 71, .292, .12f, .25f);
                        break;
                    case "summon":
                        s.Kick(.02, .28f);
                        for (int i = 0; i < 3; ++i)
                            s.Note(Voice.Keys, i * .058, Colour[v, i], .39, .143f, (i - 1) * .53f);
                        break;
                    case "charge": s.Charge(v); break;
                    case "impact": s.Impact(v); break;
                    case "start":
                        s.Brush(0, .25, .26f, .71f, 0f, true);
                        s.Kick(.23, .41f);
                        s.Note(Voice.Lead, .025, 64, .18, .17f);
                        s.Note(Voice.Lead, .175, 67, .145, .16f);
                        s.Note(Voice.Lead, .305, 71, .55, .19f);
                        s.Note(Voice.Keys, .445, 76, .56, .143f);
                        break;
                    case "win": case "lose": s.Stinger(kind == "win"); break;
                    case "tie":
                        // Mirrored chimes settle together on an open fifth.
                        s.Note(Voice.Chime, 0, 76, .65, .153f, -.52f);
                        s.Note(Voice.Chime, .15, 76, .65, .153f, .52f);
                        s.Note(Voice.Keys, .30, 64, .96, .177f);
                        s.Note(Voice.Air, .30, 71, 1.16, .116f);
                        s.Note(Voice.Bass, .30, 52, .87, .125f);
                        break;
                }
                // Fade the last 5 ms even if a long bell or reverb tail has been trimmed.
                for (int i = 1; i <= Rate / 200; ++i)
                {
                    float ramp = (i - 1) / (Rate / 200f);
                    s.pcm[s.pcm.Length - 2 * i] *= ramp;
                    s.pcm[s.pcm.Length - 2 * i + 1] *= ramp;
                }
                return s.Finish(1.13f);
            }
        }
    }
}
