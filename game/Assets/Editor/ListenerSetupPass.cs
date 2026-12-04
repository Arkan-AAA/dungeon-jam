using System.Linq;
using DeepBelow.Audio;
using DeepBelow.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Слухач в Конторе: модель Listener.fbx с процедурной анимацией, свечением кристаллов,
    /// фиолетовым светом у головы и звуком (гул, дыхание, щелчки, визг, шаги, сердце).
    /// Идемпотентный: пересобирает ART_ListenerModel и ListenerAudio заново.
    /// </summary>
    public static class ListenerSetupPass
    {
        private const string Scene = "Assets/_Project/Scenes/SC_Zone2_Office.unity";
        private const string Fbx = "Assets/_Project/Art/DeepBelowCharacters/Listener/Listener.fbx";
        private const string Crystal = "Assets/_Project/Art/DeepBelowCharacters/Listener/Materials/M_Listener_Amethyst.mat";
        private const string Sfx = "Assets/_Project/Audio/SFX/Listener/";
        private const string Pursuit = "Assets/_Project/Audio/Music/mus_pursuit.ogg";

        [MenuItem("Jam/Listener Setup Pass")]
        public static void Run()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (fbx == null) { Debug.LogError("[ListenerSetupPass] нет " + Fbx); return; }
            ConfigureClips();

            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var ai = Object.FindObjectsByType<ListenerAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (ai == null) { Debug.LogError("[ListenerSetupPass] в сцене нет ListenerAI"); return; }
            Transform root = ai.transform;

            foreach (string old in new[] { "ART_ListenerModel", "Listener_Visual" })
            {
                Transform t;
                while ((t = root.Find(old)) != null) Object.DestroyImmediate(t.gameObject);
            }
            foreach (var a in root.GetComponents<ListenerAudio>()) Object.DestroyImmediate(a);
            foreach (Transform child in root.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Audio_")) Object.DestroyImmediate(child.gameObject);

            // Держатель повёрнут как корень (агент разворачивает корень по ходу, модель смотрит в +Z).
            var holder = new GameObject("ART_ListenerModel");
            holder.transform.SetParent(root, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, holder.transform);
            model.name = "Listener";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == "Camera" || t.name == "Light" || t.name == "Cube") t.gameObject.SetActive(false);
            var anim = model.GetComponent<Animator>();
            if (anim != null) anim.enabled = false;   // клип ходьбы в FBX пустой, позу ставит ListenerAnimator

            var body = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            body.updateWhenOffscreen = false;
            // Границы с запасом: при наклоне и рывке руки выходят за исходный бокс.
            body.localBounds = new Bounds(body.localBounds.center, body.localBounds.size * 1.6f);

            var animator = holder.AddComponent<ListenerAnimator>();
            Set(animator, "ai", ai);
            Set(animator, "model", model.transform);

            Transform head = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Head");
            var lightGo = new GameObject("ListenerGlow");
            lightGo.transform.SetParent(head, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.62f, 0.3f, 1f);
            glow.range = 5f;
            glow.intensity = 0.8f;
            glow.shadows = LightShadows.None;

            var visuals = holder.AddComponent<ListenerVisuals>();
            Set(visuals, "ai", ai);
            Set(visuals, "body", body);
            Set(visuals, "crystalMaterial", AssetDatabase.LoadAssetAtPath<Material>(Crystal));
            Set(visuals, "headLight", glow);

            var audio = root.gameObject.AddComponent<ListenerAudio>();
            Set(audio, "ai", ai);
            Set(audio, "animator", animator);
            foreach (string id in new[] { "drone", "breath", "clicks", "shriek", "step", "heartbeat" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "lis_" + id + ".wav");
                if (clip == null) Debug.LogError("[ListenerSetupPass] нет " + Sfx + "lis_" + id + ".wav");
                Set(audio, id, clip);
            }

            AddPursuitTrack();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ListenerSetupPass] готово");
        }

        /// <summary>Музыка погони должна быть в MusicDirector Конторы (FIX-014).</summary>
        private static void AddPursuitTrack()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Pursuit);
            if (clip == null) { Debug.LogWarning("[ListenerSetupPass] нет " + Pursuit); return; }
            foreach (var md in Object.FindObjectsByType<MusicDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(md);
                var tracks = so.FindProperty("tracks");
                bool has = false;
                for (int i = 0; i < tracks.arraySize; i++)
                    if (tracks.GetArrayElementAtIndex(i).objectReferenceValue == clip) has = true;
                if (has) continue;
                tracks.arraySize++;
                tracks.GetArrayElementAtIndex(tracks.arraySize - 1).objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureClips()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Sfx.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter imp)) continue;
                bool longLoop = path.Contains("drone") || path.Contains("breath") || path.Contains("clicks");
                imp.forceToMono = true;
                imp.loadInBackground = longLoop;
                var s = imp.defaultSampleSettings;
                s.loadType = longLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[ListenerSetupPass] нет поля {field} у {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
