using System.Collections.Generic;
using System.Linq;
using DeepBelow.Core;
using DeepBelow.Gameplay;
using DeepBelow.Narrative;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Jam.EditorTools.Rebuild.ZoneKit;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Хор — кристаллический собор АРХИВА, собранный с нуля (STORY §8.4, GAME_DESIGN §2.7–2.8, ref_02, ref_06).
    ///
    /// Маршрут (+Z — вглубь):
    ///   Тамбур с проломленной печатью смены (записка бригадира у входа, последняя записка Кайрата там,
    ///   где он погиб — у самой печати) → неф 30×30, колонны, своды, знамёна, стены в счётных насечках
    ///   → середина нефа: «Я не он» (heard_truth) → слева ниша инкубатора: три капсулы, на пустой — табличка
    ///   (found_incubator) → справа ниша шкафа АРХИВ с инвентарной табличкой (read_stencil)
    ///   → лестница к ядру, два алтаря: левый — красный кристалл (end_a), правый — фиолетовый «мозг» (end_b).
    /// </summary>
    public static class RebuildChoir
    {
        public const string ScenePath = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";
        public static bool Enabled = false;
        private const string PrefabDir = "Assets/_Project/World/Z3";

        private static Material floorMat, wallMat, stone, niche, alloy, crystal, crystalBright, crystalDim, seam, gold, rune,
            bannerRed, bannerViolet, altarRed, labFloor, greenGlow, metalDark, rust, paper, concrete, wood, lampMat, rock;
        private static Transform world, geo, props, lights, logic;
        private static EndingManager manager;
        private static HoldBarUI holdBar;

        [MenuItem("Jam/Rebuild Zones/3 — Хор")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[RebuildChoir] выйди из Play Mode"); return; }
            // Хор теперь собран AI-3 руками (feat/ai-3-zone3-incubator, PR #96) — генератор его не перезаписывает.
            if (!Enabled) { Debug.LogWarning("[RebuildChoir] выключен: сцена Хора от AI-3. Призрак — Jam → Alibi Ghost Pass (только Хор)"); return; }
            Rng = new System.Random(4040);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ClearWorld(scene, null);

            LoadMaterials();
            world = Root("World_Z3");
            geo = Group(world, "Geometry");
            props = Group(world, "Props");
            lights = Group(world, "Lights");
            logic = Root("Gameplay_Z3");

            BuildEntry();
            BuildNave();
            BuildColumnsAndVaults();
            BuildTallyWalls();
            BuildIncubator();
            BuildArchiveNiche();
            BuildCore();
            BuildHoldBar();
            BuildGameplay();
            BuildLightAndPost();

            AlibiGhostPass.SetupOpenScene(scene);   // призрак Кайрата на репликах Голоса
            WorldTextDepthPass.SetupOpenScene();   // надписи не просвечивают сквозь стены
            MovingPartsPass.SetupOpenScene();     // двери, сейф, диски и обвал должны двигаться
            Save(scene);
            Debug.Log($"[RebuildChoir] Хор пересобран: {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} источников света");
        }

        private static void LoadMaterials()
        {
            floorMat = M("M_Z3_Floor");
            wallMat = M("M_Z2_ColdArchive_Stone");
            stone = M("M_Stone_Dark");
            niche = M("M_Z3_NicheDark");
            alloy = M("M_Alloy_Archive");
            crystal = M("M_Z3_Crystal");
            crystalBright = M("M_Z3_Crystal_Bright");
            crystalDim = M("M_Z3_Crystal_Dim");
            seam = M("M_Crystal_Seam_Emissive");
            gold = M("M_Z3_Gold");
            rune = M("M_Z3_Rune");
            bannerRed = M("M_Z3_Banner_Red");
            bannerViolet = M("M_Z3_Banner_Violet");
            altarRed = M("M_Z3_Altar_Red");
            labFloor = M("M_Z3_LabFloor");
            greenGlow = M("M_Z3_Green");
            metalDark = M("M_Z2_Metal_Dark");
            rust = M("M_Metal_Rust");
            paper = M("M_Paper_Note");
            concrete = M("M_Z2_Concrete");
            wood = M("M_Wood_Mine");
            lampMat = M("M_Emissive_WarmLamp");
            rock = M("M_Rock_Cave");
        }

        private static float Ri(float a) => R(-a, a);

        private static GameObject Prefab(string name, Vector3 pos, float yaw, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
            if (asset == null) { Debug.LogError($"[RebuildChoir] нет префаба {name}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            // Ставим на пол по фактическим границам.
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                go.transform.position += Vector3.up * (pos.y - b.min.y);
            }
            return go;
        }

        // ------------------------------------------------------------ тамбур и печать

        private static void BuildEntry()
        {
            const float h = 3.5f;
            Floor(geo, "Entry_Floor", -2f, 2f, -20f, -14f, floorMat);
            Ceil(geo, "Entry_Ceiling", -2f, 2f, -20f, -14f, h, rock);
            WallZ(geo, "Entry_W", -2f, -20f, -14f, h, +1, rock);
            WallZ(geo, "Entry_E", 2f, -20f, -14f, h, -1, rock);
            WallX(geo, "Entry_S", -20f, -2f, 2f, h, +1, rock);
            RockSkin(props, new Vector3(-2f, 0, -20f), new Vector3(-2f, 0, -14.5f), Vector3.right, h, rock);
            RockSkin(props, new Vector3(2f, 0, -20f), new Vector3(2f, 0, -14.5f), Vector3.left, h, rock);
            CeilingSkin(props, -2f, 2f, -20f, -14f, h, rock);

            // Печать смены: бетонная перемычка, проломленная изнутри. Кайрат погиб у неё.
            var seal = Group(props, "Seal_Brigade");
            Solid(seal, "Seal_L", new Vector3(-1.65f, 1.75f, -15.2f), new Vector3(0.7f, 3.5f, 0.5f), concrete);
            Solid(seal, "Seal_R", new Vector3(1.65f, 1.75f, -15.2f), new Vector3(0.7f, 3.5f, 0.5f), concrete);
            Box(seal, "Seal_Top", new Vector3(0f, 3.05f, -15.2f), new Vector3(2.6f, 0.9f, 0.5f), concrete);
            for (int i = 0; i < 8; i++)
            {
                var s = R(0.25f, 0.6f);
                var b = Box(seal, "Seal_Chunk", new Vector3(R(-1.2f, 1.2f), s * 0.35f, R(-14.8f, -13.6f)), new Vector3(s, s * 0.6f, s * 0.8f),
                    concrete, new Vector3(R(0, 40), R(0, 360), R(0, 40)));
                NoShadows(b);
            }
            Beam(seal, "Rebar_A", new Vector3(-1.3f, 2.6f, -15.1f), new Vector3(-0.6f, 2.0f, -14.6f), 0.025f, rust, false, true);
            Beam(seal, "Rebar_B", new Vector3(1.3f, 2.5f, -15.1f), new Vector3(0.8f, 1.8f, -14.5f), 0.025f, rust, false, true);
            // Насечки Архива на печати — он отметил и её.
            for (int i = 0; i < 14; i++)
                Box(seal, "SealNotch", new Vector3(-1.95f + (i % 7) * 0.08f, 2.1f - (i / 7) * 0.3f, -14.94f),
                    new Vector3(0.02f, 0.2f, 0.01f), seam, new Vector3(0f, 0f, i % 5 == 4 ? 35f : 0f));

            // Последний лагерь смены у входа: шахтные лампы, фляга, каска, одеяло.
            var camp = Group(props, "Camp_Shift");
            for (int i = 0; i < 5; i++)
                Cyl(camp, "DeadLamp", new Vector3(R(-1.6f, -0.6f), 0.1f, R(-19.5f, -16.5f)), new Vector3(0.12f, 0.1f, 0.12f), metalDark);
            Box(camp, "Blanket", new Vector3(1.2f, 0.03f, -18.2f), new Vector3(0.9f, 0.04f, 1.6f), M("M_Z2_Cloth"), new Vector3(0f, 12f, 0f));
            Cyl(camp, "Flask", new Vector3(1.5f, 0.12f, -17.2f), new Vector3(0.12f, 0.12f, 0.12f), M("M_Z2_Metal"));
            Ball(camp, "Helmet_White", new Vector3(1.2f, 0.12f, -14.2f), new Vector3(0.3f, 0.22f, 0.34f), M("M_Z2_Plaster"));
            Box(camp, "FlatStone_Foreman", new Vector3(-1.4f, 0.25f, -16.4f), new Vector3(0.7f, 0.5f, 0.6f), stone, new Vector3(0f, 18f, 0f), true);
        }

        // ------------------------------------------------------------ неф

        private const float NaveH = 22f;

        private static void BuildNave()
        {
            Floor(geo, "Nave_Floor", -15f, 15f, -14f, 16f, floorMat);
            Ceil(geo, "Nave_Ceiling", -15f, 15f, -14f, 16f, NaveH, niche);
            WallX(geo, "Nave_S_L", -14f, -15f, -2f, NaveH, +1, wallMat);
            WallX(geo, "Nave_S_R", -14f, 2f, 15f, NaveH, +1, wallMat);
            LintelX(geo, "Nave_S_Lintel", -14.5f, -2f, 2f, 3.5f, NaveH + 0.5f, wallMat);
            WallX(geo, "Nave_N", 16f, -15f, 15f, NaveH, -1, wallMat);
            WallZ(geo, "Nave_W_S", -15f, -14f, -4f, NaveH, +1, wallMat);
            WallZ(geo, "Nave_W_N", -15f, 6f, 16f, NaveH, +1, wallMat);
            LintelZ(geo, "Nave_W_Lintel", -15.5f, -4f, 6f, 5f, NaveH + 0.5f, wallMat);
            WallZ(geo, "Nave_E_S", 15f, -14f, -2f, NaveH, -1, wallMat);
            WallZ(geo, "Nave_E_N", 15f, 4f, 16f, NaveH, -1, wallMat);
            LintelZ(geo, "Nave_E_Lintel", 15.5f, -2f, 4f, 4.5f, NaveH + 0.5f, wallMat);

            // Мокрый пол: лужи с отражением фиолетового.
            for (int i = 0; i < 18; i++)
                Puddle(props, new Vector3(R(-12f, 12f), 0f, R(-12f, 6f)), R(0.8f, 2.2f), R(0.6f, 1.6f), M("M_Z2_Puddle"));
            // Плиты пола с щелями — выделяют центральный проход к ядру.
            for (float z = -13f; z < 7f; z += 1.5f)
                Box(props, "Aisle_Slab", new Vector3(0f, 0.012f, z), new Vector3(3.6f, 0.02f, 1.4f), stone, new Vector3(0f, Ri(1.5f), 0f));
            // Старые рельсы смены уходят в собор и обрываются.
            for (float z = -13.8f; z < -6f; z += 0.7f)
                Box(props, "Sleeper", new Vector3(-0.1f, 0.03f, z), new Vector3(1.05f, 0.07f, 0.2f), wood, new Vector3(0f, Ri(5f), 0f));
            Box(props, "Rail_L", new Vector3(-0.46f, 0.09f, -10f), new Vector3(0.06f, 0.08f, 7.6f), rust);
            Box(props, "Rail_R", new Vector3(0.26f, 0.09f, -10f), new Vector3(0.06f, 0.08f, 7.6f), rust, new Vector3(0f, 3f, 0f));

            // Кристаллы растут из стен и пола (ref_02).
            for (int i = 0; i < 22; i++)
            {
                bool west = i % 2 == 0;
                float z = R(-12f, 14f);
                if (west && z > -5f && z < 7f) continue;
                if (!west && z > -3f && z < 5f) continue;
                float x = west ? -14.7f : 14.7f;
                float y = R(0f, 9f);
                Crystals(props, "Crystal_Wall", new Vector3(x, y, z), new Vector3(west ? 1f : -1f, R(0.2f, 0.9f), Ri(0.3f)),
                    R(3, 8) > 5 ? 7 : 4, R(0.4f, 1.1f), y > 5f ? crystalDim : crystal);
            }
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(R(-13f, 13f), 0f, R(-12f, 7f));
                if (Mathf.Abs(p.x) < 3f) p.x += Mathf.Sign(p.x + 0.01f) * 3f;
                Crystals(props, "Crystal_Floor", p, new Vector3(Ri(0.3f), 1f, Ri(0.3f)), 5, R(0.35f, 0.8f), crystal);
            }
            for (int i = 0; i < 9; i++)
                Crystals(props, "Crystal_Ceiling", new Vector3(R(-12f, 12f), NaveH - 0.1f, R(-12f, 14f)), Vector3.down, 6,
                    R(0.8f, 1.6f), crystalDim);

            // Хоры по периметру на высоте 6 м: парапет на консолях (декор, без доступа).
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 13.9f;
                Box(props, "Gallery_Slab", new Vector3(x, 6f, 1f), new Vector3(2.2f, 0.3f, 28f), wallMat);
                Box(props, "Gallery_Parapet", new Vector3(x - side * 1.05f, 6.55f, 1f), new Vector3(0.18f, 0.8f, 28f), wallMat);
                for (float z = -12f; z <= 14f; z += 3.25f)
                    Box(props, "Gallery_Corbel", new Vector3(x + side * 0.3f, 5.5f, z), new Vector3(1.4f, 0.7f, 0.4f), stone);
            }
        }

        // ------------------------------------------------------------ колонны и своды

        private static void BuildColumnsAndVaults()
        {
            float[] zs = { -9f, -3f, 3f, 9f };
            int bannerIndex = 0;
            foreach (int side in new[] { -1, 1 })
            foreach (float z in zs)
            {
                float x = side * 7f;
                var c = Group(props, $"Column_{(side < 0 ? "W" : "E")}_{z:0}");
                Solid(c, "Base", new Vector3(x, 0.4f, z), new Vector3(2.2f, 0.8f, 2.2f), stone);
                var shaft = Cyl(c, "Shaft", new Vector3(x, 8.8f, z), new Vector3(1.5f, 8f, 1.5f), wallMat, null, true);
                MakeStatic(shaft);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 90f + 45f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    Box(c, "Flute", new Vector3(x, 8.8f, z) + dir * 0.72f, new Vector3(0.18f, 16f, 0.18f), stone);
                }
                Box(c, "Capital", new Vector3(x, 17f, z), new Vector3(2.4f, 0.8f, 2.4f), stone);
                Box(c, "Capital_Gold", new Vector3(x, 16.55f, z), new Vector3(1.9f, 0.12f, 1.9f), gold);

                // Знамёна с насечками на каждой колонне, лицом к нефу.
                var bannerMat = bannerIndex++ % 2 == 0 ? bannerRed : bannerViolet;
                float fx = x - side * 0.82f;
                Box(c, "Banner_Rod", new Vector3(fx - side * 0.05f, 12.4f, z), new Vector3(0.08f, 0.08f, 1.6f), gold);
                Box(c, "Banner", new Vector3(fx - side * 0.06f, 10.2f, z), new Vector3(0.03f, 4.4f, 1.3f), bannerMat);
                Box(c, "Banner_Tail_A", new Vector3(fx - side * 0.06f, 7.8f, z - 0.35f), new Vector3(0.03f, 0.6f, 0.4f), bannerMat, new Vector3(0f, 0f, 0f));
                Box(c, "Banner_Tail_B", new Vector3(fx - side * 0.06f, 7.9f, z + 0.35f), new Vector3(0.03f, 0.4f, 0.4f), bannerMat);
                // эмблема: кольцо и перекрестье, как на алтаре (ref_02)
                for (int k = 0; k < 10; k++)
                {
                    float a = k * Mathf.PI * 2f / 10f;
                    Box(c, "Emblem_Ring", new Vector3(fx - side * 0.08f, 10.8f + Mathf.Sin(a) * 0.38f, z + Mathf.Cos(a) * 0.38f),
                        new Vector3(0.02f, 0.06f, 0.24f), gold, new Vector3(-a * Mathf.Rad2Deg + 90f, 0f, 0f));
                }
                Box(c, "Emblem_V", new Vector3(fx - side * 0.08f, 10.8f, z), new Vector3(0.02f, 1.1f, 0.05f), gold);
                Box(c, "Emblem_H", new Vector3(fx - side * 0.08f, 10.8f, z), new Vector3(0.02f, 0.05f, 0.9f), gold);
                NoShadows(c.gameObject);
                shaft.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // Продольные арки между колоннами и поперечные нервюры свода.
            foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < zs.Length - 1; i++)
                ArchZ(props, side * 7f, zs[i], zs[i + 1], 17.4f, 2.2f);
            foreach (float z in zs)
                ArchX(props, z, -7f, 7f, 17.4f, 4.2f);
            Beam(props, "Ridge", new Vector3(0f, 21.6f, -13.5f), new Vector3(0f, 21.6f, 15.5f), 0.6f, stone);
        }

        private static void ArchZ(Transform p, float x, float z0, float z1, float baseY, float rise)
        {
            int n = 10;
            float half = (z1 - z0) * 0.5f;
            float cz = (z0 + z1) * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.PI * i / n;
                var pos = new Vector3(x, baseY + Mathf.Sin(t) * rise, cz - Mathf.Cos(t) * half);
                Box(p, "Arch_Voussoir", pos, new Vector3(0.9f, 0.7f, 0.7f), stone, new Vector3(Mathf.Atan2(Mathf.Cos(t) * rise, Mathf.Sin(t) * half) * Mathf.Rad2Deg, 0f, 0f));
            }
        }

        private static void ArchX(Transform p, float z, float x0, float x1, float baseY, float rise)
        {
            int n = 14;
            float half = (x1 - x0) * 0.5f;
            float cx = (x0 + x1) * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float t = Mathf.PI * i / n;
                var pos = new Vector3(cx - Mathf.Cos(t) * half, baseY + Mathf.Sin(t) * rise, z);
                Box(p, "Rib_Voussoir", pos, new Vector3(0.8f, 0.6f, 0.8f), stone, new Vector3(0f, 0f, -Mathf.Atan2(Mathf.Cos(t) * rise, Mathf.Sin(t) * half) * Mathf.Rad2Deg));
            }
        }

        // ------------------------------------------------------------ стены в насечках

        /// <summary>«Стены в ровных зарубках» (STORY §3.2): панели счётных насечек, три ряда в группе.</summary>
        private static void BuildTallyWalls()
        {
            var t = Group(props, "ArchiveTally_Walls");
            void PanelX(float z, float cx, float cy, int inward)
            {
                for (int row = 0; row < 9; row++)
                {
                    int count = 6 + Rng.Next(10);
                    for (int i = 0; i < count; i++)
                    {
                        var pos = new Vector3(cx - 1.4f + i * 0.17f, cy + 1.2f - row * 0.32f, z + inward * 0.03f);
                        Box(t, "Notch", pos, new Vector3(0.03f, 0.22f, 0.02f), row % 3 == 2 ? seam : rune,
                            new Vector3(0f, 0f, i % 5 == 4 ? 35f : 0f));
                    }
                }
            }
            void PanelZ(float x, float cz, float cy, int inward)
            {
                for (int row = 0; row < 9; row++)
                {
                    int count = 6 + Rng.Next(10);
                    for (int i = 0; i < count; i++)
                    {
                        var pos = new Vector3(x + inward * 0.03f, cy + 1.2f - row * 0.32f, cz - 1.4f + i * 0.17f);
                        Box(t, "Notch", pos, new Vector3(0.02f, 0.22f, 0.03f), row % 3 == 2 ? seam : rune,
                            new Vector3(i % 5 == 4 ? 35f : 0f, 0f, 0f));
                    }
                }
            }
            PanelX(-14f, -8f, 3.2f, +1);
            PanelX(-14f, 8f, 3.2f, +1);
            PanelX(16f, -9f, 4f, -1);
            PanelX(16f, 9f, 4f, -1);
            PanelZ(-15f, -9f, 3.4f, +1);
            PanelZ(-15f, 11f, 3.4f, +1);
            PanelZ(15f, -8f, 3.4f, -1);
            PanelZ(15f, 10f, 3.4f, -1);
            NoShadows(t.gameObject);
        }

        // ------------------------------------------------------------ инкубатор

        private static void BuildIncubator()
        {
            const float h = 5f;
            Floor(geo, "Incubator_Floor", -22f, -15f, -4f, 6f, labFloor);
            Ceil(geo, "Incubator_Ceiling", -22f, -15f, -4f, 6f, h, niche);
            WallX(geo, "Incubator_S", -4f, -22f, -15f, h, +1, niche);
            WallX(geo, "Incubator_N", 6f, -22f, -15f, h, -1, niche);
            WallZ(geo, "Incubator_W", -22f, -4f, 6f, h, +1, niche);

            // Портал ниши: золотая окантовка и жилы.
            Box(props, "Incubator_Arch_Top", new Vector3(-15.1f, 5f, 1f), new Vector3(0.4f, 0.3f, 10.2f), gold);
            Box(props, "Incubator_Pier_S", new Vector3(-15.1f, 2.5f, -3.9f), new Vector3(0.5f, 5f, 0.3f), wallMat);
            Box(props, "Incubator_Pier_N", new Vector3(-15.1f, 2.5f, 5.9f), new Vector3(0.5f, 5f, 0.3f), wallMat);
            // Трубы-корни: кристалл питает капсулы.
            // Идут от задней стены под потолком к крышкам капсул — не пересекают их спереди.
            foreach (float cz in new[] { -2.2f, 0.8f, 3.8f })
            for (int i = 0; i < 2; i++)
                Beam(props, "Root_Pipe", new Vector3(-21.9f, R(3.9f, 4.8f), cz + (i == 0 ? -0.5f : 0.5f)), new Vector3(-19.6f, 3.05f, cz + (i == 0 ? -0.12f : 0.12f)),
                    R(0.07f, 0.12f), crystalDim, false, true);

            // Три капсулы: разбитая, занятая (Слухач — пятое имя), пустая — с табличкой младшего.
            Prefab("PF_Capsule_Broken", new Vector3(-19.5f, 0f, -2.2f), 90f, props);
            Prefab("PF_Capsule_Occupied", new Vector3(-19.5f, 0f, 0.8f), 90f, props);
            var empty = Prefab("PF_Capsule_Empty", new Vector3(-19.5f, 0f, 3.8f), 90f, props);
            Box(props, "Plaque_Empty", new Vector3(-18.7f, 0.42f, 3.8f), new Vector3(0.02f, 0.18f, 0.5f), M("M_Plaque_Akhmetov"),
                new Vector3(0f, 0f, 0f));
            SegNumber(props, "Capsule_Number_15", "15", new Vector3(-18.72f, 2.75f, 3.8f), greenGlow);
            SegNumber(props, "Capsule_Number_5", "5", new Vector3(-18.72f, 2.75f, 0.8f), greenGlow);
            Crystals(props, "Crystal_Incubator", new Vector3(-21.8f, 0f, 5.2f), new Vector3(1f, 1f, -0.4f), 8, 0.9f, crystal);
            Box(props, "Incubator_Console", new Vector3(-16.4f, 0.55f, 5.2f), new Vector3(0.6f, 1.1f, 0.8f), alloy, new Vector3(0f, -20f, 0f), true);
        }

        /// <summary>
        /// Число из семисегментных цифр на плоскости X = pos.x, лицом к +X (к нефу).
        /// TextMesh со встроенным шрифтом рисуется поверх стен, поэтому здесь не годится.
        /// </summary>
        private static void SegNumber(Transform p, string n, string text, Vector3 pos, Material m)
        {
            var g = Group(p, n);
            const float h = 0.24f, w = 0.13f, t = 0.028f, step = 0.19f;
            // сегменты a b c d e f g: (смещение по Z, смещение по Y, вертикальный?)
            var seg = new (float z, float y, bool v)[]
            {
                (0f, h / 2f, false), (w / 2f, h / 4f, true), (w / 2f, -h / 4f, true), (0f, -h / 2f, false),
                (-w / 2f, -h / 4f, true), (-w / 2f, h / 4f, true), (0f, 0f, false),
            };
            var map = new Dictionary<char, string>
            {
                ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc",
                ['5'] = "afgcd", ['6'] = "afgedc", ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcdfg",
            };
            float z0 = -(text.Length - 1) * step * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                if (!map.TryGetValue(text[i], out var on)) continue;
                foreach (char c in on)
                {
                    var s = seg[c - 'a'];
                    var size = s.v ? new Vector3(0.012f, h / 2f, t) : new Vector3(0.012f, t, w);
                    Box(g, "Seg", pos + new Vector3(0f, s.y, z0 + i * step + s.z), size, m);
                }
            }
            NoShadows(g.gameObject);
        }

        // ------------------------------------------------------------ шкаф АРХИВ

        private static void BuildArchiveNiche()
        {
            const float h = 4.5f;
            Floor(geo, "Archive_Floor", 15f, 21f, -2f, 4f, floorMat);
            Ceil(geo, "Archive_Ceiling", 15f, 21f, -2f, 4f, h, niche);
            // Стены ниши — камень нефа: металлический сплав без отражений уходит в чёрное.
            WallX(geo, "Archive_S", -2f, 15f, 21f, h, +1, wallMat);
            WallX(geo, "Archive_N", 4f, 15f, 21f, h, -1, wallMat);
            WallZ(geo, "Archive_E", 21f, -2f, 4f, h, -1, wallMat);

            var cab = Prefab("PF_Archive_Cabinet", new Vector3(19.6f, 0f, 1f), -90f, props);
            if (cab != null)
            {
                foreach (var c in cab.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                Blocker(props, "Cabinet_Collider", new Vector3(19.8f, 1.5f, 1f), new Vector3(1.6f, 3f, 2.6f));
            }
            // Табличка геологов 1987 года: трафарет «АРХИВ» (материал из Art) и насечки поверх.
            Box(props, "Stencil_Plaque", new Vector3(18.85f, 1.6f, 1f), new Vector3(0.02f, 0.35f, 1.0f), M("M_Stencil_Archive"));
            for (int i = 0; i < 12; i++)
                Box(props, "Plaque_Notch", new Vector3(18.83f, 2.0f - (i / 6) * 0.12f, 0.6f + (i % 6) * 0.15f),
                    new Vector3(0.01f, 0.08f, 0.015f), seam);
            // Ровные ряды зарубок на сплаве — «каждое наблюдение».
            for (int row = 0; row < 6; row++)
            for (int i = 0; i < 26; i++)
                Box(props, "Alloy_Notch", new Vector3(20.95f, 0.8f + row * 0.5f, -1.6f + i * 0.2f), new Vector3(0.02f, 0.3f, 0.03f),
                    row % 2 == 0 ? rune : seam);
            Crystals(props, "Crystal_Archive", new Vector3(16f, 0f, -1.6f), new Vector3(0.4f, 1f, 0.5f), 6, 0.6f, crystal);
        }

        // ------------------------------------------------------------ ядро и алтари

        private static void BuildCore()
        {
            // Лестница к ядру: шесть ступеней по 0.25 м.
            for (int i = 0; i < 6; i++)
            {
                float z = 7.25f + i * 0.5f;
                float y = 0.125f + i * 0.25f;
                Solid(geo, "Core_Step_" + i, new Vector3(0f, y * 0.5f + 0.0625f * 0f, z), new Vector3(6f, (i + 1) * 0.25f, 0.5f), stone);
            }
            Solid(geo, "Core_Dais", new Vector3(0f, 0.75f, 12.5f), new Vector3(12f, 1.5f, 6f), stone);
            Box(props, "Dais_Rim", new Vector3(0f, 1.52f, 9.55f), new Vector3(12f, 0.05f, 0.1f), gold);
            Box(props, "Stair_Border_L", new Vector3(-3.2f, 0.9f, 8.6f), new Vector3(0.4f, 1.8f, 3.2f), wallMat, new Vector3(0f, 0f, 0f), true);
            Box(props, "Stair_Border_R", new Vector3(3.2f, 0.9f, 8.6f), new Vector3(0.4f, 1.8f, 3.2f), wallMat, null, true);

            // Ядро: огромная гроздь, вращающиеся осколки над ней.
            Crystals(props, "Core_Crystal", new Vector3(0f, 1.5f, 13.2f), Vector3.up, 14, 3.4f, crystalBright);
            Crystals(props, "Core_Crystal_Ring", new Vector3(0f, 1.5f, 13.2f), Vector3.up, 10, 1.6f, crystal);
            Blocker(logic, "Core_Collider", new Vector3(0f, 4f, 13.4f), new Vector3(4.5f, 5f, 3.2f));
            Box(props, "Core_Plinth", new Vector3(0f, 1.7f, 13.2f), new Vector3(4f, 0.4f, 3f), alloy);

            // Левый алтарь — красный кристалл (end_a), правый — фиолетовый «мозг» (end_b).
            Prefab("PF_Altar_EndA", new Vector3(-6.2f, 0f, 8.6f), 0f, props);
            var right = Prefab("PF_Altar_EndB", new Vector3(6.2f, 0f, 8.6f), 0f, props);
            Crystals(props, "Altar_A_RedCrystal", new Vector3(-6.2f, 2.6f, 8.6f), Vector3.up, 5, 0.6f, altarRed);
            var brain = Group(props, "Altar_B_Brain");
            for (int i = 0; i < 9; i++)
                Ball(brain, "Lobe", new Vector3(6.2f + R(-0.28f, 0.28f), 2.95f + R(-0.1f, 0.18f), 8.6f + R(-0.22f, 0.22f)),
                    new Vector3(R(0.3f, 0.45f), R(0.25f, 0.35f), R(0.35f, 0.5f)), crystal);
            NoShadows(brain.gameObject);

            // Жаровни-лампы смены по бокам лестницы (тёплый свет — люди здесь были).
            foreach (int side in new[] { -1, 1 })
            {
                Cyl(props, "Brazier", new Vector3(side * 4.4f, 0.45f, 9.0f), new Vector3(0.6f, 0.45f, 0.6f), M("M_Z3_Brazier"), null, true);
                Ball(props, "Ember", new Vector3(side * 4.4f, 0.92f, 9.0f), new Vector3(0.45f, 0.15f, 0.45f), lampMat);
            }
        }

        // ------------------------------------------------------------ шкала удержания

        private static void BuildHoldBar()
        {
            var overlay = Object.FindFirstObjectByType<UiOverlay>();
            if (overlay == null) { Debug.LogError("[RebuildChoir] нет UiOverlay — шкала удержания не создана"); return; }
            var old = overlay.transform.Find("HoldBar");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var bar = new GameObject("HoldBar", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            bar.transform.SetParent(overlay.transform, false);
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(320f, 8f);
            rt.anchoredPosition = new Vector2(0f, -70f);
            var bg = bar.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            bg.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bar.transform, false);
            var img = fill.GetComponent<Image>();
            img.color = new Color(0.91f, 0.64f, 0.23f, 0.95f);
            img.raycastTarget = false;

            holdBar = bar.AddComponent<HoldBarUI>();
            Set(holdBar, "group", bar.GetComponent<CanvasGroup>());
            Set(holdBar, "fill", fill.GetComponent<RectTransform>());
        }

        // ------------------------------------------------------------ геймплей

        private static void BuildGameplay()
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            PlacePlayer(new Vector3(0f, 0.1f, -18.6f), 0f);
            Checkpoint(logic, "cp_choir_entry", "z3", new Vector3(0f, 0.05f, -17.8f), 0f, cc);

            Note(logic, "Note_Foreman_Z3", "z3_note_01", "", new Vector3(-1.4f, 0.51f, -16.4f), new Vector3(0f, 25f, 0f));
            Note(logic, "Note_Alibi_Z3", "z3_note_02", "", new Vector3(0.95f, 0.02f, -14.4f), new Vector3(0f, -30f, 0f));
            // Лист лицом к нефу (−X), надпись по горизонтали: u текстуры → +Z, v → вниз (так трафарет читается прямо).
            Note(logic, "Stencil_Archive", "z3_note_03", "read_stencil", new Vector3(18.82f, 1.6f, 1f),
                Quaternion.LookRotation(Vector3.down, Vector3.left).eulerAngles,
                new Vector3(1.0f, 0.012f, 0.35f), "M_Stencil_Archive");

            FlagZone(logic, "Trigger_HeardTruth", "heard_truth", new Vector3(0f, 1.4f, -5f), new Vector3(30f, 3f, 1.2f));
            FlagZone(logic, "FollowedVoice3Trigger", "followed_voice_3", new Vector3(0f, 1.4f, 2.5f), new Vector3(30f, 3f, 1.2f));
            FlagZone(logic, "Trigger_FoundIncubator", "found_incubator", new Vector3(-16f, 1.5f, 1f), new Vector3(1.4f, 3f, 10f));

            var mgrGo = new GameObject("EndingSystem");
            mgrGo.transform.SetParent(logic, false);
            manager = mgrGo.AddComponent<EndingManager>();
            Set(manager, "endingScene", "SC_Ending");
            Set(manager, "voice", Object.FindFirstObjectByType<VoiceDirector>());
            Set(manager, "loadDelay", 3f);

            AltarChoice("AltarChoice_EndA", EndingManager.EndA, new Vector3(-6.2f, 1.45f, 7.9f));
            AltarChoice("AltarChoice_EndB", EndingManager.EndB, new Vector3(6.2f, 1.45f, 7.9f));
        }

        private static void AltarChoice(string name, string endingId, Vector3 pos)
        {
            var go = new GameObject(name, typeof(BoxCollider));
            go.transform.SetParent(logic, true);
            go.transform.position = pos;
            go.GetComponent<BoxCollider>().size = new Vector3(1.6f, 1.6f, 0.4f);
            // луч пропускает невидимые коллайдеры — даём выбору видимую печать на лицевой стороне алтаря
            var face = Box(go.transform, "Seal_Face", pos + new Vector3(0f, 0f, 0.05f), new Vector3(0.9f, 0.9f, 0.02f),
                endingId == EndingManager.EndA ? altarRed : crystal);
            face.transform.SetParent(go.transform, true);
            var choice = go.AddComponent<EndingChoice>();
            Set(choice, "manager", manager);
            Set(choice, "endingId", endingId);
            Set(choice, "prompt", "ui_prompt_hold");   // EndingChoice подменит на ui_prompt_end_a / ui_prompt_end_b
            Set(choice, "holdSeconds", 3f);
            if (holdBar != null)
            {
                var evt = (UnityEvent<float>)typeof(EndingChoice)
                    .GetField("onHoldProgress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .GetValue(choice);
                UnityEventTools.AddPersistentListener(evt, holdBar.SetProgress);
                EditorUtility.SetDirty(choice);
            }
        }

        // ------------------------------------------------------------ свет и пост

        private static void BuildLightAndPost()
        {
            var violet = new Color(0.49f, 0.3f, 1f);
            var warm = new Color(1f, 0.68f, 0.35f);

            Point(lights, "Entry_LastLamp", new Vector3(-0.9f, 0.6f, -18.5f), warm, 0.9f, 4.5f);
            Point(lights, "Entry_Seal_Glow", new Vector3(0f, 2.4f, -14.2f), violet, 1.2f, 5f);
            Point(lights, "Core_Glow", new Vector3(0f, 5.5f, 12.4f), violet, 6f, 26f, true);
            Spot(lights, "Core_Spot", new Vector3(0f, 20f, 6f), new Vector3(0f, 2f, 12.5f), new Color(0.7f, 0.55f, 1f), 8f, 30f, 38f, true);
            Point(lights, "Altar_A_Red", new Vector3(-6.2f, 3.4f, 7.6f), new Color(1f, 0.2f, 0.18f), 2.2f, 6f);
            Point(lights, "Altar_B_Violet", new Vector3(6.2f, 3.4f, 7.6f), violet, 2.2f, 6f);
            Point(lights, "Brazier_L", new Vector3(-4.4f, 1.3f, 9.0f), warm, 1.6f, 6f);
            Point(lights, "Brazier_R", new Vector3(4.4f, 1.3f, 9.0f), warm, 1.6f, 6f);
            Point(lights, "Incubator_Green", new Vector3(-18f, 3f, 1f), new Color(0.35f, 1f, 0.55f), 2.6f, 9f, true);
            Point(lights, "Incubator_Root", new Vector3(-21f, 2f, 5f), violet, 1.2f, 5f);
            Point(lights, "Archive_Cold", new Vector3(17f, 3.5f, 1f), new Color(0.6f, 0.75f, 1f), 3f, 8f);
            Point(lights, "Archive_Cabinet_Fill", new Vector3(17.6f, 2.2f, 1f), new Color(0.7f, 0.8f, 1f), 2.5f, 4f);
            Spot(lights, "Archive_Plaque_Spot", new Vector3(16.2f, 3.9f, 1f), new Vector3(18.85f, 1.6f, 1f), new Color(0.75f, 0.85f, 1f), 4f, 7f, 45f);
            Point(lights, "Nave_Crystal_W1", new Vector3(-13.5f, 2.5f, -9f), violet, 3.2f, 12f);
            Point(lights, "Nave_Crystal_W2", new Vector3(-13.5f, 3f, 11f), violet, 3.2f, 12f);
            Point(lights, "Nave_Crystal_E1", new Vector3(13.5f, 2.5f, -8f), violet, 3.2f, 12f);
            Point(lights, "Nave_Crystal_E2", new Vector3(13.5f, 3f, 10f), violet, 3.2f, 12f);
            Point(lights, "Vault_Glow", new Vector3(0f, 18f, 0f), violet, 4f, 20f);
            // Подсветка пола нефа от кристаллов вдоль прохода — без неё низ собора уходит в чёрное.
            Point(lights, "Nave_Floor_SW", new Vector3(-4.5f, 1.2f, -10f), violet, 1.8f, 9f);
            Point(lights, "Nave_Floor_SE", new Vector3(4.5f, 1.2f, -10f), violet, 1.8f, 9f);
            Point(lights, "Nave_Floor_MW", new Vector3(-4.5f, 1.2f, 0f), violet, 1.8f, 9f);
            Point(lights, "Nave_Floor_ME", new Vector3(4.5f, 1.2f, 0f), violet, 1.8f, 9f);
            Point(lights, "Banners_Fill_W", new Vector3(-4f, 10f, 0f), new Color(0.6f, 0.4f, 1f), 1.4f, 10f);
            Point(lights, "Banners_Fill_E", new Vector3(4f, 10f, 0f), new Color(0.6f, 0.4f, 1f), 1.4f, 10f);

            Atmosphere(new Color(0.12f, 0.085f, 0.19f), 0.028f, new Color(0.11f, 0.085f, 0.16f));
            var profile = Profile($"{ZonesArtDir}/PP_Choir.asset");
            Tune(profile, 0.7f, 16f, 10f, new Color(0.96f, 0.9f, 1f), 0.6f, 0.42f, 0.17f);
            AssignVolume(profile);
        }
    }
}
