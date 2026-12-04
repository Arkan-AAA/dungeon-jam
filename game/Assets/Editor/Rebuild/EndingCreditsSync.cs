using DeepBelow.Narrative;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Запасной текст титров EndingUI.creditsText в SC_Ending — тот же, что ui_credits в ui.json
    /// (основной источник — JSON; поле нужно, только если JSON не прочитался).
    /// </summary>
    public static class EndingCreditsSync
    {
        [MenuItem("Jam/Rebuild/Ending credits sync")]
        public static void Run()
        {
            if (!LocalContent.LoadUi().TryGetValue("ui_credits", out string text)) { Debug.LogError("[EndingCredits] нет ui_credits"); return; }
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Ending.unity", OpenSceneMode.Single);
            foreach (var ui in Object.FindObjectsByType<EndingUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(ui);
                so.FindProperty("creditsText").stringValue = text;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[EndingCredits] обновлено на " + ui.name);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
