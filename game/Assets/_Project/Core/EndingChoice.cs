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
        [Tooltip("Начало удержания: реплика Кайрата, гул.")]
        [SerializeField] private UnityEvent onHoldStarted;
        [SerializeField] private UnityEvent onHoldCanceled;

        [Tooltip("Свет алтаря/капсулы, который разгорается при удержании. Пусто — ищется в детях.")]
        [SerializeField] private Light[] holdLights;
        [SerializeField] private float holdLightBoost = 3f;

        private InputAction interact;
        private float[] baseIntensity;
        private PlayerInteractor holder;
        private float held;

        /// <summary>Вместо общего «[E] держать» — название самого выбора (ui_prompt_end_a / ui_prompt_end_b).</summary>
        public string Prompt => prompt == "ui_prompt_hold" && !string.IsNullOrEmpty(endingId) ? "ui_prompt_" + endingId : prompt;

        public bool CanInteract(GameObject actor) => manager != null && !manager.IsChosen;

        private void Awake()
        {
            interact = interactAction != null ? interactAction.action : InputSystem.actions?.FindAction("Player/Interact");
            if (manager == null) Debug.LogError("[EndingChoice] не назначен EndingManager", this);
            if (holdLights == null || holdLights.Length == 0) holdLights = GetComponentsInChildren<Light>(true);
            baseIntensity = new float[holdLights.Length];
            for (int i = 0; i < holdLights.Length; i++) baseIntensity[i] = holdLights[i] != null ? holdLights[i].intensity : 0f;
        }

        public void Interact(GameObject actor)
        {
            if (holder != null || !CanInteract(actor)) return;
            holder = actor.GetComponent<PlayerInteractor>();
            if (holder == null) return;
            held = 0f;
            onHoldStarted?.Invoke();
            Progress(0f);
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
                Progress(0f);
                onHoldCanceled?.Invoke();
                return;
            }

            held += Time.deltaTime;
            Progress(Mathf.Clamp01(held / holdSeconds));
            if (held >= holdSeconds)
            {
                holder = null;
                DeepBelow.UI.HoldRingUI.Show(1f, ChoiceColor());
                manager.Choose(endingId);
            }
        }

        /// <summary>Цвет выбора для экрана удержания: цвет света точки (фиолетовый у ядра, зелёный у капсулы).</summary>
        private Color ChoiceColor()
        {
            if (holdLights != null)
                foreach (var l in holdLights) if (l != null) return l.color;
            return endingId == EndingManager.EndA ? new Color(0.49f, 0.30f, 1f) : new Color(0.35f, 0.95f, 0.55f);
        }

        /// <summary>Видимое удержание: кольцо у прицела (HoldRingUI) и разгорающийся свет у точки выбора.</summary>
        private void Progress(float p)
        {
            onHoldProgress?.Invoke(p);
            if (p < 1f) DeepBelow.UI.HoldRingUI.Show(p, ChoiceColor());
            if (holdLights == null) return;
            for (int i = 0; i < holdLights.Length; i++)
                if (holdLights[i] != null) holdLights[i].intensity = baseIntensity[i] * (1f + p * p * holdLightBoost);
        }
    }
}
