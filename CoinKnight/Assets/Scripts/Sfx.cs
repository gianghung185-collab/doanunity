using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>Âm thanh 8-bit tạo bằng code (sóng vuông/tam giác/nhiễu) - không cần file âm thanh.</summary>
    public static class Sfx
    {
        const int SR = 44100;
        static AudioSource music, sfx;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<int, AudioClip> songs = new Dictionary<int, AudioClip>();
        static int curSong = -1;

        public static void Init(GameObject host)
        {
            music = host.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false;
            sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            ApplyVolumes();
        }

        public static void ApplyVolumes()
        {
            if (music != null) music.volume = Session.save.musicVol * 0.55f;
        }

        public static void Play(string name, float vol = 1f)
        {
            if (sfx == null) return;
            AudioClip c = GetClip(name);
            if (c != null) sfx.PlayOneShot(c, vol * Session.save.sfxVol);
        }

        public static void PlayMusic(int theme)
        {
            if (music == null) return;
            if (curSong == theme && music.isPlaying) return;
            AudioClip c;
            if (!songs.TryGetValue(theme, out c)) { c = MakeSong(theme); songs[theme] = c; }
            curSong = theme;
            music.clip = c;
            music.Play();
            ApplyVolumes();
        }

        public static void StopMusic()
        {
            if (music != null) music.Stop();
            curSong = -1;
        }

        public static void PauseMusic(bool pause)
        {
            if (music == null) return;
            if (pause) music.Pause(); else music.UnPause();
        }

        // ---------------------------------------------------------------- Hiệu ứng
        static float Sq(float ph, float duty) { return (ph - Mathf.Floor(ph)) < duty ? 1f : -1f; }
        static float Tri(float ph) { float p = ph - Mathf.Floor(ph); return 4f * Mathf.Abs(p - 0.5f) - 1f; }

        static AudioClip Build(string name, float dur, Func<float, float> f)
        {
            int n = (int)(dur * SR);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float v = f(i / (float)SR);
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static Func<float, float> Sweep(float f0, float f1, float dur, float vol, float duty)
        {
            float ph = 0f;
            return t =>
            {
                float k = Mathf.Clamp01(t / dur);
                ph += Mathf.Lerp(f0, f1, k) / SR;
                return Sq(ph, duty) * vol * (1f - k);
            };
        }

        static Func<float, float> Arp(float[] freqs, float noteDur, float vol, float duty)
        {
            float ph = 0f;
            return t =>
            {
                int i = Mathf.Min((int)(t / noteDur), freqs.Length - 1);
                float lt = t - i * noteDur;
                ph += freqs[i] / SR;
                float env = Mathf.Clamp01(1f - lt / noteDur * 0.8f);
                if (i == freqs.Length - 1) env = Mathf.Clamp01(1f - lt / (noteDur * 3f));
                return Sq(ph, duty) * vol * env;
            };
        }

        static Func<float, float> Noise(float dur, float vol, float tone)
        {
            System.Random r = new System.Random(99);
            float last = 0f;
            return t =>
            {
                float w = (float)(r.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(last, w, tone);
                return last * vol * Mathf.Pow(1f - Mathf.Clamp01(t / dur), 2f);
            };
        }

        static float Hz(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

        static AudioClip GetClip(string n)
        {
            AudioClip c;
            if (clips.TryGetValue(n, out c)) return c;
            switch (n)
            {
                case "jump": c = Build(n, 0.2f, Sweep(260f, 640f, 0.2f, 0.28f, 0.5f)); break;
                case "djump": c = Build(n, 0.2f, Sweep(420f, 980f, 0.2f, 0.28f, 0.25f)); break;
                case "coin": c = Build(n, 0.2f, Arp(new float[] { 988f, 1319f }, 0.07f, 0.22f, 0.5f)); break;
                case "silver": c = Build(n, 0.25f, Arp(new float[] { 1047f, 1319f, 1568f }, 0.06f, 0.22f, 0.5f)); break;
                case "gold": c = Build(n, 0.5f, Arp(new float[] { 784f, 988f, 1175f, 1568f, 1976f }, 0.07f, 0.24f, 0.25f)); break;
                case "stomp": c = Build(n, 0.15f, Sweep(300f, 90f, 0.15f, 0.4f, 0.5f)); break;
                case "hit": c = Build(n, 0.12f, Noise(0.12f, 0.5f, 0.5f)); break;
                case "kill": c = Build(n, 0.25f, Sweep(500f, 80f, 0.25f, 0.35f, 0.125f)); break;
                case "slash": c = Build(n, 0.12f, Noise(0.12f, 0.35f, 0.9f)); break;
                case "hurt": c = Build(n, 0.35f, Sweep(500f, 110f, 0.35f, 0.38f, 0.5f)); break;
                case "die": c = Build(n, 0.9f, Arp(new float[] { 523f, 466f, 392f, 349f, 311f, 262f, 196f, 131f }, 0.1f, 0.3f, 0.5f)); break;
                case "power": c = Build(n, 0.45f, Arp(new float[] { 523f, 659f, 784f, 1047f, 1319f }, 0.07f, 0.26f, 0.25f)); break;
                case "heal": c = Build(n, 0.35f, Arp(new float[] { 659f, 880f, 1319f }, 0.09f, 0.26f, 0.5f)); break;
                case "key": c = Build(n, 0.3f, Arp(new float[] { 1319f, 1568f, 2093f }, 0.07f, 0.24f, 0.125f)); break;
                case "door": c = Build(n, 0.4f, Noise(0.4f, 0.4f, 0.12f)); break;
                case "check": c = Build(n, 0.45f, Arp(new float[] { 392f, 523f, 659f, 784f }, 0.09f, 0.26f, 0.5f)); break;
                case "win": c = Build(n, 1.6f, Arp(new float[] { 523f, 523f, 523f, 659f, 523f, 659f, 784f, 784f, 1047f }, 0.14f, 0.28f, 0.5f)); break;
                case "lose": c = Build(n, 1.4f, Arp(new float[] { 392f, 370f, 349f, 330f, 311f, 294f, 262f, 196f }, 0.17f, 0.3f, 0.5f)); break;
                case "boss": c = Build(n, 0.9f, BossRoar()); break;
                case "click": c = Build(n, 0.05f, Sweep(900f, 600f, 0.05f, 0.25f, 0.5f)); break;
                case "buy": c = Build(n, 0.35f, Arp(new float[] { 784f, 1047f, 1319f, 1568f }, 0.07f, 0.26f, 0.5f)); break;
                case "deny": c = Build(n, 0.25f, Arp(new float[] { 200f, 150f }, 0.1f, 0.3f, 0.5f)); break;
                case "crumble": c = Build(n, 0.45f, Noise(0.45f, 0.45f, 0.1f)); break;
                case "fire": c = Build(n, 0.5f, Noise(0.5f, 0.3f, 0.25f)); break;
                case "clank": c = Build(n, 0.14f, Sweep(1800f, 1200f, 0.14f, 0.3f, 0.125f)); break;
                case "shoot": c = Build(n, 0.25f, Sweep(900f, 200f, 0.25f, 0.25f, 0.25f)); break;
                case "pop": c = Build(n, 0.1f, Sweep(400f, 900f, 0.1f, 0.2f, 0.5f)); break;
                default: c = Build(n, 0.1f, Sweep(600f, 300f, 0.1f, 0.2f, 0.5f)); break;
            }
            clips[n] = c;
            return c;
        }

        static Func<float, float> BossRoar()
        {
            float ph = 0f;
            System.Random r = new System.Random(5);
            return t =>
            {
                float f = 70f + 25f * Mathf.Sin(t * 40f);
                ph += f / SR;
                float env = Mathf.Clamp01(t * 20f) * Mathf.Clamp01(1f - t / 0.9f);
                return (Sq(ph, 0.5f) * 0.28f + (float)(r.NextDouble() * 2.0 - 1.0) * 0.12f) * env;
            };
        }

        // ---------------------------------------------------------------- Nhạc nền chiptune
        static AudioClip MakeSong(int theme)
        {
            Theme th = Themes.All[Mathf.Clamp(theme, 0, Themes.All.Length - 1)];
            System.Random rnd = new System.Random(4242 + theme * 77);
            int[] scale = th.minor ? new int[] { 0, 2, 3, 5, 7, 8, 10 } : new int[] { 0, 2, 4, 5, 7, 9, 11 };
            int[] prog = th.minor ? new int[] { 0, 5, 3, 4 } : new int[] { 0, 4, 5, 3 };

            float stepDur = 60f / th.bpm / 2f;       // nốt móc đơn
            int bars = 8, stepsPerBar = 8, steps = bars * stepsPerBar;
            int total = (int)(steps * stepDur * SR);
            float[] buf = new float[total];

            // Giai điệu 2 ô nhịp, lặp lại theo hợp âm
            int[] motif = new int[16];
            int cur = 4;
            for (int i = 0; i < 16; i++)
            {
                double r = rnd.NextDouble();
                if (r < 0.22) { motif[i] = -99; continue; }
                cur += rnd.Next(-2, 3);
                cur = Mathf.Clamp(cur, 1, 9);
                motif[i] = cur;
            }

            for (int s = 0; s < steps; s++)
            {
                int bar = s / stepsPerBar, st = s % stepsPerBar;
                int chordDeg = prog[bar % 4];
                int rootMidi = th.root + OctScale(scale, chordDeg);

                int start = (int)(s * stepDur * SR);
                int len = (int)(stepDur * SR);
                // Lead
                int mv = motif[((bar % 2) * 8 + st) % 16];
                float leadF = 0f;
                if (mv != -99)
                {
                    int deg = chordDeg + mv;
                    leadF = Hz(th.root + 12 + OctScale(scale, deg));
                }
                // Bass
                float bassF = 0f;
                if (st % 2 == 0)
                {
                    int bm = rootMidi - 12;
                    if (st == 6) bm += 7;
                    bassF = Hz(bm);
                }
                bool kick = st == 0 || st == 4;
                bool snare = (st == 2 || st == 6) && (th.bpm > 125);
                bool hat = st % 2 == 1;

                float lph = 0f, bph = 0f, kph = 0f;
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = i / (float)SR;
                    float k = i / (float)len;
                    float v = 0f;
                    if (leadF > 0f)
                    {
                        lph += leadF / SR;
                        v += Sq(lph, 0.25f) * 0.13f * Mathf.Exp(-3.5f * k);
                    }
                    if (bassF > 0f)
                    {
                        bph += bassF / SR;
                        v += Tri(bph) * 0.24f * (1f - 0.35f * k);
                    }
                    if (kick && t < 0.12f)
                    {
                        kph += Mathf.Lerp(130f, 45f, t / 0.12f) / SR;
                        v += Mathf.Sin(kph * 6.2831853f) * 0.3f * (1f - t / 0.12f);
                    }
                    if ((snare || hat) && t < (snare ? 0.1f : 0.03f))
                    {
                        float nz = (float)(rnd.NextDouble() * 2.0 - 1.0);
                        v += nz * (snare ? 0.14f : 0.06f) * (1f - t / (snare ? 0.1f : 0.03f));
                    }
                    buf[start + i] = v;
                }
            }
            AudioClip c = AudioClip.Create("song" + theme, total, 1, SR, false);
            c.SetData(buf, 0);
            return c;
        }

        // đổi bậc âm giai (có thể >6 hoặc âm) thành số nửa cung
        static int OctScale(int[] scale, int deg)
        {
            int oct = Mathf.FloorToInt(deg / 7f);
            int idx = deg - oct * 7;
            return scale[idx] + 12 * oct;
        }
    }
}
