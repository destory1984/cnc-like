using System;
using UnityEngine;

namespace Game
{
    public enum UiCue { Click, Deny, Place, Coin, Victory, Defeat, Draw }

    /// <summary>Short interface sounds made in code (no audio files): a press, a refusal, a placement, money in.</summary>
    public class UiSound : MonoBehaviour
    {
        const int Rate = 44100;
        const float RepeatGap = 0.05f;

        public static event Action<UiCue> Played;

        static UiSound instance;
        static readonly AudioClip[] Clips = new AudioClip[7];
        static readonly float[] LastPlayed = { -1f, -1f, -1f, -1f, -1f, -1f, -1f };

        AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            for (int i = 0; i < LastPlayed.Length; i++) LastPlayed[i] = -1f;
        }

        void Awake()
        {
            instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.5f;
            // Batch runs (automated tests) must stay silent on the developer's speakers.
            source.mute = Application.isBatchMode;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Play(UiCue cue)
        {
            int i = (int)cue;
            float now = Time.unscaledTime;
            if (LastPlayed[i] >= 0f && now - LastPlayed[i] < RepeatGap) return;
            LastPlayed[i] = now;
            if (instance != null && instance.source != null) instance.source.PlayOneShot(Clip(cue));
            Played?.Invoke(cue);
        }

        public static AudioClip Clip(UiCue cue)
        {
            int i = (int)cue;
            if (Clips[i] != null) return Clips[i];
            float[] data;
            switch (cue)
            {
                case UiCue.Click: data = Tone(0.04f, t => 1200f, false); break;
                case UiCue.Deny: data = Tone(0.15f, t => 140f, true); break;
                case UiCue.Place: data = Tone(0.12f, t => Mathf.Lerp(90f, 50f, t), false); break;
                case UiCue.Victory: data = Join(Tone(0.15f, t => 523f, false), Tone(0.15f, t => 659f, false), Tone(0.25f, t => 784f, false)); break;
                case UiCue.Draw: data = Join(Tone(0.2f, t => 440f, false), Tone(0.3f, t => 440f, false)); break;
                case UiCue.Defeat: data = Join(Tone(0.25f, t => 330f, true), Tone(0.35f, t => Mathf.Lerp(247f, 196f, t), true)); break;
                default:
                    var a = Tone(0.06f, t => 1320f, false);
                    var b = Tone(0.06f, t => 1760f, false);
                    data = new float[a.Length + b.Length];
                    a.CopyTo(data, 0);
                    b.CopyTo(data, a.Length);
                    break;
            }
            var clip = AudioClip.Create("ui-" + cue, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return Clips[i] = clip;
        }

        static float[] Join(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n += p.Length;
            var d = new float[n];
            int at = 0;
            foreach (var p in parts) { p.CopyTo(d, at); at += p.Length; }
            return d;
        }

        /// <summary>A tone whose frequency follows freq(normalized time), with a quick fade in and out.</summary>
        static float[] Tone(float seconds, Func<float, float> freq, bool square)
        {
            int n = Mathf.RoundToInt(seconds * Rate);
            var d = new float[n];
            double phase = 0;
            for (int s = 0; s < n; s++)
            {
                float t = (float)s / n;
                phase += 2.0 * Math.PI * freq(t) / Rate;
                float v = (float)Math.Sin(phase);
                if (square) v = v >= 0f ? 0.6f : -0.6f;
                float env = Mathf.Min(1f, s / (Rate * 0.004f)) * Mathf.Min(1f, (n - s) / (Rate * 0.01f));
                d[s] = v * env * 0.8f;
            }
            return d;
        }
    }
}
