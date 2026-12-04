using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Jam.EditorTools
{
    public static class EndingScenePass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Ending.unity";

        [MenuItem("Jam/Ending Scene Pass")]
        public static void Run()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Камера.
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            // Canvas.
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // Panel (тёмный фон).
            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0f, 0f, 0f, 1f);

            // Body text.
            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(panelGo.transform, false);
            var bodyRect = bodyGo.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.1f, 0.1f);
            bodyRect.anchorMax = new Vector2(0.9f, 0.9f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;
            var bodyText = bodyGo.GetComponent<Text>();
            bodyText.text = "";
            bodyText.fontSize = 28;
            bodyText.alignment = TextAnchor.MiddleCenter;
            bodyText.color = new Color(0.9f, 0.88f, 0.82f);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            // EndingUI на panel.
            var endingUI = panelGo.AddComponent<DeepBelow.UI.EndingUI>();
            var endingSo = new SerializedObject(endingUI);
            endingSo.FindProperty("panel").objectReferenceValue = panelGo;
            endingSo.FindProperty("body").objectReferenceValue = bodyText;
            endingSo.FindProperty("autoLoadFromStreamingAssets").boolValue = true;
            endingSo.FindProperty("autoShowOnStart").boolValue = true;
            endingSo.FindProperty("showDelay").floatValue = 1.5f;
            endingSo.ApplyModifiedPropertiesWithoutUndo();

            // Fade canvas.
            var fadeGo = new GameObject("Fade", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(DeepBelow.UI.FadeUI), typeof(DeepBelow.UI.FadeInOnStart));
            var fadeCanvas = fadeGo.GetComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 500;
            var fadeGroup = fadeGo.GetComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            var fadeUI = fadeGo.GetComponent<DeepBelow.UI.FadeUI>();
            var fadeSo = new SerializedObject(fadeUI);
            fadeSo.FindProperty("group").objectReferenceValue = fadeGroup;
            fadeSo.FindProperty("defaultSeconds").floatValue = 1.5f;
            fadeSo.FindProperty("startOpaque").boolValue = true;
            fadeSo.ApplyModifiedPropertiesWithoutUndo();
            var fadeIn = fadeGo.GetComponent<DeepBelow.UI.FadeInOnStart>();
            var fadeInSo = new SerializedObject(fadeIn);
            fadeInSo.FindProperty("group").objectReferenceValue = fadeGroup;
            fadeInSo.FindProperty("duration").floatValue = 1.5f;
            fadeInSo.ApplyModifiedPropertiesWithoutUndo();

            // Credits text (команда) — показывается после концовки.
            var creditsGo = new GameObject("Credits", typeof(RectTransform), typeof(Text));
            creditsGo.transform.SetParent(panelGo.transform, false);
            var creditsRect = creditsGo.GetComponent<RectTransform>();
            creditsRect.anchorMin = new Vector2(0.1f, 0.02f);
            creditsRect.anchorMax = new Vector2(0.9f, 0.35f);
            creditsRect.offsetMin = Vector2.zero;
            creditsRect.offsetMax = Vector2.zero;
            var creditsTextComp = creditsGo.GetComponent<Text>();
            creditsTextComp.text = "";
            creditsTextComp.fontSize = 20;
            creditsTextComp.alignment = TextAnchor.LowerCenter;
            creditsTextComp.color = new Color(0.75f, 0.72f, 0.68f);
            creditsTextComp.horizontalOverflow = HorizontalWrapMode.Wrap;
            creditsTextComp.verticalOverflow = VerticalWrapMode.Overflow;

            // Подключаем credits к EndingUI.
            endingSo.FindProperty("credits").objectReferenceValue = creditsTextComp;
            endingSo.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem.
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.MarkSceneDirty(scene);

            // Добавляем в Build Settings.
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            Debug.Log("[EndingScenePass] SC_Ending создана и добавлена в Build Settings");
        }
    }
}
