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

        private bool triggered;

        public bool HasCollapsed { get; private set; }

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            if (rubble != null) rubble.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || other.GetComponentInParent<PlayerMotor>() == null) return;
            triggered = true;
            if (rumble != null) rumble.Play();
            Invoke(nameof(Collapse), delay);
        }

        private void Collapse()
        {
            if (rubble != null) rubble.SetActive(true);
            HasCollapsed = true;
            onCollapse?.Invoke();
        }
    }
}
