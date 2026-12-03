using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Тряска камеры: смещение по шуму Перлина, затухает к концу. Вешается на саму камеру
    /// (локальная позиция в покое — та, что была на старте). Время игровое: пауза тряску замораживает.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float duration = 1.2f;
        [SerializeField] private float amplitude = 0.06f;   // метры
        [SerializeField] private float frequency = 22f;

        private Vector3 rest;
        private float left;
        private float total;
        private float amp;

        public bool IsShaking => left > 0f;

        private void Awake() => rest = transform.localPosition;

        /// <summary>Тряска с настройками из инспектора — для UnityEvent.</summary>
        public void Shake() => Shake(duration, amplitude);

        public void Shake(float seconds, float metres)
        {
            if (seconds <= 0f) return;
            total = left = seconds;
            amp = metres;
        }

        private void LateUpdate()
        {
            if (left <= 0f) return;
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                transform.localPosition = rest;
                return;
            }
            float k = amp * (left / total);
            float t = Time.time * frequency;
            transform.localPosition = rest + new Vector3(
                (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * k,
                (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * k,
                0f);
        }
    }
}
