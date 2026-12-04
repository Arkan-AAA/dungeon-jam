using System.Linq;
using DeepBelow.Audio;
using DeepBelow.Gameplay;
using DeepBelow.Narrative;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// HUD и звук в Конторе и Хоре: тот же интерфейс, что в Штольне, плюс музыка и реплики.
    /// Запуск: Jam.EditorTools.WireZones2And3.Run
    /// </summary>
    public static class WireZones2And3
    {
        private const string Mine = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string Office = "Assets/_Project/Scenes/SC_Zone2_Office.unity";
        private const string Choir = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";
        private const string HudPrefab = "Assets/_Project/UI/PF_Hud.prefab";

        public static void Run()
        {
            // HUD из Штольни сохраняем префабом: подсказки и субтитры нужны всем зонам.
            var mine = EditorSceneManager.OpenScene(Mine, OpenSceneMode.Single);
            var hud = mine.GetRootGameObjects().FirstOrDefault(r => r.name == "UI");
            if (hud != null) PrefabUtility.SaveAsPrefabAsset(hud, HudPrefab);

            EditorSceneManager.OpenScene(Office, OpenSceneMode.Single);
            EnsureHud();
            WireAudio("mus_mine", new string[0]);

            EditorSceneManager.OpenScene(Choir, OpenSceneMode.Single);
            EnsureHud();
            WireAudio("mus_choir", new[] { "z3_voice_tier1_01", "z3_voice_tier2_01", "z3_voice_tier3_01" });

            AssetDatabase.SaveAssets();
            Debug.Log("[WireZones2And3] Контора и Хор готовы");
        }

        private static void EnsureHud()
        {
            if (Object.FindFirstObjectByType<UiOverlay>() != null) return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefab);
            if (prefab == null) { Debug.LogError("[WireZones2And3] нет префаба HUD"); return; }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var overlay = instance.GetComponent<UiOverlay>();
            var player = GameObject.Find("Player");
            var so = new SerializedObject(overlay);
            so.FindProperty("player").objectReferenceValue = player != null ? player.GetComponent<PlayerInteractor>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireAudio(string track, string[] startLines)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects().Where(r => r.name == "Audio"))
                Object.DestroyImmediate(root);

            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Music" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            var voices = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Voices" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();

            var audioRoot = new GameObject("Audio");
            var musicGo = new GameObject("Music", typeof(AudioSource), typeof(MusicDirector));
            musicGo.transform.SetParent(audioRoot.transform, false);
            var primary = musicGo.GetComponent<AudioSource>();
            primary.playOnAwake = false;
            primary.loop = true;
            primary.volume = 0.95f;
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
            musicSo.FindProperty("tracks").arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                musicSo.FindProperty("tracks").GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            musicSo.ApplyModifiedPropertiesWithoutUndo();

            var voiceGo = new GameObject("Voice", typeof(AudioSource), typeof(VoiceDirector));
            voiceGo.transform.SetParent(audioRoot.transform, false);
            var source = voiceGo.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var voice = voiceGo.GetComponent<VoiceDirector>();
            var voiceSo = new SerializedObject(voice);
            voiceSo.FindProperty("voiceSource").objectReferenceValue = source;
            voiceSo.FindProperty("music").objectReferenceValue = music;
            var subtitles = Object.FindObjectsByType<SubtitleUI>(FindObjectsSortMode.None).FirstOrDefault();
            voiceSo.FindProperty("subtitles").objectReferenceValue = subtitles;
            voiceSo.FindProperty("clips").arraySize = voices.Length;
            for (int i = 0; i < voices.Length; i++)
                voiceSo.FindProperty("clips").GetArrayElementAtIndex(i).objectReferenceValue = voices[i];
            voiceSo.ApplyModifiedPropertiesWithoutUndo();

            var cue = audioRoot.AddComponent<SceneAudioCue>();
            var cueSo = new SerializedObject(cue);
            cueSo.FindProperty("music").objectReferenceValue = music;
            cueSo.FindProperty("voice").objectReferenceValue = voice;
            cueSo.FindProperty("startTrack").stringValue = track;
            cueSo.FindProperty("startLines").arraySize = startLines.Length;
            for (int i = 0; i < startLines.Length; i++)
                cueSo.FindProperty("startLines").GetArrayElementAtIndex(i).stringValue = startLines[i];
            cueSo.ApplyModifiedPropertiesWithoutUndo();

            var flagsCue = audioRoot.AddComponent<FlagVoiceCue>();
            var flagsSo = new SerializedObject(flagsCue);
            flagsSo.FindProperty("voice").objectReferenceValue = voice;
            var pairs = new[] // wired voices
            {
                ("read_journal", "z2_voice_tier2_01"),
                ("picked_flashlight", "z2_voice_tier2_02"),
                ("read_protocol", "z2_voice_tier2_03"),
                ("power_on", "z2_voice_tier2_04"),
                ("heard_truth", "z3_voice_reveal"),
                ("found_incubator", "z3_voice_incubator"),
                ("end_a", "end_voice_a"),
                ("end_b", "end_voice_b"),
                ("reached_altars", "z3_voice_final"),
            };
            flagsSo.FindProperty("entries").arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                var entry = flagsSo.FindProperty("entries").GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("flag").stringValue = pairs[i].Item1;
                entry.FindPropertyRelative("voiceId").stringValue = pairs[i].Item2;
            }
            flagsSo.ApplyModifiedPropertiesWithoutUndo();

            // Голос — по центру снизу, как в Штольне.
            if (subtitles != null)
            {
                var rect = subtitles.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 300f);
            }

            // Триггер у алтарей — реплика z3_voice_final.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SC_Zone3_Choir")
            {
                var altarTrigger = new GameObject("AltarTrigger", typeof(BoxCollider), typeof(FlagTrigger));
                altarTrigger.transform.position = new Vector3(0f, 1f, 13.5f);
                var ac = altarTrigger.GetComponent<BoxCollider>();
                ac.isTrigger = true;
                ac.size = new Vector3(6f, 2f, 2f);
                var ft = altarTrigger.GetComponent<FlagTrigger>();
                var ftSo = new SerializedObject(ft);
                ftSo.FindProperty("flagId").stringValue = "reached_altars";
                ftSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
