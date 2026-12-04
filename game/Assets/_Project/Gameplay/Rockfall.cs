using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Каменный обвал: несколько глыб падают с потолка, крутятся и складываются в завал,
    /// поднимая пыль. До запуска камни выключены, проход свободен; после — путь закрыт
    /// (блокирующий коллайдер включает сам обвал).
    /// </summary>
    public class Rockfall : MonoBehaviour
    {
        [Tooltip("Камни завала. До обвала выключены, при обвале падают из потолка.")]
        [SerializeField] private Transform[] rocks;
        [Tooltip("Высота, с которой падают камни, м.")]
        [SerializeField] private float fallHeight = 3.6f;
        [Tooltip("Сколько летит первый камень, сек.")]
        [SerializeField] private float fallDuration = 0.9f;
        [Tooltip("Задержка между камнями, сек.")]
        [SerializeField] private float stagger = 0.07f;
        [Tooltip("Разброс точки падения по X/Z, м.")]
        [SerializeField] private float spread = 0.55f;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private AudioSource impact;
        [Tooltip("Коллайдер, перекрывающий проход после обвала.")]
        [SerializeField] private Collider blocker;
        [SerializeField] private UnityEvent onFinished;

        private bool played;

        public bool HasPlayed => played;

        private void Awake()
        {
            foreach (Transform rock in rocks)
                if (rock != null) rock.gameObject.SetActive(false);
            if (blocker != null) blocker.enabled = false;
        }

        /// <summary>Запустить обвал. Повторный вызов игнорируется.</summary>
        public void Play()
        {
            if (played) return;
            played = true;
            if (dust != null) dust.Play();
            if (impact != null) impact.Play();
            StartCoroutine(FallAll());
        }

        private IEnumerator FallAll()
        {
            Vector3[] landing = new Vector3[rocks.Length];
            Quaternion[] landingRotation = new Quaternion[rocks.Length];

            for (int i = 0; i < rocks.Length; i++)
            {
                Transform rock = rocks[i];
                if (rock == null) continue;

                // Точка, где камень останется лежать: его текущая позиция плюс разброс.
                landing[i] = rock.localPosition;
                landingRotation[i] = rock.localRotation;

                Vector3 start = landing[i] + Vector3.up * fallHeight;
                start.x += Random.Range(-spread, spread) * 0.5f;
                start.z += Random.Range(-spread, spread) * 0.5f;

                rock.localPosition = start;
                rock.localRotation = Random.rotation;
                rock.gameObject.SetActive(true);

                StartCoroutine(FallOne(rock, start, landing[i], landingRotation[i], i * stagger));
            }

            // Ждём последний камень, затем закрываем проход и поднимаем пыль.
            float total = fallDuration + stagger * Mathf.Max(0, rocks.Length - 1);
            yield return new WaitForSeconds(total + 0.15f);
            if (blocker != null) blocker.enabled = true;
            if (dust != null) dust.Play();
            onFinished?.Invoke();
        }

        private IEnumerator FallOne(Transform rock, Vector3 start, Vector3 end, Quaternion endRotation, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float duration = fallDuration * Random.Range(0.85f, 1.25f);
            Quaternion spin = Random.rotation;
            float elapsed = 0f;
            while (elapsed < duration && rock != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Свободное падение: ускорение к концу.
                float ease = t * t;
                rock.localPosition = Vector3.Lerp(start, end, ease);
                rock.localRotation = Quaternion.Slerp(spin, endRotation, ease);
                yield return null;
            }
            if (rock == null) yield break;
            rock.localPosition = end;
            rock.localRotation = endRotation;

            // Небольшой отскок на месте.
            float bounce = 0.06f * rock.localScale.y;
            float bt = 0f;
            while (bt < 0.16f && rock != null)
            {
                bt += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(bt / 0.16f) * Mathf.PI) * bounce;
                rock.localPosition = end + Vector3.up * k;
                yield return null;
            }
            if (rock != null) rock.localPosition = end;

            if (impact != null)
            {
                impact.pitch = Random.Range(0.85f, 1.15f);
                impact.PlayOneShot(impact.clip, 0.5f);
            }
        }
    }
}
