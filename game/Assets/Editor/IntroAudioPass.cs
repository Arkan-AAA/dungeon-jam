using System.Linq;
using DeepBelow.Audio;
using DeepBelow.Narrative;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    public static class IntroAudioPass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Intro.unity";

        [MenuItem("Jam/Intro Audio Pass")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Удаляем старый Audio, если был.
            foreach (var root in scene.GetRootGameObjects().Where(r => r.name == "Audio"))
                Object.DestroyImmediate(root);

            var audioRoot = new GameObject("Audio");

            // Музыка.
            var musicGo = new GameObject("Music", typeof(AudioSource), typeof(MusicDirector));
            musicGo.transform.SetParent(audioRoot.transform, false);
            var primary = musicGo.GetComponent<AudioSource>();
            primary.playOnAwake = false;
            primary.loop = true;
            primary.volume = 0.5f;
            primary.spatialBlend = 0f;
            var secondaryGo = new GameObject("MusicB", typeof(AudioSource));
            secondaryGo.transform.SetParent(musicGo.transform, false);
            var secondary = secondaryGo.GetComponent<AudioSource>();
            secondary.playOnAwake = false;
            secondary.loop = true;
            secondary.volume = 0f;
            secondary.spatialBlend = 0f;
            var music = musicGo.GetComponent<MusicDirector>();
            var musicSo = new SerializedObject(music);
            musicSo.FindProperty("primary").objectReferenceValue = primary;
            musicSo.FindProperty("secondary").objectReferenceValue = secondary;
            var tracks = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Music" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            musicSo.FindProperty("tracks").arraySize = tracks.Length;
            for (int i = 0; i < tracks.Length; i++)
                musicSo.FindProperty("tracks").GetArrayElementAtIndex(i).objectReferenceValue = tracks[i];
            musicSo.ApplyModifiedPropertiesWithoutUndo();

            // Голос.
            var voiceGo = new GameObject("Voice", typeof(AudioSource), typeof(VoiceDirector));
            voiceGo.transform.SetParent(audioRoot.transform, false);
            var voiceSource = voiceGo.GetComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.volume = 1f;
            voiceSource.spatialBlend = 0f;
            var voice = voiceGo.GetComponent<VoiceDirector>();
            var voiceSo = new SerializedObject(voice);
            voiceSo.FindProperty("voiceSource").objectReferenceValue = voiceSource;
            voiceSo.FindProperty("music").objectReferenceValue = music;
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Voices" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            voiceSo.FindProperty("clips").arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                voiceSo.FindProperty("clips").GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            voiceSo.ApplyModifiedPropertiesWithoutUndo();

            // SceneAudioCue для старта музыки.
            var cue = audioRoot.AddComponent<SceneAudioCue>();
            var cueSo = new SerializedObject(cue);
            cueSo.FindProperty("music").objectReferenceValue = music;
            cueSo.FindProperty("voice").objectReferenceValue = voice;
            cueSo.FindProperty("startTrack").stringValue = "mus_intro";
            cueSo.ApplyModifiedPropertiesWithoutUndo();

            // Подключаем VoiceDirector к IntroCardsUI.
            var intro = Object.FindFirstObjectByType<IntroCardsUI>();
            if (intro != null)
            {
                var introSo = new SerializedObject(intro);
                introSo.FindProperty("voice").objectReferenceValue = voice;
                introSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[IntroAudioPass] готово");
        }
    }
}
