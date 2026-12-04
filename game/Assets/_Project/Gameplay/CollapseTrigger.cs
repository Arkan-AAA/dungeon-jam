using System.Collections;
using DeepBelow.Audio;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Обвал за спиной игрока (STORY §8.2, 2:10): срабатывает один раз, включает завал,
    /// который перекрывает путь назад. Звук, тряска и реплика — через onCollapse.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CollapseTrigger : MonoBehaviour
    {
        [Tooltip("Завал с коллайдером; в сцене изначально выключен.")]
        [SerializeField] private GameObject rubble;
        [SerializeField] private AudioSource rumble;
        [SerializeField] private float delay = 0.3f;
        [SerializeField] private UnityEvent onCollapse;
        [Tooltip("Каменный обвал: глыбы падают и перекрывают проход.")]
        [SerializeField] private Rockfall rockfall;
        [Tooltip("Камера для тряски (CameraRoot).")]
        [SerializeField] private Transform cameraRoot;
        [Tooltip("Длительность тряски, сек.")]
        [SerializeField] private float shakeDuration = 1.2f;
        [Tooltip("Амплитуда тряски.")]
        [SerializeField] private float shakeMagnitude = 0.35f;
        [Tooltip("Музыка для погони (mus_pursuit).")]
        [SerializeField] private MusicDirector music;
        [Tooltip("Id трека погони.")]
        [SerializeField] private string pursuitTrack = "mus_pursuit";

        private bool triggered;

        public bool HasCollapsed { get; private set; }

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            // Камни обвала прячет сам Rockfall; старый куб-заглушка — только если обвала нет.
            if (rubble != null && rockfall == null) rubble.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || other.GetComponentInParent<PlayerMotor>() == null) return;
            triggered = true;
            if (rumble != null) rumble.Play();
            if (music != null && !string.IsNullOrEmpty(pursuitTrack)) music.Play(pursuitTrack);
            if (cameraRoot != null) StartCoroutine(ShakeCamera());
            Invoke(nameof(Collapse), delay);
        }

        private void Collapse()
        {
            if (rockfall != null) rockfall.Play();
            else if (rubble != null) rubble.SetActive(true);
            HasCollapsed = true;
            GameState.SetFlag("mine_collapsed");
            onCollapse?.Invoke();
        }

        private IEnumerator ShakeCamera()
        {
            if (cameraRoot == null) yield break;
            Vector3 origin = cameraRoot.localPosition;
            float elapsed = 0f;
            while (elapsed < shakeDuration)
            {
                elapsed += Time.deltaTime;
                float k = 1f - (elapsed / shakeDuration);
                cameraRoot.localPosition = origin + new Vector3(
                    (Random.value * 2f - 1f) * shakeMagnitude * k,
                    (Random.value * 2f - 1f) * shakeMagnitude * k,
                    0f);
                yield return null;
            }
            cameraRoot.localPosition = origin;
        }
    }
}
