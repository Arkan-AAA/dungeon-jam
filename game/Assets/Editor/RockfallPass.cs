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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RockfallPass] обвал и вход в пещеру готовы");
        }

        private static void BuildRockfall(Material rockMaterial, AudioClip rumble)
        {
            var old = GameObject.Find("Rockfall_Z1");
            if (old != null) Object.DestroyImmediate(old);

            // Старый куб-заглушка больше не нужен.
            var stub = GameObject.Find("Rubble_Z1");
            if (stub != null) Object.DestroyImmediate(stub);

            var root = new GameObject("Rockfall_Z1");
            root.transform.position = new Vector3(0f, 0f, 2.6f);

            int count = 18;
            var rocks = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                // Камень — не шар, а сросток из 3 кусков: силуэт получается рваный.
                var rock = new GameObject("Rock_" + i.ToString("00"));
                rock.transform.SetParent(root.transform, false);

                float t = i / (float)(count - 1);
                float size = Mathf.Lerp(0.9f, 0.35f, t) * Random.Range(0.85f, 1.15f);
                float x = Random.Range(-1.0f, 1.0f);
                float z = Random.Range(-2.2f, -0.5f);
                float y = Mathf.Lerp(0.35f, 1.1f, t) * Random.Range(0.8f, 1.1f);
                rock.transform.localPosition = new Vector3(x, y, z);
                rock.transform.localRotation = Quaternion.Euler(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));

                int chunks = Random.Range(2, 4);
                for (int c = 0; c < chunks; c++)
                {
                    var chunk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    chunk.name = "Chunk_" + c;
                    chunk.transform.SetParent(rock.transform, false);
                    chunk.transform.localPosition = new Vector3(
                        Random.Range(-0.28f, 0.28f), Random.Range(-0.2f, 0.2f), Random.Range(-0.28f, 0.28f)) * size;
                    float cs = size * Random.Range(0.55f, 0.95f);
                    chunk.transform.localScale = new Vector3(cs, cs * Random.Range(0.75f, 1.05f), cs * Random.Range(0.8f, 1.1f));
                    chunk.transform.localRotation = Random.rotation;
                    Object.DestroyImmediate(chunk.GetComponent<Collider>());
                    var rend = chunk.GetComponent<Renderer>();
                    if (rockMaterial != null) rend.sharedMaterial = rockMaterial;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                var col = rock.AddComponent<SphereCollider>();
                col.radius = size * 0.55f;
                col.isTrigger = false;

                rocks[i] = rock.transform;
                rock.SetActive(false);
            }

            // Пыль при обвале.
            var dustGo = new GameObject("Dust");
            dustGo.transform.SetParent(root.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, 1.2f, -1.35f);
            var ps = dustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startColor = new Color(0.42f, 0.38f, 0.33f, 0.55f);
            main.gravityModifier = 0.12f;
            main.maxParticles = 220;
            main.playOnAwake = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.4f, 0.6f, 2.0f);
            var rendererPs = dustGo.GetComponent<ParticleSystemRenderer>();
            var dustMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            dustMat.SetTexture("_BaseMap", SoftDustTexture());
            dustMat.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.44f, 0.28f));
            // Прозрачное аддитивное смешивание: иначе мягкое пятно рисуется квадратом.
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

            // Звук обвала.
            var audioGo = new GameObject("Impact", typeof(AudioSource));
            audioGo.transform.SetParent(root.transform, false);
            var audio = audioGo.GetComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 2f;
            audio.maxDistance = 35f;
            if (rumble != null) audio.clip = rumble;

            // Блокирующий объём, включается после падения камней.
            var blockerGo = new GameObject("Blocker", typeof(BoxCollider));
            blockerGo.transform.SetParent(root.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 1.1f, -1.35f);
            var blocker = blockerGo.GetComponent<BoxCollider>();
            blocker.size = new Vector3(2.4f, 2.2f, 1.9f);
            blocker.enabled = false;

            var rockfall = root.AddComponent<DeepBelow.Gameplay.Rockfall>();
            var so = new SerializedObject(rockfall);
            var rocksProp = so.FindProperty("rocks");
            rocksProp.arraySize = rocks.Length;
            for (int i = 0; i < rocks.Length; i++) rocksProp.GetArrayElementAtIndex(i).objectReferenceValue = rocks[i];
            so.FindProperty("dust").objectReferenceValue = ps;
            so.FindProperty("impact").objectReferenceValue = audio;
            so.FindProperty("blocker").objectReferenceValue = blocker;
            so.FindProperty("fallHeight").floatValue = 3.6f;
            so.FindProperty("fallDuration").floatValue = 0.95f;
            so.FindProperty("stagger").floatValue = 0.06f;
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

            var root = new GameObject("Cave_Entrance");
            root.transform.position = new Vector3(0f, 0f, -7.9f);

            // Чёрный проём: за ним тоннель, но пройти нельзя (невидимая преграда).
            var voidGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            voidGo.name = "Opening_Void";
            voidGo.transform.SetParent(root.transform, false);
            voidGo.transform.localPosition = new Vector3(0f, 1.3f, -0.18f);
            voidGo.transform.localScale = new Vector3(2.0f, 2.55f, 1f);
            Object.DestroyImmediate(voidGo.GetComponent<Collider>());
            var voidMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            voidMat.SetColor("_BaseColor", new Color(0.008f, 0.009f, 0.012f, 1f));
            voidMat.SetFloat("_Surface", 0f);
            voidGo.GetComponent<Renderer>().sharedMaterial = voidMat;
            voidGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Деревянная крепь у входа — узнаваемый силуэт шахты.
            void Beam(string name, Vector3 pos, Vector3 scale, Vector3 euler)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(euler);
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                if (woodMaterial != null) go.GetComponent<Renderer>().sharedMaterial = woodMaterial;
            }
            Beam("Frame_L", new Vector3(-1.05f, 1.2f, 0.55f), new Vector3(0.16f, 2.4f, 0.18f), new Vector3(0f, 0f, 2f));
            Beam("Frame_R", new Vector3(1.05f, 1.2f, 0.55f), new Vector3(0.16f, 2.4f, 0.18f), new Vector3(0f, 0f, -2f));
            Beam("Frame_Top", new Vector3(0f, 2.4f, 0.55f), new Vector3(2.35f, 0.18f, 0.18f), Vector3.zero);
            Beam("Frame_Top2", new Vector3(0f, 2.62f, 0.55f), new Vector3(2.0f, 0.12f, 0.14f), new Vector3(0f, 0f, 1.2f));

            // Мягкий холодный свет из проёма: видно, что там выход, но не режет глаз.
            var lightGo = new GameObject("Entrance_Light", typeof(Light));
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.9f, 1.35f);
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.5f, 0.62f, 0.9f);
            light.range = 7f;
            light.intensity = 1.05f;
            light.shadows = LightShadows.None;

            var barrier = new GameObject("Invisible_Barrier", typeof(BoxCollider));
            barrier.transform.SetParent(root.transform, false);
            barrier.transform.localPosition = new Vector3(0f, 1.35f, 0.1f);
            var box = barrier.GetComponent<BoxCollider>();
            box.size = new Vector3(2.2f, 2.8f, 0.35f);
            box.isTrigger = false;
        }
    }
}
