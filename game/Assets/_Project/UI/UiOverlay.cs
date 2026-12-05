using System.Collections;
using System.Collections.Generic;
using System.IO;
using DeepBelow.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Один оверлей на сцену: подсказка взаимодействия и субтитр.
    /// Тексты записок читаются из StreamingAssets/content/notes.json.
    /// </summary>
    public class UiOverlay : MonoBehaviour
    {
        public static UiOverlay Current { get; private set; }

        [SerializeField] private PlayerInteractor player;
        [SerializeField] private Text promptText;
        [SerializeField] private Text subtitleText;

        private Dictionary<string, string> notes = new Dictionary<string, string>();
        private Coroutine subtitleRoutine;
        private GameObject notePanel;
        private Text noteText;
        private Text noteHint;
        private bool noteOpen;
        private int noteOpenedFrame = -1;

        [System.Serializable] private class NoteEntry { public string id; public string body; }
        [System.Serializable] private class NotesFile { public NoteEntry[] notes; }

        private void Awake()
        {
            Current = this;
            LoadNotes();
            var theme = UiTheme.Load();
            if (promptText != null) { promptText.font = theme.sans; promptText.text = string.Empty; }
            if (subtitleText != null) { subtitleText.font = theme.sans; subtitleText.text = string.Empty; }
            if (player != null) player.PromptChanged += OnPromptChanged;
        }

        private void OnDestroy()
        {
            if (player != null) player.PromptChanged -= OnPromptChanged;
            if (Current == this) Current = null;
        }

        private void LoadNotes()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "content", "notes.json");
            if (!File.Exists(path)) return;
            try
            {
                string json = File.ReadAllText(path).TrimStart();
                if (json.StartsWith("[")) json = "{\"notes\":" + json + "}";
                var data = JsonUtility.FromJson<NotesFile>(json);
                if (data?.notes == null) return;
                foreach (var entry in data.notes)
                    if (!string.IsNullOrEmpty(entry.id)) notes[entry.id] = entry.body;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[UiOverlay] notes.json: {e.Message}");
            }
        }

        private float promptAlpha = -1f;

        private void LateUpdate()
        {
            // Пока на экране кольцо удержания E — подсказка не перекрывает его.
            if (promptText == null) return;
            if (promptAlpha < 0f) promptAlpha = promptText.color.a;
            var c = promptText.color;
            c.a = promptAlpha * (1f - HoldRingUI.Visibility);
            promptText.color = c;
        }

        private void OnPromptChanged(string promptId)
        {
            if (promptText == null) return;
            promptText.text = string.IsNullOrEmpty(promptId) ? string.Empty : PromptText(promptId);
        }

        // Тексты подсказок — в content/ui.json (ui_prompt_*); неизвестный ключ — общая подсказка.
        private static string PromptText(string id) =>
            UiStrings.TryGet(id, out string text) ? text : UiStrings.Get("ui_prompt_default");

        /// <summary>Показать записку на весь экран: субтитр обрезал длинные документы.</summary>
        public void ShowNote(string noteId)
        {
            if (!notes.TryGetValue(noteId, out string body))
            {
                Debug.LogWarning($"[UiOverlay] нет текста записки {noteId}");
                return;
            }
            if (notePanel == null) BuildNotePanel();
            if (noteText == null) return;
            noteText.text = body;
            notePanel.SetActive(true);
            notePanel.transform.SetAsLastSibling();
            noteOpen = true;
            noteOpenedFrame = Time.frameCount;
            if (player != null) player.enabled = false;
        }

        private void Update()
        {
            if (!noteOpen || Time.frameCount == noteOpenedFrame) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) HideNote();
        }

        public void HideNote()
        {
            noteOpen = false;
            if (notePanel != null) notePanel.SetActive(false);
            if (player != null) player.enabled = true;
        }

        private void BuildNotePanel()
        {
            if (subtitleText == null || subtitleText.canvas == null) return;

            notePanel = new GameObject("NotePanel", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)notePanel.transform;
            rt.SetParent(subtitleText.canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var bg = notePanel.GetComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.03f, 0.95f);
            bg.raycastTarget = true;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var trt = (RectTransform)textGo.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(96f, 120f);
            trt.offsetMax = new Vector2(-96f, -88f);
            noteText = textGo.GetComponent<Text>();
            noteText.font = subtitleText.font;
            noteText.fontSize = 24;
            noteText.color = new Color(0.93f, 0.91f, 0.86f, 1f);
            noteText.alignment = TextAnchor.UpperLeft;
            noteText.horizontalOverflow = HorizontalWrapMode.Wrap;
            noteText.verticalOverflow = VerticalWrapMode.Overflow;
            noteText.lineSpacing = 1.05f;
            noteText.raycastTarget = false;

            var hintGo = new GameObject("Hint", typeof(RectTransform), typeof(Text));
            var hrt = (RectTransform)hintGo.transform;
            hrt.SetParent(rt, false);
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 40f);
            hrt.sizeDelta = new Vector2(-160f, 40f);
            noteHint = hintGo.GetComponent<Text>();
            noteHint.font = subtitleText.font;
            noteHint.fontSize = 18;
            noteHint.color = new Color(0.8f, 0.78f, 0.74f, 0.85f);
            noteHint.alignment = TextAnchor.LowerCenter;
            noteHint.text = "E / Esc — закрыть";
            noteHint.raycastTarget = false;

            notePanel.SetActive(false);
        }

        public void ShowPrompt(string text)
        {
            if (promptText != null) promptText.text = text ?? string.Empty;
        }

        public void HidePrompt()
        {
            if (promptText != null) promptText.text = string.Empty;
        }

        public void ShowSubtitle(string text, float seconds = 3f)
        {
            if (subtitleText == null || string.IsNullOrEmpty(text) || !DeepBelow.Core.GameSettings.Subtitles) return;
            if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
            subtitleRoutine = StartCoroutine(SubtitleRoutine(text, seconds));
        }

        private IEnumerator SubtitleRoutine(string text, float seconds)
        {
            subtitleText.text = text;
            yield return new WaitForSeconds(seconds);
            subtitleText.text = string.Empty;
            subtitleRoutine = null;
        }
    }
}
