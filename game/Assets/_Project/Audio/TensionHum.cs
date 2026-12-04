using UnityEngine;

namespace DeepBelow.Audio
{
    /// <summary>
    /// Фоновый гул напряжения: синтезируется на лету (низкий дрон с медленной модуляцией),
    /// играет во всех игровых сценах. Громкость задаётся в инспекторе.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class TensionHum : MonoBehaviour
    {
        [Tooltip("Громкость гула (0..1).")]
        [SerializeField] private float volume = 0.12f;
        [Tooltip("Базовая частота дрона, Гц.")]
        [SerializeField] private float baseFrequency = 52f;
        [Tooltip("Глубина модуляции частоты, Гц.")]
        [SerializeField] private float modDepth = 6f;
        [Tooltip("Скорость модуляции, Гц.")]
        [SerializeField] private float modRate = 0.07f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.clip = GenerateClip();
            source.Play();
        }

        private AudioClip GenerateClip()
        {
            const int sampleRate = 44100;
            const float duration = 4f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float mod = Mathf.Sin(2f * Mathf.PI * modRate * t) * modDepth;
                float freq = baseFrequency + mod;
                float phase = 2f * Mathf.PI * freq * t;
                // Основной тон + октава + лёгкий шум для «воздуха».
                float v = Mathf.Sin(phase) * 0.55f
                        + Mathf.Sin(phase * 2f) * 0.2f
                        + Mathf.Sin(phase * 0.5f) * 0.15f;
                // Медленное затухание/нарастание амплитуды (дыхание).
                float amp = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.037f * t);
                // Лёгкий шум.
                float noise = (Random.value * 2f - 1f) * 0.04f;
                data[i] = (v * amp + noise) * 0.6f;
            }

            var clip = AudioClip.Create("TensionHum", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            clip.name = "TensionHum";
            return clip;
        }
    }
}
