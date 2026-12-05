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
    /// Призрак Кайрата: собирает PF_AlibiGhost (Alibi.fbx + шейдер призрака + тусклая лампа на каске + шёпот)
    /// и ставит его с AlibiGhostDirector в три зоны. Призрак без звука: говорит только Голос,
    /// а призрак «шевелит губами» в такт реплике. Точки подсказок — дочерние объекты директора
    /// AlibiHint_&lt;id реплики&gt; на месте цели. Идемпотентный: пересобирает всё заново.
    /// </summary>
    public static class AlibiGhostPass
    {
        private const string Dir = "Assets/_Project/Art/DeepBelowCharacters/Alibi/";
        private const string Fbx = Dir + "Alibi.fbx";
        private const string GhostMat = Dir + "Ghost/M_AlibiGhost.mat";
        private const string LampMat = Dir + "Ghost/M_AlibiGhost_Lamp.mat";
        private const string Prefab = "Assets/_Project/Prefabs/PF_AlibiGhost.prefab";

        // id реплики → объект, на который показывает призрак (null — просто смотрит на игрока).
        private static readonly Dictionary<string, (string scene, string target)[]> Hints = new Dictionary<string, (string, string)[]>
        {
            ["SC_Zone1_Mine"] = new[]
            {
                ("z1_voice_tier1_01", "Lamp_Tunnel_Deep"),
                ("z1_voice_tier1_02", "FollowedVoice1Trigger"),
                ("z1_voice_tier1_03", (string)null),
                ("z1_voice_tier1_04", "Door_Z1"),
            },
            ["SC_Zone2_Office"] = new[]
            {
                ("z2_voice_tier2_01", "Fuse_Workbench"),
                ("z2_voice_tier2_02", "BlastDoor_Hinge"),
                ("z2_voice_tier2_03", (string)null),
                ("z2_voice_tier2_04", "IncubatorDoor"),
            },
            ["SC_Zone3_Choir"] = new[]
            {
                ("z3_voice_tier1_01", (string)null),
                ("z3_voice_tier2_01", (string)null),
                ("z3_voice_tier3_01", "Note_Alibi_Z3"),
                ("z3_voice_reveal", (string)null),
                ("z3_voice_incubator", "Incubator \u2022 Reactor workshop"),
                ("z3_voice_final", (string)null),
            },
        };

        [MenuItem("Jam/Alibi Ghost Pass")]
        public static void Run()
        {
            GameObject prefab = BuildPrefab();
            if (prefab == null) return;
            foreach (var pair in Hints)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{pair.Key}.unity", OpenSceneMode.Single);
                Place(scene, pair.Value, prefab);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[AlibiGhostPass] готово");
        }

        /// <summary>Для генераторов зон (Jam → Rebuild Zones): поставить призрак в уже открытую сцену, без сохранения.</summary>
        public static void SetupOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!Hints.TryGetValue(scene.name, out var hints)) { Debug.LogWarning("[AlibiGhostPass] нет подсказок для " + scene.name); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (prefab == null) prefab = BuildPrefab();
            if (prefab == null) return;
            Place(scene, hints, prefab);
        }

        /// <summary>Только Хор: сцену Хора собирает AI-3 руками, генератор её не трогает — призрак ставится поверх.</summary>
        [MenuItem("Jam/Alibi Ghost Pass (только Хор)")]
        public static void RunChoir()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) ?? BuildPrefab();
            if (prefab == null) return;
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone3_Choir.unity", OpenSceneMode.Single);
            Place(scene, Hints["SC_Zone3_Choir"], prefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AlibiGhostPass] Хор: призрак поставлен");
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

        /// <summary>Прозрачная копия родного материала Алиби (URP Lit, Transparent, ZWrite вкл — без «просвечивания» внутренних частей).</summary>
        private static Material GhostCopy(Material orig)
        {
            if (orig == null) return null;
            string path = Dir + "Ghost/" + orig.name + "_Ghost.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(orig); AssetDatabase.CreateAsset(mat, path); }
            else mat.CopyPropertiesFromMaterial(orig);
            mat.shader = orig.shader;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            // Чуть холоднее и бледнее живого, но цвета и текстуры свои.
            Color c = orig.HasProperty("_BaseColor") ? orig.GetColor("_BaseColor") : Color.white;
            c = Color.Lerp(c, new Color(0.8f, 0.86f, 0.95f) * c.maxColorComponent, 0.18f);
            c.a = 0.72f;
            mat.SetColor("_BaseColor", c);
            // В тёмной Шахте призрак без света — чёрный силуэт. Слабое собственное свечение своей же текстурой
            // (тёплое, не синее): лицо и роба читаются, но это всё ещё человек, а не голограмма.
            if (mat.HasProperty("_EmissionColor"))
            {
                Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                mat.SetTexture("_EmissionMap", baseMap);
                Color e = new Color(c.r, c.g, c.b) * 0.22f;
                e.a = 1f;
                mat.SetColor("_EmissionColor", e);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPrefab()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (fbx == null) { Debug.LogError("[AlibiGhostPass] нет " + Fbx); return null; }

            var root = new GameObject("AlibiGhost");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            model.name = "Model";
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.name == "Camera" || t.name == "Light" || t.name == "Cube") t.gameObject.SetActive(false);
            var anim = model.GetComponent<Animator>();
            if (anim != null) anim.enabled = false;

            // Призрак — сам Кайрат: родные материалы модели, только полупрозрачные (nikto, 5 дек). Не голограмма.
            Vector3 lensPos = Vector3.zero;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name == "Lamp_lens") lensPos = smr.bounds.center;
                smr.sharedMaterials = smr.sharedMaterials.Select(GhostCopy).ToArray();
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = true;
                smr.localBounds = new Bounds(smr.localBounds.center, smr.localBounds.size * 1.5f);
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

            var g = root.AddComponent<AlibiGhost>();
            Set(g, "model", model.transform);
            Set(g, "lamp", lamp);
            // Шёпота нет (призрак молчит), но появление — резкий удар (nikto, 5 дек).
            var sting = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/Alibi/ghost_hit.wav");
            Set(g, "appearSting", sting);
            Set(g, "hit", sting);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void Place(UnityEngine.SceneManagement.Scene scene, (string id, string target)[] hints, GameObject prefab)
        {
            string sceneName = scene.name;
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
