using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Обвал в Штольне: вместо одного куба — падающие глыбы, пыль и грохот,
    /// плюс видимый вход в пещеру за спиной игрока (невидимая преграда остаётся).
    /// </summary>
    public static class RockfallPass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string RockMat = "Assets/_Project/Art/M_Rock_Cave.mat";
        private const string WoodMat = "Assets/_Project/Art/M_Wood_Beam.mat";
        private const string Rumble = "Assets/_Project/Audio/SFX/mine_collapse.ogg";

        [MenuItem("Jam/Rockfall And Cave Entrance")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var rockMaterial = AssetDatabase.LoadAssetAtPath<Material>(RockMat);
            var woodMaterial = AssetDatabase.LoadAssetAtPath<Material>(WoodMat);
            var rumble = AssetDatabase.LoadAssetAtPath<AudioClip>(Rumble);

            BuildRockfall(rockMaterial, rumble);
            BuildCaveEntrance(rockMaterial, woodMaterial);
            FixDoor();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RockfallPass] обвал и вход в пещеру готовы");
        }

        private static void BuildRockfall(Material rockMaterial, AudioClip rumble)
        {
            var old = GameObject.Find("Rockfall_Z1");
            if (old != null) Object.DestroyImmediate(old);
            var stub = GameObject.Find("Rubble_Z1");
            if (stub != null) Object.DestroyImmediate(stub);

            var root = new GameObject("Rockfall_Z1");
            root.transform.position = new Vector3(0f, 0f, 2.6f);

            // Крупные отдельные глыбы в два слоя: полностью перекрывают проход 2.6 x 2.5 м.
            var layout = new (float x, float y, float z, float size)[]
            {
                (-0.95f, 0.55f, -1.75f, 1.55f),
                ( 0.00f, 0.50f, -1.70f, 1.75f),
                ( 0.98f, 0.55f, -1.80f, 1.50f),
                (-0.60f, 1.55f, -1.60f, 1.45f),
                ( 0.55f, 1.60f, -1.65f, 1.40f),
                ( 0.00f, 2.35f, -1.70f, 1.20f),
                (-0.80f, 0.55f, -0.85f, 1.35f),
                ( 0.85f, 0.55f, -0.80f, 1.30f),
                ( 0.00f, 1.45f, -0.80f, 1.50f),
                (-0.35f, 2.45f, -1.05f, 1.05f),
            };

            var rocks = new Transform[layout.Length];
            for (int i = 0; i < layout.Length; i++)
            {
                var item = layout[i];
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Boulder_" + i.ToString("00");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(item.x, item.y, item.z);
                go.transform.localScale = new Vector3(
                    item.size, item.size * Random.Range(0.85f, 1.05f), item.size * Random.Range(0.9f, 1.1f));
                go.transform.localRotation = Quaternion.Euler(
                    Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));

                var rend = go.GetComponent<Renderer>();
                if (rockMaterial != null) rend.sharedMaterial = rockMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

                var col = go.GetComponent<SphereCollider>();
                col.radius = 0.5f;

                rocks[i] = go.transform;
                go.SetActive(false);
            }

            // Пыль при обвале.
            var dustGo = new GameObject("Dust");
            dustGo.transform.SetParent(root.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 1.3f, -1.3f);
            var ps = dustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.4f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.7f);
            main.startColor = new Color(0.5f, 0.46f, 0.4f, 0.35f);
            main.gravityModifier = 0.1f;
            main.maxParticles = 260;
            main.playOnAwake = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 120) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.5f, 1.4f, 2.0f);
            var rendererPs = dustGo.GetComponent<ParticleSystemRenderer>();
            var dustMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            dustMat.SetTexture("_BaseMap", SoftDustTexture());
            dustMat.SetColor("_BaseColor", new Color(0.6f, 0.55f, 0.48f, 0.3f));
            dustMat.SetFloat("_Surface", 1f);
            dustMat.SetFloat("_Blend", 0f);
            dustMat.SetFloat("_AlphaClip", 0f);
            dustMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            dustMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            dustMat.SetFloat("_ZWrite", 0f);
            dustMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dustMat.renderQueue = 3000;
            dustMat.SetOverrideTag("RenderType", "Transparent");
            rendererPs.sharedMaterial = dustMat;
            rendererPs.renderMode = ParticleSystemRenderMode.Billboard;

            var audioGo = new GameObject("Impact", typeof(AudioSource));
            audioGo.transform.SetParent(root.transform, false);
            var audio = audioGo.GetComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 2f;
            audio.maxDistance = 40f;
            if (rumble != null) audio.clip = rumble;

            var blockerGo = new GameObject("Blocker", typeof(BoxCollider));
            blockerGo.transform.SetParent(root.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 1.3f, -1.3f);
            var blocker = blockerGo.GetComponent<BoxCollider>();
            blocker.size = new Vector3(2.5f, 2.6f, 2.2f);
            blocker.enabled = false;

            var rockfall = root.AddComponent<DeepBelow.Gameplay.Rockfall>();
            var so = new SerializedObject(rockfall);
            var rocksProp = so.FindProperty("rocks");
            rocksProp.arraySize = rocks.Length;
            for (int i = 0; i < rocks.Length; i++) rocksProp.GetArrayElementAtIndex(i).objectReferenceValue = rocks[i];
            so.FindProperty("dust").objectReferenceValue = ps;
            so.FindProperty("impact").objectReferenceValue = audio;
            so.FindProperty("blocker").objectReferenceValue = blocker;
            so.FindProperty("fallHeight").floatValue = 3.2f;
            so.FindProperty("fallDuration").floatValue = 1.05f;
            so.FindProperty("stagger").floatValue = 0.05f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var collapse = Object.FindFirstObjectByType<DeepBelow.Gameplay.CollapseTrigger>();
            if (collapse != null)
            {
                var cso = new SerializedObject(collapse);
                cso.FindProperty("rockfall").objectReferenceValue = rockfall;
                cso.FindProperty("rubble").objectReferenceValue = null;
                cso.FindProperty("rumble").objectReferenceValue = audio;
                cso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Мягкое круглое пятно для пыли: квадраты по умолчанию выглядят как мусор.</summary>
        private static Texture2D SoftDustTexture()
        {
            const string assetPath = "Assets/_Project/Art/T_DustSoft.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing != null) return existing;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / center;
                float a = Mathf.Clamp01(1f - d);
                a *= a; // мягкий край
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void BuildCaveEntrance(Material rockMaterial, Material woodMaterial)
        {
            var old = GameObject.Find("Cave_Entrance");
            if (old != null) Object.DestroyImmediate(old);
            var oldTunnel = GameObject.Find("Exit_Tunnel");
            if (oldTunnel != null) Object.DestroyImmediate(oldTunnel);

            var root = new GameObject("Cave_Entrance");
            root.transform.position = new Vector3(0f, 0f, -7.9f);

            // Деревянная крепь у входа — узнаваемый силуэт шахты.
            void Beam(string name, Vector3 pos, Vector3 scale, Vector3 euler, Transform parent)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(euler);
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                if (woodMaterial != null) go.GetComponent<Renderer>().sharedMaterial = woodMaterial;
            }
            Beam("Frame_L", new Vector3(-1.05f, 1.2f, 0.55f), new Vector3(0.16f, 2.4f, 0.18f), new Vector3(0f, 0f, 2f), root.transform);
            Beam("Frame_R", new Vector3(1.05f, 1.2f, 0.55f), new Vector3(0.16f, 2.4f, 0.18f), new Vector3(0f, 0f, -2f), root.transform);
            Beam("Frame_Top", new Vector3(0f, 2.4f, 0.55f), new Vector3(2.35f, 0.18f, 0.18f), Vector3.zero, root.transform);

            var barrier = new GameObject("Invisible_Barrier", typeof(BoxCollider));
            barrier.transform.SetParent(root.transform, false);
            barrier.transform.localPosition = new Vector3(0f, 1.35f, 0.15f);
            var box = barrier.GetComponent<BoxCollider>();
            box.size = new Vector3(2.2f, 2.8f, 0.35f);
            box.isTrigger = false;

            // ---- Выход наружу: тёмный ствол и далёкая дырка со светом ----
            // Пещера — замкнутая модель, поэтому глубину рисуем текстурой на проёме.
            var hole = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hole.name = "Exit_Tunnel_View";
            hole.transform.SetParent(root.transform, false);
            hole.transform.localPosition = new Vector3(0f, 1.3f, 0.1f);
            hole.transform.localScale = new Vector3(2.0f, 2.55f, 1f);
            hole.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // лицом к игроку
            Object.DestroyImmediate(hole.GetComponent<Collider>());
            var holeMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            holeMat.SetColor("_BaseColor", new Color(0.012f, 0.014f, 0.02f, 1f));
            hole.GetComponent<Renderer>().sharedMaterial = holeMat;
            hole.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Сама дырка света — маленькая яркая точка в глубине проёма.
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "Distant_Light";
            dot.transform.SetParent(root.transform, false);
            dot.transform.localPosition = new Vector3(0f, 1.36f, 0.52f);
            dot.transform.localScale = new Vector3(0.26f, 0.26f, 0.26f);
            Object.DestroyImmediate(dot.GetComponent<Collider>());
            var dotMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            dotMat.SetColor("_BaseColor", new Color(0.88f, 0.94f, 1f, 1f));
            dot.GetComponent<Renderer>().sharedMaterial = dotMat;
            dot.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var dotLight = new GameObject("Dot_Glow", typeof(Light));
            dotLight.transform.SetParent(root.transform, false);
            dotLight.transform.localPosition = new Vector3(0f, 1.36f, 0.75f);
            var dl = dotLight.GetComponent<Light>();
            dl.type = LightType.Point;
            dl.color = new Color(0.72f, 0.82f, 1f);
            dl.range = 3.2f;
            dl.intensity = 1.6f;
            dl.shadows = LightShadows.None;

            // Слабый холодный отблеск на крепи — свет будто идёт из глубины.
            var glow = new GameObject("Entrance_Light", typeof(Light));
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.9f, 1.1f);
            var gl = glow.GetComponent<Light>();
            gl.type = LightType.Point;
            gl.color = new Color(0.55f, 0.68f, 0.95f);
            gl.range = 6f;
            gl.intensity = 0.9f;
            gl.shadows = LightShadows.None;
        }

        /// <summary>
        /// Текстура «тоннель вдаль»: тёмные стены, крепь и яркая дырка света в конце.
        /// </summary>
        private static Texture2D TunnelDepthTexture()
        {
            const string assetPath = "Assets/_Project/Art/T_ExitTunnel.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing != null) return existing;

            const int w = 256, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float v = (y + 0.5f) / h;
                float du = Mathf.Abs(u - 0.5f) * 2f;

                // Ствол почти чёрный; чуть светлее у пола.
                float baseValue = 0.006f + 0.012f * (1f - du) * Mathf.Clamp01(1.15f - v);

                // Далёкая дырка: маленькая и очень яркая, вокруг — слабое свечение.
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) * 1.1f + (v - 0.47f) * (v - 0.47f));
                float core = Mathf.Clamp01(1f - r / 0.03f);
                float halo = Mathf.Clamp01(1f - r / 0.12f);

                var color = new Color(baseValue, baseValue * 1.05f, baseValue * 1.25f);
                color += new Color(0.28f, 0.34f, 0.5f) * halo * halo * 0.5f;
                color += new Color(1f, 1f, 1f) * core * core;
                color.a = 1f;
                pixels[y * w + x] = color;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>Дверь в конце Штольни: петля на краю проёма и створка по размеру проёма.</summary>
        private static void FixDoor()
        {
            var door = Object.FindObjectsByType<DeepBelow.Gameplay.Door>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(d => d.name == "Door_Z1");
            if (door == null) { Debug.LogWarning("[RockfallPass] Door_Z1 не найдена"); return; }

            var so = new SerializedObject(door);
            var hinge = so.FindProperty("hinge").objectReferenceValue as Transform;
            if (hinge == null) { Debug.LogWarning("[RockfallPass] у двери нет hinge"); return; }

            // Проём: стойки на z = 28.74 и 31.06, плоскость x = 11.11.
            var doorRoot = door.transform;
            hinge.localPosition = doorRoot.InverseTransformPoint(new Vector3(11.11f, 0f, 28.74f));

            Transform leaf = hinge.childCount > 0 ? hinge.GetChild(0) : null;
            if (leaf != null)
            {
                leaf.localPosition = new Vector3(0f, 1.17f, 1.14f);
                leaf.localRotation = Quaternion.identity;
                leaf.localScale = new Vector3(0.075f, 2.28f, 2.24f);
            }
            so.FindProperty("openAngle").floatValue = 102f;
            so.FindProperty("openTime").floatValue = 1.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(door);
        }
    }
}
