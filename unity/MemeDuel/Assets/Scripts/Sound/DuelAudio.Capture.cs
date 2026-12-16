using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace MemeDuel
{
    public sealed partial class DuelAudio
    {
        FrameMixer capture;

        /// <summary>Start a fresh take at the current scene and gain settings, before the first cue.</summary>
        public void BeginCapture(int fps)
        {
            if (fps < 1 || fps > Rate) throw new ArgumentOutOfRangeException(nameof(fps));
            if (capture != null) throw new InvalidOperationException("A take is already in progress.");
            if (bus == null) throw new InvalidOperationException("DuelAudio has not been initialised.");

            ResetPlayback();
            // Reuse the worker's original PCM if Unity hasn't consumed it yet. Rebuilding
            // a warm track also works with audio disabled and never reads back a device.
            var tracks = music != null ? music.GetAwaiter().GetResult() : new[] {
                Score.Track(false, CancellationToken.None), Score.Track(true, CancellationToken.None)
            };
            capture = new FrameMixer(fps, tracks);
        }

        /// <summary>Commit exactly one frame, including all cues received since the previous call.</summary>
        public void CaptureFrame()
        {
            if (capture == null) throw new InvalidOperationException("Call BeginCapture first.");
            started = isActiveAndEnabled;
            capture.Append(this);
        }

        /// <summary>Finish the last committed frame and write little-endian 24 kHz stereo PCM16.</summary>
        public void EndCapture(string wavPath)
        {
            if (capture == null) throw new InvalidOperationException("Call BeginCapture first.");
            try { capture.WriteWave(wavPath); }
            finally
            {
                capture = null;
                ResetPlayback();
                ApplyVolumes();
            }
        }

        void ResetPlayback()
        {
            lobby.Stop();
            duel.Stop();
            StopEffects();
            started = false;
            mix = inBattle ? 1f : 0f;
            fade = 0f;
            duck = 1f;
            next = 0;
            nextHover = nextTap = 0f;
        }

        // The existing cue switch still owns voice allocation, cancellation, pitch and
        // duck deadlines. Each of its ten sources corresponds to at most one cursor.
        sealed class FrameMixer
        {
            sealed class Cursor
            {
                public float[] pcm;
                public double at, pitch;
                public float pan;

                public void Add(float[] block, int length, float gain)
                {
                    if (pcm == null) return;
                    int end = pcm.Length / 2;
                    float left=gain*(1-Mathf.Max(0,pan)),right=gain*(1+Mathf.Min(0,pan));
                    for (int i = 0; i < length; i += 2)
                    {
                        int index = (int)at;
                        if (index >= end) { pcm = null; break; }
                        float u = (float)(at - index);
                        int a = index * 2;
                        int b = index + 1 < end ? a + 2 : a;
                        block[i] += left * (pcm[a] + (pcm[b] - pcm[a]) * u);
                        block[i+1] += right * (pcm[a+1] + (pcm[b+1] - pcm[a+1]) * u);
                        at += pitch;
                    }
                }
            }

            readonly Dictionary<AudioSource, Cursor> voices = new Dictionary<AudioSource, Cursor>(Voices + 3);
            readonly Dictionary<(string, int), float[]> sounds = new Dictionary<(string, int), float[]>();
            readonly float[] menu, match, block;
            readonly int fps;
            readonly byte[] encoded;
            readonly MemoryStream wave = new MemoryStream();
            long frames, samples;
            int position;

            public FrameMixer(int fps, float[][] tracks)
            {
                this.fps = fps;
                menu = tracks[0];
                match = tracks[1];
                block = new float[2 * ((Rate + fps - 1) / fps)];
                encoded = new byte[block.Length * 2];
                Rewind();
            }

            public float Seconds => (float)((double)samples / Rate);

            public void Rewind() => position = -(int)(Rate * DownbeatDelay);

            public float[] Sound(string kind, int variant)
            {
                var key = (kind, variant);
                if (sounds.TryGetValue(key, out var pcm)) return pcm;
                pcm = Score.Sound(kind, variant);
                if (pcm != null) sounds.Add(key, pcm);
                return pcm;
            }

            public void Play(AudioSource source, float[] pcm, float pitch)
            {
                if (!voices.TryGetValue(source, out var voice))
                    voices.Add(source, voice = new Cursor());
                voice.pcm = pcm;
                voice.pitch = pitch;
                voice.pan=source.panStereo;
                voice.at = 0;
            }

            public void Stop(AudioSource source)
            {
                if (voices.TryGetValue(source, out var voice)) voice.pcm = null;
            }

            public void Append(DuelAudio owner)
            {
                // Compute boundaries in integers. Even frame rates that do not divide
                // the score's rate have less than one sample of cumulative error.
                long end = ++frames * Rate / fps;
                int length = checked((int)(end - samples) * 2);
                if (owner.started)
                {
                    float goal = owner.inBattle ? 1f : 0f;
                    for (int i = 0; i < length; i += 2)
                    {
                        float damp = owner.Underscore(Seconds);
                        owner.AdvanceMix(1f / Rate, goal, damp);
                        float gain = owner.musicGain * owner.duck * owner.fade;
                        float a = gain * (1f - owner.mix), b = gain * owner.mix;
                        int p = position * 2;
                        block[i] = p < 0 ? 0f : menu[p] * a + match[p] * b;
                        block[i+1] = p < 0 ? 0f : menu[p+1] * a + match[p+1] * b;
                        if (++position == menu.Length / 2) position = 0;
                        samples++;
                    }
                    foreach (var pair in voices) pair.Value.Add(block,length,pair.Key==owner.cadence?owner.musicGain:owner.fxGain);
                    Encode(length);
                }
                else
                {
                    Array.Clear(encoded, 0, length * 2);
                    samples = end;
                }
                wave.Write(encoded, 0, length * 2);
            }

            // A linked soft knee preserves stereo placement and the original level
            // below 0.70. Even coincident hits stay under 0.88 of full scale.
            void Encode(int length)
            {
                for (int i = 0; i < length; i += 2)
                {
                    float left = block[i], right = block[i+1];
                    float peak = Math.Max(Math.Abs(left), Math.Abs(right));
                    if (peak > .70f)
                    {
                        float over = peak - .70f;
                        float scale = (.70f + .18f * over / (.18f + over)) / peak;
                        left *= scale;
                        right *= scale;
                    }
                    Put(encoded, i*2, (int)Math.Round(left * 32767f));
                    Put(encoded, i*2+2, (int)Math.Round(right * 32767f));
                }
            }

            static void Put(byte[] bytes, int i, int value)
            {
                bytes[i] = unchecked((byte)value);
                bytes[i+1] = unchecked((byte)(value >> 8));
            }

            static int ReadSample(byte[] data, int j) => unchecked((short)(data[j] | data[j+1] << 8));

            // A hot stack of short noise bursts may peak between 24 kHz samples.
            // Check three fractional phases with a Hann-windowed sinc, then trim both
            // channels by one fixed gain. Normal takes pass through bit-for-bit.
            const int Taps = 24;
            static readonly float[] Phases = MakeFilter();

            static float[] MakeFilter()
            {
                var table = new float[3*Taps];
                for (int phase = 0; phase < 3; phase++)
                {
                    float sum = 0f;
                    for (int i = 0; i < Taps; i++)
                    {
                        double x = Math.PI * (i + 1 - Taps/2 - (phase+1) * .25);
                        float w = (float)(Math.Sin(x) / x * (.5 + .5 * Math.Cos(2*x/Taps)));
                        table[phase*Taps+i] = w;
                        sum += w;
                    }
                    for (int i = 0; i < Taps; i++) table[phase*Taps+i] /= sum;
                }
                return table;
            }

            static void ReserveHeadroom(byte[] bytes, int count)
            {
                const float ceiling = 32767f * .79f;
                float peak = ceiling;
                var window = new float[2*Taps];
                for (int channel = 0; channel < 2; channel++)
                {
                    Array.Clear(window, 0, window.Length);
                    int head = 0, hot = 0;
                    for (int j = 2*channel; j < count + 4*Taps; j += 4)
                    {
                        float s = j < count ? ReadSample(bytes, j) : 0;
                        window[head] = window[head+Taps] = s;
                        if (++head == Taps) head = 0;
                        // Each phase has an absolute coefficient sum under three.
                        if (Math.Abs(s) > ceiling/3f) hot = Taps;
                        if (hot == 0) continue;
                        hot--;
                        float a = 0f, b = 0f, c = 0f;
                        for (int k = 0; k < Taps; k++)
                        {
                            float x = window[head+k];
                            a += Phases[k] * x;
                            b += Phases[Taps+k] * x;
                            c += Phases[2*Taps+k] * x;
                        }
                        peak = Math.Max(peak, Math.Max(Math.Abs(s), Math.Abs(a)));
                        peak = Math.Max(peak, Math.Max(Math.Abs(b), Math.Abs(c)));
                    }
                }
                if (peak <= ceiling) return;
                float gain = ceiling / peak;
                for (int j = 0; j < count; j += 2)
                    Put(bytes, j, (int)Math.Round(ReadSample(bytes, j) * gain));
            }

            public void WriteWave(string path)
            {
                if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Missing WAV path.", nameof(path));
                int count = checked((int)wave.Length);
                byte[] bytes = wave.GetBuffer();
                // Ramp only the final 5 ms so a cut mid-note does not click or add a tail.
                int tail = Math.Min(Rate / 200, count / 4);
                for (int i = 0; i < tail; i++)
                {
                    for (int c = 0; c < 2; c++)
                    {
                        int j = count - 4*(i+1) + 2*c;
                        int value = ReadSample(bytes, j);
                        Put(bytes, j, value * i / tail);
                    }
                }
                ReserveHeadroom(bytes, count);
                string full = Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                using (var output = new BinaryWriter(File.Create(full)))
                {
                    output.Write(Encoding.ASCII.GetBytes("RIFF"));
                    output.Write(36 + count);
                    output.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                    output.Write(16);
                    output.Write((short)1);
                    output.Write((short)2);
                    output.Write(Rate);
                    output.Write(Rate * 4);
                    output.Write((short)4);
                    output.Write((short)16);
                    output.Write(Encoding.ASCII.GetBytes("data"));
                    output.Write(count);
                    output.Write(bytes, 0, count);
                }
            }
        }
    }
}
