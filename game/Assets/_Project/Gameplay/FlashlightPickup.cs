using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Фонарь у камня (STORY §8.2, 1:05). До подбора Flashlight игрока выключен и F не работает.
    /// </summary>
    public class FlashlightPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private Flashlight playerFlashlight;
        [SerializeField] private GameObject visual;
        [SerializeField] private string promptId = "ui_prompt_take";
        [SerializeField] private string flagOnPickup = "picked_flashlight";
        [SerializeField] private bool turnOnWhenPicked = true;

        private bool picked;

        public string Prompt => promptId;

        private void Awake()
        {
            if (playerFlashlight != null) playerFlashlight.enabled = false;
        }

        public bool CanInteract(GameObject actor) => !picked && playerFlashlight != null;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            picked = true;
            playerFlashlight.enabled = true;
            if (turnOnWhenPicked) playerFlashlight.SetOn(true);
            if (!string.IsNullOrEmpty(flagOnPickup)) GameState.SetFlag(flagOnPickup);
            if (visual != null) visual.SetActive(false);
        }
    }
}
