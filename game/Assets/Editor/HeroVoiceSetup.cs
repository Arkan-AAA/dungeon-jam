using System.Collections.Generic;
using System.Linq;
using DeepBelow.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Добавляет hero_*.ogg из Audio/Voices в массивы VoiceDirector.clips во всех игровых сценах.
/// Запускать после генерации озвучки мыслей: DeepBelow → Setup Hero Voice Clips.
/// </summary>
public static class HeroVoiceSetup
{
    private static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
        "Assets/_Project/Scenes/SC_Zone2_Office.unity",
        "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
    };

    [MenuItem("DeepBelow/Clear Hero Voice Clips")]
    public static void Clear()
    {
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var voice = Object.FindFirstObjectByType<VoiceDirector>();
            if (voice == null) continue;

            var so = new SerializedObject(voice);
            var array = so.FindProperty("clips");
            int removed = 0;
            for (int i = array.arraySize - 1; i >= 0; i--)
            {
                var clip = array.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip;
                if (clip == null || !clip.name.StartsWith("hero_")) continue;
                array.DeleteArrayElementAtIndex(i);
                removed++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[HeroVoiceSetup] {path}: удалено {removed} старых hero-клипов");
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("DeepBelow/Setup Hero Voice Clips")]
    public static void Setup()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Voices" });
        AudioClip[] clips = guids
            .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(c => c != null && c.name.StartsWith("hero_"))
            .OrderBy(c => c.name)
            .ToArray();

        if (clips.Length == 0)
        {
            Debug.LogWarning("[HeroVoiceSetup] в Audio/Voices нет hero_*.ogg");
            return;
        }

        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var voice = Object.FindFirstObjectByType<VoiceDirector>();
            if (voice == null)
            {
                Debug.LogWarning($"[HeroVoiceSetup] нет VoiceDirector в {path}");
                continue;
            }

            var so = new SerializedObject(voice);
            var array = so.FindProperty("clips");
            var existing = new HashSet<Object>();
            for (int i = 0; i < array.arraySize; i++)
                existing.Add(array.GetArrayElementAtIndex(i).objectReferenceValue);

            int added = 0;
            foreach (AudioClip clip in clips)
            {
                if (existing.Contains(clip)) continue;
                array.InsertArrayElementAtIndex(array.arraySize);
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = clip;
                added++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[HeroVoiceSetup] {path}: добавлено {added} клипов");
        }
        AssetDatabase.SaveAssets();
    }
}
