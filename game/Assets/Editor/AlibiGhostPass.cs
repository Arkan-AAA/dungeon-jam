using System.Collections.Generic;
using System.Linq;
using DeepBelow.Gameplay;
using DeepBelow.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Призрак Алиби: собирает PF_AlibiGhost (Alibi.fbx + шейдер призрака + тусклая лампа на каске + шёпот)
    /// и ставит его с AlibiGhostDirector в три зоны. Точки подсказок — дочерние объекты директора
    /// AlibiHint_&lt;id реплики&gt; на месте цели. Идемпотентный: пересобирает всё заново.
    /// </summary>
    public static class AlibiGhostPass
    {
        private const string Dir = "Assets/_Project/Art/DeepBelowCharacters/Alibi/";
        private const string Fbx = Dir + "Alibi.fbx";
        private const string GhostMat = Dir + "Ghost/M_AlibiGhost.mat";
        private const string LampMat = Dir + "Ghost/M_AlibiGhost_Lamp.mat";
        private const string Prefab = "Assets/_Project/Prefabs/PF_AlibiGhost.prefab";
        private const string Sfx = "Assets/_Project/Audio/SFX/Alibi/";

        // id реплики → объект, на который показывает призрак (null — просто смотрит на игрока).
        private static readonly Dictionary<string, (string scene, string target)[]> Hints = new Dictionary<string, (string, string)[]>
        {
            ["SC_Zone1_Mine"] = new[]
            {
                ("z1_voice_tier1_01", "FlashlightPickup"),
                ("z1_voice_tier1_02", "FollowedVoice1Trigger"),
                ("z1_voice_tier1_03", (string)null),
                ("z1_voice_tier1_04", "Door_Z1"),
            },
            ["SC_Zone2_Office"] = new[]
            {
                ("z2_voice_tier2_01", "Fuse_01_WorkbenchDrawer"),
                ("z2_voice_tier2_02", "BlastDoor_Gallery"),
                ("z2_voice_tier2_03", (string)null),
                ("z2_voice_tier2_04", "Door_ToChoir"),
            },
            ["SC_Zone3_Choir"] = new[]
            {
                ("z3_voice_tier1_01", (string)null),
                ("z3_voice_tier2_01", (string)null),
                ("z3_voice_tier3_01", "Note_Alibi_Z3"),
                ("z3_voice_reveal", (string)null),
                ("z3_voice_incubator", "Trigger_FoundIncubator"),
                ("z3_voice_final", (string)null),
            },
        };

        [MenuItem("Jam/Alibi Ghost Pass")]
        public static void Run()
        {
            ConfigureClips();
            GameObject prefab = BuildPrefab();
            if (prefab == null) return;
            foreach (var pair in Hints) SetupScene(pair.Key, pair.Value, prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[AlibiGhostPass] готово");
        }

        private static Material Mat(string path, Color color, float core, float glow, float rim)
        {
            var shader = Shader.Find("DeepBelow/AlibiGhost");
            if (shader == null) { Debug.LogError("[AlibiGhostPass] нет шейдера DeepBelow/AlibiGhost"); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_Color", color);
            mat.SetFloat("_Core", core);
            mat.SetFloat("_Glow", glow);
            mat.SetFloat("_RimPower", rim);
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Textures/T_Alibi_Workwear.png"));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPrefab()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (fbx == null) { Debug.LogError("[AlibiGhostPass] нет " + Fbx); return null; }
            Material ghost = Mat(GhostMat, new Color(0.55f, 0.78f, 1f), 0.07f, 1.6f, 2.4f);
            Material lampGlass = Mat(LampMat, new Color(1f, 0.85f, 0.55f), 0.9f, 2.5f, 1f);
            if (ghost == null) return null;

            var root = new GameObject("AlibiGhost");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            model.name = "Model";
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == "Camera" || t.name == "Light" || t.name == "Cube") t.gameObject.SetActive(false);
            var anim = model.GetComponent<Animator>();
            if (anim != null) anim.enabled = false;

            Vector3 lensPos = Vector3.zero;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool lens = smr.name == "Lamp_lens";
                if (lens) lensPos = smr.bounds.center;
                smr.sharedMaterials = Enumerable.Repeat(lens ? lampGlass : ghost, smr.sharedMaterials.Length).ToArray();
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
                smr.localBounds = new Bounds(smr.localBounds.center, smr.localBounds.size * 1.5f);
            }
            // Брови и глаза у призрака не нужны: светятся точками.
            foreach (var n in new[] { "Brows", "Eyes" })
            {
                var t = model.transform.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }

            Transform head = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "head");
            var lampGo = new GameObject("CapLamp");
            lampGo.transform.SetParent(head, true);
            lampGo.transform.position = lensPos;
            lampGo.transform.rotation = Quaternion.LookRotation(root.transform.forward + Vector3.down * 0.25f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.color = new Color(1f, 0.82f, 0.55f);
            lamp.range = 9f;
            lamp.spotAngle = 48f;
            lamp.intensity = 1.1f;
            lamp.shadows = LightShadows.None;

            var src = root.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1.5f;
            src.maxDistance = 16f;
            src.dopplerLevel = 0f;

            var g = root.AddComponent<AlibiGhost>();
            Set(g, "model", model.transform);
            Set(g, "lamp", lamp);
            Set(g, "voice3D", src);
            Set(g, "whisper", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "ghost_whisper.wav"));
            Set(g, "hit", AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + "ghost_hit.wav"));

            var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void SetupScene(string sceneName, (string id, string target)[] hints, GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{sceneName}.unity", OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "AlibiGhost" || go.name == "AlibiGhostDirector") Object.DestroyImmediate(go);

            var ghost = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            ghost.name = "AlibiGhost";
            ghost.transform.position = new Vector3(0f, -50f, 0f);   // до первого появления — вне зоны

            var dirGo = new GameObject("AlibiGhostDirector");
            var director = dirGo.AddComponent<AlibiGhostDirector>();
            Set(director, "ghost", ghost.GetComponent<AlibiGhost>());

            var voice = Object.FindObjectsByType<VoiceDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (voice != null) Set(director, "voiceSource", new SerializedObject(voice).FindProperty("voiceSource").objectReferenceValue);
            else Debug.LogWarning("[AlibiGhostPass] нет VoiceDirector в " + sceneName);

            var so = new SerializedObject(director);
            var list = so.FindProperty("hints");
            list.arraySize = hints.Length;
            for (int i = 0; i < hints.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("voiceId").stringValue = hints[i].id;
                Transform marker = null;
                if (hints[i].target != null)
                {
                    var target = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == hints[i].target);
                    if (target == null) Debug.LogWarning($"[AlibiGhostPass] {sceneName}: нет цели {hints[i].target}");
                    else
                    {
                        marker = new GameObject("AlibiHint_" + hints[i].id).transform;
                        marker.SetParent(dirGo.transform, false);
                        marker.position = target.position;
                    }
                }
                e.FindPropertyRelative("target").objectReferenceValue = marker;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureClips()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Sfx.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter imp)) continue;
                imp.forceToMono = true;
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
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
            if (p == null) { Debug.LogError($"[AlibiGhostPass] нет поля {field} у {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
