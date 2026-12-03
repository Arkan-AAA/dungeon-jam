using DeepBelow.Gameplay;
using UnityEngine;

namespace DeepBelow.Enemy
{
    /// <summary>
    /// Точка, которую слышит Слухач. Собирает все INoiseSource на своём объекте и детях
    /// (игрок: шаги и фонарь; дверь: скрип) и отдаёт самый громкий.
    /// Слышимость — NoiseLevel × 10 м (TECH §5).
    /// </summary>
    public class NoiseEmitter : MonoBehaviour
    {
        public const float MetersPerLevel = 10f;

        private INoiseSource[] sources;

        public float Level
        {
            get
            {
                float max = 0f;
                if (sources == null) return max;
                foreach (var source in sources)
                {
                    if (source == null) continue;
                    float level = source.NoiseLevel;
                    if (level > max) max = level;
                }
                return Mathf.Clamp(max, 0f, 3f);
            }
        }

        public float AudibleRadius => Level * MetersPerLevel;

        private void Awake()
        {
            sources = GetComponentsInChildren<INoiseSource>(true);
        }

        /// <summary>Слышен ли сейчас этот источник из точки listener.</summary>
        public bool IsAudibleFrom(Vector3 listener)
        {
            float radius = AudibleRadius;
            return radius > 0f && (transform.position - listener).sqrMagnitude <= radius * radius;
        }
    }
}
