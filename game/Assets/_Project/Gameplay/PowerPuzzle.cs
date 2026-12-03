using DeepBelow.Core;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Щиток Конторы (STORY §8.3, 5:30–6:00): собрать три предохранителя, вставить их — свет
    /// и гермозатвор. Гермозатвор — это Door с requiredFlag = power_on.
    /// </summary>
    public class PowerPuzzle : MonoBehaviour, IInteractable
    {
        [SerializeField] private Fuse[] fuses;
        [SerializeField] private int fusesRequired = 3;
        [SerializeField] private string insertPromptId = "ui_prompt_insert";
        [SerializeField] private string powerFlag = "power_on";
        [Tooltip("Модели вставленных предохранителей в гнёздах щитка, по порядку.")]
        [SerializeField] private GameObject[] socketVisuals;
        [SerializeField] private AudioSource insertSound;
        [SerializeField] private UnityEvent onPowered;

        private int carried;
        private int inserted;

        public bool IsPowered { get; private set; }

        public int Carried => carried;
        public int Inserted => inserted;

        public string Prompt => insertPromptId;

        private void Start()
        {
            SetSockets(0);
            // После загрузки сейва питание уже включено: щиток сразу в конечном состоянии.
            if (GameState.HasFlag(powerFlag)) PowerOn(true);
        }

        internal void AddFuse()
        {
            if (!IsPowered) carried++;
        }

        public bool CanInteract(GameObject actor) => !IsPowered && carried > 0;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            inserted += carried;
            carried = 0;
            if (insertSound != null) insertSound.Play();
            SetSockets(inserted);
            if (inserted >= fusesRequired) PowerOn(false);
        }

        private void PowerOn(bool fromSave)
        {
            if (IsPowered) return;
            IsPowered = true;
            inserted = fusesRequired;
            SetSockets(inserted);
            if (fromSave && fuses != null)
            {
                foreach (var fuse in fuses)
                {
                    if (fuse != null) fuse.HideAsUsed();
                }
            }
            GameState.SetFlag(powerFlag);
            onPowered?.Invoke();
        }

        private void SetSockets(int count)
        {
            if (socketVisuals == null) return;
            for (int i = 0; i < socketVisuals.Length; i++)
            {
                if (socketVisuals[i] != null) socketVisuals[i].SetActive(i < count);
            }
        }
    }
}
