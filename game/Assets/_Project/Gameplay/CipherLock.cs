using System.Collections;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Кодовый замок сейфа бригадира. Код записан на стене счётными насечками АРХИВА,
    /// ключ к насечкам — записка Айгуль (z2_note_04). Код хранится в сцене, а не в тексте.
    /// Открылся — ставит флаг и поворачивает дверцу; внутри третий предохранитель.
    /// </summary>
    public class CipherLock : MonoBehaviour
    {
        [SerializeField] private CipherWheel[] wheels;
        [Tooltip("Правильные цифры по порядку дисков.")]
        [SerializeField] private int[] code = { 0, 1, 5 };
        [SerializeField] private Transform doorHinge;
        [SerializeField] private float openAngle = -110f;
        [SerializeField] private float openTime = 1.2f;
        [SerializeField] private string flagOnOpen = "solved_cipher";
        [Tooltip("Объекты, которые включаются при открытии (предохранитель внутри, подсветка).")]
        [SerializeField] private GameObject[] revealOnOpen;
        [SerializeField] private AudioSource openSound;
        [SerializeField] private UnityEvent onOpened;

        public bool IsOpen { get; private set; }

        private void Start()
        {
            SetRevealed(false);
            if (!string.IsNullOrEmpty(flagOnOpen) && GameState.HasFlag(flagOnOpen)) Open(true);
        }

        public void Check()
        {
            if (IsOpen || wheels == null || code == null || wheels.Length != code.Length) return;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheels[i].Value != code[i]) return;
            }
            Open(false);
        }

        private void Open(bool instant)
        {
            if (IsOpen) return;
            IsOpen = true;
            if (!string.IsNullOrEmpty(flagOnOpen)) GameState.SetFlag(flagOnOpen);
            SetRevealed(true);
            if (!instant && openSound != null) openSound.Play();
            if (doorHinge != null) StartCoroutine(Swing(instant));
            onOpened?.Invoke();
        }

        private IEnumerator Swing(bool instant)
        {
            Quaternion from = doorHinge.localRotation;
            Quaternion to = from * Quaternion.Euler(0f, openAngle, 0f);
            if (!instant)
            {
                yield return new WaitForSeconds(0.35f);
                for (float t = 0f; t < openTime; t += Time.deltaTime)
                {
                    doorHinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / openTime));
                    yield return null;
                }
            }
            doorHinge.localRotation = to;
        }

        private void SetRevealed(bool on)
        {
            if (revealOnOpen == null) return;
            foreach (var go in revealOnOpen)
                if (go != null) go.SetActive(on);
        }
    }
}
