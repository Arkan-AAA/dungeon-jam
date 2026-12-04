using UnityEngine;
using UnityEngine.InputSystem;

namespace DeepBelow.Gameplay
{
    /// <summary>Фонарь на F. Щелчок — короткий импульс шума 0.5 (TECH §5).</summary>
    public class Flashlight : MonoBehaviour, INoiseSource
    {
        [SerializeField] private Light lamp;
        [SerializeField] private bool startOn;
        [SerializeField] private string flagOnSwitchOn;
        // F нет в InputSystem_Actions (зона Архитектора), поэтому действие задано здесь.
        [SerializeField] private InputAction toggleAction = new InputAction("Flashlight", InputActionType.Button, "<Keyboard>/f");
        [SerializeField] private float clickNoise = 0.5f;
        [SerializeField] private float impulseDuration = 0.25f;

        private float impulseUntil = float.NegativeInfinity;

        public bool IsOn => lamp != null && lamp.enabled;

        public float NoiseLevel => Time.time < impulseUntil ? clickNoise : 0f;

        /// <summary>Включить или выключить без шума — для подбора и катсцен.</summary>
        public void SetOn(bool on)
        {
            if (lamp != null) lamp.enabled = on;
        }

        private void Awake()
        {
            if (lamp != null) lamp.enabled = startOn;
        }

        private void OnEnable()
        {
            toggleAction.performed += OnToggle;
            toggleAction.Enable();
        }

        private void OnDisable()
        {
            toggleAction.performed -= OnToggle;
            toggleAction.Disable();
        }

        private void OnToggle(InputAction.CallbackContext _)
        {
            if (lamp == null) return;
            lamp.enabled = !lamp.enabled;
            if (lamp.enabled) DeepBelow.Core.GameState.SetFlag(flagOnSwitchOn);
            impulseUntil = Time.time + impulseDuration;
        }
    }
}
