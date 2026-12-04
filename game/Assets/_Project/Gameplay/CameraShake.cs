using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Тряска камеры: смещение и лёгкий поворот по шуму Перлина, затухает к концу. Вешается на CameraRoot
    /// (локальная позиция в покое — та, что была на старте). Время игровое: пауза тряску замораживает.
    /// Поворот добавляется поверх того, что поставил PlayerLook в Update, и не накапливается.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float duration = 1.2f;
        [SerializeField] private float amplitude = 0.06f;   // метры
        [SerializeField] private float frequency = 22f;
        [Tooltip("Наклон камеры на пике тряски, градусы на метр амплитуды.")]
        [SerializeField] private float degreesPerMetre = 40f;

        private Vector3 rest;
        private float left;
        private float total;
        private float amp;
        private Quaternion lastBase = Quaternion.identity;
        private Quaternion lastApplied = Quaternion.identity;
        private bool rotated;

        public static CameraShake Instance { get; private set; }

        public bool IsShaking => left > 0f;

        private void Awake()
        {
            rest = transform.localPosition;
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Тряска с настройками из инспектора — для UnityEvent.</summary>
        public void Shake() => Shake(duration, amplitude);

        /// <summary>Новая тряска не гасит более сильную, что ещё идёт.</summary>
        public void Shake(float seconds, float metres)
        {
            if (seconds <= 0f) return;
            float current = left > 0f ? amp * (left / total) : 0f;
            if (current > metres) return;
            total = left = seconds;
            amp = metres;
        }

        private void LateUpdate()
        {
            Quaternion baseRot = rotated && transform.localRotation == lastApplied ? lastBase : transform.localRotation;
            if (left <= 0f)
            {
                if (rotated) transform.localRotation = baseRot;
                rotated = false;
                return;
            }
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                transform.localPosition = rest;
                transform.localRotation = baseRot;
                rotated = false;
                return;
            }
            float k = amp * (left / total);
            float t = Time.time * frequency;
            transform.localPosition = rest + new Vector3(
                (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * k,
                (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * k,
                0f);
            float deg = k * degreesPerMetre;
            Quaternion jitter = Quaternion.Euler(
                (Mathf.PerlinNoise(t, 3.3f) - 0.5f) * 2f * deg,
                (Mathf.PerlinNoise(5.1f, t) - 0.5f) * 2f * deg * 0.5f,
                (Mathf.PerlinNoise(t, 7.7f) - 0.5f) * 2f * deg);
            lastBase = baseRot;
            lastApplied = baseRot * jitter;
            transform.localRotation = lastApplied;
            rotated = true;
        }
    }
}
