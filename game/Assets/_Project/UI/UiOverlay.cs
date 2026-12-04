using System.Collections;
using System.Collections.Generic;
using System.IO;
using DeepBelow.Gameplay;
using UnityEngine;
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

        [System.Serializable] private class NoteEntry { public string id; public string body; }
        [System.Serializable] private class NotesFile { public NoteEntry[] notes; }

        private void Awake()
        {
            Current = this;
            LoadNotes();
            if (promptText != null) promptText.text = string.Empty;
            if (subtitleText != null) subtitleText.text = string.Empty;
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

        /// <summary>Показать текст записки по id (вызывается из Note.onRead).</summary>
        public void ShowNote(string noteId)
        {
            if (notes.TryGetValue(noteId, out string body)) ShowSubtitle(body, 10f);
            else Debug.LogWarning($"[UiOverlay] нет текста записки {noteId}");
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
