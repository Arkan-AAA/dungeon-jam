using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Все TextMesh в трёх зонах получают WorldTextDepth: надписи перестают просвечивать сквозь стены.
    /// Генераторы зон вызывают SetupOpenScene перед сохранением; пункт меню проходит по готовым сценам.
    /// </summary>
    public static class WorldTextDepthPass
    {
        private const string ShaderPath = "Assets/_Project/Art/Shaders/WorldText.shader";

        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
            "Assets/_Project/Scenes/SC_Zone2_Office.unity",
            "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
        };

        [MenuItem("Jam/Rebuild/World text depth (all zones)")]
        public static void Run()
        {
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = SetupOpenScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[WorldTextDepth] {path}: {n} надписей");
            }
        }

        public static int SetupOpenScene()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            int n = 0;
            foreach (var tm in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (EditorUtility.IsPersistent(tm)) continue;
                var fix = tm.GetComponent<WorldTextDepth>();
                if (fix == null) fix = tm.gameObject.AddComponent<WorldTextDepth>();
                var so = new SerializedObject(fix);
                so.FindProperty("shader").objectReferenceValue = shader;
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            return n;
        }
    }
}
