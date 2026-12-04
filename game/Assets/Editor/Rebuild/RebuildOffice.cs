using System.Collections.Generic;
using System.Linq;
using DeepBelow.Core;
using DeepBelow.Enemy;
using DeepBelow.Gameplay;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static Jam.EditorTools.Rebuild.ZoneKit;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Контора участка «Пятая вертикаль», собранная с нуля (STORY §8.3, GAME_DESIGN §2.4–2.6, ref_03, ref_06).
    ///
    /// Маршрут (+Z — вглубь):
    ///   Ламповая (стеллаж ламп, жетонная доска: четырнадцать пустых крючков, шкафчик — предохранитель №2)
    ///   → Контора 20×15: стол бригадира с зелёной лампой, телефон без трубки, журнал смены, фото бригады;
    ///     картотека с протоколом; уголок Айгуль с кернами и ключом к насечкам; верстак — предохранитель №1
    ///     («в ящике под верстаком»); сейф Сапарова с кодовым замком — предохранитель №3.
    ///     Код сейфа записан насечками АРХИВА на стальном листе над сейфом: 0-1-5. Объект пятнадцать.
    ///   → Щитовая: три гнезда, рубильник, знак высокого напряжения → power_on, свет, гермозатвор.
    ///   → Галерея 12×35: три кармана тишины (за вагонетками, в нише крепи, за штабелем шпал), Слухач,
    ///     записка Айгуль у ремонтного верстака → арка в Хор.
    /// </summary>
    public static class RebuildOffice
    {
        public const string ScenePath = "Assets/_Project/Scenes/SC_Zone2_Office.unity";
        private const string NavMeshPath = "Assets/_Project/World/Z2/NavMesh_Z2_Gallery_Rebuilt.asset";

        private static Material plaster, concrete, floorWood, woodDark, wood, metal, metalDark, brass, paper, cloth,
            stoneFloor, rock, stone, puddle, crystal, seam, lampMat, yellow, mark, red, green, beam, woodOld, rust;
        private static Transform world, geo, props, lights, logic, gallery, powered;
        private static PowerPuzzle puzzle;
        private static readonly List<Fuse> Fuses = new List<Fuse>();

        [MenuItem("Jam/Rebuild Zones/2 — Контора")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[RebuildOffice] выйди из Play Mode"); return; }
            Rng = new System.Random(2016);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ClearWorld(scene, null);
            UnityEditor.AI.NavMeshBuilder.ClearAllNavMeshes();

            LoadMaterials();
            Fuses.Clear();
            world = Root("World_Z2");
            geo = Group(world, "Geometry");
            props = Group(world, "Props");
            lights = Group(world, "Lights");
            powered = Group(lights, "PoweredLights");
            logic = Root("Gameplay_Z2");
            gallery = Root("Gallery_Nav");

            BuildLampRoom();
            BuildOffice();
            BuildElectrical();
            BuildCipherSafe();
            BuildGallery();
            BuildGameplay();
            BuildLightAndPost();
            BakeNavMesh();

            powered.gameObject.SetActive(false);
            AlibiGhostPass.SetupOpenScene(scene);   // призрак Алиби на репликах Голоса
            Save(scene);
            Debug.Log($"[RebuildOffice] Контора пересобрана: {Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} источников света, "
                      + $"{Fuses.Count} предохранителя");
        }

        private static void LoadMaterials()
        {
            plaster = M("M_Z2_Plaster");
            concrete = M("M_Z2_Concrete");
            floorWood = M("M_Z2_Floor");
            woodDark = M("M_Z2_Wood_Dark");
            wood = M("M_Z2_Wood");
            metal = M("M_Z2_Metal");
            metalDark = M("M_Z2_Metal_Dark");
            brass = M("M_Z2_Brass");
            paper = M("M_Z2_Paper");
            cloth = M("M_Z2_Cloth");
            stoneFloor = M("M_Z2_Stone_Floor");
            rock = M("M_Rock_Cave");
            stone = M("M_Stone_Dark");
            puddle = M("M_Z2_Puddle");
            crystal = M("M_Crystal_Emissive");
            seam = M("M_Crystal_Seam_Emissive");
            lampMat = M("M_Emissive_WarmLamp");
            yellow = M("M_Z2_Yellow");
            mark = M("M_Z2_Mark");
            red = M("M_Emissive_DangerRed");
            green = M("M_Capsule_Glow_Green");
            beam = M("M_Wood_Beam");
            woodOld = M("M_Wood_Mine");
            rust = M("M_Metal_Rust");
        }

        private static float Ri(float a) => R(-a, a);

        private static Light CeilingLamp(Transform parent, string n, Vector3 pos, float intensity, float range, bool flicker = false,
            bool shadows = false)
        {
            var g = Group(props, n);
            Beam(g, "Rod", pos + Vector3.up * 0.6f, pos + Vector3.up * 0.1f, 0.02f, metalDark, false, true);
            var shade = Cyl(g, "Shade", pos + Vector3.up * 0.06f, new Vector3(0.5f, 0.05f, 0.5f), M("M_Z2_Lamp"));
            NoShadows(shade);
            var bulb = Ball(g, "Bulb", pos - Vector3.up * 0.02f, new Vector3(0.14f, 0.14f, 0.14f), lampMat);
            NoShadows(bulb);
            var l = Point(parent, n + "_Light", pos - Vector3.up * 0.15f, new Color(1f, 0.78f, 0.52f), intensity, range, shadows);
            if (flicker) l.gameObject.AddComponent<DeepBelow.World.LampFlicker>();
            return l;
        }

        // ------------------------------------------------------------ ламповая

        private static void BuildLampRoom()
        {
            const float h = 3f;
            Floor(geo, "LampRoom_Floor", -3f, 3f, 0f, 6f, concrete);
            Ceil(geo, "LampRoom_Ceiling", -3f, 3f, 0f, 6f, h, concrete);
            WallZ(geo, "LampRoom_W", -3f, 0f, 6f, h, +1, plaster);
            WallZ(geo, "LampRoom_E", 3f, 0f, 6f, h, -1, plaster);
            WallX(geo, "LampRoom_S", 0f, -3f, 3f, h, +1, plaster);
            WallX(geo, "LampRoom_N_L", 6f, -3f, -1.5f, h, -1, plaster);
            WallX(geo, "LampRoom_N_R", 6f, 1.5f, 3f, h, -1, plaster);
            LintelX(geo, "LampRoom_N_Lintel", 6.5f, -1.5f, 1.5f, 2.4f, h + 0.5f, plaster);

            // Дверь из шахты за спиной — закрыта, герой только что вошёл.
            Box(props, "MineDoor_Back", new Vector3(0f, 1.15f, 0.05f), new Vector3(1.3f, 2.3f, 0.08f), metalDark);
            Box(props, "MineDoor_Wheel", new Vector3(0f, 1.2f, 0.12f), new Vector3(0.4f, 0.4f, 0.04f), rust, new Vector3(0f, 0f, 45f));

            // Стеллаж зарядки ламп (западная стена): ряды касок и аккумуляторов, часть мест пустая.
            var rack = Group(props, "LampRack");
            for (int row = 0; row < 4; row++)
            {
                float y = 0.5f + row * 0.55f;
                Box(rack, "Shelf", new Vector3(-2.75f, y, 3f), new Vector3(0.45f, 0.04f, 4.4f), woodDark, null, true);
                for (int i = 0; i < 9; i++)
                {
                    if (Rng.NextDouble() < 0.4) continue; // пустые гнёзда: четырнадцать не вернулись
                    float z = 1.1f + i * 0.48f;
                    Cyl(rack, "Battery", new Vector3(-2.75f, y + 0.12f, z), new Vector3(0.12f, 0.1f, 0.12f), metalDark);
                    Ball(rack, "Helmet", new Vector3(-2.72f, y + 0.3f, z), new Vector3(0.24f, 0.17f, 0.27f), yellow);
                }
            }
            NoShadows(rack.gameObject);

            // Жетонная доска (восточная стена): жетоны тех, кто наверху. Четырнадцать крючков пусты.
            var board = Group(props, "TokenBoard");
            Box(board, "Board", new Vector3(2.95f, 1.6f, 2.2f), new Vector3(0.05f, 1.1f, 1.8f), woodDark);
            for (int row = 0; row < 6; row++)
            for (int col = 0; col < 8; col++)
            {
                var p = new Vector3(2.91f, 2.0f - row * 0.16f, 1.5f + col * 0.2f);
                Box(board, "Hook", p, new Vector3(0.03f, 0.02f, 0.02f), metal);
                bool empty = row * 8 + col >= 34; // последние четырнадцать
                if (!empty) Cyl(board, "Token", p + new Vector3(-0.01f, -0.05f, 0f), new Vector3(0.07f, 0.006f, 0.07f), brass,
                    new Vector3(0f, 0f, 90f));
            }
            NoShadows(board.gameObject);

            // Шкафчик горняка — внутри предохранитель №2.
            var locker = Group(props, "Locker");
            Box(locker, "Body_Back", new Vector3(2.88f, 1f, 4.6f), new Vector3(0.04f, 2f, 0.6f), metal, null, true);
            Box(locker, "Body_Top", new Vector3(2.62f, 2f, 4.6f), new Vector3(0.55f, 0.04f, 0.6f), metal, null, true);
            Box(locker, "Body_Bottom", new Vector3(2.62f, 0.05f, 4.6f), new Vector3(0.55f, 0.1f, 0.6f), metal, null, true);
            Box(locker, "Body_SideA", new Vector3(2.62f, 1f, 4.3f), new Vector3(0.55f, 2f, 0.03f), metal, null, true);
            Box(locker, "Body_SideB", new Vector3(2.62f, 1f, 4.9f), new Vector3(0.55f, 2f, 0.03f), metal, null, true);
            Box(locker, "Shelf", new Vector3(2.62f, 1.25f, 4.6f), new Vector3(0.5f, 0.03f, 0.56f), metal);
            Box(locker, "Door_Open", new Vector3(2.1f, 1f, 4.15f), new Vector3(0.55f, 1.9f, 0.03f), metal, new Vector3(0f, 55f, 0f));
            Box(locker, "Jacket", new Vector3(2.7f, 1.5f, 4.62f), new Vector3(0.25f, 0.6f, 0.4f), cloth);
            AddFuse(new Vector3(2.55f, 1.31f, 4.6f), "Fuse_Locker");

            // Аварийная лампа над дверью (красная) — единственный свет при входе.
            Box(props, "EmergencyLamp", new Vector3(0f, 2.55f, 0.12f), new Vector3(0.3f, 0.12f, 0.12f), red);
            Rubble(props, new Vector3(-1.8f, 0f, 0.8f), 0.4f, 4, stone);
        }

        // ------------------------------------------------------------ контора

        private static void BuildOffice()
        {
            const float h = 3.2f;
            Floor(geo, "Office_Floor", -10f, 10f, 6f, 21f, floorWood);
            Ceil(geo, "Office_Ceiling", -10f, 10f, 6f, 21f, h, concrete);
            WallX(geo, "Office_S_L", 6f, -10f, -1.5f, h, +1, plaster);
            WallX(geo, "Office_S_R", 6f, 1.5f, 10f, h, +1, plaster);
            LintelX(geo, "Office_S_Lintel", 5.5f, -1.5f, 1.5f, 2.4f, h + 0.5f, plaster);
            WallZ(geo, "Office_W", -10f, 6f, 21f, h, +1, plaster);
            WallZ(geo, "Office_E_S", 10f, 6f, 11f, h, -1, plaster);
            WallZ(geo, "Office_E_N", 10f, 13f, 21f, h, -1, plaster);
            LintelZ(geo, "Office_E_Lintel", 10.5f, 11f, 13f, 2.3f, h + 0.5f, plaster);
            WallX(geo, "Office_N_L", 21f, -10f, -1.4f, h, -1, concrete);
            WallX(geo, "Office_N_R", 21f, 1.4f, 10f, h, -1, concrete);
            LintelX(geo, "Office_N_Lintel", 21.5f, -1.4f, 1.4f, 2.5f, h + 0.5f, concrete);

            // Панели по низу стен, плинтусы, балки потолка.
            foreach (var (a, b, z, side) in new[] { (-10f, -1.5f, 6f, 1), (1.5f, 10f, 6f, 1), (-10f, -1.4f, 21f, -1), (1.4f, 10f, 21f, -1) })
                Box(props, "Wainscot", new Vector3((a + b) * 0.5f, 0.5f, z + side * 0.02f), new Vector3(b - a, 1f, 0.04f), woodDark);
            foreach (var (x, a, b, side) in new[] { (-10f, 6f, 21f, 1), (10f, 6f, 11f, -1), (10f, 13f, 21f, -1) })
                Box(props, "Wainscot", new Vector3(x + side * 0.02f, 0.5f, (a + b) * 0.5f), new Vector3(0.04f, 1f, b - a), woodDark);
            for (float z = 8f; z < 21f; z += 3f)
                Box(props, "CeilingBeam", new Vector3(0f, h - 0.15f, z), new Vector3(20f, 0.3f, 0.25f), beam);

            // ---- стол бригадира (ref_06): лампа с зелёным абажуром, телефон без трубки, журнал, фото, кружка
            var desk = Group(props, "Desk_Foreman");
            Box(desk, "Top", new Vector3(0f, 0.78f, 14f), new Vector3(1.9f, 0.06f, 0.9f), woodDark, null, true);
            Box(desk, "Pedestal_L", new Vector3(-0.72f, 0.38f, 14f), new Vector3(0.42f, 0.76f, 0.85f), woodDark, null, true);
            Box(desk, "Pedestal_R", new Vector3(0.72f, 0.38f, 14f), new Vector3(0.42f, 0.76f, 0.85f), woodDark, null, true);
            Box(desk, "Modesty", new Vector3(0f, 0.45f, 14.4f), new Vector3(1.0f, 0.6f, 0.03f), woodDark);
            Box(desk, "Chair_Seat", new Vector3(0f, 0.46f, 14.9f), new Vector3(0.5f, 0.05f, 0.48f), wood, null, true);
            Box(desk, "Chair_Back", new Vector3(0f, 0.8f, 15.13f), new Vector3(0.5f, 0.6f, 0.04f), wood, new Vector3(-8f, 0f, 0f));
            foreach (var (x, z) in new[] { (-0.22f, 14.7f), (0.22f, 14.7f), (-0.22f, 15.1f), (0.22f, 15.1f) })
                Box(desk, "Chair_Leg", new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), wood);
            // лампа
            Cyl(desk, "Lamp_Base", new Vector3(0.65f, 0.83f, 14.2f), new Vector3(0.18f, 0.02f, 0.18f), brass);
            Beam(desk, "Lamp_Stem", new Vector3(0.65f, 0.84f, 14.2f), new Vector3(0.62f, 1.18f, 14.05f), 0.025f, brass, false, true);
            Cyl(desk, "Lamp_Shade", new Vector3(0.6f, 1.2f, 13.98f), new Vector3(0.3f, 0.07f, 0.18f), green, new Vector3(-18f, 0f, 0f));
            // телефон: корпус, диск, рычаг без трубки, шнур, красный индикатор
            Box(desk, "Phone_Body", new Vector3(-0.5f, 0.86f, 14.1f), new Vector3(0.24f, 0.1f, 0.22f), M("M_Z2_Metal_Dark"));
            Cyl(desk, "Phone_Dial", new Vector3(-0.5f, 0.92f, 14.05f), new Vector3(0.14f, 0.01f, 0.14f), metal, new Vector3(-20f, 0f, 0f));
            Box(desk, "Phone_Cradle", new Vector3(-0.5f, 0.93f, 14.18f), new Vector3(0.22f, 0.02f, 0.03f), metalDark);
            Beam(desk, "Phone_Cord", new Vector3(-0.62f, 0.84f, 14.1f), new Vector3(-0.98f, 0.3f, 14.2f), 0.012f, metalDark, false, true);
            Ball(desk, "Phone_Indicator", new Vector3(-0.39f, 0.9f, 14.0f), new Vector3(0.025f, 0.025f, 0.025f), red);
            // журнал — интерактив ниже; фото бригады; кружка
            Box(desk, "Photo", new Vector3(-0.15f, 0.815f, 13.75f), new Vector3(0.24f, 0.005f, 0.18f), paper, new Vector3(0f, -12f, 0f));
            Box(desk, "Photo_Frame", new Vector3(-0.15f, 0.812f, 13.75f), new Vector3(0.27f, 0.004f, 0.21f), woodDark, new Vector3(0f, -12f, 0f));
            Cyl(desk, "Mug", new Vector3(0.35f, 0.86f, 13.75f), new Vector3(0.08f, 0.05f, 0.08f), M("M_Z2_Metal"));
            Box(desk, "Papers", new Vector3(0.75f, 0.815f, 13.75f), new Vector3(0.22f, 0.01f, 0.3f), paper, new Vector3(0f, 8f, 0f));

            // ---- картотека (запад): протокол в открытом ящике
            var files = Group(props, "FilingCabinets");
            for (int i = 0; i < 4; i++)
            {
                float z = 8.6f + i * 0.75f;
                Box(files, "Cabinet", new Vector3(-9.68f, 0.7f, z), new Vector3(0.6f, 1.4f, 0.7f), metal, null, true);
                for (int d = 0; d < 4; d++)
                    Box(files, "Handle", new Vector3(-9.37f, 0.25f + d * 0.33f, z), new Vector3(0.02f, 0.03f, 0.14f), brass);
            }
            Box(files, "Drawer_Open", new Vector3(-9.1f, 0.92f, 10.85f), new Vector3(0.6f, 0.22f, 0.62f), metal, null, true);
            Box(files, "Folders", new Vector3(-9.1f, 0.99f, 10.85f), new Vector3(0.5f, 0.14f, 0.55f), M("M_Z2_Cloth"));
            Box(files, "Binders_Top", new Vector3(-9.68f, 1.5f, 9.4f), new Vector3(0.4f, 0.2f, 1.2f), paper, new Vector3(0f, 4f, 0f));

            // ---- схема вентиляции на северной стене
            var scheme = Group(props, "VentScheme");
            Box(scheme, "Sheet", new Vector3(-5f, 1.85f, 20.97f), new Vector3(2.4f, 1.3f, 0.02f), paper);
            for (int i = 0; i < 9; i++)
            {
                var a = new Vector3(-6f + R(0f, 2f), 1.35f + R(0f, 1f), 20.955f);
                var b = a + new Vector3(R(-0.6f, 0.6f), R(-0.3f, 0.3f), 0f);
                Beam(scheme, "Line", a, b, 0.012f, mark);
            }
            Box(scheme, "RedMark", new Vector3(-4.3f, 1.55f, 20.955f), new Vector3(0.08f, 0.08f, 0.01f), red);

            // ---- уголок Айгуль (юго-запад): стол с кернами, лупа, ящики образцов
            var lab = Group(props, "Aigul_Corner");
            Box(lab, "Table", new Vector3(-7.4f, 0.8f, 7.2f), new Vector3(2f, 0.06f, 0.9f), wood, null, true);
            foreach (var (x, z) in new[] { (-8.3f, 6.85f), (-6.5f, 6.85f), (-8.3f, 7.55f), (-6.5f, 7.55f) })
                Box(lab, "Leg", new Vector3(x, 0.39f, z), new Vector3(0.06f, 0.78f, 0.06f), wood);
            for (int i = 0; i < 5; i++)
                Cyl(lab, "Core", new Vector3(-8.1f + i * 0.2f, 0.87f, 7.3f), new Vector3(0.08f, 0.22f, 0.08f), i == 3 ? crystal : stone,
                    new Vector3(90f, 0f, 0f));
            Box(lab, "CoreTray", new Vector3(-7.7f, 0.83f, 7.3f), new Vector3(1.1f, 0.03f, 0.5f), woodOld);
            Cyl(lab, "Loupe", new Vector3(-6.7f, 0.9f, 7.05f), new Vector3(0.1f, 0.06f, 0.1f), brass);
            for (int i = 0; i < 3; i++)
                Box(lab, "SampleBox", new Vector3(-9.3f, 0.2f + i * 0.32f, 6.7f), new Vector3(0.55f, 0.3f, 0.4f), woodOld,
                    new Vector3(0f, Ri(6f), 0f), true);

            // ---- верстак (восток, север): тиски, инструмент на стене, ящик под верстаком — предохранитель №1
            var bench = Group(props, "Workbench");
            Box(bench, "Top", new Vector3(9.3f, 0.9f, 17.6f), new Vector3(1f, 0.08f, 2.6f), woodOld, null, true);
            foreach (var z in new[] { 16.4f, 18.8f })
            {
                Box(bench, "Leg", new Vector3(8.9f, 0.43f, z), new Vector3(0.08f, 0.86f, 0.08f), metalDark);
                Box(bench, "Leg", new Vector3(9.7f, 0.43f, z), new Vector3(0.08f, 0.86f, 0.08f), metalDark);
            }
            Box(bench, "Vise", new Vector3(9.1f, 1.02f, 16.7f), new Vector3(0.2f, 0.16f, 0.3f), rust);
            Box(bench, "Pegboard", new Vector3(9.96f, 1.7f, 17.6f), new Vector3(0.03f, 0.9f, 2.4f), woodDark);
            for (int i = 0; i < 7; i++)
                Box(bench, "Tool", new Vector3(9.92f, R(1.4f, 2f), 16.6f + i * 0.32f), new Vector3(0.03f, R(0.2f, 0.45f), 0.05f), metal,
                    new Vector3(Ri(12f), 0f, 0f));
            Box(bench, "UnderBox", new Vector3(9.2f, 0.25f, 17.4f), new Vector3(0.7f, 0.4f, 0.6f), woodOld);
            Box(bench, "UnderBox_Lid", new Vector3(8.82f, 0.48f, 17.4f), new Vector3(0.04f, 0.4f, 0.6f), woodOld, new Vector3(0f, 0f, 35f));
            AddFuse(new Vector3(9.05f, 0.5f, 17.45f), "Fuse_Workbench");
            Cyl(bench, "Canister", new Vector3(9.4f, 0.3f, 19.4f), new Vector3(0.35f, 0.3f, 0.35f), rust, null, true);

            // ---- прочее: буржуйка, вешалка с робой, часы, полки
            Cyl(props, "Stove", new Vector3(-8.8f, 0.45f, 16f), new Vector3(0.6f, 0.45f, 0.6f), metalDark, null, true);
            Beam(props, "StovePipe", new Vector3(-8.8f, 0.9f, 16f), new Vector3(-8.8f, 3.1f, 16f), 0.15f, metalDark, false, true);
            Cyl(props, "CoatStand", new Vector3(-2.6f, 0.9f, 6.6f), new Vector3(0.05f, 0.9f, 0.05f), wood, null, true);
            Box(props, "Coat", new Vector3(-2.6f, 1.35f, 6.75f), new Vector3(0.45f, 0.85f, 0.18f), cloth, new Vector3(0f, 0f, 4f));
            Cyl(props, "Clock", new Vector3(2.5f, 2.4f, 20.97f), new Vector3(0.34f, 0.02f, 0.34f), paper, new Vector3(90f, 0f, 0f));
            Box(props, "Clock_HandH", new Vector3(2.5f, 2.42f, 20.955f), new Vector3(0.02f, 0.1f, 0.005f), mark, new Vector3(0f, 0f, -140f));
            Box(props, "Clock_HandM", new Vector3(2.52f, 2.4f, 20.955f), new Vector3(0.015f, 0.14f, 0.005f), mark, new Vector3(0f, 0f, 120f));
            for (int i = 0; i < 3; i++)
                Box(props, "Shelf_N", new Vector3(6f, 1.3f + i * 0.45f, 20.82f), new Vector3(2.4f, 0.04f, 0.32f), woodDark);
            for (int i = 0; i < 12; i++)
                Box(props, "Binder", new Vector3(5f + i * 0.18f, 1.47f + (i % 3) * 0.45f, 20.82f), new Vector3(0.07f, 0.28f, 0.26f),
                    i % 2 == 0 ? paper : cloth, new Vector3(0f, 0f, Ri(6f)));
            Box(props, "Rug", new Vector3(0f, 0.005f, 13f), new Vector3(3.2f, 0.01f, 2.2f), cloth);

            // Жила просачивается сквозь штукатурку у гермозатвора.
            Box(props, "Crack_Seam", new Vector3(-2.4f, 1.6f, 20.96f), new Vector3(0.05f, 2.2f, 0.02f), seam, new Vector3(0f, 0f, 14f));
            Crystals(props, "Crystal_Office", new Vector3(-2.2f, 0f, 20.5f), Vector3.up, 4, 0.3f, crystal);
        }

        private static void AddFuse(Vector3 pos, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(logic, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(0.07f, 0.09f, 0.07f);
            go.GetComponent<Renderer>().sharedMaterial = M("M_Z2_Brass");
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(3f, 1.6f, 3f);
            var cap = Ball(go.transform, "Glass", pos, new Vector3(0.05f, 0.05f, 0.05f), M("M_Capsule_Glass"));
            cap.transform.SetParent(go.transform, true);
            var fuse = go.AddComponent<Fuse>();
            Set(fuse, "promptId", "ui_prompt_take");
            Fuses.Add(fuse);
        }

        // ------------------------------------------------------------ щитовая

        private static void BuildElectrical()
        {
            const float h = 3f;
            Floor(geo, "Electrical_Floor", 10f, 17f, 9f, 16f, concrete);
            Ceil(geo, "Electrical_Ceiling", 10f, 17f, 9f, 16f, h, concrete);
            WallX(geo, "Electrical_S", 9f, 10f, 17f, h, +1, concrete);
            WallX(geo, "Electrical_N", 16f, 10f, 17f, h, -1, concrete);
            WallZ(geo, "Electrical_E", 17f, 9f, 16f, h, -1, concrete);
            WallZ(geo, "Electrical_W_S", 10f, 9f, 11f, h, +1, concrete);
            WallZ(geo, "Electrical_W_N", 10f, 13f, 16f, h, +1, concrete);

            var panel = Group(props, "PowerPanel_Z2");
            Box(panel, "Cabinet", new Vector3(16.7f, 1.1f, 12.5f), new Vector3(0.5f, 2.2f, 1.8f), M("M_Z2_Metal"), null, true);
            Box(panel, "Face", new Vector3(16.44f, 1.25f, 12.5f), new Vector3(0.03f, 1.6f, 1.5f), metalDark);
            Box(panel, "Gauge_A", new Vector3(16.42f, 1.8f, 12.15f), new Vector3(0.02f, 0.22f, 0.22f), paper);
            Box(panel, "Gauge_B", new Vector3(16.42f, 1.8f, 12.5f), new Vector3(0.02f, 0.22f, 0.22f), paper);
            // знак высокого напряжения: жёлтый ромб и молния
            Box(panel, "HV_Sign", new Vector3(16.42f, 1.8f, 12.95f), new Vector3(0.01f, 0.2f, 0.2f), yellow, new Vector3(45f, 0f, 0f));
            Box(panel, "HV_Bolt", new Vector3(16.41f, 1.8f, 12.95f), new Vector3(0.005f, 0.16f, 0.03f), mark, new Vector3(-25f, 0f, 0f));
            // рубильник
            Box(panel, "Breaker_Base", new Vector3(16.42f, 0.95f, 13.05f), new Vector3(0.04f, 0.4f, 0.16f), metalDark);
            Beam(panel, "Breaker_Lever", new Vector3(16.4f, 0.95f, 13.05f), new Vector3(16.2f, 0.75f, 13.05f), 0.03f, red, false, true);
            // три гнезда и вставленные предохранители (видны по мере вставки)
            var sockets = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                var sp = new Vector3(16.41f, 1.2f, 12.05f + i * 0.3f);
                Box(panel, "Socket", sp, new Vector3(0.02f, 0.2f, 0.12f), mark);
                var vis = Cyl(panel, "Fuse_Inserted_" + i, sp + new Vector3(-0.03f, 0f, 0f), new Vector3(0.06f, 0.08f, 0.06f), brass);
                sockets.Add(vis);
                Ball(panel, "Indicator_Red_" + i, new Vector3(16.42f, 1.5f, 12.05f + i * 0.3f), new Vector3(0.04f, 0.04f, 0.04f), red);
                var g = Ball(powered, "Indicator_Green_" + i, new Vector3(16.415f, 1.5f, 12.05f + i * 0.3f), new Vector3(0.045f, 0.045f, 0.045f), green);
                g.transform.SetParent(powered, true);
            }

            // Интерактив щитка: PowerPuzzle на лицевой панели.
            var puzzleGo = new GameObject("PowerPuzzle", typeof(BoxCollider));
            puzzleGo.transform.SetParent(logic, true);
            puzzleGo.transform.position = new Vector3(16.38f, 1.2f, 12.35f);
            puzzleGo.GetComponent<BoxCollider>().size = new Vector3(0.15f, 0.8f, 1.2f);
            // невидимый коллайдер игнорируется лучом, поэтому вешаем рендер-заглушку внутрь щитка
            var dummy = Box(puzzleGo.transform, "PanelFace_Interact", new Vector3(16.43f, 1.2f, 12.35f), new Vector3(0.01f, 0.5f, 1f), metalDark);
            dummy.transform.SetParent(puzzleGo.transform, true);
            puzzle = puzzleGo.AddComponent<PowerPuzzle>();
            Set(puzzle, "fusesRequired", 3f);
            Set(puzzle, "insertPromptId", "ui_prompt_insert");
            Set(puzzle, "powerFlag", "power_on");
            SetArray(puzzle, "socketVisuals", sockets);

            // Кабельные трассы и мёртвые предохранители в ящике.
            for (int i = 0; i < 4; i++)
                Beam(props, "CableRun", new Vector3(16.95f, 2.2f - i * 0.08f, 9.2f), new Vector3(16.95f, 2.2f - i * 0.08f, 15.8f), 0.04f,
                    metalDark, false, true);
            Box(props, "DeadFuseBox", new Vector3(11f, 0.15f, 15.4f), new Vector3(0.5f, 0.3f, 0.4f), woodOld, null, true);
            for (int i = 0; i < 6; i++)
                Cyl(props, "DeadFuse", new Vector3(10.85f + (i % 3) * 0.12f, 0.33f, 15.3f + (i / 3) * 0.15f), new Vector3(0.05f, 0.06f, 0.05f),
                    stone, new Vector3(0f, 0f, 90f));
            Box(props, "Transformer", new Vector3(11f, 0.7f, 10f), new Vector3(1.2f, 1.4f, 1f), M("M_Z2_Metal_Dark"), null, true);
        }

        // ------------------------------------------------------------ сейф и насечки

        private static void BuildCipherSafe()
        {
            // Сейф Сапарова у западной стены, лицом на восток (+X).
            var safe = Group(logic, "CipherSafe");
            safe.position = new Vector3(-9.45f, 0f, 18.6f);
            Box(safe, "Body_Back", new Vector3(-9.9f, 0.6f, 18.6f), new Vector3(0.06f, 1.2f, 0.9f), metalDark, null, true);
            Box(safe, "Body_Top", new Vector3(-9.55f, 1.17f, 18.6f), new Vector3(0.75f, 0.06f, 0.9f), metalDark, null, true);
            Box(safe, "Body_Bottom", new Vector3(-9.55f, 0.06f, 18.6f), new Vector3(0.75f, 0.12f, 0.9f), metalDark, null, true);
            Box(safe, "Body_SideS", new Vector3(-9.55f, 0.6f, 18.18f), new Vector3(0.75f, 1.2f, 0.06f), metalDark, null, true);
            Box(safe, "Body_SideN", new Vector3(-9.55f, 0.6f, 19.02f), new Vector3(0.75f, 1.2f, 0.06f), metalDark, null, true);
            Box(safe, "Shelf", new Vector3(-9.55f, 0.55f, 18.6f), new Vector3(0.7f, 0.03f, 0.8f), metal);
            Box(safe, "Plinth", new Vector3(-9.5f, 0.02f, 18.6f), new Vector3(0.9f, 0.04f, 1.05f), concrete);

            // Предохранитель №3 внутри: пока дверца закрыта, луч упирается в неё.
            AddFuse(new Vector3(-9.5f, 0.62f, 18.6f), "Fuse_Safe");

            // Дверца на петле (южный край), три диска на лицевой стороне.
            var hinge = new GameObject("Safe_Hinge").transform;
            hinge.SetParent(safe, true);
            hinge.position = new Vector3(-9.15f, 0.6f, 18.15f);
            var door = Box(hinge, "Safe_Door", new Vector3(-9.15f, 0.6f, 18.6f), new Vector3(0.06f, 1.08f, 0.88f), M("M_Z2_Metal"), null, true);
            door.transform.SetParent(hinge, true);
            var handle = Cyl(hinge, "Safe_Handle", new Vector3(-9.1f, 0.45f, 18.9f), new Vector3(0.04f, 0.08f, 0.04f), brass,
                new Vector3(0f, 0f, 90f));
            handle.transform.SetParent(hinge, true);
            var plate = Box(hinge, "Safe_Plate", new Vector3(-9.115f, 0.85f, 18.6f), new Vector3(0.01f, 0.22f, 0.62f), brass);
            plate.transform.SetParent(hinge, true);

            var lockGo = new GameObject("CipherLock");
            lockGo.transform.SetParent(safe, true);
            var cipher = lockGo.AddComponent<CipherLock>();
            var wheels = new List<Object>();
            int[] start = { 3, 7, 2 };
            for (int i = 0; i < 3; i++)
            {
                var wp = new Vector3(-9.08f, 0.85f, 18.4f + i * 0.2f);
                var wheelGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheelGo.name = "Wheel_" + i;
                wheelGo.transform.SetParent(hinge, true);
                wheelGo.transform.position = wp;
                wheelGo.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                wheelGo.transform.localScale = new Vector3(0.15f, 0.025f, 0.15f);
                wheelGo.GetComponent<Renderer>().sharedMaterial = metal;
                Object.DestroyImmediate(wheelGo.GetComponent<Collider>());
                var wbox = wheelGo.AddComponent<BoxCollider>();
                wbox.size = new Vector3(1.2f, 4f, 1.2f);
                var notch = Box(wheelGo.transform, "Notch", wp + new Vector3(0.03f, 0.06f, 0f), new Vector3(0.01f, 0.02f, 0.01f), mark);
                notch.transform.SetParent(wheelGo.transform, true);
                var label = Label(hinge, "Digit_" + i, start[i].ToString(), wp + new Vector3(0.035f, 0f, 0f), new Vector3(0f, -90f, 0f),
                    0.07f, new Color(0.95f, 0.9f, 0.75f));
                label.transform.SetParent(hinge, true);
                var wheel = wheelGo.AddComponent<CipherWheel>();
                Set(wheel, "owner", cipher);
                Set(wheel, "digitLabel", label);
                Set(wheel, "value", start[i]);
                wheels.Add(wheel);
            }
            SetArray(cipher, "wheels", wheels);
            SetInts(cipher, "code", new[] { 0, 1, 5 });
            Set(cipher, "doorHinge", hinge);
            Set(cipher, "openAngle", 105f);
            Set(cipher, "flagOnOpen", "solved_cipher");
            var glow = Point(safe, "Safe_InnerGlow", new Vector3(-9.6f, 0.9f, 18.6f), new Color(0.49f, 0.3f, 1f), 0.6f, 1.6f);
            SetArray(cipher, "revealOnOpen", new List<Object> { glow.gameObject });

            // Стальной лист над сейфом: насечки АРХИВА, три ряда (объект — реакция — вывод).
            // Ключ Айгуль: круг = 0, вертикальная = 1, четыре вертикальных с косой = 5.
            var tally = Group(props, "ArchiveTally_Safe");
            Box(tally, "SteelSheet", new Vector3(-9.96f, 2.05f, 18.6f), new Vector3(0.03f, 1.2f, 1.3f), rust);
            float x = -9.935f;
            // ряд 1 — ноль: кольцо из восьми зарубок
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Box(tally, "Ring", new Vector3(x, 2.45f + Mathf.Sin(a) * 0.11f, 18.6f + Mathf.Cos(a) * 0.11f),
                    new Vector3(0.012f, 0.025f, 0.08f), seam, new Vector3(-a * Mathf.Rad2Deg + 90f, 0f, 0f));
            }
            // ряд 2 — единица
            Box(tally, "One", new Vector3(x, 2.05f, 18.6f), new Vector3(0.012f, 0.22f, 0.03f), seam);
            // ряд 3 — пять: четыре вертикальных и косая
            for (int i = 0; i < 4; i++)
                Box(tally, "Five", new Vector3(x, 1.66f, 18.45f + i * 0.1f), new Vector3(0.012f, 0.22f, 0.03f), seam);
            Box(tally, "Five_Slash", new Vector3(x - 0.004f, 1.66f, 18.6f), new Vector3(0.012f, 0.03f, 0.48f), seam, new Vector3(-28f, 0f, 0f));
            // разделители рядов — как на камне в Штольне
            Box(tally, "Rule", new Vector3(x, 2.25f, 18.6f), new Vector3(0.01f, 0.01f, 1.0f), mark);
            Box(tally, "Rule", new Vector3(x, 1.86f, 18.6f), new Vector3(0.01f, 0.01f, 1.0f), mark);
            NoShadows(tally.gameObject);
        }

        // ------------------------------------------------------------ галерея

        private static void BuildGallery()
        {
            const float h = 3.2f;
            var gg = Group(gallery, "Geometry");

            // Тамбур за гермозатвором.
            Floor(gg, "Lock_Floor", -1.6f, 1.6f, 21f, 24f, concrete);
            Ceil(geo, "Lock_Ceiling", -1.6f, 1.6f, 21f, 24f, 2.6f, concrete);
            WallZ(gg, "Lock_W", -1.6f, 21f, 24f, 2.6f, +1, concrete);
            WallZ(gg, "Lock_E", 1.6f, 21f, 24f, 2.6f, -1, concrete);

            Floor(gg, "Gallery_Floor", -6f, 6f, 24f, 59f, stoneFloor);
            Ceil(geo, "Gallery_Ceiling", -6f, 6f, 24f, 59f, h, rock);
            WallX(gg, "Gallery_S_L", 24f, -6f, -1.6f, h, +1, rock);
            WallX(gg, "Gallery_S_R", 24f, 1.6f, 6f, h, +1, rock);
            LintelX(geo, "Gallery_S_Lintel", 23.5f, -1.6f, 1.6f, 2.6f, h + 0.5f, rock);
            WallZ(gg, "Gallery_W", -6f, 24f, 59f, h, +1, rock);
            WallZ(gg, "Gallery_E_S", 6f, 24f, 39f, h, -1, rock);
            WallZ(gg, "Gallery_E_N", 6f, 41.6f, 59f, h, -1, rock);
            LintelZ(geo, "Gallery_E_NicheLintel", 6.5f, 39f, 41.6f, 2.4f, h + 0.5f, rock);
            WallX(gg, "Gallery_N_L", 59f, -6f, -1.6f, h, -1, rock);
            WallX(gg, "Gallery_N_R", 59f, 1.6f, 6f, h, -1, rock);
            LintelX(geo, "Gallery_N_Lintel", 59.5f, -1.6f, 1.6f, 2.8f, h + 0.5f, rock);

            // Карман №2 — ниша крепи в восточной стене.
            Floor(gg, "Niche_Floor", 6f, 8.2f, 39f, 41.6f, stoneFloor);
            Ceil(geo, "Niche_Ceiling", 6f, 8.2f, 39f, 41.6f, 2.4f, rock);
            WallX(gg, "Niche_S", 39f, 6f, 8.2f, 2.4f, +1, rock);
            WallX(gg, "Niche_N", 41.6f, 6f, 8.2f, 2.4f, -1, rock);
            WallZ(gg, "Niche_E", 8.2f, 39f, 41.6f, 2.4f, -1, rock);
            foreach (float z in new[] { 39.3f, 41.3f })
            {
                Solid(gg, "Niche_Post", new Vector3(6.15f, 1.15f, z), new Vector3(0.22f, 2.3f, 0.22f), beam);
            }
            Box(props, "Niche_Cap", new Vector3(6.15f, 2.3f, 40.3f), new Vector3(0.26f, 0.24f, 2.4f), beam);
            for (int i = 0; i < 4; i++)
                Box(props, "Niche_Board", new Vector3(8.1f, 0.4f + i * 0.5f, 40.3f), new Vector3(0.05f, 0.25f, 2.4f), woodOld);

            // Тамбур-портал в Хор: короткий коридор за аркой.
            Floor(gg, "ChoirLink_Floor", -1.6f, 1.6f, 59f, 64f, stoneFloor);
            Ceil(geo, "ChoirLink_Ceiling", -1.6f, 1.6f, 59f, 64f, 2.8f, rock);
            WallZ(gg, "ChoirLink_W", -1.6f, 59f, 64f, 2.8f, +1, rock);
            WallZ(gg, "ChoirLink_E", 1.6f, 59f, 64f, 2.8f, -1, rock);
            WallX(gg, "ChoirLink_End", 64f, -1.6f, 1.6f, 2.8f, -1, rock);

            var skin = Group(world, "RockSkin");
            var avoid = new List<Vector3> { new Vector3(6f, 1.2f, 40.3f), new Vector3(6f, 1f, 53f) };
            RockSkin(skin, new Vector3(-6f, 0, 24f), new Vector3(-6f, 0, 59f), Vector3.right, h, rock, avoid);
            RockSkin(skin, new Vector3(6f, 0, 24f), new Vector3(6f, 0, 39f), Vector3.left, h, stone, avoid);
            RockSkin(skin, new Vector3(6f, 0, 41.6f), new Vector3(6f, 0, 59f), Vector3.left, h, rock, avoid);
            RockSkin(skin, new Vector3(-6f, 0, 59f), new Vector3(-1.6f, 0, 59f), Vector3.back, h, rock);
            RockSkin(skin, new Vector3(1.6f, 0, 59f), new Vector3(6f, 0, 59f), Vector3.back, h, rock);
            RockSkin(skin, new Vector3(-6f, 0, 24f), new Vector3(-1.6f, 0, 24f), Vector3.forward, h, stone);
            RockSkin(skin, new Vector3(1.6f, 0, 24f), new Vector3(6f, 0, 24f), Vector3.forward, h, stone);
            CeilingSkin(skin, -6f, 6f, 24f, 59f, h, rock, 1.6f);

            // Крепь аркой каждые 5 м, рельсы по центру, кабель, лужи.
            for (float z = 27f; z < 58f; z += 5f)
            {
                var c = Group(props, $"GalleryCrib_{z:0}");
                Solid(gallery, "Post_L", new Vector3(-5.6f, 1.5f, z), new Vector3(0.26f, 3f, 0.26f), beam);
                Solid(gallery, "Post_R", new Vector3(5.6f, 1.5f, z), new Vector3(0.26f, 3f, 0.26f), beam);
                Box(c, "Cap", new Vector3(0f, h - 0.18f, z), new Vector3(11.6f, 0.28f, 0.3f), beam);
                Beam(c, "Brace_L", new Vector3(-5.6f, 2.3f, z), new Vector3(-4.6f, 3.0f, z), 0.14f, woodOld);
                Beam(c, "Brace_R", new Vector3(5.6f, 2.3f, z), new Vector3(4.6f, 3.0f, z), 0.14f, woodOld);
            }
            var rails = Group(props, "GalleryRails");
            Box(rails, "Rail_L", new Vector3(-0.36f, 0.09f, 41.5f), new Vector3(0.06f, 0.08f, 35f), M("M_Metal_Rust"));
            Box(rails, "Rail_R", new Vector3(0.36f, 0.09f, 41.5f), new Vector3(0.06f, 0.08f, 35f), M("M_Metal_Rust"));
            for (float z = 24.4f; z < 59f; z += 0.7f)
                Box(rails, "Sleeper", new Vector3(Ri(0.03f), 0.03f, z), new Vector3(1.05f, 0.07f, 0.2f), woodOld, new Vector3(0f, Ri(2.5f), 0f));
            NoShadows(rails.gameObject);
            for (float z = 26f; z < 58f; z += R(2.5f, 4f))
                Puddle(props, new Vector3(R(-4.5f, 4.5f), 0f, z), R(0.8f, 1.8f), R(0.6f, 1.4f), puddle);
            Beam(props, "Cable_Gallery", new Vector3(5.3f, 2.9f, 24.5f), new Vector3(5.3f, 2.75f, 58.5f), 0.04f, metalDark, false, true);

            // Карман №1 — за двумя вагонетками у западной стены.
            GalleryCart(new Vector3(-4.3f, 0f, 30f));
            GalleryCart(new Vector3(-4.3f, 0f, 31.9f));

            // Карман №3 — за штабелем шпал у западной стены.
            for (int layer = 0; layer < 6; layer++)
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-3.9f + (layer % 2) * 0.05f, 0.11f + layer * 0.22f, 49.2f + i * 0.5f + (layer % 2) * 0.1f);
                Solid(gallery, "Sleeper_Stack", p, new Vector3(1.0f, 0.2f, 0.42f), woodOld, new Vector3(0f, 90f + Ri(4f), 0f));
            }
            Solid(gallery, "Sleeper_Stack_Long", new Vector3(-3.85f, 0.75f, 49.7f), new Vector3(0.6f, 1.5f, 2.6f), woodOld);

            // Ремонтный верстак у восточной стены — записка Айгуль (z2_note_03).
            var rb = Group(props, "RepairBench");
            Solid(gallery, "RepairBench_Top", new Vector3(5.4f, 0.88f, 53f), new Vector3(0.9f, 0.08f, 2f), woodOld);
            foreach (var z in new[] { 52.15f, 53.85f })
            {
                Box(rb, "Leg", new Vector3(5.05f, 0.42f, z), new Vector3(0.07f, 0.84f, 0.07f), metalDark);
                Box(rb, "Leg", new Vector3(5.75f, 0.42f, z), new Vector3(0.07f, 0.84f, 0.07f), metalDark);
            }
            Box(rb, "Lantern_Broken", new Vector3(5.6f, 1.0f, 52.4f), new Vector3(0.18f, 0.22f, 0.18f), rust, new Vector3(0f, 0f, 80f));
            Box(rb, "Wrench", new Vector3(5.3f, 0.93f, 53.5f), new Vector3(0.05f, 0.02f, 0.35f), M("M_Z2_Metal"), new Vector3(0f, 30f, 0f));

            // Арка в Хор: массивные каменные пяты, кристаллы сквозь кладку.
            var arch = Group(props, "ChoirArch");
            Box(arch, "Pier_L", new Vector3(-2.1f, 1.6f, 58.7f), new Vector3(1f, 3.2f, 0.6f), stone);
            Box(arch, "Pier_R", new Vector3(2.1f, 1.6f, 58.7f), new Vector3(1f, 3.2f, 0.6f), stone);
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.PI * i / 8f;
                Box(arch, "Voussoir", new Vector3(Mathf.Cos(a) * 1.9f, 2.6f + Mathf.Sin(a) * 0.55f, 58.65f),
                    new Vector3(0.45f, 0.35f, 0.7f), stone, new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
            }
            Crystals(props, "Crystal_Arch_L", new Vector3(-2.7f, 0f, 58.3f), new Vector3(0.3f, 1f, -0.3f), 7, 0.5f, crystal);
            Crystals(props, "Crystal_Arch_R", new Vector3(2.8f, 0.2f, 58.3f), new Vector3(-0.3f, 1f, -0.3f), 6, 0.45f, crystal);
            Crystals(props, "Crystal_Arch_Top", new Vector3(0.6f, 3.1f, 58.4f), Vector3.down, 5, 0.35f, crystal);
            for (int i = 0; i < 5; i++)
                Box(props, "Seam_Gallery", new Vector3(-5.96f, R(0.8f, 2.4f), 34f + i * 5f), new Vector3(0.04f, 0.07f, R(1.5f, 3f)), seam,
                    new Vector3(Ri(12f), 0f, 0f));

            // Гермозатвор: рама и предупреждающий щит.
            Box(props, "Blast_Frame_L", new Vector3(-1.5f, 1.3f, 21.1f), new Vector3(0.2f, 2.6f, 0.4f), metalDark);
            Box(props, "Blast_Frame_R", new Vector3(1.5f, 1.3f, 21.1f), new Vector3(0.2f, 2.6f, 0.4f), metalDark);
            Box(props, "Blast_Frame_Top", new Vector3(0f, 2.6f, 21.1f), new Vector3(3.2f, 0.2f, 0.4f), metalDark);
            for (int i = 0; i < 6; i++)
                Box(props, "Hazard", new Vector3(-1.25f + i * 0.5f, 2.6f, 20.88f), new Vector3(0.25f, 0.18f, 0.01f), i % 2 == 0 ? yellow : mark,
                    new Vector3(0f, 0f, 35f));
        }

        private static void GalleryCart(Vector3 pos)
        {
            var g = Group(props, "GalleryCart");
            Box(g, "Body", pos + new Vector3(0f, 0.8f, 0f), new Vector3(1.0f, 0.75f, 1.6f), M("M_Metal_Rust"));
            Box(g, "Rim", pos + new Vector3(0f, 1.19f, 0f), new Vector3(1.08f, 0.05f, 1.68f), metalDark);
            Ball(g, "Ore", pos + new Vector3(0f, 1.15f, 0f), new Vector3(0.9f, 0.3f, 1.45f), stone);
            foreach (var (x, z) in new[] { (-0.4f, 0.5f), (0.4f, 0.5f), (-0.4f, -0.5f), (0.4f, -0.5f) })
                Cyl(g, "Wheel", pos + new Vector3(x, 0.24f, z), new Vector3(0.44f, 0.04f, 0.44f), metalDark, new Vector3(0f, 0f, 90f));
            Blocker(gallery, "Cart_Collider", pos + new Vector3(0f, 0.65f, 0f), new Vector3(1.1f, 1.3f, 1.75f));
        }

        // ------------------------------------------------------------ геймплей

        private static void BuildGameplay()
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            PlacePlayer(new Vector3(0f, 0.1f, 1.3f), 0f);

            Note(logic, "Journal_Z2", "z2_note_01", "read_journal", new Vector3(0.1f, 0.82f, 13.85f), new Vector3(0f, 6f, 0f),
                new Vector3(0.42f, 0.03f, 0.3f), "M_Z2_Paper");
            Note(logic, "Protocol_Z2", "z2_note_02", "read_protocol", new Vector3(-9.05f, 1.07f, 10.85f), new Vector3(0f, 80f, 0f),
                new Vector3(0.22f, 0.01f, 0.3f));
            Note(logic, "CipherKey_Aigul", "z2_note_04", "", new Vector3(-7.2f, 0.84f, 7.05f), new Vector3(0f, -14f, 0f));
            Note(logic, "Note_Aigul_Z2", "z2_note_03", "read_note_2", new Vector3(5.35f, 0.93f, 53.2f), new Vector3(0f, 20f, 0f));

            foreach (var f in Fuses) Set(f, "puzzle", puzzle);
            SetArray(puzzle, "fuses", Fuses.Cast<Object>().ToList());
            var onPowered = (UnityEngine.Events.UnityEvent)typeof(PowerPuzzle)
                .GetField("onPowered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(puzzle);
            UnityEventTools.AddBoolPersistentListener(onPowered, powered.gameObject.SetActive, true);
            EditorUtility.SetDirty(puzzle);

            // Гермозатвор: тяжёлая стальная створка, открывается только с питанием. Скрип слышит Слухач.
            var hinge = new GameObject("BlastDoor_Hinge").transform;
            hinge.SetParent(logic, true);
            hinge.position = new Vector3(-1.3f, 0f, 21.2f);
            var leaf = Box(hinge, "BlastDoor_Leaf", new Vector3(0f, 1.25f, 21.2f), new Vector3(2.6f, 2.5f, 0.16f), metalDark, null, true);
            leaf.transform.SetParent(hinge, true);
            var wheel = Cyl(hinge, "BlastDoor_Wheel", new Vector3(0.4f, 1.25f, 21.1f), new Vector3(0.5f, 0.03f, 0.5f), M("M_Metal_Rust"),
                new Vector3(90f, 0f, 0f));
            wheel.transform.SetParent(hinge, true);
            for (int i = 0; i < 3; i++)
            {
                var r = Box(hinge, "Rib", new Vector3(0f, 0.5f + i * 0.75f, 21.1f), new Vector3(2.5f, 0.08f, 0.04f), M("M_Metal_Rust"));
                r.transform.SetParent(hinge, true);
            }
            // Door ищется лучом через GetComponentInParent — компонент на петле, створка — её ребёнок.
            var door = hinge.gameObject.AddComponent<Door>();
            Set(door, "hinge", hinge);
            Set(door, "openAngle", -100f);
            Set(door, "openTime", 2.4f);
            Set(door, "promptId", "ui_prompt_open");
            Set(door, "requiredFlag", "power_on");
            Set(door, "openNoise", 2.5f);
            Set(door, "impulseDuration", 1.5f);

            FlagZone(logic, "FollowedVoice2Trigger", "followed_voice_2", new Vector3(8.2f, 1.1f, 17.6f), new Vector3(2.4f, 2.2f, 3.4f));
            FlagZone(logic, "MetListenerTrigger", "met_listener", new Vector3(0f, 1.2f, 25.5f), new Vector3(11.5f, 2.4f, 1.2f));

            Checkpoint(logic, "cp_office_desk", "z2", new Vector3(0f, 0.05f, 2.2f), 0f, cc);
            Checkpoint(logic, "cp_gallery_entry", "z2", new Vector3(0f, 0.05f, 22.6f), 0f, cc);

            var portalGo = new GameObject("Portal_ToChoir", typeof(BoxCollider));
            portalGo.transform.SetParent(logic, true);
            portalGo.transform.position = new Vector3(0f, 1.2f, 62.2f);
            var pbox = portalGo.GetComponent<BoxCollider>();
            pbox.isTrigger = true;
            pbox.size = new Vector3(3f, 2.4f, 1.6f);
            var portal = portalGo.AddComponent<ScenePortal>();
            Set(portal, "sceneName", "SC_Zone3_Choir");
            Set(portal, "requireFlag", "");
            Set(portal, "fadeSeconds", 0.9f);

            // Слухач: стоит посреди галереи, лицом ко входу. Слышит шаги, двери, щелчок фонаря.
            var listener = Object.FindFirstObjectByType<ListenerAI>(FindObjectsInactive.Include);
            if (listener != null)
            {
                listener.transform.root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                listener.transform.SetPositionAndRotation(new Vector3(0.4f, 0f, 44f), Quaternion.Euler(0f, 180f, 0f));
                var emitters = new List<Object>();
                var doorNoise = hinge.gameObject.AddComponent<NoiseEmitter>();
                emitters.Add(doorNoise);
                SetArray(listener, "worldEmitters", emitters);
            }
            else Debug.LogError("[RebuildOffice] Слухач не найден в сцене — проверь SC_Zone2_Office");
        }

        // ------------------------------------------------------------ свет и пост

        private static void BuildLightAndPost()
        {
            var violet = new Color(0.49f, 0.3f, 1f);
            var warm = new Color(1f, 0.74f, 0.45f);

            // Без питания: аварийная красная у входа, зелёная лампа на столе (резервная линия телефона жива).
            Point(lights, "Emergency_Red", new Vector3(0f, 2.4f, 0.5f), new Color(1f, 0.18f, 0.12f), 0.9f, 5f);
            Point(lights, "DeskLamp", new Vector3(0.6f, 1.05f, 13.95f), new Color(0.75f, 1f, 0.6f), 1.6f, 4.5f, true);
            Point(lights, "Aigul_Core_Glow", new Vector3(-7.5f, 1.1f, 7.3f), violet, 0.5f, 2f);
            Point(lights, "Office_Crack_Glow", new Vector3(-2.2f, 1f, 20.3f), violet, 0.9f, 3.5f);
            CeilingLamp(lights, "Electrical_Dying", new Vector3(13.5f, 2.6f, 12.5f), 2.0f, 8f, true);

            // С питанием (power_on): потолочные лампы конторы, щитовой, ламповой.
            CeilingLamp(powered, "Office_Lamp_A", new Vector3(-5f, 2.6f, 10f), 1.4f, 8f);
            CeilingLamp(powered, "Office_Lamp_B", new Vector3(5f, 2.6f, 10f), 1.4f, 8f);
            CeilingLamp(powered, "Office_Lamp_C", new Vector3(-5f, 2.6f, 17f), 1.4f, 8f);
            CeilingLamp(powered, "Office_Lamp_D", new Vector3(5f, 2.6f, 17f), 1.2f, 8f, true);
            CeilingLamp(powered, "LampRoom_Lamp", new Vector3(0f, 2.5f, 3f), 1.1f, 6f);
            Point(powered, "Blast_Warning", new Vector3(0f, 2.3f, 20.6f), new Color(1f, 0.6f, 0.15f), 1.2f, 4f);

            // Галерея: фонари на крепи — редкие и тусклые, середина тёмная (там Слухач).
            MineLamp(lights, "Gallery_Lamp_Entry", new Vector3(-5.2f, 2.4f, 27f), 1.8f, 8f, false);
            MineLamp(lights, "Gallery_Lamp_Cart", new Vector3(-5.2f, 2.4f, 32f), 0.9f, 6f, true);
            MineLamp(lights, "Gallery_Lamp_Niche", new Vector3(5.2f, 2.3f, 42f), 0.8f, 5.5f, false);
            MineLamp(lights, "Gallery_Lamp_Bench", new Vector3(5.2f, 2.4f, 52f), 1.5f, 7f, true);
            Point(lights, "Gallery_Vein_A", new Vector3(-5.5f, 1.6f, 39f), violet, 0.8f, 4f);
            Point(lights, "Gallery_Vein_B", new Vector3(-5.5f, 1.6f, 49f), violet, 0.8f, 4f);
            Point(lights, "Arch_Glow", new Vector3(0f, 2f, 58f), violet, 2.2f, 8f, true);
            Point(lights, "ChoirLink_Glow", new Vector3(0f, 1.6f, 63f), violet, 1.6f, 5f);

            Atmosphere(new Color(0.078f, 0.075f, 0.102f), 0.05f, new Color(0.04f, 0.036f, 0.045f));
            var profile = Profile($"{ZonesArtDir}/PP_Office.asset");
            Tune(profile, 0.35f, 12f, -6f, new Color(1f, 0.94f, 0.86f), 0.3f, 0.36f, 0.15f);
            AssignVolume(profile);
        }

        // ------------------------------------------------------------ навмеш галереи

        private static void BakeNavMesh()
        {
            // Старая поверхность из Gallery_35x12 (корень сохраняется ради Слухача) держит навмеш прямо в сцене:
            // NavMeshData вне ассета пишется только бинарно, и из-за неё вся сцена сохранялась бинарной.
            // Навмеш Слухачу теперь даёт только Gallery_Nav.
            foreach (var old in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(old);
            var surface = gallery.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            if (surface.navMeshData == null) { Debug.LogError("[RebuildOffice] навмеш не построился"); return; }
            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
            EditorUtility.SetDirty(surface);
        }
    }
}
