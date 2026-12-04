using DeepBelow.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Контора: «Малыш, не свети так. Оно слышит» (z2_voice_tier2_02) висела на флаге picked_flashlight,
    /// который ставится ещё в Шахте, — реплика звучала сразу при входе, не к месту.
    /// Перевешиваем её на met_listener (галерея Слухача). Остальные пары FlagVoiceCue не трогаем.
    /// </summary>
    public static class OfficeVoiceCueFix
    {
        [MenuItem("Jam/Rebuild/Office voice cue fix")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone2_Office.unity", OpenSceneMode.Single);
            int changed = 0;
            foreach (var cue in Object.FindObjectsByType<FlagVoiceCue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(cue);
                var entries = so.FindProperty("entries");
                for (int i = 0; i < entries.arraySize; i++)
                {
                    var e = entries.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("voiceId").stringValue != "z2_voice_tier2_02") continue;
                    var flag = e.FindPropertyRelative("flag");
                    Debug.Log($"[OfficeVoiceCue] {cue.name}: {flag.stringValue} → met_listener");
                    if (flag.stringValue != "met_listener") { flag.stringValue = "met_listener"; changed++; }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (changed > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            Debug.Log($"[OfficeVoiceCue] готово, изменено {changed}");
        }
    }
}
