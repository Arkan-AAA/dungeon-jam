using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Jam.EditorTools
{
    public static class IntroVideoPass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Intro.unity";
        private const string VideoUrl = "docs/trailer.mp4";

        [MenuItem("Jam/Intro Video Pass")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Отключаем старый пролог (карточки).
            var intro = Object.FindFirstObjectByType<DeepBelow.UI.IntroCardsUI>();
            if (intro != null) intro.enabled = false;
            var canvas = GameObject.Find("Canvas");
            if (canvas != null)
            {
                foreach (var name in new[] { "Backdrop", "Background", "Dim", "Caption", "Body", "Counter", "Hint" })
                {
                    var t = canvas.transform.Find(name);
                    if (t != null) t.gameObject.SetActive(false);
                }
            }

            // Удаляем прежний VideoPlayer, если был.
            var oldVp = Object.FindFirstObjectByType<VideoPlayer>();
            if (oldVp != null) Object.DestroyImmediate(oldVp.gameObject);

            // VideoPlayer на Main Camera (рендер поверх экрана).
            var cam = Camera.main;
            if (cam == null) { Debug.LogError("Main Camera not found"); return; }
            var vpGo = new GameObject("IntroVideoPlayer");
            vpGo.transform.SetParent(cam.transform, false);
            var vp = vpGo.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.renderMode = VideoRenderMode.CameraNearPlane;
            vp.targetCamera = cam;
            vp.targetCameraAlpha = 1f;
            vp.url = VideoUrl;
            vp.isLooping = false;
            vp.skipOnDrop = true;

            // Скрипт автоперехода.
            var ctrl = vpGo.AddComponent<IntroVideoController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("nextScene").stringValue = "SC_Zone1_Mine";
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[IntroVideoPass] готово. Видео: " + VideoUrl);
        }
    }
}
