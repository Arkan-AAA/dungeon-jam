using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    public static class TrustSystemPass
    {
        [MenuItem("Jam/Trust System Pass")]
        public static void Run()
        {
            // Z1: TrustSystem + followed_voice_1 trigger near flashlight/door.
            var z1 = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone1_Mine.unity", OpenSceneMode.Single);
            AddTrustSystem();
            AddFlagTrigger("FollowedVoice1Trigger", new Vector3(0f, 1f, 15f), new Vector3(4f, 2f, 2f), "followed_voice_1");
            EditorSceneManager.MarkSceneDirty(z1);
            EditorSceneManager.SaveScene(z1);

            // Z2: TrustSystem + followed_voice_2 trigger at gallery entrance.
            var z2 = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone2_Office.unity", OpenSceneMode.Single);
            AddTrustSystem();
            AddFlagTrigger("FollowedVoice2Trigger", new Vector3(0f, 1f, 21f), new Vector3(6f, 2f, 2f), "followed_voice_2");
            EditorSceneManager.MarkSceneDirty(z2);
            EditorSceneManager.SaveScene(z2);

            // Z3: TrustSystem + followed_voice_3 trigger at choir entrance.
            var z3 = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone3_Choir.unity", OpenSceneMode.Single);
            AddTrustSystem();
            AddFlagTrigger("FollowedVoice3Trigger", new Vector3(0f, 1f, -10f), new Vector3(6f, 2f, 2f), "followed_voice_3");
            EditorSceneManager.MarkSceneDirty(z3);
            EditorSceneManager.SaveScene(z3);

            Debug.Log("[TrustSystemPass] готово");
        }

        private static void AddTrustSystem()
        {
            if (Object.FindFirstObjectByType<DeepBelow.Narrative.TrustSystem>() != null) return;
            var audio = GameObject.Find("Audio");
            var go = audio != null
                ? new GameObject("TrustSystem", typeof(DeepBelow.Narrative.TrustSystem))
                : new GameObject("TrustSystem", typeof(DeepBelow.Narrative.TrustSystem));
            if (audio != null) go.transform.SetParent(audio.transform, false);
        }

        private static void AddFlagTrigger(string name, Vector3 pos, Vector3 size, string flagId)
        {
            if (GameObject.Find(name) != null) return;
            var go = new GameObject(name, typeof(BoxCollider), typeof(DeepBelow.Gameplay.FlagTrigger));
            go.transform.position = pos;
            var bc = go.GetComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            var ft = go.GetComponent<DeepBelow.Gameplay.FlagTrigger>();
            var so = new UnityEditor.SerializedObject(ft);
            so.FindProperty("flagId").stringValue = flagId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
