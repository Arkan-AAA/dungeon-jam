using System.Linq;
using DeepBelow.Narrative;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>Хор: субтитры голоса и свет у входа, чтобы зал читался.</summary>
    public static class ChoirPolish
    {
        private const string Choir = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(Choir, OpenSceneMode.Single);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/NotoSerif-Regular.ttf");

            if (Object.FindFirstObjectByType<SubtitleUI>() == null)
            {
                var template = GameObject.Find("Subtitle");
                GameObject go;
                if (template != null)
                {
                    go = Object.Instantiate(template, template.transform.parent);
                    go.name = "VoiceSubtitle";
                }
                else
                {
                    var canvas = Object.FindFirstObjectByType<Canvas>();
                    go = new GameObject("VoiceSubtitle", typeof(RectTransform), typeof(Text));
                    go.transform.SetParent(canvas.transform, false);
                }

                var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 300f);
                rect.sizeDelta = new Vector2(1500f, 200f);

                var label = go.GetComponent<Text>();
                if (label != null)
                {
                    label.text = string.Empty;
                    label.font = font != null ? font : label.font;
                    label.fontSize = 24;
                    label.alignment = TextAnchor.LowerCenter;
                }

                var subtitle = go.AddComponent<SubtitleUI>();
                var so = new SerializedObject(subtitle);
                so.FindProperty("panel").objectReferenceValue = go;
                so.FindProperty("label").objectReferenceValue = label;
                so.ApplyModifiedPropertiesWithoutUndo();

                var voice = Object.FindFirstObjectByType<VoiceDirector>();
                if (voice != null)
                {
                    var voiceSo = new SerializedObject(voice);
                    voiceSo.FindProperty("subtitles").objectReferenceValue = subtitle;
                    voiceSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (GameObject.Find("Choir_EntryLight") == null)
            {
                foreach (var pos in new[] { new Vector3(0f, 4.2f, -9f), new Vector3(0f, 4.2f, -3f) })
                {
                    var go = new GameObject("Choir_EntryLight", typeof(Light));
                    go.transform.position = pos;
                    var light = go.GetComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.86f, 0.68f);
                    light.intensity = 6f;
                    light.range = 14f;
                    light.shadows = LightShadows.Soft;
                }
            }

            RenderSettings.ambientLight = new Color(0.05f, 0.045f, 0.06f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ChoirPolish] готово");
        }
    }
}
