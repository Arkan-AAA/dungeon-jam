using System.IO;
using DeepBelow.Gameplay;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// Пауза на Esc: панель, курсор, кнопки «Продолжить», «Полный экран», «В главное меню».
    /// Подписи берутся из StreamingAssets/content/ui.json. Запуск: Jam.EditorTools.WirePause.Run
    /// </summary>
    public static class WirePause
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
            "Assets/_Project/Scenes/SC_Zone2_Office.unity",
            "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
        };

        public static void Run()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/NotoSans-Light.ttf");
            var serif = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/NotoSerif-Light.ttf");
            int wired = 0;
            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var player = GameObject.Find("Player");
                if (player == null) continue;
                if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                    new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                        typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == "Pause") Object.DestroyImmediate(root);

                var canvasGo = new GameObject("Pause", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 900;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(canvasGo.transform, false);
                var prt = panel.GetComponent<RectTransform>();
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                panel.GetComponent<Image>().color = new Color(0.01f, 0.01f, 0.015f, 0.74f);
                panel.GetComponent<Image>().raycastTarget = true;

                var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(panel.transform, false);
                var crt = card.GetComponent<RectTransform>();
                crt.sizeDelta = new Vector2(680, 520);
                card.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.04f, 0.80f);
                foreach (var edge in new[] { 1f, -1f })
                {
                    var line = new GameObject(edge > 0f ? "EdgeTop" : "EdgeBottom", typeof(RectTransform), typeof(Image));
                    line.transform.SetParent(card.transform, false);
                    var ert = line.GetComponent<RectTransform>();
                    ert.anchorMin = new Vector2(0f, edge > 0f ? 1f : 0f);
                    ert.anchorMax = new Vector2(1f, edge > 0f ? 1f : 0f);
                    ert.pivot = new Vector2(0.5f, edge > 0f ? 1f : 0f);
                    ert.anchoredPosition = Vector2.zero;
                    ert.sizeDelta = new Vector2(0f, 1f);
                    line.GetComponent<Image>().color = new Color(0.85f, 0.68f, 0.45f, 0.6f);
                    line.GetComponent<Image>().raycastTarget = false;
                }

                Text(card.transform, "PauseTitle", Label("ui_pause_title"), serif, 54, new Vector2(0, 170), new Vector2(600, 90));
                var buttons = new[]
                {
                    Button(card.transform, Label("ui_pause_resume"), new Vector2(0, 50), font),
                    Button(card.transform, Label("ui_pause_fullscreen"), new Vector2(0, -40), font),
                    Button(card.transform, Label("ui_pause_menu"), new Vector2(0, -130), font),
                };

                var pause = canvasGo.AddComponent<PauseController>();
                var actions = canvasGo.AddComponent<PauseMenuActions>();
                var pauseSo = new SerializedObject(pause);
                pauseSo.FindProperty("panel").objectReferenceValue = panel;
                var components = pauseSo.FindProperty("playerComponents");
                var behaviours = new Behaviour[]
                {
                    player.GetComponent<PlayerLook>(), player.GetComponent<PlayerMotor>(), player.GetComponent<PlayerInteractor>(),
                };
                components.arraySize = behaviours.Length;
                for (int i = 0; i < behaviours.Length; i++)
                    components.GetArrayElementAtIndex(i).objectReferenceValue = behaviours[i];
                pauseSo.ApplyModifiedPropertiesWithoutUndo();

                var actionSo = new SerializedObject(actions);
                actionSo.FindProperty("pause").objectReferenceValue = pause;
                actionSo.ApplyModifiedPropertiesWithoutUndo();

                // На паузе реплика Архива замолкает вместе с субтитром.
                var voice = UnityEngine.Object.FindFirstObjectByType<DeepBelow.Narrative.VoiceDirector>();
                var field = typeof(PauseController).GetField("onPaused",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var pausedEvent = field?.GetValue(pause) as UnityEngine.Events.UnityEvent;
                if (voice != null && pausedEvent != null)
                    UnityEventTools.AddPersistentListener(pausedEvent, voice.Stop);
                UnityEventTools.AddPersistentListener(buttons[0].onClick, actions.Resume);
                UnityEventTools.AddPersistentListener(buttons[1].onClick, actions.ToggleFullscreen);
                UnityEventTools.AddPersistentListener(buttons[2].onClick, actions.ToMenu);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                wired++;
            }
            Debug.Log($"[WirePause] пауза в {wired} сценах");
        }

        private static string Label(string id)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "content", "ui.json");
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path).TrimStart();
                if (json.StartsWith("[")) json = "{\"items\":" + json + "}";
                var data = JsonUtility.FromJson<UiFile>(json);
                if (data?.items != null)
                    foreach (var item in data.items)
                        if (item.id == id && !string.IsNullOrEmpty(item.text)) return item.text;
            }
            Debug.LogError($"[WirePause] нет строки {id} в ui.json");
            return id;
        }

        private static Text Text(Transform parent, string name, string value, Font font, int size, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = pos;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.color = new Color(0.95f, 0.93f, 0.88f);
            text.alignment = TextAnchor.MiddleCenter;
            return text;
        }

        private static Button Button(Transform parent, string label, Vector2 pos, Font font)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(480, 66);
            rt.anchoredPosition = pos;
            var image = go.GetComponent<Image>();
            image.color = new Color(0.04f, 0.04f, 0.05f, 1f);
            var text = Text(go.transform, "Label", label, font, 27, Vector2.zero, new Vector2(480, 66));
            text.raycastTarget = false;
            foreach (var edge in new[] { 1f, -1f })
            {
                var line = new GameObject(edge > 0f ? "EdgeTop" : "EdgeBottom", typeof(RectTransform), typeof(Image));
                line.transform.SetParent(go.transform, false);
                var ert = line.GetComponent<RectTransform>();
                ert.anchorMin = new Vector2(0f, edge > 0f ? 1f : 0f);
                ert.anchorMax = new Vector2(1f, edge > 0f ? 1f : 0f);
                ert.pivot = new Vector2(0.5f, edge > 0f ? 1f : 0f);
                ert.anchoredPosition = Vector2.zero;
                ert.sizeDelta = new Vector2(0f, 1f);
                line.GetComponent<Image>().color = new Color(0.85f, 0.68f, 0.45f, 0.55f);
                line.GetComponent<Image>().raycastTarget = false;
            }
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.42f);
            colors.highlightedColor = new Color(1f, 0.86f, 0.62f, 0.70f);
            colors.pressedColor = new Color(1f, 0.90f, 0.72f, 0.85f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            return button;
        }

        [System.Serializable] private class UiItem { public string id; public string text; }
        [System.Serializable] private class UiFile { public UiItem[] items; }
    }
}
