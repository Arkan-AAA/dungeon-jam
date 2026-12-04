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
    /// <summary>
    /// Подключает звук к сценам: музыка, очередь реплик, субтитры, реплики по флагам.
    /// Запуск: -executeMethod Jam.EditorTools.WireAudio.Run
    /// </summary>
    public static class WireAudio
    {
        private const string MinePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string MenuPath = "Assets/_Project/Scenes/SC_Menu.unity";

        public static void Run()
        {
            WireMine();
            WireMenu();
            AssetDatabase.SaveAssets();
            Debug.Log("[WireAudio] готово");
        }

        private static AudioClip[] Clips(string folder)
        {
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(clip => clip != null)
                .ToArray();
        }

        private static void WireMine()
        {
            var scene = EditorSceneManager.OpenScene(MinePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Audio") Object.DestroyImmediate(root);

            EnsureListener();

            var audioRoot = new GameObject("Audio");

            var music = new GameObject("Music", typeof(AudioSource), typeof(MusicDirector));
            music.transform.SetParent(audioRoot.transform, false);
            var primary = music.GetComponent<AudioSource>();
            primary.playOnAwake = false;
            primary.loop = true;
            primary.volume = 0.95f;
            primary.spatialBlend = 0f;

            var second = new GameObject("MusicB", typeof(AudioSource));
            second.transform.SetParent(music.transform, false);
            var secondary = second.GetComponent<AudioSource>();
            secondary.playOnAwake = false;
            secondary.loop = true;
            secondary.volume = 0f;
            secondary.spatialBlend = 0f;

            var musicDirector = music.GetComponent<MusicDirector>();
            var musicSo = new SerializedObject(musicDirector);
            musicSo.FindProperty("primary").objectReferenceValue = primary;
            musicSo.FindProperty("secondary").objectReferenceValue = secondary;
            musicSo.FindProperty("tracks").arraySize = 0;
            var tracks = Clips("Assets/_Project/Audio/Music");
            musicSo.FindProperty("tracks").arraySize = tracks.Length;
            for (int i = 0; i < tracks.Length; i++)
                musicSo.FindProperty("tracks").GetArrayElementAtIndex(i).objectReferenceValue = tracks[i];
            musicSo.ApplyModifiedPropertiesWithoutUndo();

            var voiceGo = new GameObject("Voice", typeof(AudioSource), typeof(VoiceDirector));
            voiceGo.transform.SetParent(audioRoot.transform, false);
            var voiceSource = voiceGo.GetComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.volume = 1f;
            voiceSource.spatialBlend = 0f;

            var subtitles = MakeVoiceSubtitle();
            var voiceDirector = voiceGo.GetComponent<VoiceDirector>();
            var voiceSo = new SerializedObject(voiceDirector);
            voiceSo.FindProperty("voiceSource").objectReferenceValue = voiceSource;
            voiceSo.FindProperty("subtitles").objectReferenceValue = subtitles;
            voiceSo.FindProperty("music").objectReferenceValue = musicDirector;
            var clips = Clips("Assets/_Project/Audio/Voices");
            voiceSo.FindProperty("clips").arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                voiceSo.FindProperty("clips").GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            voiceSo.ApplyModifiedPropertiesWithoutUndo();

            var cue = audioRoot.AddComponent<SceneAudioCue>();
            var cueSo = new SerializedObject(cue);
            cueSo.FindProperty("music").objectReferenceValue = musicDirector;
            cueSo.FindProperty("voice").objectReferenceValue = voiceDirector;
            cueSo.FindProperty("startTrack").stringValue = "mus_mine";
            var flags = cueSo.FindProperty("startFlags");
            flags.arraySize = 1;
            flags.GetArrayElementAtIndex(0).stringValue = "heard_first_call";
            var lines = cueSo.FindProperty("startLines");
            lines.arraySize = 1;
            lines.GetArrayElementAtIndex(0).stringValue = "z1_voice_tier1_01";
            cueSo.ApplyModifiedPropertiesWithoutUndo();

            var flagCue = audioRoot.AddComponent<FlagVoiceCue>();
            var flagSo = new SerializedObject(flagCue);
            flagSo.FindProperty("voice").objectReferenceValue = voiceDirector;
            ConfigureEntries(flagSo, scene.name);
            flagSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void ConfigureEntries(SerializedObject flagSo, string scene)
        {
            var entries = flagSo.FindProperty("entries");
            var pairs = scene switch
            {
                "SC_Zone1_Mine" => new[] {
                    ("mine_collapsed", "z1_voice_tier1_02"),
                    ("followed_voice_1", "z1_voice_tier1_03"),
                    ("reached_door_z1", "z1_voice_tier1_04") },
                "SC_Zone2_Office" => new[] {
                    ("read_journal", "z2_voice_tier2_01"),
                    ("office_light_on", "z2_voice_tier2_02"),
                    ("read_protocol", "z2_voice_tier2_03"),
                    ("met_listener", "z2_voice_tier2_04") },
                "SC_Zone3_Choir" => new[] {
                    ("heard_truth", "z3_voice_reveal"),
                    ("found_incubator", "z3_voice_incubator"),
                    ("read_stencil", "z3_voice_final") },
                _ => throw new System.ArgumentException(scene)
            };
            entries.arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("flag").stringValue = pairs[i].Item1;
                entry.FindPropertyRelative("voiceId").stringValue = pairs[i].Item2;
            }
        }

        private static void WireMenu()
        {
            var scene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "MenuMusic") Object.DestroyImmediate(root);

            EnsureListener();

            var go = new GameObject("MenuMusic", typeof(AudioSource), typeof(MusicDirector));
            var source = go.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0.5f;
            source.spatialBlend = 0f;

            var second = new GameObject("MusicB", typeof(AudioSource));
            second.transform.SetParent(go.transform, false);
            var secondary = second.GetComponent<AudioSource>();
            secondary.playOnAwake = false;
            secondary.loop = true;
            secondary.volume = 0f;
            secondary.spatialBlend = 0f;

            var director = go.GetComponent<MusicDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("primary").objectReferenceValue = source;
            so.FindProperty("secondary").objectReferenceValue = secondary;
            var tracks = Clips("Assets/_Project/Audio/Music");
            so.FindProperty("tracks").arraySize = tracks.Length;
            for (int i = 0; i < tracks.Length; i++)
                so.FindProperty("tracks").GetArrayElementAtIndex(i).objectReferenceValue = tracks[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var cue = go.AddComponent<SceneAudioCue>();
            var cueSo = new SerializedObject(cue);
            cueSo.FindProperty("music").objectReferenceValue = director;
            cueSo.FindProperty("startTrack").stringValue = "mus_title";
            cueSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureListener()
        {
            if (Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length > 0) return;
            var camera = Camera.main;
            if (camera != null) camera.gameObject.AddComponent<AudioListener>();
        }

        /// <summary>Свой субтитр для голоса: копия существующей панели, чтобы не спорить с UiOverlay.</summary>
        private static SubtitleUI MakeVoiceSubtitle()
        {
            var template = GameObject.Find("Subtitle");
            GameObject go;
            if (template != null)
            {
                go = Object.Instantiate(template, template.transform.parent);
                go.name = "VoiceSubtitle";
                var rect = go.GetComponent<RectTransform>();
                if (rect != null) rect.anchoredPosition += new Vector2(0f, 84f);
                Object.DestroyImmediate(go.GetComponent<SubtitleUI>());
            }
            else
            {
                var canvas = Object.FindFirstObjectByType<Canvas>();
                go = new GameObject("VoiceSubtitle", typeof(RectTransform), typeof(Text));
                if (canvas != null) go.transform.SetParent(canvas.transform, false);
            }

            var label = go.GetComponent<Text>();
            if (label != null)
            {
                label.text = string.Empty;
                label.fontSize = 24;
                label.alignment = TextAnchor.LowerCenter;
                label.color = new Color(0.95f, 0.93f, 0.86f);
            }

            var subtitle = go.GetComponent<SubtitleUI>();
            if (subtitle == null) subtitle = go.AddComponent<SubtitleUI>();
            var so = new SerializedObject(subtitle);
            var panel = so.FindProperty("panel");
            if (panel != null) panel.objectReferenceValue = go;
            var labelProperty = so.FindProperty("label");
            if (labelProperty != null) labelProperty.objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            return subtitle;
        }
    }
}
