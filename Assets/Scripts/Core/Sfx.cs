using UnityEngine;

namespace Riverhold
{
    /// <summary>Tiny synthesized sound palette; no external audio assets required.</summary>
    public static class Sfx
    {
        public static AudioClip Click, Place, Trained, Complete, Error, Alert, Eliminate, Victory, Defeat;

        const int SampleRate = 22050;
        static AudioSource source;

        public static void Init(GameObject host)
        {
            source = host.GetComponent<AudioSource>();
            if (source == null) source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.5f;

            Click = MakeSequence("sfx_click", new[] { 740f }, 0.045f, 0.3f, 0);
            Place = MakeSequence("sfx_place", new[] { 392f, 523f }, 0.065f, 0.42f, 0);
            Trained = MakeSequence("sfx_trained", new[] { 523f, 659f }, 0.075f, 0.38f, 0);
            Complete = MakeSequence("sfx_complete", new[] { 440f, 554f, 659f }, 0.085f, 0.42f, 0);
            Error = MakeSequence("sfx_error", new[] { 185f, 150f }, 0.09f, 0.32f, 1);
            Alert = MakeSequence("sfx_alert", new[] { 330f, 0f, 330f, 0f }, 0.11f, 0.4f, 1);
            Eliminate = MakeSequence("sfx_eliminate", new[] { 440f, 349f, 262f, 196f }, 0.11f, 0.42f, 2);
            Victory = MakeSequence("sfx_victory", new[] { 523f, 659f, 784f, 1047f }, 0.14f, 0.42f, 0);
            Defeat = MakeSequence("sfx_defeat", new[] { 392f, 330f, 262f, 196f }, 0.18f, 0.4f, 2);
        }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (source == null || clip == null) return;
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        static AudioClip MakeSequence(string name, float[] freqs, float noteLen, float vol, int wave)
        {
            int perNote = Mathf.CeilToInt(noteLen * SampleRate);
            int total = perNote * freqs.Length;
            var data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                if (f <= 0f) continue;
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)SampleRate;
                    float u = i / (float)perNote;
                    float env = Mathf.Min(1f, i / (SampleRate * 0.008f)) * (1f - u) * (1f - u * 0.4f);
                    float phase = 2f * Mathf.PI * f * t;
                    float s;
                    if (wave == 1)
                    {
                        // Soft triangle-ish pulse for alerts/errors.
                        s = Mathf.Sin(phase) * 0.7f + Mathf.Sign(Mathf.Sin(phase)) * 0.18f;
                    }
                    else if (wave == 2)
                    {
                        s = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 0.5f) * 0.25f;
                    }
                    else
                    {
                        s = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.16f + Mathf.Sin(phase * 3f) * 0.06f;
                    }
                    data[n * perNote + i] = s * env * vol;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
