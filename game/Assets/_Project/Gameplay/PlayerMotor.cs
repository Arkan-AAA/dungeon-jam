using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Ходьба, бег и присед на CharacterController. Числа — из TECH §5 и промта AI-1.
    /// Пивот объекта — у ног: центр капсулы пересчитывается от высоты.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour, INoiseSource
    {
        [Header("Ввод (пусто — берётся Player/* из project-wide actions)")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference crouchAction;

        [Header("Скорость, м/с")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.0f;
        [SerializeField] private float crouchSpeed = 1.6f;

        [Header("Присед")]
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float cameraOffsetFromTop = 0.1f;
        [SerializeField] private float heightLerpSpeed = 8f;

        [Header("Шум")]
        [SerializeField] private float crouchNoise = 0.2f;
        [SerializeField] private float walkNoise = 1.0f;
        [SerializeField] private float sprintNoise = 2.5f;

        [SerializeField] private float gravity = -19.6f;

        private CharacterController controller;
        private InputAction move;
        private InputAction sprint;
        private InputAction crouch;
        private float standHeight;
        private float verticalVelocity;
        private bool isCrouching;
        private bool isMoving;
        private bool isSprinting;
        private readonly Collider[] overlapBuffer = new Collider[8];

        public float NoiseLevel
        {
            get
            {
                if (!isMoving) return 0f;
                if (isCrouching) return crouchNoise;
                return isSprinting ? sprintNoise : walkNoise;
            }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            standHeight = controller.height;
            move = Resolve(moveAction, "Player/Move");
            sprint = Resolve(sprintAction, "Player/Sprint");
            crouch = Resolve(crouchAction, "Player/Crouch");
        }

        private void OnEnable()
        {
            move?.Enable();
            sprint?.Enable();
            crouch?.Enable();
        }

        private void Update()
        {
            Vector2 input = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
            isMoving = input.sqrMagnitude > 0.01f;

            bool wantsCrouch = crouch != null && crouch.IsPressed();
            // Встать можно, только если над головой есть место: иначе капсула застрянет в потолке.
            isCrouching = wantsCrouch || (isCrouching && !HasHeadroom());
            isSprinting = !isCrouching && isMoving && sprint != null && sprint.IsPressed();

            float speed = isCrouching ? crouchSpeed : isSprinting ? sprintSpeed : walkSpeed;
            Vector3 horizontal = (transform.right * input.x + transform.forward * input.y);
            if (horizontal.sqrMagnitude > 1f) horizontal.Normalize();

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((horizontal * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
            UpdateHeight();
        }

        private void UpdateHeight()
        {
            float target = isCrouching ? crouchHeight : standHeight;
            float height = Mathf.MoveTowards(controller.height, target, heightLerpSpeed * Time.deltaTime);
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
            if (cameraRoot != null)
            {
                Vector3 local = cameraRoot.localPosition;
                local.y = height - cameraOffsetFromTop;
                cameraRoot.localPosition = local;
            }
        }

        private bool HasHeadroom()
        {
            float radius = controller.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (controller.height - radius);
            Vector3 top = transform.position + Vector3.up * (standHeight - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Собственная капсула всегда пересекается с проверкой — её пропускаем.
                if (overlapBuffer[i] != controller) return false;
            }
            return true;
        }

        private static InputAction Resolve(InputActionReference reference, string path)
        {
            if (reference != null) return reference.action;
            var action = InputSystem.actions?.FindAction(path);
            if (action == null) Debug.LogError($"[PlayerMotor] нет действия {path}");
            return action;
        }
    }
}
