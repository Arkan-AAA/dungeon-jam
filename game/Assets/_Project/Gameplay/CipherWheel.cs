using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Один диск кодового замка (головоломка «насечки» в Конторе).
    /// E — повернуть на одну цифру. Цифра видна на ободе диска (TextMesh — цифра, не текст игры).
    /// </summary>
    public class CipherWheel : MonoBehaviour, IInteractable, INoiseSource
    {
        [SerializeField] private CipherLock owner;
        [SerializeField] private TextMesh digitLabel;
        [SerializeField] private Transform dial;
        [SerializeField] private string promptId = "ui_prompt_turn";
        [SerializeField] private int value;
        [Tooltip("Щелчок диска слышит Слухач, если он рядом.")]
        [SerializeField] private float clickNoise = 0.6f;
        [SerializeField] private AudioSource clickSound;

        private float impulseUntil = float.NegativeInfinity;

        public int Value => value;
        public string Prompt => promptId;
        public float NoiseLevel => Time.time < impulseUntil ? clickNoise : 0f;

        private void Start() => Refresh();

        public bool CanInteract(GameObject actor) => owner != null && !owner.IsOpen;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            value = (value + 1) % 10;
            impulseUntil = Time.time + 0.2f;
            if (clickSound != null) clickSound.Play();
            Refresh();
            owner.Check();
        }

        private void Refresh()
        {
            if (digitLabel != null) digitLabel.text = value.ToString();
            if (dial != null) dial.localRotation = Quaternion.Euler(0f, 0f, -36f * value);
        }
    }
}
