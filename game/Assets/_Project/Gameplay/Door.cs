using System.Collections;
using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>Дверь на петле. Может требовать флаг; при открытии — импульс шума 1.5 (TECH §5).</summary>
    public class Door : MonoBehaviour, IInteractable, INoiseSource
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private float openTime = 0.8f;
        [SerializeField] private string promptId = "ui_prompt_open";
        [Tooltip("Пусто — дверь не заперта. Иначе открывается только при этом флаге.")]
        [SerializeField] private string requiredFlag;
        [SerializeField] private float openNoise = 1.5f;
        [SerializeField] private float impulseDuration = 0.25f;

        private bool isOpen;
        private bool isMoving;
        private float impulseUntil = float.NegativeInfinity;

        public string Prompt => promptId;

        public float NoiseLevel => Time.time < impulseUntil ? openNoise : 0f;

        public bool CanInteract(GameObject actor)
        {
            if (isOpen || isMoving || hinge == null) return false;
            return string.IsNullOrEmpty(requiredFlag) || GameState.HasFlag(requiredFlag);
        }

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            impulseUntil = Time.time + impulseDuration;
            StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            isMoving = true;
            Quaternion from = hinge.localRotation;
            Quaternion to = from * Quaternion.Euler(0f, openAngle, 0f);
            for (float t = 0f; t < openTime; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / openTime));
                yield return null;
            }
            hinge.localRotation = to;
            isMoving = false;
            isOpen = true;
        }
    }
}
