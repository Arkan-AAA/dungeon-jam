using System.Collections;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Пробуждение в пещере (STORY §8.2, 0:50): герой лежит на камне, кашель, темнота,
    /// затем медленно поднимает голову. Управление возвращается в конце.
    /// Затемнение и звук подключаются в сцене: onStarted / onFinished и AudioSource.
    /// </summary>
    public class WakeUpSequence : MonoBehaviour
    {
        [SerializeField] private string zone = "z1";
        [Tooltip("Компоненты игрока, выключенные на время пробуждения: PlayerMotor, PlayerLook, PlayerInteractor.")]
        [SerializeField] private Behaviour[] lockedWhileWaking;
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float lyingPitch = -70f;     // взгляд в потолок пещеры
        [SerializeField] private float darknessTime = 2.5f;   // темнота и кашель до первого движения
        [SerializeField] private float riseTime = 3f;
        [SerializeField] private AudioSource coughSource;
        [SerializeField] private UnityEvent onStarted;
        [SerializeField] private UnityEvent onFinished;

        public bool IsWaking { get; private set; }

        private void Start()
        {
            GameState.Zone = zone;
            // «Продолжить» грузит чекпоинт: герой уже очнулся, пробуждение не повторяем.
            if (!string.IsNullOrEmpty(SaveSystem.Checkpoint)) return;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            IsWaking = true;
            SetLocked(true);
            Quaternion lying = Quaternion.Euler(lyingPitch, 0f, 0f);
            if (cameraRoot != null) cameraRoot.localRotation = lying;
            onStarted?.Invoke();
            if (coughSource != null) coughSource.Play();

            yield return new WaitForSeconds(darknessTime);

            for (float t = 0f; t < riseTime; t += Time.deltaTime)
            {
                if (cameraRoot != null)
                    cameraRoot.localRotation = Quaternion.Slerp(lying, Quaternion.identity, Mathf.SmoothStep(0f, 1f, t / riseTime));
                yield return null;
            }
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.identity;

            SetLocked(false);
            IsWaking = false;
            onFinished?.Invoke();
        }

        private void SetLocked(bool locked)
        {
            if (lockedWhileWaking == null) return;
            foreach (var behaviour in lockedWhileWaking)
            {
                if (behaviour != null) behaviour.enabled = !locked;
            }
        }
    }
}
