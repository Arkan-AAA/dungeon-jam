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

        private Dictionary<string, string> uiTexts = new Dictionary<string, string>();

        private void LoadNotes()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "content", "notes.json");
            if (File.Exists(path)) try
            {
                string json = File.ReadAllText(path).TrimStart();
                if (json.StartsWith("[")) json = "{\"notes\":" + json + "}";
                var data = JsonUtility.FromJson<NotesFile>(json);
                if (data?.notes != null)
                    foreach (var entry in data.notes)
                        if (!string.IsNullOrEmpty(entry.id)) notes[entry.id] = entry.body;
            }
            catch (System.Exception e) { Debug.LogError($"[UiOverlay] notes.json: {e.Message}"); }

            // ui.json — подсказки и подписи интерфейса.
            string uiPath = Path.Combine(Application.streamingAssetsPath, "content", "ui.json");
            if (!File.Exists(uiPath)) return;
            try
            {
                string json = File.ReadAllText(uiPath).TrimStart();
                if (json.StartsWith("[")) json = "{\"entries\":" + json + "}";
                var data = JsonUtility.FromJson<UiFile>(json);
                if (data?.entries == null) return;
                foreach (var entry in data.entries)
                    if (!string.IsNullOrEmpty(entry.id)) uiTexts[entry.id] = entry.text;
            }
            catch (System.Exception e) { Debug.LogError($"[UiOverlay] ui.json: {e.Message}"); }
        }

        [System.Serializable] private class UiEntry { public string id; public string text; }
        [System.Serializable] private class UiFile { public UiEntry[] entries; }

        private void OnPromptChanged(string promptId)
        {
            if (promptText == null) return;
            promptText.text = string.IsNullOrEmpty(promptId) ? string.Empty : PromptText(promptId);
        }

        private static string PromptText(string id)
        {
            if (Current != null && Current.uiTexts.TryGetValue(id, out var t)) return t;
            switch (id)
            {
                case "ui_prompt_read": return "[E] прочитать";
                case "ui_prompt_open": return "[E] открыть";
                case "ui_prompt_use": return "[E] использовать";
                case "ui_prompt_take": return "[E] взять";
                case "ui_prompt_insert": return "[E] вставить";
                case "ui_prompt_hold": return "[E] держать";
                default: return "[E]";
            }
        }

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
            if (subtitleText == null || string.IsNullOrEmpty(text)) return;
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
