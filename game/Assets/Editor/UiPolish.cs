using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// Шрифт с кириллицей во всех сценах, текст у нижнего края, полный экран по умолчанию.
    /// Запуск: -executeMethod Jam.EditorTools.UiPolish.Run
    /// </summary>
    public static class UiPolish
    {
        private const string FontPath = "Assets/_Project/Art/UI/Fonts/NotoSans-Light.ttf";
        private const string SerifLightPath = "Assets/_Project/Art/UI/Fonts/NotoSerif-Light.ttf";
        private const string SerifPath = "Assets/_Project/Art/UI/Fonts/NotoSerif-Regular.ttf";

        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/SC_Menu.unity",
            "Assets/_Project/Scenes/SC_Intro.unity",
            "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
            "Assets/_Project/Scenes/SC_Zone2_Office.unity",
            "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
        };

        public static void Run()
        {
            AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(SerifLightPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(SerifPath, ImportAssetOptions.ForceUpdate);
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) { Debug.LogError("[UiPolish] нет шрифта " + FontPath); return; }
            var serifLight = AssetDatabase.LoadAssetAtPath<Font>(SerifLightPath);
            var serif = AssetDatabase.LoadAssetAtPath<Font>(SerifPath);

            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            int touched = 0;
            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                {
                    // Заголовок — антиква светлым начертанием; голос Архива и документы — антиква.
                    if (text.name == "Title") text.font = serifLight;
                    else if (text.name == "VoiceSubtitle" || text.name == "Subtitle" || text.name == "Body" ||
                             text.name == "NoteBody") text.font = serif;
                    else text.font = font;
                    touched++;
                }
                if (scene.name == "SC_Zone1_Mine") MoveHudToBottom();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[UiPolish] шрифты у {touched} надписей, полный экран включён");
        }

        /// <summary>Подсказка и субтитры — у нижнего края по центру.</summary>
        private static void MoveHudToBottom()
        {
            Place("Subtitle", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1500f, 200f));
            Place("VoiceSubtitle", new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(1500f, 200f));
            Place("Prompt", new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(1200f, 70f));
        }

        private static void Place(string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            var rect = go.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
