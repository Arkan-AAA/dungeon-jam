using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Звуковая ловушка в комнате Слухача: связка пустых банок на проволоке.
    /// Игрок задел — банки звенят и качаются, на секунду это громкий шум (NoiseEmitter на том же объекте
    /// слышит Слухач). Перезаряжается через cooldown, чтобы не звенело без конца.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class NoiseTrap : MonoBehaviour, INoiseSource
    {
        [SerializeField] private float noise = 1.6f;
        [SerializeField] private float noiseSeconds = 1.2f;
        [SerializeField] private float cooldown = 6f;
        [SerializeField] private AudioSource rattle;
        [Tooltip("Что качается: связка банок.")]
        [SerializeField] private Transform swing;

        private float noiseUntil = -1f;
        private float readyAt;
        private float swingStart = -99f;
        private Quaternion swingRest;

        public float NoiseLevel => Time.time < noiseUntil ? noise : 0f;

        private void Awake()
        {
            if (swing != null) swingRest = swing.localRotation;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < readyAt || other.GetComponentInParent<PlayerMotor>() == null) return;
            readyAt = Time.time + cooldown;
            noiseUntil = Time.time + noiseSeconds;
            swingStart = Time.time;
            if (rattle != null) rattle.Play();
        }

        private void Update()
        {
            if (swing == null) return;
            float t = Time.time - swingStart;
            if (t > 3f) { swing.localRotation = swingRest; return; }
            float a = Mathf.Sin(t * 9f) * 22f * Mathf.Exp(-t * 1.6f);
            swing.localRotation = swingRest * Quaternion.Euler(a, 0f, a * 0.4f);
        }
    }
}
