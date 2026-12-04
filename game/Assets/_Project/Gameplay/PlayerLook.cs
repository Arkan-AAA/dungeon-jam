using DeepBelow.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepBelow.Gameplay
{
    /// <summary>Взгляд мышью: рыскание поворачивает тело, тангаж — только камеру.</summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float sensitivity = 0.1f;   // градусов на пиксель мыши; множитель — из настроек (GameSettings)
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        private InputAction look;
        private float pitch;

        private void Awake()
        {
            look = lookAction != null ? lookAction.action : InputSystem.actions?.FindAction("Player/Look");
            if (look == null) Debug.LogError("[PlayerLook] нет действия Player/Look");
        }

        private void OnEnable()
        {
            look?.Enable();
            // Курсор захвачен по TECH §7; освобождает его пауза (AI-3), отключая этот компонент.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (look == null || cameraRoot == null) return;
            // Дельта мыши уже за кадр, поэтому deltaTime не умножаем.
            Vector2 delta = look.ReadValue<Vector2>() * (sensitivity * GameSettings.LookSensitivity);
            transform.Rotate(0f, delta.x, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
