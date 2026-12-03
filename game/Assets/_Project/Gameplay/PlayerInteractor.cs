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

        private InputAction interact;

        /// <summary>Объект под прицелом, с которым можно взаимодействовать. null — нет такого.</summary>
        public IInteractable Current { get; private set; }

        /// <summary>id подсказки текущей цели или null, когда цели нет.</summary>
        public event Action<string> PromptChanged;

        private void Awake()
        {
            interact = interactAction != null ? interactAction.action : InputSystem.actions?.FindAction("Player/Interact");
            if (interact == null) Debug.LogError("[PlayerInteractor] нет действия Player/Interact");
        }

        private void OnEnable() => interact?.Enable();

        private void OnDisable() => SetCurrent(null);

        private void Update()
        {
            SetCurrent(FindTarget());
            if (Current != null && interact != null && interact.WasPressedThisFrame())
            {
                Current.Interact(gameObject);
            }
        }

        private IInteractable FindTarget()
        {
            if (rayOrigin == null) return null;
            // Триггеры учитываются: записке достаточно коллайдера-триггера.
            if (!Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, distance, mask, QueryTriggerInteraction.Collide))
                return null;
            var target = hit.collider.GetComponentInParent<IInteractable>();
            return target != null && target.CanInteract(gameObject) ? target : null;
        }

        private void SetCurrent(IInteractable target)
        {
            if (ReferenceEquals(target, Current)) return;
            Current = target;
            PromptChanged?.Invoke(target?.Prompt);
        }
    }
}
