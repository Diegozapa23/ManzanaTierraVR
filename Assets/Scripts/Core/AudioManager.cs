using UnityEngine;

namespace ManzanaTierra
{
    public enum SoundId
    {
        Grab,
        Release,
        Click,
        Level,
        Open,
        Close
    }

    /// <summary>Sonidos suaves generados por codigo (sin assets externos).</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public float volume = 0.35f;

        private AudioSource _source;
        private AudioClip[] _clips;

        private void Awake()
        {
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = volume;

            _clips = new AudioClip[6];
            _clips[(int)SoundId.Grab] = MakeTone("Grab", 0.07f, 420f, 620f, 0.5f);
            _clips[(int)SoundId.Release] = MakeTone("Release", 0.08f, 330f, 220f, 0.45f);
            _clips[(int)SoundId.Click] = MakeTone("Click", 0.035f, 1150f, 900f, 0.6f);
            _clips[(int)SoundId.Level] = MakeTone("Level", 0.28f, 280f, 640f, 0.35f);
            _clips[(int)SoundId.Open] = MakeSweep("Open", 0.55f, 170f, 75f, 0.4f);
            _clips[(int)SoundId.Close] = MakeSweep("Close", 0.40f, 85f, 150f, 0.35f);
        }

        public void Play(SoundId id)
        {
            if (_source == null) return;
            int i = (int)id;
            if (i < 0 || i >= _clips.Length || _clips[i] == null) return;
            _source.PlayOneShot(_clips[i], volume);
        }

        private static AudioClip MakeTone(string name, float seconds, float f0, float f1, float gain)
        {
            const int rate = 44100;
            int samples = Mathf.Max(16, Mathf.RoundToInt(seconds * rate));
            var data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Exp(-6f * t) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeSweep(string name, float seconds, float f0, float f1, float gain)
        {
            const int rate = 44100;
            int samples = Mathf.Max(16, Mathf.RoundToInt(seconds * rate));
            var data = new float[samples];
            float phase = 0f;
            uint noise = 12345u;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float f = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * f / rate;
                noise = noise * 1664525u + 1013904223u;
                float n = ((noise >> 9) & 0x7FFFFF) / 8388608f * 2f - 1f;
                float env = Mathf.Sin(Mathf.PI * t) * Mathf.Exp(-1.5f * t);
                data[i] = (Mathf.Sin(phase) * 0.8f + n * 0.15f) * env * gain;
            }
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
