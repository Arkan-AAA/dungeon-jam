using System.Collections;
using DeepBelow.Audio;
using DeepBelow.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Пролог: пять карточек с кроссфейдом, Esc — пропустить. Озвучка по страницам + финальная реплика.</summary>
    public class IntroCardsUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text body;
        [SerializeField] private Text counter;
        [SerializeField] private Image background;
        [SerializeField] private Sprite[] backgrounds;
        [SerializeField] private string nextScene = "SC_Zone1_Mine";
        [SerializeField] private string[] pages;
        [SerializeField] private float crossfade = 0.35f;

        [Tooltip("Голос рассказчика (VoiceDirector). Если не задан — ищется в сцене.")]
        [SerializeField] private VoiceDirector voice;
        [Tooltip("Id реплик по страницам. Пусто — intro_narr_01..N.")]
        [SerializeField] private string[] voiceIds;
        [Tooltip("Id финальной реплики после пролога.")]
        [SerializeField] private string finalVoiceId = "intro_voice_00";
        [Tooltip("Пауза тишины перед финальной репликой, сек.")]
        [SerializeField] private float silenceBeforeFinal = 3f;

        private int index;
        private Coroutine fadeRoutine;

        private void Awake()
        {
            if (pages == null || pages.Length == 0)
                pages = new[] { "Пролог не заполнен." };
            if (voice == null) voice = FindFirstObjectByType<VoiceDirector>();
            if (voiceIds == null || voiceIds.Length != pages.Length)
            {
                voiceIds = new string[pages.Length];
                for (int i = 0; i < pages.Length; i++) voiceIds[i] = "intro_narr_" + (i + 1).ToString("00");
            }
            index = 0;
            Apply();
            if (group != null)
            {
                group.alpha = 0f;
                StartCoroutine(FadeTo(1f, 1.2f));
            }
            PlayVoiceForPage(index);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                kb.enterKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Prev();
            else if (kb.escapeKey.wasPressedThisFrame) Skip();
        }

        public void Next()
        {
            if (index >= pages.Length - 1) { Finish(); return; }
            CrossfadeTo(index + 1);
        }

        public void Prev()
        {
            if (index > 0) CrossfadeTo(index - 1);
        }

        public void Skip()
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            StartCoroutine(SkipRoutine());
        }

        private void Finish()
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            StartCoroutine(FinishRoutine());
        }

        private IEnumerator FinishRoutine()
        {
            yield return FadeTo(0f, crossfade);
            if (voice != null && !string.IsNullOrEmpty(finalVoiceId))
            {
                if (silenceBeforeFinal > 0f) yield return new WaitForSecondsRealtime(silenceBeforeFinal);
                voice.TryPlay(finalVoiceId);
                // Ждём окончания реплики (или таймаут).
                float waited = 0f;
                while (voice.IsPlaying && waited < 12f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else Debug.LogError($"[Intro] сцена {nextScene} не в Build Settings");
        }

        private IEnumerator SkipRoutine()
        {
            yield return FadeTo(0f, crossfade);
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else Debug.LogError($"[Intro] сцена {nextScene} не в Build Settings");
        }

        private void CrossfadeTo(int target)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(CrossfadeRoutine(target));
        }

        private IEnumerator CrossfadeRoutine(int target)
        {
            yield return FadeTo(0f, crossfade * 0.5f);
            index = target;
            Apply();
            yield return FadeTo(1f, crossfade * 0.5f);
            fadeRoutine = null;
            PlayVoiceForPage(index);
        }

        private void Apply()
        {
            if (body != null) body.text = pages[index];
            if (counter != null) counter.text = $"{index + 1} / {pages.Length}";
            if (background != null && backgrounds != null && index < backgrounds.Length)
            {
                background.sprite = backgrounds[index];
                background.color = Color.white;
            }
        }

        private void PlayVoiceForPage(int i)
        {
            if (voice == null || voiceIds == null || i < 0 || i >= voiceIds.Length) return;
            string id = voiceIds[i];
            if (!string.IsNullOrEmpty(id)) voice.TryPlay(id);
        }

        private IEnumerator FadeTo(float target, float duration)
        {
            if (group == null) yield break;
            float from = group.alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = target;
        }
    }
}
