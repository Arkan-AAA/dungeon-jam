using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    public static class PhysicsTexturePass
    {
        [MenuItem("Jam/Physics Texture Pass")]
        public static void Run()
        {
            foreach (var scenePath in new[]
            {
                "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
                "Assets/_Project/Scenes/SC_Zone2_Office.unity",
                "Assets/_Project/Scenes/SC_Zone3_Choir.unity"
            })
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int added = 0;
                foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                {
                    var n = g.name;
                    bool solid = n.Contains("Wall") || n.Contains("Floor") || n.Contains("Ceiling") ||
                                 n.Contains("Door") || n.Contains("Lintel") || n.Contains("Jamb");
                    if (!solid) continue;
                    if (g.GetComponent<Collider>() != null) continue;
                    // Add BoxCollider based on renderer bounds.
                    var rend = g.GetComponent<Renderer>();
                    if (rend == null) continue;
                    var bc = g.AddComponent<BoxCollider>();
                    bc.isTrigger = false;
                    // Size in local space: use lossy scale.
                    var b = rend.bounds;
                    var ls = g.transform.lossyScale;
                    bc.size = new Vector3(b.size.x / Mathf.Abs(ls.x), b.size.y / Mathf.Abs(ls.y), b.size.z / Mathf.Abs(ls.z));
                    bc.center = g.transform.InverseTransformPoint(b.center);
                    added++;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[PhysicsTexturePass] " + scenePath + ": added " + added + " colliders");
            }
        }
    }
}
