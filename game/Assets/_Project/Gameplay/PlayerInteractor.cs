using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepBelow.Gameplay
{
    /// <summary>Луч из камеры на 3 м и клавиша E. Подсказку рисует UI (AI-3) по PromptChanged.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private Transform rayOrigin;
        [SerializeField] private float distance = 3f;
        [SerializeField] private LayerMask mask = ~0;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private InputAction interact;
        private float readyAt;

        /// <summary>Объект под прицелом, с которым можно взаимодействовать. null — нет такого.</summary>
        public IInteractable Current { get; private set; }

        /// <summary>id подсказки текущей цели или null, когда цели нет.</summary>
        public event Action<string> PromptChanged;

        private void Awake()
        {
            interact = interactAction != null ? interactAction.action : InputSystem.actions?.FindAction("Player/Interact");
            if (interact == null) Debug.LogError("[PlayerInteractor] нет действия Player/Interact");
        }

        private void OnEnable()
        {
            interact?.Enable();
            // После загрузки сцены E ещё может быть зажата дверью — не открываем записку сама.
            readyAt = Time.time + 0.45f;
        }

        private void OnDisable() => SetCurrent(null);

        private void Update()
        {
            SetCurrent(FindTarget());
            if (Time.time < readyAt) return;
            if (Current != null && interact != null && interact.WasPressedThisFrame())
            {
                Current.Interact(gameObject);
            }
        }

        private IInteractable FindTarget()
        {
            if (rayOrigin == null) return null;
            // Триггеры учитываются: записке достаточно коллайдера-триггера.
            int count = Physics.RaycastNonAlloc(rayOrigin.position, rayOrigin.forward, hits, distance, mask, QueryTriggerInteraction.Collide);
            SortByDistance(count);
            for (int i = 0; i < count; i++)
            {
                Collider col = hits[i].collider;
                if (col.transform.IsChildOf(transform)) continue;
                var target = col.GetComponentInParent<IInteractable>();
                if (target != null) return target.CanInteract(gameObject) ? target : null;
                // Невидимое не заслоняет то, что игрок видит: триггеры зон и страховочная коллизия пещеры.
                if (col.isTrigger || IsInvisible(col)) continue;
                return null;
            }
            return null;
        }

        private static bool IsInvisible(Collider col) =>
            col.GetComponentInParent<Renderer>() == null && col.GetComponentInChildren<Renderer>() == null;

        private void SortByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit h = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > h.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = h;
            }
        }

        private void SetCurrent(IInteractable target)
        {
            if (ReferenceEquals(target, Current)) return;
            Current = target;
            PromptChanged?.Invoke(target?.Prompt);
        }
    }
}
