using System.Collections.Generic;
using UnityEngine;

namespace FoxNoodle
{
    /// <summary>Procedurally synthesized sound effects + haptics (no audio assets).</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        public bool Muted;
        AudioSource src;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int Rate = 44100;

        void Awake()
        {
            I = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
        }

        enum Wave { Sine, Square, Triangle, Saw }

        struct Note { public float f, start, dur, vol, slide; public Wave w; }

        static Note N(float f, float start, float dur, Wave w = Wave.Sine, float vol = .3f, float slide = 0)
            => new Note { f = f, start = start, dur = dur, w = w, vol = vol, slide = slide };

        AudioClip Make(string name, params Note[] notes)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            float len = 0; foreach (var n in notes) len = Mathf.Max(len, n.start + n.dur);
            int total = Mathf.CeilToInt((len + .02f) * Rate);
            var data = new float[total];
            foreach (var n in notes)
            {
                int s0 = Mathf.FloorToInt(n.start * Rate), cnt = Mathf.FloorToInt(n.dur * Rate);
                double phase = 0;
                for (int i = 0; i < cnt && s0 + i < total; i++)
                {
                    float t = i / (float)cnt;
                    float f = n.slide > 0 ? Mathf.Lerp(n.f, n.slide, t) : n.f;
                    phase += f / Rate;
                    float ph = (float)(phase % 1.0), v;
                    switch (n.w)
                    {
                        case Wave.Square: v = ph < .5f ? 1 : -1; break;
                        case Wave.Triangle: v = 4 * Mathf.Abs(ph - .5f) - 1; break;
                        case Wave.Saw: v = 2 * ph - 1; break;
                        default: v = Mathf.Sin(ph * Mathf.PI * 2); break;
                    }
                    float env = Mathf.Min(1, i / (Rate * .004f)) * Mathf.Pow(1 - t, 2);
                    data[s0 + i] += v * env * n.vol;
                }
            }
            c = AudioClip.Create(name, total, 1, Rate, false);
            c.SetData(data, 0);
            clips[name] = c;
            return c;
        }

        void Play(AudioClip c) { if (!Muted && c != null) src.PlayOneShot(c); }

        public void Tap() { Play(Make("tap", N(520, 0, .05f, Wave.Triangle, .25f))); }
        public void Ready() { Play(Make("ready", N(880, 0, .1f), N(1320, .09f, .14f))); }
        public void Coin(int combo)
        {
            combo = Mathf.Clamp(combo, 1, 6);
            float b = 660 * Mathf.Pow(1.12f, combo);
            Play(Make("coin" + combo, N(b, 0, .08f, Wave.Square, .12f), N(b * 1.5f, .07f, .12f, Wave.Square, .1f)));
        }
        public void Wrong() { Play(Make("wrong", N(160, 0, .22f, Wave.Saw, .2f, 110))); Haptic(); }
        public void Burn() { Play(Make("burn", N(300, 0, .4f, Wave.Saw, .12f, 80))); Haptic(); }
        public void Leave() { Play(Make("leave", N(260, 0, .25f, Wave.Triangle, .25f, 140))); }
        public void Fanfare() { Play(Make("fan", N(523, 0, .22f, Wave.Triangle), N(659, .13f, .22f, Wave.Triangle), N(784, .26f, .22f, Wave.Triangle), N(1046, .39f, .35f, Wave.Triangle))); }

        void Haptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (!Muted) Handheld.Vibrate();
#endif
        }
    }
}
