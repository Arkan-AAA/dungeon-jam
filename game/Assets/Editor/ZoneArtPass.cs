using System.Collections.Generic;
using System.Linq;
using DeepBelow.Audio;
using DeepBelow.Core;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// Арт-пасс Конторы (Z2) и Хора (Z3) + плавный переход и громкость музыки.
    /// Идемпотентный: удаляет прежние ART_* и собирает заново.
    /// Запуск: Jam → Zone Art Pass. Только визуал: коллайдеры и геймплей не меняются.
    /// </summary>
    public static class ZoneArtPass
    {
        private const string OfficeScene = "Assets/_Project/Scenes/SC_Zone2_Office.unity";
        private const string ChoirScene = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";
        private const string MineScene = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string ArtDir = "Assets/_Project/Art/Zones";

        private static Material stone, concrete, plaster, wood, woodDark, metal, metalDark, brass, paper, cloth, puddle;
        private static Material lamp, vein, crystal, crystalBright, crystalDim, gold;
        private static Material bannerRed, bannerViolet, rune, altarRed, altarCyan, greenGlow, brazier;

        [MenuItem("Jam/Zone Art Pass (2-3)")]
        public static void Run()
        {
            EnsureFolder();
            BuildMaterials();

            var office = EditorSceneManager.OpenScene(OfficeScene, OpenSceneMode.Single);
            ApplyOfficeMaterials();
            BuildOfficeLights();
            BuildOfficePost();
            BuildOfficeProps();
            BuildOfficeGeometry();
            EnsureFadeAndMusic(office);
            EditorSceneManager.MarkSceneDirty(office);
            EditorSceneManager.SaveScene(office);

            var choir = EditorSceneManager.OpenScene(ChoirScene, OpenSceneMode.Single);
            ApplyChoirMaterials();
            BuildChoirLights();
            BuildChoirPost();
            BuildChoirProps();
            BuildChoirGeometry();
            EnsureFadeAndMusic(choir);
            EditorSceneManager.MarkSceneDirty(choir);
            EditorSceneManager.SaveScene(choir);

            var mine = EditorSceneManager.OpenScene(MineScene, OpenSceneMode.Single);
            EnsureFadeAndMusic(mine);
            EditorSceneManager.MarkSceneDirty(mine);
            EditorSceneManager.SaveScene(mine);

            AssetDatabase.SaveAssets();
            Debug.Log("[ZoneArtPass] Контора и Хор обновлены");
        }

        // ---------------------------------------------------------------- материалы

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Zones");
        }

        private static void BuildMaterials()
        {
            var rock = Load("Assets/_Project/Art/M_Rock_Cave.mat");
            var woodSrc = Load("Assets/_Project/Art/M_Wood_Beam.mat");
            var rust = Load("Assets/_Project/Art/M_Metal_Rust.mat");
            var alloy = Load("Assets/_Project/Art/M_Alloy_Archive.mat");
            var paperSrc = Load("Assets/_Project/Art/M_Paper_Note.mat");
            var plain = Load("Assets/_Project/Art/M_Stone_Dark.mat");
            var glowSrc = Load("Assets/_Project/Art/M_Crystal_Emissive.mat");

            concrete = Mat("M_Z2_Concrete", rock, new Color(0.30f, 0.28f, 0.25f), 0.12f, 0f, null, 2f);
            plaster = Mat("M_Z2_Plaster", plain, new Color(0.42f, 0.37f, 0.31f), 0.1f, 0f, null, 1f);
            stone = Mat("M_Z2_Stone", rock, new Color(0.26f, 0.24f, 0.28f), 0.16f, 0f, null, 2f);
            wood = Mat("M_Z2_Wood", woodSrc, new Color(0.46f, 0.34f, 0.22f), 0.2f, 0f, null, 1.5f);
            woodDark = Mat("M_Z2_Wood_Dark", woodSrc, new Color(0.28f, 0.2f, 0.13f), 0.18f, 0f, null, 1.5f);
            metal = Mat("M_Z2_Metal", rust, new Color(0.42f, 0.42f, 0.44f), 0.38f, 0.35f, null, 1.5f);
            metalDark = Mat("M_Z2_Metal_Dark", alloy, new Color(0.11f, 0.12f, 0.14f), 0.34f, 0.4f, null, 1.5f);
            brass = Mat("M_Z2_Brass", rust, new Color(0.72f, 0.53f, 0.25f), 0.68f, 0.9f, null, 1f);
            paper = Mat("M_Z2_Paper", paperSrc, new Color(0.86f, 0.81f, 0.7f), 0.08f, 0f, null, 1f);
            cloth = Mat("M_Z2_Cloth", plain, new Color(0.22f, 0.16f, 0.13f), 0.06f, 0f, null, 1f);
            puddle = Mat("M_Z2_Puddle", plain, new Color(0.04f, 0.05f, 0.07f), 0.92f, 0.25f, null, 1f);
            lamp = Mat("M_Z2_Lamp", glowSrc, new Color(1f, 0.88f, 0.7f), 0.3f, 0f, new Color(1.7f, 1.1f, 0.6f), 1f);
            vein = Mat("M_Z2_Vein", glowSrc, new Color(0.34f, 0.18f, 0.58f), 0.5f, 0f, new Color(0.7f, 0.2f, 1.3f), 1f);
            yellow = Mat("M_Z2_Yellow", plain, new Color(0.72f, 0.52f, 0.1f), 0.35f, 0.2f, null, 1f);

            crystal = Mat("M_Z3_Crystal", glowSrc, new Color(0.26f, 0.1f, 0.48f), 0.55f, 0f, new Color(0.75f, 0.2f, 1.5f), 1f);
            crystalBright = Mat("M_Z3_Crystal_Bright", glowSrc, new Color(0.34f, 0.14f, 0.62f), 0.6f, 0f, new Color(1.35f, 0.42f, 2.4f), 1f);
            crystalDim = Mat("M_Z3_Crystal_Dim", glowSrc, new Color(0.2f, 0.08f, 0.36f), 0.45f, 0f, new Color(0.32f, 0.07f, 0.65f), 1f);
            gold = Mat("M_Z3_Gold", rust, new Color(0.66f, 0.5f, 0.24f), 0.7f, 0.9f, null, 1f);
            bannerRed = Mat("M_Z3_Banner_Red", plain, new Color(0.36f, 0.05f, 0.07f), 0.05f, 0f, null, 1f);
            bannerViolet = Mat("M_Z3_Banner_Violet", plain, new Color(0.22f, 0.07f, 0.36f), 0.05f, 0f, null, 1f);
            rune = Mat("M_Z3_Rune", glowSrc, new Color(0.8f, 0.7f, 1f), 0.3f, 0f, new Color(1.15f, 0.45f, 1.9f), 1f);
            altarRed = Mat("M_Z3_Altar_Red", glowSrc, new Color(0.5f, 0.07f, 0.05f), 0.4f, 0f, new Color(1.5f, 0.1f, 0.07f), 1f);
            altarCyan = Mat("M_Z3_Altar_Cyan", glowSrc, new Color(0.08f, 0.46f, 0.5f), 0.4f, 0f, new Color(0.08f, 1.05f, 1.45f), 1f);
            greenGlow = Mat("M_Z3_Green", glowSrc, new Color(0.1f, 0.46f, 0.26f), 0.4f, 0f, new Color(0.14f, 1.15f, 0.42f), 1f);
            brazier = Mat("M_Z3_Brazier", glowSrc, new Color(0.6f, 0.3f, 0.09f), 0.3f, 0f, new Color(1.6f, 0.65f, 0.15f), 1f);
        }

        private static Material Load(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) Debug.LogError("[ZoneArtPass] нет материала " + path);
            return m;
        }

        private static Material Mat(string name, Material src, Color color, float smoothness,
            float metallic, Color? emission, float tiling)
        {
            string path = ArtDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(src) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = src.shader;
                mat.CopyPropertiesFromMaterial(src);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            var scale = new Vector2(tiling, tiling);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", scale);
            if (mat.HasProperty("_BumpMap")) mat.SetTextureScale("_BumpMap", scale);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------------------------------------------------------- Контора

        private static void ApplyOfficeMaterials()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.name;
                if (n.Contains("Listener")) continue;
                if (n == "Cube_Reference") { r.gameObject.SetActive(false); continue; }

                Material m = null;
                float tile = 2f;

                if (n.Contains("CrystalVein")) { m = vein; tile = 1f; }
                else if (n.Contains("Note_") || n.Contains("Journal")) { m = paper; tile = 1f; }
                else if (n.Contains("Fuse")) { m = brass; tile = 1f; }
                else if (n.Contains("Phone")) { m = metalDark; tile = 1f; }
                else if (n.Contains("DeskLamp_Shade")) { m = metalDark; tile = 0.5f; }
                else if (n.Contains("DeskLamp")) { m = brass; tile = 0.5f; }
                else if (n.Contains("Chair")) { m = woodDark; tile = 1f; }
                else if (n.Contains("Office_Floor") || n.Contains("Office_Ceiling")) { m = plaster; tile = 5f; }
                else if (n.Contains("Gallery_Floor") || n.Contains("Gallery_Ceiling")) { m = stone; tile = 6f; }
                else if (n.Contains("Gallery_RockMass")) { m = stone; tile = 7f; }
                else if (n.Contains("Wall") || n.Contains("Pillar") || n.Contains("Partition") || n.Contains("Lintel"))
                { m = n.Contains("Gallery") ? stone : plaster; tile = n.Contains("Gallery") ? 5f : 1f; }
                else if (n.Contains("RockMass")) { m = stone; tile = 6f; }
                else if (n.Contains("Timber") || n.Contains("Alcove") || n.Contains("Sleepers") ||
                         n.Contains("Rail_Tie") || n.Contains("Desk_") || n.Contains("Workbench") ||
                         n.Contains("Rack_") || n.Contains("Storage_Rack") || n.Contains("Supply_Crate") ||
                         n.Contains("Drawer")) { m = n.Contains("Desk_") ? wood : woodDark; tile = 1.5f; }
                else if (n.Contains("Rail_") || n.Contains("Minecart") || n.Contains("PowerBoard") ||
                         n.Contains("Socket_Frame") || n.Contains("BlastDoor") || n.Contains("Door_") ||
                         n.Contains("Hinge")) { m = metal; tile = 1.5f; }

                if (m != null)
                {
                    r.sharedMaterial = m;
                    Tile(r, tile);
                }
            }

            // Пол и стены каменные, но пол темнее — чтобы свет читался.
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.name == "Office_Floor" || r.name == "Gallery_Floor")
                {
                    r.sharedMaterial = Mat("M_Z2_Floor", concrete, new Color(0.24f, 0.22f, 0.21f), 0.42f, 0.05f, null, 5f);
                    Tile(r, 5f);
                }
            }
        }

        private static void Tile(Renderer r, float meters)
        {
            Vector3 s = r.transform.lossyScale;
            float ax = Mathf.Abs(s.x), ay = Mathf.Abs(s.y), az = Mathf.Abs(s.z);
            float su, sv;

            string n = r.name;
            bool flat = n.Contains("Floor") || n.Contains("Ceiling") || n.Contains("Walkway") ||
                        n.Contains("Platform") || n.Contains("Puddle") || n.Contains("WetPatch");
            bool wall = n.Contains("Wall") || n.Contains("Lintel") || n.Contains("Partition");

            if (flat)
            {
                su = ax / meters;
                sv = az / meters;
            }
            else if (wall)
            {
                su = Mathf.Max(ax, az) / meters;
                sv = ay / meters;
            }
            else
            {
                su = Mathf.Max(ax, Mathf.Max(ay, az)) / meters;
                sv = su;
            }

            su = Mathf.Max(1f, su);
            sv = Mathf.Max(1f, sv);
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetVector("_BaseMap_ST", new Vector4(su, sv, 0f, 0f));
            mpb.SetVector("_BumpMap_ST", new Vector4(su, sv, 0f, 0f));
            r.SetPropertyBlock(mpb);
        }

        private static void BuildOfficeLights()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.105f, 0.093f, 0.082f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.fogColor = new Color(0.07f, 0.062f, 0.058f);

            var root = FindOrCreate("ART_Lights_Office");
            foreach (Transform t in root.transform) Object.DestroyImmediate(t.gameObject);

            var warm = new Color(1f, 0.76f, 0.48f);
            var fill = new Color(1f, 0.62f, 0.36f);
            Point(root.transform, "CeilingLamp_Entry", new Vector3(0f, 2.75f, 3.5f), warm, 3.2f, 10f, true);
            Point(root.transform, "CeilingLamp_Desk", new Vector3(-3.2f, 2.7f, 6.6f), warm, 4.5f, 9f, true);
            Point(root.transform, "CeilingLamp_Workbench", new Vector3(8.8f, 2.7f, 8f), warm, 4.2f, 9f, true);
            Point(root.transform, "CeilingLamp_Storage", new Vector3(-8.5f, 2.7f, 14.5f), warm, 3.4f, 9f, false);
            Point(root.transform, "OfficeFill_SW", new Vector3(-9.5f, 2.6f, 2.5f), fill, 2.2f, 12f, false);
            Point(root.transform, "OfficeFill_SE", new Vector3(9.5f, 2.6f, 2.5f), fill, 2.2f, 12f, false);
            Point(root.transform, "OfficeFill_NE", new Vector3(9.5f, 2.6f, 17f), fill, 2.0f, 12f, false);
            Point(root.transform, "OfficeFill_NW", new Vector3(-9.5f, 2.6f, 17f), fill, 2.0f, 12f, false);
            Point(root.transform, "Gallery_Lamp_25", new Vector3(0f, 2.4f, 25f), warm, 3.4f, 9f, false);
            Point(root.transform, "Gallery_Lamp_33", new Vector3(0f, 2.4f, 33f), warm, 3.4f, 9f, false);
            Point(root.transform, "Gallery_Lamp_41", new Vector3(0f, 2.4f, 41f), warm, 3.2f, 9f, true);
            Point(root.transform, "Gallery_Lamp_49", new Vector3(0f, 2.4f, 49f), warm, 3.0f, 9f, true);
            Point(root.transform, "Gallery_Vein_Glow", new Vector3(2.1f, 1.4f, 51.5f), new Color(0.62f, 0.36f, 1f), 1.8f, 7f, false);

            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name == "PointLight_Desk") { l.intensity = 3.4f; l.range = 7f; l.color = warm; l.shadows = LightShadows.Soft; }
                if (l.name == "PointLight_Workbench") { l.intensity = 3.0f; l.range = 8f; l.color = warm; l.shadows = LightShadows.Soft; }
                if (l.name == "PointLight_BlastDoor_Powered") { l.intensity = 2.2f; l.range = 7f; l.color = warm; }
                if (l.name == "PointLight_Gallery_Alcove") { l.intensity = 2.6f; l.range = 8f; l.color = warm; }
                if (l.name == "PointLight_Gallery_Exit") { l.intensity = 3.4f; l.range = 10f; l.color = warm; l.shadows = LightShadows.Soft; }
            }
        }

        // ---------------------------------------------------------------- Хор

        private static void ApplyChoirMaterials()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.name;
                if (n.Contains("Listener") || n.Contains("Plaque") || n.Contains("Note_")) continue;
                if (n.Contains("Capsule_Glass")) continue;

                Material m = null;
                float tile = 2.5f;

                bool altarLeft = r.transform.parent != null && r.transform.parent.name.Contains("Left");
                bool altarRight = r.transform.parent != null && r.transform.parent.name.Contains("Right");

                if (n.Contains("GlowRing") || n.Contains("FrontRing") || n.Contains("FrontSeal") || n.Contains("CrownCrystal"))
                {
                    m = altarLeft ? altarRed : altarRight ? altarCyan : greenGlow;
                    tile = 1f;
                }
                else if (n.Contains("GrandSpire") || n.Contains("Core_Shard")) { m = crystalBright; tile = 1f; }
                else if (n.Contains("VaultCrystal")) { m = crystalBright; tile = 1f; }
                else if (n.Contains("WallCrystal")) { m = crystal; tile = 1f; }
                else if (n.Contains("Vein_") || n.Contains("Notch_") || n.Contains("Crystal_Remnant")) { m = crystalDim; tile = 1f; }
                else if (n.Contains("Choir_Floor") || n.Contains("Chamber_Floor")) { m = null; tile = 3f; }
                else if (n.Contains("Choir_Wall") || n.Contains("Choir_Ceiling") || n.Contains("Cathedral_Pillar") ||
                         n.Contains("Vault_Rib") || n.Contains("Nave_StoneWalkway") || n.Contains("GrandCore_Step") ||
                         n.Contains("Altar_Monolith") || n.Contains("Altar_BaseStep")) { m = stone; tile = 3f; }
                else if (n.Contains("Door_FromGallery") || n.Contains("Entry_") || n.Contains("EntryFrame") ||
                         n.Contains("GrandCore_Plinth") || n.Contains("Cabinet") || n.Contains("Base_Plinth") ||
                         n.Contains("Top_Cap") || n.Contains("Chamber_Platform") || n.Contains("Pillar_B") ||
                         n.Contains("Pillar_F") || n.Contains("Pillar_FL") || n.Contains("Pillar_FR") ||
                         n.Contains("Pillar_BL") || n.Contains("Pillar_BR") || n.Contains("Pillar_Back") ||
                         n.Contains("Pillar_Broken") || n.Contains("Altar_TopSlab") || n.Contains("Altar_SideButtress"))
                { m = metal; tile = 2f; }
                else if (n.Contains("Altar_")) { m = stone; tile = 2f; }

                if (m != null)
                {
                    r.sharedMaterial = m;
                    Tile(r, tile);
                }
            }

            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.name == "Choir_Floor")
                {
                    r.sharedMaterial = Mat("M_Z3_Floor", stone, new Color(0.11f, 0.09f, 0.15f), 0.68f, 0.1f, null, 3f);
                    Tile(r, 3f);
                }
                if (r.name == "Chamber_Floor")
                {
                    r.sharedMaterial = Mat("M_Z3_LabFloor", metal, new Color(0.14f, 0.16f, 0.17f), 0.45f, 0.7f, null, 2f);
                    Tile(r, 2f);
                }
            }
        }

        private static void BuildChoirLights()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.075f, 0.052f, 0.105f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0135f;
            RenderSettings.fogColor = new Color(0.06f, 0.03f, 0.1f);

            var root = FindOrCreate("ART_Lights_Choir");
            foreach (Transform t in root.transform) Object.DestroyImmediate(t.gameObject);

            var violet = new Color(0.62f, 0.34f, 1f);
            Point(root.transform, "Core_Glow_Low", new Vector3(0f, 3.2f, 11.2f), violet, 12f, 20f, true);
            Point(root.transform, "Core_Glow_High", new Vector3(0f, 9.5f, 11.2f), new Color(0.75f, 0.5f, 1f), 8f, 18f, false);
            Point(root.transform, "Core_Halo_Left", new Vector3(-3.4f, 5.5f, 10.5f), violet, 4.5f, 12f, false);
            Point(root.transform, "Core_Halo_Right", new Vector3(3.4f, 5.5f, 10.5f), violet, 4.5f, 12f, false);
            foreach (float z in new[] { -9f, -1f, 7f })
            {
                Point(root.transform, "Nave_Crystal_W_" + z, new Vector3(-10.5f, 4.5f, z), new Color(0.55f, 0.3f, 1f), 5.5f, 14f, false);
                Point(root.transform, "Nave_Crystal_E_" + z, new Vector3(10.5f, 4.5f, z), new Color(0.55f, 0.3f, 1f), 5.5f, 14f, false);
            }
            Point(root.transform, "Nave_Fill_Top", new Vector3(0f, 12f, -2f), new Color(0.5f, 0.32f, 0.9f), 3.5f, 22f, false);
            Point(root.transform, "Incubator_Green", new Vector3(0f, 2.2f, 0.5f), new Color(0.28f, 1f, 0.65f), 2.6f, 8f, false);
            Point(root.transform, "Altar_Left_Red", new Vector3(-9.2f, 2.4f, 0.9f), new Color(1f, 0.18f, 0.12f), 4.2f, 8f, true);
            Point(root.transform, "Altar_Right_Cyan", new Vector3(9.2f, 2.4f, 0.9f), new Color(0.2f, 1f, 1.1f), 4.0f, 8f, true);
            Point(root.transform, "Entry_Spawn_Fill", new Vector3(0f, 2.0f, -11.5f), new Color(1f, 0.85f, 0.65f), 3.6f, 9f, false);
            Point(root.transform, "Entry_Brazier_R", new Vector3(3.6f, 1.6f, -12.6f), new Color(1f, 0.55f, 0.2f), 2.8f, 7f, false);

            // Прожекторы сверху на ядро — «столбы света» из референса.
            Spot(root.transform, "Core_Shaft", new Vector3(0f, 17.5f, 11.2f), new Color(0.85f, 0.7f, 1f), 14f, 34f, 42f, true);

            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name == "PointLight_GrandCore_Glow") { l.intensity = 8f; l.range = 20f; l.color = violet; l.shadows = LightShadows.Soft; }
                if (l.name == "PointLight_Altar_Left") { l.intensity = 3.4f; l.range = 10f; l.color = new Color(1f, 0.2f, 0.16f); }
                if (l.name == "PointLight_Altar_Right") { l.intensity = 3.4f; l.range = 10f; l.color = new Color(0.2f, 1f, 1.05f); }
                if (l.name == "PointLight_Incubator") { l.intensity = 2.2f; l.color = new Color(0.3f, 1f, 0.7f); }
                if (l.name == "Choir_EntryLight") { l.intensity = 3.6f; l.range = 12f; }
                if (l.name == "PointLight_Entry_Warm") { l.intensity = 2.6f; l.range = 10f; }
                if (l.name == "DirectionalLight_Choir") { l.intensity = 0.3f; l.color = new Color(0.45f, 0.38f, 0.8f); }
            }
        }

        // ---------------------------------------------------------------- свет и пост

        private static Light Point(Transform parent, string name, Vector3 pos, Color color,
            float intensity, float range, bool shadows)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.75f;
            return l;
        }

        private static Light Spot(Transform parent, string name, Vector3 pos, Color color,
            float intensity, float range, float angle, bool shadows)
        {
            var l = Point(parent, name, pos, color, intensity, range, shadows);
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.55f;
            l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return l;
        }

        private static void BuildOfficePost()
        {
            var profile = Profile("PP_Office");
            Tune(profile, 0.35f, 10f, -4f, new Color(1f, 0.94f, 0.86f), 0.28f, 0.34f, 0.14f);
            AssignVolume(profile);
        }

        private static void BuildChoirPost()
        {
            var profile = Profile("PP_Choir");
            Tune(profile, 0.42f, 14f, 8f, new Color(0.96f, 0.9f, 1f), 0.55f, 0.44f, 0.18f);
            AssignVolume(profile);
        }

        private static VolumeProfile Profile(string name)
        {
            string path = ArtDir + "/" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            return p;
        }

        private static void Tune(VolumeProfile profile, float exposure, float contrast, float saturation,
            Color filter, float bloom, float vignette, float grain)
        {
            var tone = GetOrAdd<Tonemapping>(profile);
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            var ca = GetOrAdd<ColorAdjustments>(profile);
            ca.active = true;
            ca.postExposure.Override(exposure);
            ca.contrast.Override(contrast);
            ca.saturation.Override(saturation);
            ca.colorFilter.Override(filter);

            var bl = GetOrAdd<Bloom>(profile);
            bl.active = true;
            bl.threshold.Override(0.85f);
            bl.intensity.Override(bloom);
            bl.scatter.Override(0.72f);

            var vig = GetOrAdd<Vignette>(profile);
            vig.active = true;
            vig.intensity.Override(vignette);
            vig.smoothness.Override(0.4f);

            var fg = GetOrAdd<FilmGrain>(profile);
            fg.active = true;
            fg.type.Override(FilmGrainLookup.Medium1);
            fg.intensity.Override(grain);

            EditorUtility.SetDirty(profile);
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var c)) c = profile.Add<T>(true);
            return c;
        }

        private static void AssignVolume(VolumeProfile profile)
        {
            var volume = Object.FindFirstObjectByType<Volume>();
            if (volume == null)
            {
                var go = new GameObject("Global Volume", typeof(Volume));
                volume = go.GetComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }

        // ---------------------------------------------------------------- переход и музыка

        private static void EnsureFadeAndMusic(Scene scene)
        {
            var fade = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Fade");
            CanvasGroup group;
            Image image;

            if (fade == null)
            {
                var canvasGo = new GameObject("Fade", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
                canvasGo.transform.SetParent(null);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;

                var imgGo = new GameObject("FadeImage", typeof(Image));
                imgGo.transform.SetParent(canvasGo.transform, false);
                image = imgGo.GetComponent<Image>();
                image.color = Color.black;
                var rect = imgGo.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                group = canvasGo.GetComponent<CanvasGroup>();
                group.alpha = 1f;
                group.blocksRaycasts = false;
                group.interactable = false;
                fade = canvasGo;
            }
            else
            {
                group = fade.GetComponent<CanvasGroup>();
                if (group == null) group = fade.AddComponent<CanvasGroup>();
                image = fade.GetComponentInChildren<Image>(true);
            }

            if (fade.GetComponent<FadeInOnStart>() == null)
            {
                var start = fade.AddComponent<FadeInOnStart>();
                var so = new SerializedObject(start);
                so.FindProperty("group").objectReferenceValue = group;
                so.FindProperty("duration").floatValue = 1.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (fade.GetComponent<FadeUI>() == null)
            {
                var fader = fade.AddComponent<FadeUI>();
                var so = new SerializedObject(fader);
                so.FindProperty("group").objectReferenceValue = group;
                so.FindProperty("defaultSeconds").floatValue = 0.8f;
                so.FindProperty("startOpaque").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (image != null) image.raycastTarget = false;

            foreach (var music in Object.FindObjectsByType<MusicDirector>(FindObjectsSortMode.None))
            {
                var so = new SerializedObject(music);
                var primary = so.FindProperty("primary").objectReferenceValue as AudioSource;
                if (primary != null) primary.volume = 0.95f;
                so.FindProperty("defaultFade").floatValue = 2.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject FindOrCreate(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null) return existing;
            var go = new GameObject(name);
            return go;
        }

        // ---------------------------------------------------------------- декор

        private static Transform Root(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
            go = new GameObject(name);
            return go.transform;
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null)
        {
            return Primitive(parent, name, PrimitiveType.Cube, pos, scale, mat, euler);
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null)
        {
            return Primitive(parent, name, PrimitiveType.Cylinder, pos, scale, mat, euler);
        }

        private static GameObject Ball(Transform parent, string name, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null)
        {
            return Primitive(parent, name, PrimitiveType.Sphere, pos, scale, mat, euler);
        }

        private static GameObject Primitive(Transform parent, string name, PrimitiveType type,
            Vector3 pos, Vector3 scale, Material mat, Vector3? euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void BuildOfficeProps()
        {
            var root = Root("ART_Office");

            // Потолочные балки и длинные прогоны.
            for (int i = 0; i < 5; i++)
                Box(root, "Beam_Ceiling_" + i, new Vector3(0f, 2.88f, 3f + i * 4f),
                    new Vector3(25f, 0.14f, 0.2f), woodDark);
            for (int i = 0; i < 3; i++)
                Box(root, "Beam_Long_" + i, new Vector3(-8f + i * 8f, 2.9f, 10f),
                    new Vector3(0.18f, 0.12f, 20f), woodDark);

            // Панели и плинтусы.
            Box(root, "Wainscot_W", new Vector3(-12.38f, 0.62f, 10f), new Vector3(0.08f, 1.2f, 19.4f), woodDark);
            Box(root, "Wainscot_E", new Vector3(12.38f, 0.62f, 10f), new Vector3(0.08f, 1.2f, 19.4f), woodDark);
            Box(root, "Wainscot_S", new Vector3(0f, 0.62f, 0.12f), new Vector3(25f, 1.2f, 0.08f), woodDark);
            Box(root, "Skirting_W", new Vector3(-12.36f, 0.09f, 10f), new Vector3(0.06f, 0.18f, 19.4f), wood);
            Box(root, "Skirting_E", new Vector3(12.36f, 0.09f, 10f), new Vector3(0.06f, 0.18f, 19.4f), wood);

            // Карта на западной стене и полка с книгами.
            Box(root, "Map_Frame", new Vector3(-12.3f, 1.85f, 6.5f), new Vector3(0.05f, 1.25f, 1.85f), woodDark);
            Box(root, "Map_Paper", new Vector3(-12.26f, 1.85f, 6.5f), new Vector3(0.01f, 1.12f, 1.7f), paper);
            Box(root, "Map_Road_1", new Vector3(-12.24f, 1.86f, 6.2f), new Vector3(0.005f, 0.03f, 1.2f), woodDark, new Vector3(0f, 12f, 0f));
            Box(root, "Map_Road_2", new Vector3(-12.24f, 1.99f, 6.6f), new Vector3(0.005f, 0.025f, 0.9f), woodDark, new Vector3(0f, -24f, 0f));
            Box(root, "Map_Mark", new Vector3(-12.23f, 1.75f, 6.9f), new Vector3(0.006f, 0.12f, 0.12f), altRedForOffice());

            Box(root, "Shelf_Desk", new Vector3(-12.2f, 2.18f, 6.5f), new Vector3(0.3f, 0.06f, 1.9f), wood);
            for (int i = 0; i < 9; i++)
            {
                float z = 5.75f + i * 0.18f;
                float h = 0.26f + (i % 3) * 0.04f;
                Box(root, "Book_" + i, new Vector3(-12.19f, 2.21f + h * 0.5f, z),
                    new Vector3(0.2f, h, 0.07f), i % 3 == 0 ? cloth : woodDark);
            }

            // Картотека.
            Box(root, "FileCabinet", new Vector3(-7.2f, 0.6f, 5.2f), new Vector3(0.6f, 1.2f, 0.55f), metalDark);
            for (int i = 0; i < 3; i++)
            {
                Box(root, "FileDrawer_" + i, new Vector3(-7.2f, 0.22f + i * 0.36f, 5.49f),
                    new Vector3(0.52f, 0.3f, 0.02f), metal);
                Box(root, "FileHandle_" + i, new Vector3(-7.2f, 0.22f + i * 0.36f, 5.51f),
                    new Vector3(0.14f, 0.03f, 0.02f), brass);
            }

            // Бумаги и мелочь на столе.
            var paperRot = new[] { 8f, -14f, 24f, -6f, 17f, -22f };
            for (int i = 0; i < 6; i++)
                Box(root, "Desk_Paper_" + i,
                    new Vector3(-4.15f + (i % 3) * 0.42f, 0.845f, 6.28f + (i / 3) * 0.42f),
                    new Vector3(0.3f, 0.006f, 0.38f), paper, new Vector3(0f, paperRot[i], 0f));
            Box(root, "Desk_Folder", new Vector3(-2.95f, 0.85f, 6.15f), new Vector3(0.36f, 0.02f, 0.28f), cloth, new Vector3(0f, 18f, 0f));
            Cyl(root, "Desk_Mug", new Vector3(-2.72f, 0.9f, 6.9f), new Vector3(0.09f, 0.09f, 0.09f), plaster);
            Cyl(root, "Desk_Ashtray", new Vector3(-2.9f, 0.845f, 6.35f), new Vector3(0.12f, 0.015f, 0.12f), metal);
            Box(root, "Desk_Photo", new Vector3(-4.4f, 0.95f, 6.15f), new Vector3(0.28f, 0.2f, 0.03f), brass, new Vector3(0f, 24f, 0f));
            Box(root, "Desk_PhotoImage", new Vector3(-4.39f, 0.95f, 6.14f), new Vector3(0.22f, 0.15f, 0.01f), paper, new Vector3(0f, 24f, 0f));
            Cyl(root, "Desk_Pen", new Vector3(-3.55f, 0.86f, 6.55f), new Vector3(0.012f, 0.09f, 0.012f), brass, new Vector3(0f, 0f, 90f));
            Cyl(root, "Desk_Thermos", new Vector3(-4.25f, 0.97f, 6.85f), new Vector3(0.09f, 0.16f, 0.09f), metal);
            Box(root, "Desk_Radio", new Vector3(-2.55f, 0.92f, 6.5f), new Vector3(0.26f, 0.13f, 0.13f), metalDark, new Vector3(0f, -12f, 0f));
            Cyl(root, "Desk_RadioDial", new Vector3(-2.55f, 0.92f, 6.57f), new Vector3(0.03f, 0.05f, 0.03f), brass, new Vector3(90f, 0f, 0f));

            // Стул: подушка и спинка.
            Box(root, "Chair_Cushion", new Vector3(-3.5f, 0.44f, 5.72f), new Vector3(0.5f, 0.08f, 0.5f), cloth);
            Box(root, "Chair_BackCushion", new Vector3(-3.5f, 0.76f, 5.52f), new Vector3(0.46f, 0.34f, 0.07f), cloth);

            // Верстак: инструмент, тиски, канистры, каски.
            Box(root, "Toolbox", new Vector3(9.55f, 0.95f, 6.95f), new Vector3(0.5f, 0.22f, 0.3f), metal);
            Box(root, "Toolbox_Handle", new Vector3(9.55f, 1.08f, 6.95f), new Vector3(0.3f, 0.04f, 0.04f), metalDark);
            Box(root, "Vice_Base", new Vector3(9.1f, 0.88f, 8.75f), new Vector3(0.26f, 0.12f, 0.2f), metalDark);
            Box(root, "Vice_Jaw", new Vector3(9.1f, 1.02f, 8.75f), new Vector3(0.18f, 0.18f, 0.12f), metal);
            Cyl(root, "Vice_Screw", new Vector3(9.1f, 0.98f, 8.95f), new Vector3(0.035f, 0.16f, 0.035f), brass, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                Cyl(root, "Canister_" + i, new Vector3(9.85f, 0.98f, 9.0f + i * 0.18f),
                    new Vector3(0.1f, 0.24f, 0.1f), i == 1 ? brass : metal);
            Cyl(root, "OilCan", new Vector3(8.85f, 0.93f, 7.75f), new Vector3(0.1f, 0.16f, 0.1f), metal, new Vector3(0f, 0f, 12f));
            Ball(root, "Helmet_1", new Vector3(8.65f, 0.92f, 6.55f), new Vector3(0.2f, 0.13f, 0.2f), yellow);
            Ball(root, "Helmet_2", new Vector3(9.0f, 0.92f, 6.85f), new Vector3(0.2f, 0.13f, 0.2f), yellow);
            Box(root, "ToolBoard", new Vector3(12.36f, 1.6f, 7.9f), new Vector3(0.05f, 1.3f, 2.4f), woodDark);
            Box(root, "Hammer_Handle", new Vector3(12.3f, 1.75f, 7.35f), new Vector3(0.04f, 0.5f, 0.05f), wood, new Vector3(0f, 0f, 18f));
            Box(root, "Hammer_Head", new Vector3(12.3f, 1.98f, 7.35f), new Vector3(0.12f, 0.09f, 0.07f), metalDark, new Vector3(0f, 0f, 18f));
            Box(root, "Wrench", new Vector3(12.3f, 1.6f, 8.15f), new Vector3(0.04f, 0.55f, 0.06f), metal, new Vector3(0f, 0f, -12f));
            Box(root, "Saw", new Vector3(12.3f, 1.45f, 8.65f), new Vector3(0.03f, 0.42f, 0.18f), metal, new Vector3(0f, 0f, 9f));

            // Стеллаж и склад.
            var rng = new System.Random(7);
            for (int i = 0; i < 7; i++)
            {
                float x = -9.9f + (float)rng.NextDouble() * 1.0f;
                float z = 12.3f + (float)rng.NextDouble() * 1.8f;
                float y = 0.34f + (i % 3) * 0.67f;
                float s = 0.36f + (float)rng.NextDouble() * 0.2f;
                Box(root, "RackCrate_" + i, new Vector3(x, y + s * 0.5f, z),
                    new Vector3(s, s, s), i % 2 == 0 ? wood : woodDark, new Vector3(0f, i * 17f, 0f));
            }
            Ball(root, "Sack_1", new Vector3(-11.1f, 0.3f, 11.8f), new Vector3(0.5f, 0.42f, 0.4f), cloth);
            Ball(root, "Sack_2", new Vector3(-11.3f, 0.3f, 14.7f), new Vector3(0.45f, 0.38f, 0.36f), cloth);
            Cyl(root, "Barrel_A", new Vector3(-8.4f, 0.45f, 15.6f), new Vector3(0.42f, 0.45f, 0.42f), wood);
            Cyl(root, "Barrel_B", new Vector3(-11.0f, 0.45f, 16.2f), new Vector3(0.42f, 0.45f, 0.42f), wood);
            Box(root, "Crate_Extra", new Vector3(4.6f, 0.35f, 18.1f), new Vector3(0.7f, 0.7f, 0.7f), wood, new Vector3(0f, 22f, 0f));

            // Шкафчики и снаряжение у выхода.
            for (int i = 0; i < 2; i++)
            {
                Box(root, "Locker_" + i, new Vector3(10.4f + i * 0.65f, 1.0f, 16.8f), new Vector3(0.6f, 2.0f, 0.55f), metalDark);
                Box(root, "LockerDoor_" + i, new Vector3(10.4f + i * 0.65f, 1.0f, 16.51f), new Vector3(0.5f, 1.85f, 0.02f), metal);
                Box(root, "LockerHandle_" + i, new Vector3(10.4f + i * 0.65f, 1.0f, 16.49f), new Vector3(0.04f, 0.16f, 0.02f), brass);
            }

            // Вешалка и сапоги у двери.
            Cyl(root, "CoatPole", new Vector3(-4.9f, 0.85f, 1.4f), new Vector3(0.04f, 0.85f, 0.04f), metalDark);
            Box(root, "CoatJacket", new Vector3(-4.9f, 1.35f, 1.4f), new Vector3(0.45f, 0.7f, 0.28f), cloth);
            Box(root, "Boot_L", new Vector3(-4.5f, 0.12f, 1.95f), new Vector3(0.16f, 0.24f, 0.34f), woodDark);
            Box(root, "Boot_R", new Vector3(-4.15f, 0.12f, 1.95f), new Vector3(0.16f, 0.24f, 0.34f), woodDark);

            // Часы и объявления.
            Cyl(root, "WallClock", new Vector3(-12.34f, 2.35f, 3.9f), new Vector3(0.28f, 0.04f, 0.28f), metalDark, new Vector3(0f, 0f, 90f));
            Cyl(root, "WallClockFace", new Vector3(-12.31f, 2.35f, 3.9f), new Vector3(0.23f, 0.01f, 0.23f), paper, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++)
            {
                float z = 4.5f + i * 2.6f;
                Box(root, "Notice_" + i, new Vector3(-12.33f, 1.8f + (i % 2) * 0.25f, z),
                    new Vector3(0.012f, 0.3f, 0.22f), paper, new Vector3(0f, 90f, 0f));
            }
            Box(root, "Notice_South", new Vector3(-8.4f, 1.7f, 0.14f), new Vector3(0.42f, 0.3f, 0.012f), paper);

            // Трубы, кабели и висячие лампы.
            Cyl(root, "Pipe_W", new Vector3(-12.2f, 2.72f, 10f), new Vector3(0.09f, 19f, 0.09f), metal, new Vector3(90f, 0f, 0f));
            Cyl(root, "Pipe_N", new Vector3(0f, 2.8f, 19.85f), new Vector3(0.07f, 12f, 0.07f), metal, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++)
            {
                float z = 4f + i * 4f;
                Cyl(root, "LampCable_" + i, new Vector3(-6.5f + (i % 2) * 13f, 2.68f, z), new Vector3(0.012f, 0.28f, 0.012f), metalDark);
                Cyl(root, "LampShade_" + i, new Vector3(-6.5f + (i % 2) * 13f, 2.42f, z), new Vector3(0.3f, 0.1f, 0.3f), metalDark);
                Ball(root, "LampBulb_" + i, new Vector3(-6.5f + (i % 2) * 13f, 2.35f, z), new Vector3(0.12f, 0.1f, 0.12f), lamp);
            }

            // Галерея: укосины, фонари, лужи, обломки, бочки, вагонетка.
            float[] frames = { 23f, 32.5f, 42f, 52f };
            foreach (float z in frames)
            {
                Box(root, "Brace_L_" + z, new Vector3(-2.1f, 1.55f, z), new Vector3(0.12f, 2.6f, 0.12f), woodDark, new Vector3(0f, 0f, 32f));
                Box(root, "Brace_R_" + z, new Vector3(2.1f, 1.55f, z), new Vector3(0.12f, 2.6f, 0.12f), woodDark, new Vector3(0f, 0f, -32f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(root, "LanternFrame_" + z + "_" + side, new Vector3(side * 2.0f, 2.15f, z), new Vector3(0.18f, 0.3f, 0.18f), metalDark);
                    Box(root, "LanternGlow_" + z + "_" + side, new Vector3(side * 2.0f, 2.15f, z), new Vector3(0.11f, 0.2f, 0.11f), lamp);
                }
            }

            var puddles = new[] { new Vector3(0f, 0.012f, 27f), new Vector3(-1.6f, 0.012f, 34.5f), new Vector3(1.4f, 0.012f, 43f), new Vector3(0f, 0.012f, 50.5f) };
            for (int i = 0; i < puddles.Length; i++)
                Box(root, "Puddle_" + i, puddles[i], new Vector3(2.4f + i * 0.4f, 0.01f, 3.2f + i * 0.5f), puddle, new Vector3(0f, i * 24f, 0f));

            var rockRng = new System.Random(11);
            for (int i = 0; i < 22; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (4.0f + (float)rockRng.NextDouble() * 1.5f);
                float z = 21f + (float)rockRng.NextDouble() * 33f;
                float s = 0.2f + (float)rockRng.NextDouble() * 0.45f;
                Box(root, "Rubble_" + i, new Vector3(x, s * 0.4f, z),
                    new Vector3(s, s * 0.7f, s), stone,
                    new Vector3((float)rockRng.NextDouble() * 40f, (float)rockRng.NextDouble() * 360f, (float)rockRng.NextDouble() * 40f));
            }

            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -4.6f : 4.6f;
                float z = 25f + i * 7f;
                Cyl(root, "GalleryBarrel_" + i, new Vector3(x, 0.45f, z), new Vector3(0.4f, 0.45f, 0.4f), wood);
                Cyl(root, "GalleryBarrelBand_" + i, new Vector3(x, 0.45f, z), new Vector3(0.42f, 0.06f, 0.42f), metal);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = i % 2 == 0 ? -4.8f : 4.7f;
                float z = 24f + i * 6f;
                float s = 0.5f + (i % 2) * 0.15f;
                Box(root, "GalleryCrate_" + i, new Vector3(x, s * 0.5f, z), new Vector3(s, s, s), wood, new Vector3(0f, i * 31f, 0f));
            }

            // Вагонетка: колёса, ручка, руда.
            float[] wheelX = { 2.55f, 4.25f };
            float[] wheelZ = { 27.35f, 28.65f };
            foreach (float x in wheelX)
                foreach (float z in wheelZ)
                    Cyl(root, "CartWheel", new Vector3(x, 0.34f, z), new Vector3(0.34f, 0.07f, 0.34f), metalDark, new Vector3(0f, 0f, 90f));
            Box(root, "CartHandle", new Vector3(3.4f, 0.9f, 29.05f), new Vector3(1.0f, 0.07f, 0.07f), metal);
            Box(root, "CartHandle_L", new Vector3(2.95f, 0.75f, 29.05f), new Vector3(0.07f, 0.4f, 0.07f), metal);
            Box(root, "CartHandle_R", new Vector3(3.85f, 0.75f, 29.05f), new Vector3(0.07f, 0.4f, 0.07f), metal);
            var oreRng = new System.Random(3);
            for (int i = 0; i < 8; i++)
                Box(root, "CartOre_" + i, new Vector3(3.0f + (float)oreRng.NextDouble() * 0.8f, 1.55f, 27.7f + (float)oreRng.NextDouble() * 0.6f),
                    new Vector3(0.2f, 0.16f, 0.2f), i % 3 == 0 ? vein : stone,
                    new Vector3((float)oreRng.NextDouble() * 40f, (float)oreRng.NextDouble() * 360f, (float)oreRng.NextDouble() * 40f));

            // Предупреждающий щит у гермозатвора.
            Box(root, "HazardSign", new Vector3(2.4f, 1.9f, 19.84f), new Vector3(1.1f, 0.55f, 0.05f), metalDark);
            for (int i = 0; i < 4; i++)
                Box(root, "HazardStripe_" + i, new Vector3(2.04f + i * 0.24f, 1.9f, 19.81f), new Vector3(0.1f, 0.5f, 0.02f), yellow, new Vector3(0f, 0f, 38f));

            // Штабель шпал и кристаллическая жила.
            for (int i = 0; i < 5; i++)
                Box(root, "SleeperStack_" + i, new Vector3(-4.8f, 0.12f + i * 0.22f, 46f), new Vector3(0.26f, 0.2f, 2.4f), woodDark);
            CrystalCluster(root, new Vector3(2.1f, 0.05f, 51.3f), 5, 0.5f, vein);
            CrystalCluster(root, new Vector3(-5.1f, 0.05f, 38.2f), 4, 0.42f, vein);
        }

        private static Material altRedForOffice()
        {
            return Mat("M_Z2_Mark", cloth, new Color(0.7f, 0.1f, 0.08f), 0.1f, 0f, null, 1f);
        }

        private static Material yellow;

        private static void BuildChoirProps()
        {
            var root = Root("ART_Choir");

            // Кристаллические гроздья у стен и под сводом.
            float[] zs = { -11f, -7f, -3f, 1f, 5f, 9f, 13f };
            foreach (float z in zs)
            {
                CrystalCluster(root, new Vector3(-13.2f, 0.1f, z), 6, 0.85f, crystal);
                CrystalCluster(root, new Vector3(13.2f, 0.1f, z), 6, 0.85f, crystal);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -9f + i * 6f;
                CrystalCluster(root, new Vector3(-6.5f, 0.05f, z), 4, 0.6f, crystal);
                CrystalCluster(root, new Vector3(6.5f, 0.05f, z), 4, 0.6f, crystal);
            }

            // Свисающие кристаллы под сводом.
            for (int i = 0; i < 3; i++)
            {
                var hang = CrystalCluster(root, new Vector3(0f, 17.2f, -8f + i * 8f), 7, 1.1f, crystalBright);
                hang.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }

            // Кольца вокруг ядра и парящие осколки.
            Halo(root, new Vector3(0f, 5.4f, 11.6f), 2.3f, 14, rune);
            Halo(root, new Vector3(0f, 8.6f, 11.6f), 1.7f, 12, rune);
            var shardRng = new System.Random(21);
            for (int i = 0; i < 10; i++)
            {
                float ang = i * 36f * Mathf.Deg2Rad;
                float rad = 2.1f + (float)shardRng.NextDouble() * 1.2f;
                Box(root, "CoreShard_" + i,
                    new Vector3(Mathf.Cos(ang) * rad, 2.6f + (float)shardRng.NextDouble() * 6f, 11.6f + Mathf.Sin(ang) * rad),
                    new Vector3(0.16f, 0.5f + (float)shardRng.NextDouble() * 0.6f, 0.16f),
                    crystalBright, new Vector3((float)shardRng.NextDouble() * 50f, (float)shardRng.NextDouble() * 360f, (float)shardRng.NextDouble() * 50f));
            }

            // Знамёна на колоннах.
            float[] bannerZ = { -10.5f, -3.5f, 3.5f, 10.5f };
            for (int i = 0; i < bannerZ.Length; i++)
            {
                Material clothMat = i % 2 == 0 ? bannerRed : bannerViolet;
                float side = 13.28f;
                Box(root, "Banner_" + i, new Vector3(-side, 8f, bannerZ[i]), new Vector3(0.04f, 4.6f, 1.25f), clothMat);
                Box(root, "BannerTrim_" + i, new Vector3(-side + 0.03f, 10.3f, bannerZ[i]), new Vector3(0.03f, 0.12f, 1.35f), gold);
                Box(root, "BannerTrimB_" + i, new Vector3(-side + 0.03f, 5.7f, bannerZ[i]), new Vector3(0.03f, 0.12f, 1.35f), gold);
                HaloVertical(root, new Vector3(-side + 0.07f, 8.2f, bannerZ[i]), 0.3f, 10, rune);
            }

            // Жаровни и свечи.
            foreach (var p in new[] { new Vector3(-3.6f, 0f, -12.6f), new Vector3(3.6f, 0f, -12.6f), new Vector3(-5.2f, 0f, 6f), new Vector3(5.2f, 0f, 6f) })
            {
                Brazier(root, p);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = i % 2 == 0 ? -9.2f : 9.2f;
                float z = 0.35f + (i / 2) * 0.35f;
                Cyl(root, "Candle_" + i, new Vector3(x + (i % 2 == 0 ? -1.1f : 1.1f), 0.42f, z), new Vector3(0.06f, 0.12f, 0.06f), plaster);
                Ball(root, "CandleFlame_" + i, new Vector3(x + (i % 2 == 0 ? -1.1f : 1.1f), 0.57f, z), new Vector3(0.05f, 0.09f, 0.05f), brazier);
            }

            // Лужи и блики на полу.
            var wetRng = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float x = -8f + (float)wetRng.NextDouble() * 16f;
                float z = -12f + (float)wetRng.NextDouble() * 22f;
                Box(root, "WetPatch_" + i, new Vector3(x, 0.015f, z),
                    new Vector3(1.5f + (float)wetRng.NextDouble() * 2.5f, 0.01f, 1.2f + (float)wetRng.NextDouble() * 2f),
                    puddle, new Vector3(0f, (float)wetRng.NextDouble() * 180f, 0f));
            }

            // Трубы инкубатора и зелёные жилы.
            for (int i = 0; i < 4; i++)
            {
                float x = -2.4f + i * 1.6f;
                Cyl(root, "LabPipe_" + i, new Vector3(x, 1.9f, 2.4f), new Vector3(0.07f, 2.1f, 0.07f), metal, new Vector3(0f, 0f, 12f));
            }
            Box(root, "LabGlowStrip", new Vector3(0f, 0.22f, 2.2f), new Vector3(7.5f, 0.02f, 0.12f), greenGlow);

            // Ступени ядра с подсветкой.
            for (int i = 0; i < 2; i++)
                Box(root, "StepGlow_" + i, new Vector3(0f, 0.47f + i * 0.5f, 13.9f - i * 0.9f),
                    new Vector3(9.6f - i * 1.2f, 0.03f, 0.08f), rune);

            // Цепи под сводом.
            for (int i = 0; i < 6; i++)
            {
                float x = i % 2 == 0 ? -6f : 6f;
                float z = -10f + (i / 2) * 10f;
                Cyl(root, "Chain_" + i, new Vector3(x, 16.2f, z), new Vector3(0.035f, 1.8f, 0.035f), metalDark);
            }

            // Обломки.
            var rubbleRng = new System.Random(31);
            for (int i = 0; i < 16; i++)
            {
                float x = -12f + (float)rubbleRng.NextDouble() * 24f;
                float z = -13f + (float)rubbleRng.NextDouble() * 26f;
                if (Mathf.Abs(x) < 3f) continue;
                float s = 0.15f + (float)rubbleRng.NextDouble() * 0.35f;
                Box(root, "ChoirRubble_" + i, new Vector3(x, s * 0.3f, z), new Vector3(s, s * 0.6f, s), stone,
                    new Vector3((float)rubbleRng.NextDouble() * 40f, (float)rubbleRng.NextDouble() * 360f, (float)rubbleRng.NextDouble() * 40f));
            }
        }

        private static Transform CrystalCluster(Transform parent, Vector3 center, int count, float size, Material mat)
        {
            var root = new GameObject("CrystalCluster").transform;
            root.SetParent(parent, false);
            root.localPosition = center;
            var rng = new System.Random((int)(center.x * 73f + center.z * 31f + count * 17 + size * 100));
            for (int i = 0; i < count; i++)
            {
                float ang = i * (360f / count) * Mathf.Deg2Rad + (float)rng.NextDouble() * 0.4f;
                float rad = (float)rng.NextDouble() * size * 0.6f;
                float h = size * (0.6f + (float)rng.NextDouble() * 1.4f);
                Box(root, "Shard_" + i,
                    new Vector3(Mathf.Cos(ang) * rad, h * 0.5f, Mathf.Sin(ang) * rad),
                    new Vector3(size * 0.18f, h, size * 0.18f), mat,
                    new Vector3((float)rng.NextDouble() * 18f - 9f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 18f - 9f));
            }
            return root;
        }

        private static void Halo(Transform parent, Vector3 center, float radius, int segments, Material mat, Vector3? axis = null)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var pos = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Box(parent, "Halo_" + i, center + pos,
                    new Vector3(0.08f, 0.08f, radius * 2f * Mathf.PI / segments * 0.55f), mat,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }
        }

        private static void HaloVertical(Transform parent, Vector3 center, float radius, int segments, Material mat)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var pos = new Vector3(0f, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                Box(parent, "Rune_" + i, center + pos,
                    new Vector3(0.05f, radius * 2f * Mathf.PI / segments * 0.5f, 0.05f), mat,
                    new Vector3(90f + a * Mathf.Rad2Deg, 0f, 0f));
            }
        }

        private static void Brazier(Transform parent, Vector3 pos)
        {
            Cyl(parent, "BrazierBowl", pos + new Vector3(0f, 0.9f, 0f), new Vector3(0.34f, 0.18f, 0.34f), metalDark);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Cyl(parent, "BrazierLeg_" + i,
                    pos + new Vector3(Mathf.Cos(a) * 0.22f, 0.42f, Mathf.Sin(a) * 0.22f),
                    new Vector3(0.04f, 0.42f, 0.04f), metal);
            }
            Ball(parent, "BrazierCoal", pos + new Vector3(0f, 1.02f, 0f), new Vector3(0.28f, 0.12f, 0.28f), brazier);
        }

        // ---------------------------------------------------------------- архитектура

        private static void Pilaster(Transform parent, string name, Vector3 basePos, float height,
            float width, float depth, Material shaftMat, Material trimMat)
        {
            Box(parent, name, basePos + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), shaftMat);
            Box(parent, name + "_Base", basePos + new Vector3(0f, 0.14f, 0f),
                new Vector3(width + 0.16f, 0.28f, depth + 0.2f), trimMat);
            Box(parent, name + "_Cap", basePos + new Vector3(0f, height - 0.11f, 0f),
                new Vector3(width + 0.2f, 0.2f, depth + 0.24f), trimMat);
        }

        /// <summary>Арка в плоскости XY (смотрит вдоль Z).</summary>
        private static void ArchXY(Transform parent, string prefix, Vector3 center, float radius,
            float thickness, float depth, int segments, Material mat)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * i / segments;
                float a1 = Mathf.PI * (i + 1) / segments;
                float am = (a0 + a1) * 0.5f;
                float len = radius * (a1 - a0) * 1.1f;
                var p = center + new Vector3(Mathf.Cos(am) * radius, Mathf.Sin(am) * radius, 0f);
                Box(parent, prefix + "_" + i, p, new Vector3(len, thickness, depth), mat,
                    new Vector3(0f, 0f, am * Mathf.Rad2Deg + 90f));
            }
        }

        /// <summary>Арка в плоскости ZY (смотрит вдоль X).</summary>
        private static void ArchZY(Transform parent, string prefix, Vector3 center, float radius,
            float thickness, float depth, int segments, Material mat)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * i / segments;
                float a1 = Mathf.PI * (i + 1) / segments;
                float am = (a0 + a1) * 0.5f;
                float len = radius * (a1 - a0) * 1.1f;
                var p = center + new Vector3(0f, Mathf.Sin(am) * radius, Mathf.Cos(am) * radius);
                Box(parent, prefix + "_" + i, p, new Vector3(depth, thickness, len), mat,
                    new Vector3(-(am * Mathf.Rad2Deg + 90f), 0f, 0f));
            }
        }

        /// <summary>Ниша на стене, смотрящей вдоль X. dir — в сторону комнаты.</summary>
        private static void WallNiche(Transform parent, string name, float x, float z, float y,
            float width, float height, float dir, Material frameMat, Material backMat)
        {
            float front = x + dir * 0.05f;
            Box(parent, name + "_Back", new Vector3(x, y, z), new Vector3(0.06f, height, width), backMat);
            Box(parent, name + "_FrameTop", new Vector3(front, y + height * 0.5f + 0.08f, z),
                new Vector3(0.2f, 0.16f, width + 0.34f), frameMat);
            Box(parent, name + "_FrameBottom", new Vector3(front, y - height * 0.5f - 0.08f, z),
                new Vector3(0.24f, 0.16f, width + 0.34f), frameMat);
            Box(parent, name + "_FrameL", new Vector3(front, y, z - width * 0.5f - 0.09f),
                new Vector3(0.2f, height + 0.3f, 0.18f), frameMat);
            Box(parent, name + "_FrameR", new Vector3(front, y, z + width * 0.5f + 0.09f),
                new Vector3(0.2f, height + 0.3f, 0.18f), frameMat);
            Box(parent, name + "_Shelf", new Vector3(front + dir * 0.08f, y - height * 0.18f, z),
                new Vector3(0.24f, 0.06f, width - 0.18f), woodDark);
            Box(parent, name + "_Box", new Vector3(front + dir * 0.09f, y - height * 0.36f, z - width * 0.22f),
                new Vector3(0.26f, 0.2f, 0.3f), wood);
            Box(parent, name + "_Box2", new Vector3(front + dir * 0.09f, y - height * 0.36f, z + width * 0.2f),
                new Vector3(0.24f, 0.16f, 0.26f), metalDark);
        }

        private static void BuildOfficeGeometry()
        {
            var root = Root("ART_Office_Arch");

            // Пилястры офиса.
            foreach (float z in new[] { 2.5f, 7.5f, 12.5f, 17.5f })
            {
                Pilaster(root, "Pilaster_W_" + (int)z, new Vector3(-12.32f, 0f, z), 3.0f, 0.44f, 0.7f, plaster, woodDark);
                Pilaster(root, "Pilaster_E_" + (int)z, new Vector3(12.32f, 0f, z), 3.0f, 0.44f, 0.7f, plaster, woodDark);
            }
            foreach (float x in new[] { -10f, -5f, 5f, 10f })
            {
                Pilaster(root, "Pilaster_N_" + (int)x, new Vector3(x, 0f, 19.8f), 3.0f, 0.44f, 0.6f, plaster, woodDark);
                Pilaster(root, "Pilaster_S_" + (int)x, new Vector3(x, 0f, 0.2f), 3.0f, 0.44f, 0.6f, plaster, woodDark);
            }

            // Входная дверь со стороны Штольни (южная стена).
            Box(root, "EntryDoor_JambL", new Vector3(-0.85f, 1.25f, 0.22f), new Vector3(0.28f, 2.5f, 0.42f), plaster);
            Box(root, "EntryDoor_JambR", new Vector3(0.85f, 1.25f, 0.22f), new Vector3(0.28f, 2.5f, 0.42f), plaster);
            Box(root, "EntryDoor_Lintel", new Vector3(0f, 2.58f, 0.22f), new Vector3(2.1f, 0.32f, 0.48f), plaster);
            Box(root, "EntryDoor_Leaf", new Vector3(0f, 1.25f, 0.2f), new Vector3(1.7f, 2.5f, 0.08f), woodDark);
            Box(root, "EntryDoor_Handle", new Vector3(0.62f, 1.25f, 0.25f), new Vector3(0.12f, 0.05f, 0.06f), brass);
            Box(root, "EntryDoor_Rune", new Vector3(0f, 2.58f, 0.46f), new Vector3(1.6f, 0.1f, 0.03f), rune);
            CrystalCluster(root, new Vector3(-0.85f, 0.1f, 0.45f), 3, 0.3f, vein);
            CrystalCluster(root, new Vector3(0.85f, 0.1f, 0.45f), 3, 0.3f, vein);

            // Ниши в стенах.
            WallNiche(root, "Niche_W", -12.44f, 10.5f, 1.65f, 2.0f, 1.7f, 1f, woodDark, stone);
            WallNiche(root, "Niche_E", 12.44f, 3.7f, 1.65f, 1.9f, 1.6f, -1f, woodDark, stone);

            // Арка над проёмом в галерею.
            Box(root, "DoorArch_JambL", new Vector3(-1.28f, 1.25f, 19.78f), new Vector3(0.32f, 2.5f, 0.42f), plaster);
            Box(root, "DoorArch_JambR", new Vector3(1.28f, 1.25f, 19.78f), new Vector3(0.32f, 2.5f, 0.42f), plaster);
            Box(root, "DoorArch_Lintel", new Vector3(0f, 2.62f, 19.78f), new Vector3(2.9f, 0.32f, 0.48f), plaster);
            Box(root, "DoorArch_CorbelL", new Vector3(-1.06f, 2.4f, 19.76f), new Vector3(0.34f, 0.46f, 0.52f), woodDark);
            Box(root, "DoorArch_CorbelR", new Vector3(1.06f, 2.4f, 19.76f), new Vector3(0.34f, 0.46f, 0.52f), woodDark);
            Box(root, "DoorArch_Key", new Vector3(0f, 2.72f, 19.74f), new Vector3(0.4f, 0.5f, 0.54f), woodDark);

            // Стропила под потолком.
            foreach (float z in new[] { 3.5f, 7.5f, 11.5f, 15.5f })
            {
                Box(root, "Truss_Cross_" + (int)z, new Vector3(0f, 2.84f, z), new Vector3(24.6f, 0.14f, 0.18f), woodDark);
                Box(root, "Truss_BraceL_" + (int)z, new Vector3(-7.2f, 2.7f, z), new Vector3(9.6f, 0.1f, 0.14f), woodDark, new Vector3(0f, 0f, 5.5f));
                Box(root, "Truss_BraceR_" + (int)z, new Vector3(7.2f, 2.7f, z), new Vector3(9.6f, 0.1f, 0.14f), woodDark, new Vector3(0f, 0f, -5.5f));
            }

            // Антресоль над складом.
            Box(root, "Mezzanine_Deck", new Vector3(-7f, 2.3f, 19.42f), new Vector3(9.8f, 0.14f, 1.0f), wood);
            foreach (float x in new[] { -11.4f, -9f, -6.6f, -4.2f, -2.4f })
                Box(root, "Mezzanine_Strut_" + (int)(x * 10), new Vector3(x, 1.12f, 19.0f), new Vector3(0.12f, 2.24f, 0.12f), woodDark);
            Box(root, "Mezzanine_Rail", new Vector3(-7f, 2.98f, 18.95f), new Vector3(9.8f, 0.08f, 0.1f), metalDark);
            for (int i = 0; i < 9; i++)
                Box(root, "Mezzanine_Post_" + i, new Vector3(-11.6f + i * 1.15f, 2.66f, 18.95f), new Vector3(0.06f, 0.56f, 0.06f), metalDark);
            for (int i = 0; i < 4; i++)
                Box(root, "Mezzanine_Crate_" + i, new Vector3(-10.6f + i * 2.0f, 2.55f, 19.45f),
                    new Vector3(0.8f, 0.45f, 0.7f), i % 2 == 0 ? wood : woodDark, new Vector3(0f, i * 12f, 0f));
            Cyl(root, "Mezzanine_Ladder_L", new Vector3(-1.75f, 1.15f, 19.1f), new Vector3(0.05f, 1.15f, 0.05f), metalDark);
            Cyl(root, "Mezzanine_Ladder_R", new Vector3(-1.45f, 1.15f, 19.1f), new Vector3(0.05f, 1.15f, 0.05f), metalDark);
            for (int i = 0; i < 6; i++)
                Box(root, "Mezzanine_Rung_" + i, new Vector3(-1.6f, 0.25f + i * 0.36f, 19.1f), new Vector3(0.34f, 0.05f, 0.05f), metal);

            // Арочные порталы галереи.
            foreach (float z in new[] { 26f, 34f, 42f, 50f })
            {
                Box(root, "GalleryArch_JambL_" + (int)z, new Vector3(-3.15f, 1.25f, z), new Vector3(0.38f, 2.5f, 0.55f), stone);
                Box(root, "GalleryArch_JambR_" + (int)z, new Vector3(3.15f, 1.25f, z), new Vector3(0.38f, 2.5f, 0.55f), stone);
                Box(root, "GalleryArch_Lintel_" + (int)z, new Vector3(0f, 2.58f, z), new Vector3(6.9f, 0.3f, 0.62f), stone);
                Box(root, "GalleryArch_CorbelL_" + (int)z, new Vector3(-2.85f, 2.34f, z), new Vector3(0.4f, 0.48f, 0.68f), stone);
                Box(root, "GalleryArch_CorbelR_" + (int)z, new Vector3(2.85f, 2.34f, z), new Vector3(0.4f, 0.48f, 0.68f), stone);
                Box(root, "GalleryArch_Key_" + (int)z, new Vector3(0f, 2.62f, z), new Vector3(0.38f, 0.42f, 0.68f), woodDark);
                Ball(root, "GalleryArch_LanternL_" + (int)z, new Vector3(-2.95f, 1.8f, z + 0.32f), new Vector3(0.16f, 0.2f, 0.16f), lamp);
                Ball(root, "GalleryArch_LanternR_" + (int)z, new Vector3(2.95f, 1.8f, z + 0.32f), new Vector3(0.16f, 0.2f, 0.16f), lamp);
            }

            // Обрушения у стен галереи.
            var rng = new System.Random(41);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (5.0f + (float)rng.NextDouble() * 0.6f);
                float z = 24f + (float)rng.NextDouble() * 30f;
                float s = 0.3f + (float)rng.NextDouble() * 0.5f;
                Box(root, "WallCollapse_" + i, new Vector3(x, s * 0.5f, z), new Vector3(s, s, s * 1.4f), stone,
                    new Vector3((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f));
            }

            // Парадная арка портала в Хор.
            Box(root, "ChoirPortal_JambL", new Vector3(-0.85f, 1.25f, 54.9f), new Vector3(0.36f, 2.5f, 0.5f), stone);
            Box(root, "ChoirPortal_JambR", new Vector3(0.85f, 1.25f, 54.9f), new Vector3(0.36f, 2.5f, 0.5f), stone);
            Box(root, "ChoirPortal_Lintel", new Vector3(0f, 2.56f, 54.9f), new Vector3(2.2f, 0.34f, 0.54f), stone);
            Box(root, "ChoirPortal_Rune", new Vector3(0f, 2.58f, 54.62f), new Vector3(1.8f, 0.12f, 0.03f), rune);
            CrystalCluster(root, new Vector3(-0.85f, 0.15f, 54.55f), 4, 0.42f, vein);
            CrystalCluster(root, new Vector3(0.85f, 0.15f, 54.55f), 4, 0.42f, vein);
            Ball(root, "ChoirPortal_LanternL", new Vector3(-0.65f, 2.1f, 54.6f), new Vector3(0.14f, 0.16f, 0.14f), lamp);
            Ball(root, "ChoirPortal_LanternR", new Vector3(0.65f, 2.1f, 54.6f), new Vector3(0.14f, 0.16f, 0.14f), lamp);
        }

        private static void BuildChoirGeometry()
        {
            var root = Root("ART_Choir_Arch");

            // Базы и капители соборных колонн.
            foreach (float x in new[] { -14.2f, 14.2f })
                foreach (float z in new[] { -10.5f, -3.5f, 3.5f, 10.5f })
                {
                    string key = (x < 0 ? "W" : "E") + (int)z;
                    Box(root, "PillarBase_" + key, new Vector3(x, 0.5f, z), new Vector3(2.1f, 0.55f, 1.8f), stone);
                    Box(root, "PillarBand_" + key, new Vector3(x, 1.0f, z), new Vector3(2.0f, 0.18f, 1.7f), gold);
                    Box(root, "PillarCap_" + key, new Vector3(x, 15.7f, z), new Vector3(2.2f, 0.65f, 1.9f), stone);
                    Box(root, "PillarCapBand_" + key, new Vector3(x, 15.35f, z), new Vector3(2.1f, 0.14f, 1.8f), gold);
                }

            // Трифорий — слепые арки на стенах между колоннами.
            foreach (float x in new[] { -14.82f, 14.82f })
                foreach (float z in new[] { -7f, 0f, 7f })
                {
                    string key = (x < 0 ? "W" : "E") + (int)z;
                    Box(root, "Arcade_L_" + key, new Vector3(x, 9.4f, z - 2.55f), new Vector3(0.3f, 3.0f, 0.42f), stone);
                    Box(root, "Arcade_R_" + key, new Vector3(x, 9.4f, z + 2.55f), new Vector3(0.3f, 3.0f, 0.42f), stone);
                    ArchZY(root, "Arcade_" + key, new Vector3(x, 9.4f, z), 2.5f, 0.26f, 0.3f, 6, stone);
                }

            // Декоративные хоры по периметру.
            foreach (float x in new[] { -14.1f, 14.1f })
                foreach (float z in new[] { -7f, 0f, 7f })
                {
                    string key = (x < 0 ? "W" : "E") + (int)z;
                    float side = x < 0 ? -1f : 1f;
                    float railX = x + side * 0.95f;
                    Box(root, "Balcony_" + key, new Vector3(x, 6.05f, z), new Vector3(1.9f, 0.22f, 5.4f), stone);
                    Box(root, "BalconyRail_" + key, new Vector3(railX, 6.6f, z), new Vector3(0.18f, 0.9f, 5.3f), stone);
                    Box(root, "BalconyTop_" + key, new Vector3(railX, 7.1f, z), new Vector3(0.26f, 0.12f, 5.42f), gold);
                    for (int i = 0; i < 5; i++)
                        Box(root, "BalconyPost_" + key + "_" + i, new Vector3(railX, 6.82f, z - 2.2f + i * 1.1f),
                            new Vector3(0.12f, 0.5f, 0.12f), gold);
                    Box(root, "BalconyBanner_" + key, new Vector3(railX, 5.15f, z), new Vector3(0.05f, 1.7f, 2.6f),
                        (int)z % 2 == 0 ? bannerViolet : bannerRed);
                }

            // Ниши в стенах с кристаллами.
            foreach (float x in new[] { -14.95f, 14.95f })
                foreach (float z in new[] { -6f, 1f, 8f })
                {
                    string key = (x < 0 ? "W" : "E") + (int)z;
                    float dir = x < 0 ? 1f : -1f;
                    float front = x + dir * 0.05f;
                    Box(root, "ChoirNiche_Back_" + key, new Vector3(x, 2.1f, z), new Vector3(0.08f, 3.4f, 2.6f), Mat("M_Z3_NicheDark", stone, new Color(0.05f, 0.03f, 0.08f), 0.3f, 0f, null, 1f));
                    Box(root, "ChoirNiche_Top_" + key, new Vector3(front, 3.86f, z), new Vector3(0.22f, 0.22f, 3.0f), stone);
                    Box(root, "ChoirNiche_SideL_" + key, new Vector3(front, 2.1f, z - 1.38f), new Vector3(0.22f, 3.7f, 0.24f), stone);
                    Box(root, "ChoirNiche_SideR_" + key, new Vector3(front, 2.1f, z + 1.38f), new Vector3(0.22f, 3.7f, 0.24f), stone);
                    CrystalCluster(root, new Vector3(front + dir * 0.2f, 0.1f, z), 5, 0.65f, crystal);
                    Box(root, "ChoirNiche_Statue_" + key, new Vector3(front + dir * 0.15f, 2.0f, z + 0.55f),
                        new Vector3(0.5f, 1.9f, 0.55f), stone, new Vector3(0f, dir * 12f, 0f));
                }

            // Обрушенные колонны у стен.
            foreach (var p in new[] { new Vector3(-12.3f, 0.72f, -4.5f), new Vector3(12.3f, 0.72f, 5.5f) })
            {
                Cyl(root, "FallenColumn", p, new Vector3(0.75f, 4.0f, 0.75f), stone, new Vector3(90f, 0f, 0f));
                Cyl(root, "FallenColumnRing", p + new Vector3(0f, 0.05f, 3.0f), new Vector3(0.85f, 0.14f, 0.85f), stone);
                Cyl(root, "FallenColumnPlinth", p + new Vector3(0f, 0.1f, -3.6f), new Vector3(0.95f, 0.25f, 0.95f), stone);
            }
            for (int i = 0; i < 10; i++)
            {
                var rng = new System.Random(77 + i);
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (10.5f + (float)rng.NextDouble() * 1.8f);
                float z = -8f + (float)rng.NextDouble() * 16f;
                float s = 0.25f + (float)rng.NextDouble() * 0.4f;
                Box(root, "ChoirCollapse_" + i, new Vector3(x, s * 0.4f, z), new Vector3(s, s * 0.8f, s), stone,
                    new Vector3((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f));
            }

            // Входная арка.
            ArchXY(root, "EntryArch", new Vector3(0f, 2.8f, -3.72f), 2.55f, 0.36f, 0.5f, 9, stone);
            Box(root, "EntryArch_Key", new Vector3(0f, 5.45f, -3.72f), new Vector3(0.55f, 0.6f, 0.56f), gold);
            Box(root, "EntryArch_Rune", new Vector3(0f, 4.6f, -3.44f), new Vector3(0.12f, 2.2f, 0.03f), rune);

            // Бортики ступеней ядра.
            foreach (float x in new[] { -5.05f, 5.05f })
            {
                Box(root, "CorePylon_" + (int)x, new Vector3(x, 0.7f, 8.6f), new Vector3(0.55f, 1.4f, 0.55f), stone);
                Ball(root, "CorePylonGlow_" + (int)x, new Vector3(x, 1.5f, 8.6f), new Vector3(0.22f, 0.16f, 0.22f), rune);
                Box(root, "CoreRail_" + (int)x, new Vector3(x, 1.35f, 11.4f), new Vector3(0.14f, 0.14f, 5.6f), stone);
                for (int i = 0; i < 5; i++)
                    Box(root, "CoreRailPost_" + (int)x + "_" + i, new Vector3(x, 1.0f, 8.9f + i * 1.25f),
                        new Vector3(0.12f, 0.7f, 0.12f), stone);
            }
        }

    }
}
