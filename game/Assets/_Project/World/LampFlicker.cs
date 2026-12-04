using UnityEngine;

namespace DeepBelow.World
{
    /// <summary>
    /// Мигание шахтной лампы (GAME_DESIGN §7: «лампы мигают 0.2 Гц»).
    /// Плавный шум плюс редкие провалы. Без синглтонов, работает на одной лампе.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LampFlicker : MonoBehaviour
    {
        [Tooltip("Базовая частота колебаний, Гц.")]
        [SerializeField] private float frequency = 0.2f;
        [Tooltip("Глубина плавного колебания, доля от яркости.")]
        [Range(0f, 1f)] [SerializeField] private float depth = 0.35f;
        [Tooltip("Шанс провала в секунду.")]
        [SerializeField] private float dropoutsPerSecond = 0.25f;
        [Tooltip("Материал колбы гаснет вместе со светом (необязательно).")]
        [SerializeField] private Renderer bulb;

        private Light lamp;
        private float baseIntensity;
        private float seed;
        private float dropoutUntil;
        private MaterialPropertyBlock block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Color baseEmission;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            seed = Random.value * 100f;
            if (bulb != null && bulb.sharedMaterial != null && bulb.sharedMaterial.HasProperty(EmissionId))
            {
                block = new MaterialPropertyBlock();
                baseEmission = bulb.sharedMaterial.GetColor(EmissionId);
            }
        }

        private void Update()
        {
            float t = Time.time;
            if (t > dropoutUntil && Random.value < dropoutsPerSecond * Time.deltaTime)
                dropoutUntil = t + Random.Range(0.05f, 0.25f);

            float wave = Mathf.PerlinNoise(seed, t * frequency * 6f);
            float k = 1f - depth + depth * wave;
            if (t < dropoutUntil) k *= 0.08f;
            lamp.intensity = baseIntensity * k;

            if (block != null)
            {
                block.SetColor(EmissionId, baseEmission * k);
                bulb.SetPropertyBlock(block);
            }
        }
    }
}
