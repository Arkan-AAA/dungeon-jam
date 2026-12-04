using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    public static class TensionHumPass
    {
        [MenuItem("Jam/Tension Hum Pass")]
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
                var audioRoot = GameObject.Find("Audio");
                if (audioRoot == null) { Debug.LogWarning("Audio root not found in " + scenePath); continue; }

                var existing = audioRoot.transform.Find("TensionHum");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);

                var go = new GameObject("TensionHum", typeof(AudioSource), typeof(DeepBelow.Audio.TensionHum));
                go.transform.SetParent(audioRoot.transform, false);
                var src = go.GetComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                src.volume = 0.12f;
                src.spatialBlend = 0f;

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[TensionHumPass] готово");
        }
    }
}
