using DeepBelow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Хор: у точек выбора финала (EndingChoice) — свой точечный свет, который разгорается при удержании E
    /// (фиолетовый у ядра end_a, зелёный у капсулы end_b). Прописывает его в holdLights. Идемпотентный.
    /// </summary>
    public static class ChoiceLightsPass
    {
        private const string LightName = "HoldLight";

        [MenuItem("Jam/Rebuild/Choice hold lights")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ChoirNotesToTables.ScenePath, OpenSceneMode.Single);
            foreach (var choice in Object.FindObjectsByType<EndingChoice>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(choice);
                bool endA = so.FindProperty("endingId").stringValue == EndingManager.EndA;
                Transform old = choice.transform.Find(LightName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var own = choice.GetComponentsInChildren<Light>(true);
                Light light;
                if (own.Length > 0) light = own[0];
                else
                {
                    var go = new GameObject(LightName);
                    go.transform.SetParent(choice.transform, false);
                    Bounds b = Bounds(choice.gameObject);
                    go.transform.position = b.center + Vector3.up * Mathf.Min(0.6f, b.extents.y);
                    light = go.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = endA ? new Color(0.49f, 0.3f, 1f) : new Color(0.3f, 1f, 0.6f);
                    light.intensity = 0.8f;
                    light.range = 4f;
                    light.shadows = LightShadows.None;
                }
                var lights = so.FindProperty("holdLights");
                lights.arraySize = 1;
                lights.GetArrayElementAtIndex(0).objectReferenceValue = light;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[ChoiceLights] {choice.name} ({(endA ? "end_a" : "end_b")}): свет {light.name} {light.color} у {light.transform.position}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var cs = go.GetComponentsInChildren<Collider>(true);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in rs) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            foreach (var c in cs) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
            return b;
        }
    }
}
