using System.Collections.Generic;
using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// ZoneKit помечает всю геометрию статичной (batching/occlusion). Статичный меш при static batching
    /// остаётся на месте, даже если его петля повернулась, — дверь сейфа и гермозатвор «не открывались».
    /// Здесь со всего, что двигается в игре (петли дверей, сейф, диски шифра, обвал, банки-ловушки),
    /// снимаются статичные флаги. Генераторы зон вызывают SetupOpenScene перед сохранением.
    /// </summary>
    public static class MovingPartsPass
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
            "Assets/_Project/Scenes/SC_Zone2_Office.unity",
            "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
        };

        [MenuItem("Jam/Rebuild/Moving parts not static (all zones)")]
        public static void Run()
        {
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = SetupOpenScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[MovingParts] {path}: {n} объектов больше не статичны");
            }
        }

        public static int SetupOpenScene()
        {
            var roots = new HashSet<Transform>();
            foreach (var d in Find<Door>()) { var h = Ref(d, "hinge"); roots.Add(h != null ? h : d.transform); }
            foreach (var c in Find<CipherLock>()) { var h = Ref(c, "doorHinge"); if (h != null) roots.Add(h); }
            foreach (var w in Find<CipherWheel>()) roots.Add(w.transform);
            foreach (var r in Find<Rockfall>())
            {
                roots.Add(r.transform);
                var rocks = new SerializedObject(r).FindProperty("rocks");
                for (int i = 0; rocks != null && i < rocks.arraySize; i++)
                    if (rocks.GetArrayElementAtIndex(i).objectReferenceValue is Transform rock) roots.Add(rock);
            }
            foreach (var t in Find<NoiseTrap>()) { roots.Add(t.transform); var s = Ref(t, "swing"); if (s != null) roots.Add(s); }
            foreach (var g in Find<AlibiGhost>()) roots.Add(g.transform);

            int n = 0;
            foreach (var root in roots)
            {
                if (root == null) continue;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) == 0) continue;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    n++;
                }
            }
            return n;
        }

        private static T[] Find<T>() where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        private static Transform Ref(Object o, string field)
        {
            var p = new SerializedObject(o).FindProperty(field);
            return p != null ? p.objectReferenceValue as Transform : null;
        }
    }
}
