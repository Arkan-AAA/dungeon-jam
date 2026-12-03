using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using DeepBelow.Gameplay;

namespace DeepBelow.Core
{
    /// <summary>
    /// Точка выбора финала: ядро в шкафу (end_a) или пустая капсула (end_b).
    /// Выбор подтверждается удержанием E 3 секунды (STORY §8.4). Отпустил клавишу
    /// или отвёл взгляд — прогресс сбрасывается.
    /// </summary>
    public class EndingChoice : MonoBehaviour, IInteractable
    {
        [SerializeField] private EndingManager manager;
        [Tooltip("end_a — разбить ядро, end_b — войти в капсулу.")]
        [SerializeField] private string endingId = EndingManager.EndA;
        [SerializeField] private string prompt = "ui_prompt_hold";
        [SerializeField] private float holdSeconds = 3f;
        [SerializeField] private InputActionReference interactAction;
        [Tooltip("Прогресс удержания 0..1 для полоски в UI.")]
        [SerializeField] private UnityEvent<float> onHoldProgress;
        [Tooltip("Начало удержания: реплика Алиби, гул.")]
        [SerializeField] private UnityEvent onHoldStarted;
        [SerializeField] private UnityEvent onHoldCanceled;

        private InputAction interact;
        private PlayerInteractor holder;
        private float held;

        public string Prompt => prompt;

        public bool CanInteract(GameObject actor) => manager != null && !manager.IsChosen;

        private void Awake()
        {
            interact = interactAction != null ? interactAction.action : InputSystem.actions?.FindAction("Player/Interact");
            if (manager == null) Debug.LogError("[EndingChoice] не назначен EndingManager", this);
        }

        public void Interact(GameObject actor)
        {
            if (holder != null || !CanInteract(actor)) return;
            holder = actor.GetComponent<PlayerInteractor>();
            if (holder == null) return;
            held = 0f;
            onHoldStarted?.Invoke();
            onHoldProgress?.Invoke(0f);
        }

        private void Update()
        {
            if (holder == null) return;

            bool stillHolding = interact != null && interact.IsPressed()
                                && ReferenceEquals(holder.Current, this);
            if (!stillHolding)
            {
                holder = null;
                held = 0f;
                onHoldProgress?.Invoke(0f);
                onHoldCanceled?.Invoke();
                return;
            }

            held += Time.deltaTime;
            onHoldProgress?.Invoke(Mathf.Clamp01(held / holdSeconds));
            if (held >= holdSeconds)
            {
                holder = null;
                manager.Choose(endingId);
            }
        }
    }
}
