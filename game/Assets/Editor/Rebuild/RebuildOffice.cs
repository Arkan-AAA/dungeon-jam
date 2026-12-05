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
        private static readonly List<GameObject> NoiseTraps = new List<GameObject>();

        [MenuItem("Jam/Rebuild Zones/2 — Контора")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[RebuildOffice] выйди из Play Mode"); return; }
            Rng = new System.Random(2016);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ClearWorld(scene, null);
            UnityEditor.AI.NavMeshBuilder.ClearAllNavMeshes();
            StripOldGallery();

            LoadMaterials();
            Fuses.Clear();
            NoiseTraps.Clear();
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
            AlibiGhostPass.SetupOpenScene(scene);   // призрак Кайрата на репликах Голоса
            WorldTextDepthPass.SetupOpenScene();   // надписи не просвечивают сквозь стены
            MovingPartsPass.SetupOpenScene();     // двери, сейф, диски и обвал должны двигаться
            Save(scene);
            Debug.Log($"[RebuildOffice] Контора пересобрана: {Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} источников света, "
                      + $"{Fuses.Count} предохранителя");
        }

        /// <summary>
        /// Корень Слухача (Gallery_35x12) переживает ClearWorld целиком, а с ним — старая галерея: стены, потолок 2.9 м,
        /// северная стена на z 55, рельсы, вагонетка. Она стоит внутри новой и перекрывает обход. Оставляем только
        /// самого Слухача и CatchRespawner; чекпоинт и флаг «met_listener» генератор ставит заново.
        /// </summary>
        private static void StripOldGallery()
        {
            var listener = Object.FindFirstObjectByType<ListenerAI>(FindObjectsInactive.Include);
            if (listener == null) return;
            var root = listener.transform.root;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                if (listener.transform.IsChildOf(child)) continue;
                if (child.GetComponentInChildren<DeepBelow.Core.CatchRespawner>(true) != null) continue;
                Object.DestroyImmediate(child.gameObject);
            }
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
            Beam(g, "Rod", pos + Vector3.up * 0.95f, pos + Vector3.up * 0.1f, 0.02f, metalDark, false, true);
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

        // ------------------------------------------------------------ контора: исследовательский сектор

        private const float OfficeH = 3.6f;

        /// <summary>Табличка на стене: светлая жесть с тёмной надписью и рамкой. normal — куда смотрит лицо.</summary>
        private static void Sign(Transform p, string n, string text, Vector3 pos, Vector3 normal, float w, float h, float size,
            bool hazard = false)
        {
            var g = Group(p, n);
            var rot = Quaternion.LookRotation(-normal);
            var euler = rot.eulerAngles;
            Box(g, "Plate", pos, Vector3.Scale(new Vector3(w, h, 0.02f), Vector3.one), hazard ? yellow : M("M_Paper_Note"), euler);
            Box(g, "Frame", pos - normal * 0.006f, new Vector3(w + 0.06f, h + 0.06f, 0.012f), metalDark, euler);
            Label(g, "Text", text, pos + normal * 0.016f, euler, size, new Color(0.08f, 0.07f, 0.06f));
            NoShadows(g.gameObject);
        }

        /// <summary>Скрещённые кайла — знак горняков (на кружках, табличках, вагонетках).</summary>
        private static void Hammers(Transform p, Vector3 c, Vector3 normal, float s, Material m)
        {
            var right = Vector3.Cross(Vector3.up, normal).normalized;
            Beam(p, "Hammer_A", c - right * s * 0.5f - Vector3.up * s * 0.5f, c + right * s * 0.5f + Vector3.up * s * 0.5f, s * 0.12f, m);
            Beam(p, "Hammer_B", c + right * s * 0.5f - Vector3.up * s * 0.5f, c - right * s * 0.5f + Vector3.up * s * 0.5f, s * 0.12f, m);
            Box(p, "Head_A", c + right * s * 0.45f + Vector3.up * s * 0.45f, new Vector3(s * 0.4f, s * 0.12f, s * 0.12f), m,
                Quaternion.LookRotation(-normal).eulerAngles + new Vector3(0f, 0f, -45f));
            Box(p, "Head_B", c - right * s * 0.45f + Vector3.up * s * 0.45f, new Vector3(s * 0.4f, s * 0.12f, s * 0.12f), m,
                Quaternion.LookRotation(-normal).eulerAngles + new Vector3(0f, 0f, 45f));
        }

        /// <summary>Колпак с образцом кристалла: подставка, стекло, кристалл, слабое свечение.</summary>
        private static void BellJar(Transform p, Vector3 pos, float s = 1f)
        {
            var g = Group(p, "BellJar");
            Cyl(g, "Base", pos + Vector3.up * 0.02f * s, new Vector3(0.24f, 0.02f, 0.24f) * s, woodDark);
            Crystals(g, "Sample", pos + Vector3.up * 0.04f * s, Vector3.up, 4, 0.12f * s, crystal);
            Cyl(g, "Glass", pos + Vector3.up * 0.15f * s, new Vector3(0.2f, 0.13f, 0.2f) * s, M("M_Capsule_Glass"));
            Ball(g, "Dome", pos + Vector3.up * 0.28f * s, new Vector3(0.2f, 0.12f, 0.2f) * s, M("M_Capsule_Glass"));
            Point(lights, "BellJar_Glow", pos + Vector3.up * 0.2f * s, new Color(0.55f, 0.3f, 1f), 0.35f, 1.4f);
        }

        /// <summary>Стопка книг/папок: ровно, с небольшим разворотом.</summary>
        private static void BookStack(Transform p, Vector3 pos, int count, float yaw)
        {
            float y = pos.y;
            for (int i = 0; i < count; i++)
            {
                float t = R(0.035f, 0.06f);
                Box(p, "Book", new Vector3(pos.x, y + t * 0.5f, pos.z), new Vector3(R(0.22f, 0.28f), t, R(0.3f, 0.36f)),
                    i % 3 == 0 ? M("M_Z2_Cloth") : i % 3 == 1 ? woodDark : rust, new Vector3(0f, yaw + Ri(6f), 0f));
                y += t;
            }
        }

        /// <summary>Ящик (деревянный или металлический кейс), с коллайдером — укрытие.</summary>
        private static GameObject Crate(Transform p, Vector3 pos, Vector3 size, float yaw, bool metalCase = false, Transform colliderParent = null)
        {
            var g = Group(p, metalCase ? "Case" : "Crate");
            var body = Box(g, "Body", pos + Vector3.up * size.y * 0.5f, size, metalCase ? metalDark : woodOld, new Vector3(0f, yaw, 0f));
            if (!metalCase)
            {
                Box(g, "Slat_A", pos + Vector3.up * size.y * 0.5f, new Vector3(size.x + 0.02f, 0.06f, size.z + 0.02f), wood, new Vector3(0f, yaw, 0f));
                Box(g, "Slat_B", pos + Vector3.up * (size.y - 0.04f), new Vector3(size.x + 0.02f, 0.05f, size.z + 0.02f), wood, new Vector3(0f, yaw, 0f));
            }
            else
            {
                Box(g, "Latch", pos + Vector3.up * size.y * 0.75f + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (size.z * 0.5f + 0.01f),
                    new Vector3(size.x * 0.5f, 0.05f, 0.02f), metal, new Vector3(0f, yaw, 0f));
            }
            Solid(colliderParent != null ? colliderParent : g, "Crate_Collider", pos + Vector3.up * size.y * 0.5f, size, metalCase ? metalDark : woodOld,
                new Vector3(0f, yaw, 0f)).GetComponent<Renderer>().enabled = false;
            return body;
        }

        private static void BuildOffice()
        {
            const float h = OfficeH;
            Floor(geo, "Office_Floor", -10f, 10f, 6f, 21f, concrete);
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
            LintelX(geo, "Office_N_Lintel", 21.5f, -1.4f, 1.4f, 2.6f, h + 0.5f, concrete);

            // ---- пол: центральный проход с жёлтой разметкой и решётками водостока, стрелки к двери-аномалии
            var floorG = Group(props, "FloorMarking");
            foreach (float x in new[] { -1.65f, 1.65f })
            {
                Box(floorG, "SafetyStripe", new Vector3(x, 0.006f, 13.5f), new Vector3(0.1f, 0.012f, 15f), yellow);
                float gx = x + Mathf.Sign(x) * 0.32f;
                Box(floorG, "Drain", new Vector3(gx, 0.004f, 13.5f), new Vector3(0.36f, 0.01f, 14.6f), metalDark);
                for (float z = 6.3f; z < 20.8f; z += 0.12f)
                    Box(floorG, "Drain_Slat", new Vector3(gx, 0.011f, z), new Vector3(0.34f, 0.006f, 0.03f), metal);
            }
            foreach (float z in new[] { 8.5f, 14.5f })
                for (int i = 0; i < 2; i++)
                    Box(floorG, "Arrow", new Vector3(i == 0 ? -0.25f : 0.25f, 0.007f, z), new Vector3(0.1f, 0.012f, 0.75f), yellow,
                        new Vector3(0f, i == 0 ? 35f : -35f, 0f));
            NoShadows(floorG.gameObject);
            for (int i = 0; i < 4; i++)
                Puddle(props, new Vector3(R(-1.2f, 1.2f), 0f, 7.5f + i * 3.4f), R(0.5f, 1.1f), R(0.4f, 0.9f), puddle);
            Box(props, "Wear_Aisle", new Vector3(0f, 0.003f, 13.5f), new Vector3(2.8f, 0.004f, 15f), M("M_Z2_Stone"));

            // ---- колонны: защитные накладки, жёлто-чёрная лента, номера; балки и подвесы
            int colN = 1;
            foreach (float z in new[] { 10f, 16.5f })
            foreach (float x in new[] { -3.6f, 3.6f })
            {
                var c = Group(props, $"Column_{colN}");
                Solid(c, "Shaft", new Vector3(x, h * 0.5f, z), new Vector3(0.7f, h, 0.7f), concrete);
                for (int b = 0; b < 6; b++)
                {
                    float y = 0.1f + b * 0.16f;
                    var bandMat = b % 2 == 0 ? yellow : mark;
                    Box(c, "Band", new Vector3(x, y + 0.08f, z), new Vector3(0.72f, 0.16f, 0.72f), bandMat);
                }
                foreach (var (dx, dz) in new[] { (-0.36f, -0.36f), (0.36f, -0.36f), (-0.36f, 0.36f), (0.36f, 0.36f) })
                    Box(c, "CornerGuard", new Vector3(x + dx, 1.1f, z + dz), new Vector3(0.06f, 1.2f, 0.06f), metal);
                Box(c, "Bracket", new Vector3(x, h - 0.35f, z), new Vector3(0.8f, 0.12f, 0.8f), metalDark);
                Sign(c, "ColumnNumber", $"К-{colN}", new Vector3(x, 1.75f, z - 0.36f), Vector3.back, 0.3f, 0.2f, 0.11f);
                colN++;
            }
            Box(props, "MainBeam_W", new Vector3(-3.6f, h - 0.2f, 13.5f), new Vector3(0.35f, 0.4f, 15f), beam);
            Box(props, "MainBeam_E", new Vector3(3.6f, h - 0.2f, 13.5f), new Vector3(0.35f, 0.4f, 15f), beam);
            for (float z = 7.5f; z < 21f; z += 3f)
                Box(props, "CeilingBeam", new Vector3(0f, h - 0.12f, z), new Vector3(20f, 0.24f, 0.22f), beam);
            // табличка сектора на западной колонне у входа
            var sector = Group(props, "Sign_Sector");
            Box(sector, "Plate", new Vector3(-3.6f, 2.35f, 9.63f), new Vector3(0.62f, 0.62f, 0.02f), M("M_Paper_Note"));
            Box(sector, "Frame", new Vector3(-3.6f, 2.35f, 9.637f), new Vector3(0.66f, 0.66f, 0.01f), metalDark);
            Hammers(sector, new Vector3(-3.6f, 2.53f, 9.61f), Vector3.back, 0.16f, mark);
            Label(sector, "Text", "ИССЛЕДОВАТЕЛЬСКИЙ\nСЕКТОР\nКРИСТАЛЛА", new Vector3(-3.6f, 2.26f, 9.615f), Vector3.zero, 0.055f,
                new Color(0.08f, 0.07f, 0.06f));
            NoShadows(sector.gameObject);

            // ---- трубы и кабели под потолком: вентиляция, вода, пар; кабель-лотки
            var pipes = Group(props, "Pipes");
            Beam(pipes, "Pipe_Vent", new Vector3(-6.5f, h - 0.35f, 6.2f), new Vector3(-6.5f, h - 0.35f, 20.8f), 0.32f, rust, false, true);
            Beam(pipes, "Pipe_Water", new Vector3(-5.8f, h - 0.3f, 6.2f), new Vector3(-5.8f, h - 0.3f, 20.8f), 0.12f, metalDark, false, true);
            Beam(pipes, "Pipe_Steam", new Vector3(6.6f, h - 0.4f, 6.2f), new Vector3(6.6f, h - 0.4f, 20.8f), 0.2f, rust, false, true);
            for (float z = 7f; z < 21f; z += 2.5f)
            {
                Box(pipes, "Hanger", new Vector3(-6.2f, h - 0.15f, z), new Vector3(0.9f, 0.04f, 0.04f), metalDark);
                Box(pipes, "Hanger", new Vector3(6.6f, h - 0.15f, z), new Vector3(0.4f, 0.04f, 0.04f), metalDark);
            }
            Box(pipes, "CableTray", new Vector3(7.6f, h - 0.25f, 13.5f), new Vector3(0.45f, 0.06f, 14.6f), metal);
            for (int i = 0; i < 4; i++)
                Beam(pipes, "Cable", new Vector3(7.45f + i * 0.1f, h - 0.2f, 6.2f), new Vector3(7.45f + i * 0.1f, h - 0.2f, 20.8f), 0.035f,
                    metalDark, false, true);
            Cyl(pipes, "Valve", new Vector3(-6.5f, h - 0.35f, 14f), new Vector3(0.42f, 0.1f, 0.42f), red, new Vector3(0f, 0f, 90f));
            Box(pipes, "Condensate", new Vector3(-6.5f, 0.002f, 14f), new Vector3(0.7f, 0.004f, 0.9f), puddle);
            NoShadows(pipes.gameObject);

            // ---- ЗАПАД: стол бригадира (ref_06), картотека, стеллажи, уголок Айгуль, сейф (BuildCipherSafe)
            Vector3 o = new Vector3(-6.2f, 0f, -4.4f);   // стол бригадира сдвинут к стене: проход свободен
            var desk = Group(props, "Desk_Foreman");
            Box(desk, "Top", o + new Vector3(0f, 0.78f, 14f), new Vector3(1.9f, 0.06f, 0.9f), woodDark, null, true);
            Box(desk, "Pedestal_L", o + new Vector3(-0.72f, 0.38f, 14f), new Vector3(0.42f, 0.76f, 0.85f), woodDark, null, true);
            Box(desk, "Pedestal_R", o + new Vector3(0.72f, 0.38f, 14f), new Vector3(0.42f, 0.76f, 0.85f), woodDark, null, true);
            Box(desk, "Modesty", o + new Vector3(0f, 0.45f, 14.4f), new Vector3(1.0f, 0.6f, 0.03f), woodDark);
            Box(desk, "Chair_Seat", o + new Vector3(0f, 0.46f, 14.9f), new Vector3(0.5f, 0.05f, 0.48f), wood, null, true);
            Box(desk, "Chair_Back", o + new Vector3(0f, 0.8f, 15.13f), new Vector3(0.5f, 0.6f, 0.04f), wood, new Vector3(-8f, 0f, 0f));
            foreach (var (x, z) in new[] { (-0.22f, 14.7f), (0.22f, 14.7f), (-0.22f, 15.1f), (0.22f, 15.1f) })
                Box(desk, "Chair_Leg", o + new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), wood);
            Cyl(desk, "Lamp_Base", o + new Vector3(0.65f, 0.83f, 14.2f), new Vector3(0.18f, 0.02f, 0.18f), brass);
            Beam(desk, "Lamp_Stem", o + new Vector3(0.65f, 0.84f, 14.2f), o + new Vector3(0.62f, 1.18f, 14.05f), 0.025f, brass, false, true);
            Cyl(desk, "Lamp_Shade", o + new Vector3(0.6f, 1.2f, 13.98f), new Vector3(0.3f, 0.07f, 0.18f), green, new Vector3(-18f, 0f, 0f));
            Box(desk, "Phone_Body", o + new Vector3(-0.5f, 0.86f, 14.1f), new Vector3(0.24f, 0.1f, 0.22f), metalDark);
            Cyl(desk, "Phone_Dial", o + new Vector3(-0.5f, 0.92f, 14.05f), new Vector3(0.14f, 0.01f, 0.14f), metal, new Vector3(-20f, 0f, 0f));
            Box(desk, "Phone_Cradle", o + new Vector3(-0.5f, 0.93f, 14.18f), new Vector3(0.22f, 0.02f, 0.03f), metalDark);
            Beam(desk, "Phone_Cord", o + new Vector3(-0.62f, 0.84f, 14.1f), o + new Vector3(-0.98f, 0.3f, 14.2f), 0.012f, metalDark, false, true);
            Ball(desk, "Phone_Indicator", o + new Vector3(-0.39f, 0.9f, 14.0f), new Vector3(0.025f, 0.025f, 0.025f), red);
            Box(desk, "Photo", o + new Vector3(-0.15f, 0.815f, 13.75f), new Vector3(0.24f, 0.005f, 0.18f), paper, new Vector3(0f, -12f, 0f));
            Box(desk, "Photo_Frame", o + new Vector3(-0.15f, 0.812f, 13.75f), new Vector3(0.27f, 0.004f, 0.21f), woodDark, new Vector3(0f, -12f, 0f));
            var mug = Cyl(desk, "Mug", o + new Vector3(0.35f, 0.86f, 13.75f), new Vector3(0.08f, 0.05f, 0.08f), paper);
            Hammers(desk, o + new Vector3(0.35f, 0.865f, 13.705f), Vector3.back, 0.03f, mark);
            BookStack(desk, o + new Vector3(0.78f, 0.81f, 14.25f), 3, 6f);

            // картотека: протокол в открытом ящике
            var files = Group(props, "FilingCabinets");
            for (int i = 0; i < 4; i++)
            {
                float z = 8.6f + i * 0.75f;
                Box(files, "Cabinet", new Vector3(-9.68f, 0.7f, z), new Vector3(0.6f, 1.4f, 0.7f), metal, null, true);
                for (int d = 0; d < 4; d++)
                    Box(files, "Handle", new Vector3(-9.37f, 0.25f + d * 0.33f, z), new Vector3(0.02f, 0.03f, 0.14f), brass);
                Box(files, "Label", new Vector3(-9.375f, 1.25f, z), new Vector3(0.005f, 0.06f, 0.16f), paper);
            }
            Box(files, "Drawer_Open", new Vector3(-9.1f, 0.92f, 10.85f), new Vector3(0.6f, 0.22f, 0.62f), metal, null, true);
            Box(files, "Folders", new Vector3(-9.1f, 0.99f, 10.85f), new Vector3(0.5f, 0.14f, 0.55f), cloth);
            for (int i = 0; i < 3; i++)
                Box(files, "Box_Top", new Vector3(-9.68f, 1.56f, 8.8f + i * 0.85f), new Vector3(0.5f, 0.3f, 0.6f), M("M_Z2_Cloth"), new Vector3(0f, Ri(4f), 0f));

            // стеллажи с архивными коробками, папками и образцами (западная стена)
            var shelves = Group(props, "ArchiveShelves");
            foreach (float z0 in new[] { 12.2f, 14.6f })
            {
                foreach (float dz in new[] { 0f, 2.0f })
                    for (int y = 0; y < 2; y++)
                        Box(shelves, "Upright", new Vector3(-9.85f + y * 0.5f, 1.3f, z0 + dz), new Vector3(0.05f, 2.6f, 0.05f), metalDark);
                for (int s = 0; s < 5; s++)
                {
                    float y = 0.15f + s * 0.58f;
                    Box(shelves, "Shelf", new Vector3(-9.6f, y, z0 + 1f), new Vector3(0.55f, 0.04f, 2.05f), metal, null, s == 0);
                    if (s == 4) continue;
                    float z = z0 + 0.15f;
                    while (z < z0 + 1.85f)
                    {
                        float pick = R(0f, 1f);
                        if (pick < 0.45f)
                        {
                            float w = R(0.35f, 0.5f);
                            Box(shelves, "ArchiveBox", new Vector3(-9.6f, y + 0.17f, z + w * 0.5f), new Vector3(0.45f, 0.3f, w), pick < 0.2f ? metalDark : woodOld,
                                new Vector3(0f, Ri(3f), 0f));
                            z += w + 0.05f;
                        }
                        else if (pick < 0.85f)
                        {
                            int n = Rng.Next(3, 7);
                            for (int b = 0; b < n; b++)
                                Box(shelves, "Binder", new Vector3(-9.55f, y + 0.16f, z + b * 0.075f), new Vector3(0.3f, 0.3f, 0.065f),
                                    b % 3 == 0 ? cloth : b % 3 == 1 ? woodDark : paper, new Vector3(Ri(2f), 0f, 0f));
                            z += n * 0.075f + 0.08f;
                        }
                        else
                        {
                            Crystals(shelves, "ShelfSample", new Vector3(-9.6f, y + 0.02f, z + 0.12f), Vector3.up, 3, 0.1f, crystal);
                            z += 0.3f;
                        }
                    }
                }
            }
            Blocker(shelves, "Shelves_Collider", new Vector3(-9.6f, 1.3f, 14.6f), new Vector3(0.6f, 2.6f, 4.9f));
            NoShadows(shelves.gameObject);

            // уголок Айгуль — исследовательская зона: колпаки с образцами, керны, лупа, открытая книга
            var lab = Group(props, "Aigul_Corner");
            Box(lab, "Table", new Vector3(-7.4f, 0.8f, 7.2f), new Vector3(2.2f, 0.06f, 0.9f), wood, null, true);
            foreach (var (x, z) in new[] { (-8.4f, 6.85f), (-6.4f, 6.85f), (-8.4f, 7.55f), (-6.4f, 7.55f) })
                Box(lab, "Leg", new Vector3(x, 0.39f, z), new Vector3(0.06f, 0.78f, 0.06f), wood);
            Box(lab, "CoreTray", new Vector3(-8.0f, 0.83f, 7.35f), new Vector3(0.8f, 0.03f, 0.4f), woodOld);
            for (int i = 0; i < 4; i++)
                Cyl(lab, "Core", new Vector3(-8.3f + i * 0.2f, 0.87f, 7.35f), new Vector3(0.08f, 0.18f, 0.08f), i == 2 ? crystal : stone,
                    new Vector3(90f, 0f, 0f));
            BellJar(lab, new Vector3(-6.75f, 0.83f, 7.4f));
            BellJar(lab, new Vector3(-7.25f, 0.83f, 7.5f), 0.8f);
            Cyl(lab, "Loupe", new Vector3(-6.5f, 0.85f, 7.0f), new Vector3(0.1f, 0.01f, 0.1f), brass);
            // одна открытая книга с рисунком кристалла — на переднем плане
            Box(lab, "Book_Open_L", new Vector3(-7.55f, 0.84f, 7.0f), new Vector3(0.3f, 0.02f, 0.38f), paper, new Vector3(0f, 0f, 4f));
            Box(lab, "Book_Open_R", new Vector3(-7.25f, 0.84f, 7.0f), new Vector3(0.3f, 0.02f, 0.38f), paper, new Vector3(0f, 0f, -4f));
            Box(lab, "Book_Cover", new Vector3(-7.4f, 0.826f, 7.0f), new Vector3(0.64f, 0.01f, 0.4f), rust);
            Crystals(lab, "Book_Drawing", new Vector3(-7.55f, 0.852f, 7.0f), Vector3.up, 3, 0.04f, seam);
            Cyl(lab, "Pencils", new Vector3(-8.35f, 0.9f, 7.05f), new Vector3(0.07f, 0.06f, 0.07f), metal);
            for (int i = 0; i < 3; i++)
                Box(lab, "SampleBox", new Vector3(-9.3f, 0.2f + i * 0.32f, 6.7f), new Vector3(0.55f, 0.3f, 0.4f), woodOld,
                    new Vector3(0f, Ri(6f), 0f), true);
            // доска над столом: заметки, фото кристаллов, схема
            var board = Group(props, "Aigul_Board");
            Box(board, "Cork", new Vector3(-7.4f, 1.85f, 6.04f), new Vector3(2f, 1f, 0.03f), woodOld);
            for (int i = 0; i < 7; i++)
                Box(board, "Pin_Sheet", new Vector3(-8.2f + i * 0.27f + Ri(0.04f), 1.85f + Ri(0.25f), 6.02f), new Vector3(R(0.16f, 0.24f), R(0.18f, 0.28f), 0.005f),
                    i % 3 == 0 ? M("M_Paper_Note") : paper, new Vector3(0f, 0f, Ri(6f)));
            Crystals(board, "Sketch", new Vector3(-7.0f, 1.7f, 6.015f), Vector3.back, 3, 0.07f, seam);
            Beam(board, "String", new Vector3(-8.1f, 2.1f, 6.01f), new Vector3(-7.0f, 1.65f, 6.01f), 0.005f, red);
            NoShadows(board.gameObject);

            // второй стол — инвентарь и замеры: радио, измеритель, стопки журналов (у колонны К-3)
            var inv = Group(props, "Desk_Inventory");
            Box(inv, "Top", new Vector3(-6.4f, 0.78f, 17.6f), new Vector3(1.6f, 0.06f, 0.8f), woodDark, null, true);
            foreach (var (x, z) in new[] { (-7.1f, 17.3f), (-5.7f, 17.3f), (-7.1f, 17.9f), (-5.7f, 17.9f) })
                Box(inv, "Leg", new Vector3(x, 0.38f, z), new Vector3(0.05f, 0.76f, 0.05f), metalDark);
            Box(inv, "Radio", new Vector3(-6.9f, 0.92f, 17.7f), new Vector3(0.36f, 0.22f, 0.22f), metalDark);
            Cyl(inv, "Radio_Dial", new Vector3(-6.82f, 0.93f, 17.585f), new Vector3(0.08f, 0.01f, 0.08f), paper, new Vector3(90f, 0f, 0f));
            Beam(inv, "Radio_Antenna", new Vector3(-6.78f, 1.03f, 17.75f), new Vector3(-6.6f, 1.4f, 17.8f), 0.008f, metal);
            Box(inv, "Meter", new Vector3(-6.3f, 0.88f, 17.6f), new Vector3(0.26f, 0.14f, 0.18f), yellow);
            Box(inv, "Meter_Face", new Vector3(-6.3f, 0.9f, 17.505f), new Vector3(0.18f, 0.08f, 0.005f), paper);
            BookStack(inv, new Vector3(-5.85f, 0.81f, 17.7f), 4, -8f);
            Box(inv, "Chair_Seat", new Vector3(-6.4f, 0.46f, 17.0f), new Vector3(0.45f, 0.05f, 0.45f), wood, null, true);
            Box(inv, "Chair_Back", new Vector3(-6.4f, 0.78f, 16.78f), new Vector3(0.45f, 0.55f, 0.04f), wood, new Vector3(8f, 0f, 0f));

            // ---- ВОСТОК: шкафчики, щитовая, стол наблюдения с мониторами, лабораторный стол, верстак
            var lockers = Group(props, "Lockers");
            for (int i = 0; i < 6; i++)
            {
                float z = 6.55f + i * 0.62f;
                Box(lockers, "Locker", new Vector3(9.68f, 1f, z), new Vector3(0.55f, 2f, 0.6f), i == 3 ? rust : metal, null, true);
                for (int s = 0; s < 3; s++)
                    Box(lockers, "Vent", new Vector3(9.4f, 1.7f + s * 0.06f, z), new Vector3(0.005f, 0.02f, 0.3f), metalDark);
                Box(lockers, "Handle", new Vector3(9.395f, 1.05f, z + 0.2f), new Vector3(0.02f, 0.12f, 0.02f), brass);
                Box(lockers, "Number", new Vector3(9.398f, 1.88f, z), new Vector3(0.005f, 0.08f, 0.12f), paper);
            }
            Box(lockers, "Locker_Door_Open", new Vector3(9.15f, 1f, 9.0f), new Vector3(0.03f, 1.9f, 0.58f), metal, new Vector3(0f, -60f, 0f));
            Box(lockers, "Helmet_Top", new Vector3(9.68f, 2.1f, 7.2f), new Vector3(0.3f, 0.18f, 0.32f), yellow);
            Sign(props, "Sign_Electrical", "ЩИТОВАЯ", new Vector3(9.98f, 2.55f, 12f), Vector3.left, 0.9f, 0.22f, 0.12f);
            Sign(props, "Sign_HV", "⚡ ОПАСНО", new Vector3(9.98f, 1.6f, 13.45f), Vector3.left, 0.42f, 0.32f, 0.08f, true);

            var lab2 = Group(props, "Desk_Lab");
            Box(lab2, "Top", new Vector3(5.6f, 0.86f, 8.2f), new Vector3(1.8f, 0.06f, 0.8f), metal, null, true);
            foreach (var (x, z) in new[] { (4.8f, 7.9f), (6.4f, 7.9f), (4.8f, 8.5f), (6.4f, 8.5f) })
                Box(lab2, "Leg", new Vector3(x, 0.42f, z), new Vector3(0.05f, 0.84f, 0.05f), metalDark);
            BellJar(lab2, new Vector3(5.2f, 0.89f, 8.25f));
            Box(lab2, "Microscope_Base", new Vector3(6.0f, 0.92f, 8.3f), new Vector3(0.18f, 0.05f, 0.24f), metalDark);
            Beam(lab2, "Microscope_Arm", new Vector3(6.0f, 0.94f, 8.4f), new Vector3(6.0f, 1.2f, 8.28f), 0.04f, metalDark);
            Cyl(lab2, "Microscope_Tube", new Vector3(6.0f, 1.16f, 8.22f), new Vector3(0.05f, 0.09f, 0.05f), metal, new Vector3(-20f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                Cyl(lab2, "Flask", new Vector3(6.35f, 0.95f, 8.0f + i * 0.14f), new Vector3(0.06f, 0.07f, 0.06f), M("M_Capsule_Glass"));
            Box(lab2, "Stool", new Vector3(5.6f, 0.35f, 7.45f), new Vector3(0.35f, 0.7f, 0.35f), metalDark, null, true);

            var console = Group(props, "Console_Monitoring");
            Box(console, "Desk", new Vector3(5.6f, 0.45f, 19.9f), new Vector3(2.6f, 0.9f, 0.8f), metalDark, null, true);
            Box(console, "Panel", new Vector3(5.6f, 0.95f, 20.05f), new Vector3(2.4f, 0.12f, 0.5f), metal, new Vector3(-15f, 0f, 0f));
            for (int i = 0; i < 12; i++)
                Box(console, "Switch", new Vector3(4.6f + i * 0.18f, 1.0f, 19.92f), new Vector3(0.05f, 0.03f, 0.05f), i % 4 == 0 ? red : brass);
            for (int i = 0; i < 3; i++)
            {
                float x = 4.75f + i * 0.85f;
                Box(console, "CRT", new Vector3(x, 1.25f, 20.3f), new Vector3(0.6f, 0.48f, 0.48f), metalDark, null, true);
                Box(console, "Screen", new Vector3(x, 1.27f, 20.055f), new Vector3(0.48f, 0.36f, 0.01f), green);
                for (int l = 0; l < 4; l++)
                    Box(console, "Trace", new Vector3(x + Ri(0.1f), 1.18f + l * 0.06f, 20.048f), new Vector3(R(0.1f, 0.3f), 0.012f, 0.004f), crystal);
            }
            Box(console, "Chair_Seat", new Vector3(5.2f, 0.46f, 19.0f), new Vector3(0.45f, 0.05f, 0.45f), cloth, null, true);

            // верстак: тиски, инструмент на стене, ящик под верстаком — предохранитель №1
            var bench = Group(props, "Workbench");
            Box(bench, "Top", new Vector3(9.3f, 0.9f, 17.2f), new Vector3(1f, 0.08f, 2.6f), woodOld, null, true);
            foreach (var z in new[] { 16.0f, 18.4f })
            {
                Box(bench, "Leg", new Vector3(8.9f, 0.43f, z), new Vector3(0.08f, 0.86f, 0.08f), metalDark);
                Box(bench, "Leg", new Vector3(9.7f, 0.43f, z), new Vector3(0.08f, 0.86f, 0.08f), metalDark);
            }
            Box(bench, "Vise", new Vector3(9.1f, 1.02f, 16.3f), new Vector3(0.2f, 0.16f, 0.3f), rust);
            Box(bench, "Pegboard", new Vector3(9.96f, 1.7f, 17.2f), new Vector3(0.03f, 0.9f, 2.4f), woodDark);
            for (int i = 0; i < 7; i++)
                Box(bench, "Tool", new Vector3(9.92f, R(1.4f, 2f), 16.2f + i * 0.32f), new Vector3(0.03f, R(0.2f, 0.45f), 0.05f), metal,
                    new Vector3(Ri(12f), 0f, 0f));
            Box(bench, "UnderBox", new Vector3(9.2f, 0.25f, 17.4f), new Vector3(0.7f, 0.4f, 0.6f), woodOld);
            Box(bench, "UnderBox_Lid", new Vector3(8.82f, 0.48f, 17.4f), new Vector3(0.04f, 0.4f, 0.6f), woodOld, new Vector3(0f, 0f, 35f));
            AddFuse(new Vector3(9.05f, 0.5f, 17.45f), "Fuse_Workbench");
            var wallLamp = Group(props, "WallLamp_Bench");
            Box(wallLamp, "Arm", new Vector3(9.8f, 2.55f, 17.2f), new Vector3(0.35f, 0.04f, 0.04f), metalDark);

            // схемы и чертежи кристаллов на восточной стене между щитовой и верстаком
            var charts = Group(props, "CrystalCharts");
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector3(9.97f, 1.85f + (i == 1 ? 0.15f : 0f), 14.0f + i * 0.75f);
                Box(charts, "Sheet", c, new Vector3(0.005f, 0.8f, 0.6f), M("M_Paper_Note"));
                Crystals(charts, "Drawing", c + new Vector3(-0.01f, -0.2f, 0f), Vector3.left, 2 + i, 0.13f, mark);
            }
            Box(charts, "Circle_A", new Vector3(9.965f, 1.2f, 14.75f), new Vector3(0.005f, 0.45f, 0.45f), paper);
            NoShadows(charts.gameObject);

            // ---- укрытия у прохода: ящики и кейсы (не на проходе), бумаги — 3 листа на кейсе у колонны К-1
            Crate(props, new Vector3(-2.65f, 0f, 12.4f), new Vector3(0.9f, 0.7f, 0.7f), 4f);
            Crate(props, new Vector3(-2.6f, 0.7f, 12.4f), new Vector3(0.6f, 0.45f, 0.5f), -9f, true);
            Crate(props, new Vector3(2.7f, 0f, 14.0f), new Vector3(0.8f, 0.6f, 0.8f), -6f);
            Crate(props, new Vector3(4.7f, 0f, 14.2f), new Vector3(1.0f, 0.8f, 0.8f), 12f);
            Crate(props, new Vector3(4.6f, 0.8f, 14.1f), new Vector3(0.6f, 0.35f, 0.45f), 30f, true);
            Crate(props, new Vector3(-2.7f, 0f, 19.6f), new Vector3(0.9f, 0.7f, 0.9f), 0f);
            for (int i = 0; i < 3; i++)
                Box(props, "Sheet_Group", new Vector3(-2.6f + i * 0.08f, 1.16f + i * 0.002f, 12.35f + i * 0.04f), new Vector3(0.21f, 0.002f, 0.29f), paper,
                    new Vector3(0f, -10f + i * 9f, 0f));

            // ---- север: схема шахты, часы, стенд
            var scheme = Group(props, "MineScheme");
            Box(scheme, "Sheet", new Vector3(-5.6f, 1.95f, 20.97f), new Vector3(2.6f, 1.4f, 0.02f), M("M_Paper_Note"));
            for (int i = 0; i < 11; i++)
            {
                var a = new Vector3(-6.7f + R(0f, 2.2f), 1.4f + R(0f, 1.1f), 20.955f);
                var b = a + new Vector3(R(-0.6f, 0.6f), R(-0.3f, 0.3f), 0f);
                Beam(scheme, "Line", a, b, 0.012f, mark);
            }
            Box(scheme, "RedMark", new Vector3(-4.9f, 1.6f, 20.955f), new Vector3(0.08f, 0.08f, 0.01f), red);
            Cyl(props, "Clock", new Vector3(-3f, 2.7f, 20.97f), new Vector3(0.34f, 0.02f, 0.34f), paper, new Vector3(90f, 0f, 0f));
            Box(props, "Clock_HandH", new Vector3(-3f, 2.72f, 20.955f), new Vector3(0.02f, 0.1f, 0.005f), mark, new Vector3(0f, 0f, -140f));
            Box(props, "Clock_HandM", new Vector3(-2.98f, 2.7f, 20.955f), new Vector3(0.015f, 0.14f, 0.005f), mark, new Vector3(0f, 0f, 120f));

            // ---- дверь-аномалия (гермозатвор в галерею): фиолетовая полоса, кристаллы у основания, знак опасности
            var anomaly = Group(props, "AnomalyDoor");
            Box(anomaly, "Glow_Strip", new Vector3(0f, 2.78f, 20.93f), new Vector3(2.9f, 0.07f, 0.05f), crystal);
            Box(anomaly, "Glow_Strip_L", new Vector3(-1.5f, 1.4f, 20.93f), new Vector3(0.05f, 2.75f, 0.05f), seam);
            Box(anomaly, "Glow_Strip_R", new Vector3(1.5f, 1.4f, 20.93f), new Vector3(0.05f, 2.75f, 0.05f), seam);
            Crystals(anomaly, "Crystal_Door_L", new Vector3(-1.85f, 0f, 20.6f), new Vector3(0.2f, 1f, -0.2f), 6, 0.42f, crystal);
            Crystals(anomaly, "Crystal_Door_R", new Vector3(1.9f, 0f, 20.6f), new Vector3(-0.2f, 1f, -0.2f), 7, 0.48f, crystal);
            Sign(anomaly, "Sign_Danger", "ОПАСНАЯ ЗОНА\nКРИСТАЛЬНАЯ\nАКТИВНОСТЬ", new Vector3(3.3f, 1.9f, 20.97f), Vector3.back, 0.95f, 0.6f, 0.07f);
            Box(anomaly, "Warn_Triangle", new Vector3(2.98f, 1.9f, 20.955f), new Vector3(0.18f, 0.18f, 0.005f), yellow, new Vector3(0f, 0f, 45f));
            Sign(anomaly, "Sign_Sector", "СЕКТОР В-2 · ГАЛЕРЕЯ", new Vector3(0f, 3.15f, 20.97f), Vector3.back, 1.6f, 0.2f, 0.085f);
            Box(props, "Crack_Seam", new Vector3(-2.4f, 1.6f, 20.96f), new Vector3(0.05f, 2.2f, 0.02f), seam, new Vector3(0f, 0f, 14f));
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

        // ------------------------------------------------------------ галерея: комната Слухача

        private const float GalleryH = 3.6f;

        private static void BuildGallery()
        {
            const float h = GalleryH;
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
            // Северная стена сплошная: дверь в инкубатор не открывается — переход через темноту.
            WallX(gg, "Gallery_N", 59f, -6f, 6f, h, -1, rock);

            // Карман тишины №2 — ниша крепи в восточной стене.
            Floor(gg, "Niche_Floor", 6f, 8.2f, 39f, 41.6f, stoneFloor);
            Ceil(geo, "Niche_Ceiling", 6f, 8.2f, 39f, 41.6f, 2.4f, rock);
            WallX(gg, "Niche_S", 39f, 6f, 8.2f, 2.4f, +1, rock);
            WallX(gg, "Niche_N", 41.6f, 6f, 8.2f, 2.4f, -1, rock);
            WallZ(gg, "Niche_E", 8.2f, 39f, 41.6f, 2.4f, -1, rock);
            foreach (float z in new[] { 39.3f, 41.3f })
                Solid(gg, "Niche_Post", new Vector3(6.15f, 1.15f, z), new Vector3(0.22f, 2.3f, 0.22f), beam);
            Box(props, "Niche_Cap", new Vector3(6.15f, 2.3f, 40.3f), new Vector3(0.26f, 0.24f, 2.4f), beam);
            for (int i = 0; i < 4; i++)
                Box(props, "Niche_Board", new Vector3(8.1f, 0.4f + i * 0.5f, 40.3f), new Vector3(0.05f, 0.25f, 2.4f), woodOld);
            Box(props, "Niche_Tarp", new Vector3(7.4f, 0.35f, 40.0f), new Vector3(1.0f, 0.7f, 1.1f), cloth, new Vector3(0f, 8f, 0f));

            var skin = Group(world, "RockSkin");
            var avoid = new List<Vector3> { new Vector3(6f, 1.2f, 40.3f), new Vector3(6f, 1f, 53f) };
            RockSkin(skin, new Vector3(-6f, 0, 24f), new Vector3(-6f, 0, 59f), Vector3.right, h, rock, avoid);
            RockSkin(skin, new Vector3(6f, 0, 24f), new Vector3(6f, 0, 39f), Vector3.left, h, stone, avoid);
            RockSkin(skin, new Vector3(6f, 0, 41.6f), new Vector3(6f, 0, 59f), Vector3.left, h, rock, avoid);
            RockSkin(skin, new Vector3(-6f, 0, 24f), new Vector3(-1.6f, 0, 24f), Vector3.forward, h, stone);
            RockSkin(skin, new Vector3(1.6f, 0, 24f), new Vector3(6f, 0, 24f), Vector3.forward, h, stone);
            CeilingSkin(skin, -6f, 6f, 24f, 59f, h, rock, 1.6f);

            // ---- крепь: стойки, верхняки, раскосы и продольные прогоны — дробят пространство и дают укрытие
            for (float z = 27f; z < 58f; z += 5f)
            {
                var c = Group(props, $"GalleryCrib_{z:0}");
                Solid(gallery, "Post_L", new Vector3(-5.55f, h * 0.5f, z), new Vector3(0.3f, h, 0.3f), beam);
                Solid(gallery, "Post_R", new Vector3(5.55f, h * 0.5f, z), new Vector3(0.3f, h, 0.3f), beam);
                Box(c, "Cap", new Vector3(0f, h - 0.2f, z), new Vector3(11.6f, 0.32f, 0.32f), beam);
                Beam(c, "Brace_L", new Vector3(-5.55f, 2.5f, z), new Vector3(-4.4f, h - 0.3f, z), 0.16f, woodOld);
                Beam(c, "Brace_R", new Vector3(5.55f, 2.5f, z), new Vector3(4.4f, h - 0.3f, z), 0.16f, woodOld);
                Box(c, "Plate", new Vector3(-5.38f, 1.6f, z), new Vector3(0.02f, 0.18f, 0.26f), yellow);
                Label(c, "SectorNo", $"В-2/{(int)((z - 22f) / 5f):00}", new Vector3(-5.37f, 1.6f, z), new Vector3(0f, -90f, 0f), 0.08f,
                    new Color(0.1f, 0.08f, 0.05f));
            }
            Box(props, "Purlin_L", new Vector3(-4.6f, h - 0.45f, 41.5f), new Vector3(0.22f, 0.22f, 33f), beam);
            Box(props, "Purlin_R", new Vector3(4.6f, h - 0.45f, 41.5f), new Vector3(0.22f, 0.22f, 33f), beam);

            // ---- трубы и кабели по правой стене и под кровлей
            var pipes = Group(props, "Gallery_Pipes");
            Beam(pipes, "Pipe_Big", new Vector3(4.9f, h - 0.7f, 24.3f), new Vector3(4.9f, h - 0.7f, 58.7f), 0.42f, rust, false, true);
            Beam(pipes, "Pipe_Small", new Vector3(5.35f, h - 1.1f, 24.3f), new Vector3(5.35f, h - 1.1f, 58.7f), 0.14f, metalDark, false, true);
            for (int i = 0; i < 3; i++)
                Beam(pipes, "Cable", new Vector3(-5.3f, h - 0.6f - i * 0.07f, 24.3f), new Vector3(-5.3f, h - 0.75f - i * 0.07f, 58.7f), 0.035f,
                    metalDark, false, true);
            for (float z = 26f; z < 58f; z += 4f)
                Box(pipes, "Pipe_Clamp", new Vector3(5.1f, h - 0.7f, z), new Vector3(0.5f, 0.06f, 0.08f), metalDark);
            Box(pipes, "Pipe_Drip", new Vector3(4.9f, 0.003f, 36.5f), new Vector3(1.2f, 0.004f, 0.9f), puddle);
            NoShadows(pipes.gameObject);

            // ---- центр открыт: рельсы, шпалы, жёлтые полосы и стрелки к двери инкубатора
            var rails = Group(props, "GalleryRails");
            Box(rails, "Rail_L", new Vector3(-0.36f, 0.09f, 41.5f), new Vector3(0.06f, 0.08f, 35f), rust);
            Box(rails, "Rail_R", new Vector3(0.36f, 0.09f, 41.5f), new Vector3(0.06f, 0.08f, 35f), rust);
            for (float z = 24.4f; z < 59f; z += 0.7f)
                Box(rails, "Sleeper", new Vector3(Ri(0.03f), 0.03f, z), new Vector3(1.05f, 0.07f, 0.2f), woodOld, new Vector3(0f, Ri(2.5f), 0f));
            foreach (float x in new[] { -1.45f, 1.45f })
                for (float z = 24.6f; z < 58.6f; z += 1.2f)
                    Box(rails, "Stripe", new Vector3(x, 0.005f, z), new Vector3(0.09f, 0.01f, 0.7f), yellow);
            foreach (float z in new[] { 30f, 45f, 55f })
                for (int i = 0; i < 2; i++)
                    Box(rails, "Arrow", new Vector3(i == 0 ? -0.95f : 0.95f, 0.006f, z), new Vector3(0.09f, 0.01f, 0.6f), yellow,
                        new Vector3(0f, i == 0 ? 30f : -30f, 0f));
            NoShadows(rails.gameObject);
            for (float z = 26f; z < 58f; z += R(2.2f, 3.6f))
                Puddle(props, new Vector3(R(-4.5f, 4.5f), 0f, z), R(0.8f, 1.8f), R(0.6f, 1.4f), puddle);

            // ---- ЛЕВО: боковой обход вдоль западной стены за линией ящиков и стеллажей (x -6…-3.9)
            // Линия укрытий по x ≈ -3.4 с проходами на z 33–35 и 45–47.
            var bypass = Group(props, "Bypass_Wall");
            Crate(bypass, new Vector3(-3.4f, 0f, 27.3f), new Vector3(1.0f, 1.0f, 1.0f), 3f, false, gallery);
            Crate(bypass, new Vector3(-3.35f, 1.0f, 27.3f), new Vector3(0.8f, 0.6f, 0.8f), -8f, false, gallery);
            Crate(bypass, new Vector3(-3.4f, 0f, 28.6f), new Vector3(1.0f, 1.1f, 1.2f), -3f, false, gallery);
            ShelfUnit(bypass, new Vector3(-3.4f, 0f, 30.8f), 2.4f);
            Crate(bypass, new Vector3(-3.4f, 0f, 32.5f), new Vector3(1.0f, 0.8f, 1.0f), 6f, true, gallery);
            // проход 33–35
            Crate(bypass, new Vector3(-3.4f, 0f, 36.0f), new Vector3(1.1f, 1.2f, 1.1f), 0f, false, gallery);
            Tarp(bypass, new Vector3(-3.4f, 0f, 36.0f), new Vector3(1.25f, 1.25f, 1.25f));
            Crate(bypass, new Vector3(-3.4f, 0f, 37.4f), new Vector3(1.0f, 0.9f, 1.2f), -5f, false, gallery);
            ShelfUnit(bypass, new Vector3(-3.4f, 0f, 39.6f), 2.6f);
            Crate(bypass, new Vector3(-3.4f, 0f, 41.6f), new Vector3(1.0f, 1.0f, 1.0f), 9f, false, gallery);
            Crate(bypass, new Vector3(-3.45f, 1.0f, 41.6f), new Vector3(0.7f, 0.5f, 0.7f), -12f, true, gallery);
            Crate(bypass, new Vector3(-3.4f, 0f, 43.1f), new Vector3(1.0f, 1.1f, 1.2f), 0f, false, gallery);
            // проход 45–47
            // штабель шпал — карман тишины №3
            for (int layer = 0; layer < 6; layer++)
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-3.4f + (layer % 2) * 0.05f, 0.11f + layer * 0.22f, 48.3f + i * 0.5f + (layer % 2) * 0.1f);
                Solid(gallery, "Sleeper_Stack", p, new Vector3(1.0f, 0.2f, 0.42f), woodOld, new Vector3(0f, 90f + Ri(4f), 0f));
            }
            Solid(gallery, "Sleeper_Stack_Long", new Vector3(-3.35f, 0.75f, 48.8f), new Vector3(0.6f, 1.5f, 2.6f), woodOld);
            Crate(bypass, new Vector3(-3.4f, 0f, 51.2f), new Vector3(1.0f, 0.9f, 1.0f), 4f, false, gallery);
            ShelfUnit(bypass, new Vector3(-3.4f, 0f, 53.4f), 2.4f);
            Crate(bypass, new Vector3(-3.4f, 0f, 55.4f), new Vector3(1.0f, 1.1f, 1.1f), -7f, true, gallery);

            // звуковые ловушки — связки пустых банок над проходами обхода
            NoiseCans(new Vector3(-4.9f, 0f, 34f));
            NoiseCans(new Vector3(-4.95f, 0f, 46f));
            NoiseCans(new Vector3(-2.2f, 0f, 46f));

            // ---- ПРАВО: вагонетки с рудой и кристаллами (карман тишины №1), генератор, щиток, катушка кабеля
            GalleryCart(new Vector3(3.6f, 0f, 30f), 0f);
            GalleryCart(new Vector3(3.6f, 0f, 31.9f), 4f);
            GalleryCart(new Vector3(3.7f, 0f, 47.8f), -6f);
            var gen = Group(props, "Generator");
            Solid(gallery, "Generator_Body", new Vector3(4.4f, 0.55f, 35.6f), new Vector3(1.2f, 1.1f, 0.9f), metalDark);
            Cyl(gen, "Generator_Tank", new Vector3(4.4f, 1.25f, 35.6f), new Vector3(0.5f, 0.3f, 0.5f), red, new Vector3(0f, 0f, 90f));
            Box(gen, "Generator_Grill", new Vector3(3.79f, 0.6f, 35.6f), new Vector3(0.02f, 0.6f, 0.6f), metal);
            Cyl(gen, "CableReel", new Vector3(3.0f, 0.4f, 37.4f), new Vector3(0.8f, 0.3f, 0.8f), woodOld, new Vector3(90f, 0f, 0f), true);
            Cyl(gen, "CableReel_Core", new Vector3(3.0f, 0.4f, 37.4f), new Vector3(0.5f, 0.32f, 0.5f), metalDark, new Vector3(90f, 0f, 0f));
            var box = Group(props, "ElectricBox");
            Box(box, "Box", new Vector3(5.38f, 1.5f, 44f), new Vector3(0.25f, 0.8f, 0.6f), metal);
            Box(box, "HV", new Vector3(5.25f, 1.6f, 44f), new Vector3(0.005f, 0.22f, 0.22f), yellow, new Vector3(45f, 0f, 0f));
            Ball(box, "Lamp_Red", new Vector3(5.25f, 1.95f, 43.8f), new Vector3(0.06f, 0.06f, 0.06f), red);
            Ball(box, "Lamp_Green", new Vector3(5.25f, 1.95f, 44.0f), new Vector3(0.05f, 0.05f, 0.05f), stone);
            Crate(props, new Vector3(3.9f, 0f, 41.2f), new Vector3(1.0f, 0.9f, 0.9f), 10f, false, gallery);
            Crate(props, new Vector3(4.5f, 0f, 55.6f), new Vector3(0.9f, 0.8f, 0.9f), -4f, false, gallery);
            Barrel(new Vector3(4.3f, 0f, 27.0f));
            Barrel(new Vector3(4.9f, 0f, 27.6f));
            Barrel(new Vector3(4.6f, 0f, 50.6f));

            // ---- следы смены: каски, термос, брезент, лампа на ящике
            var traces = Group(props, "ShiftTraces");
            Ball(traces, "Helmet", new Vector3(-2.3f, 0.09f, 38.2f), new Vector3(0.3f, 0.18f, 0.34f), yellow, new Vector3(0f, 0f, 160f));
            Ball(traces, "Helmet", new Vector3(2.6f, 0.1f, 52.4f), new Vector3(0.3f, 0.18f, 0.34f), yellow, new Vector3(20f, 40f, 0f));
            Cyl(traces, "Thermos", new Vector3(-3.4f, 1.15f, 37.3f), new Vector3(0.09f, 0.16f, 0.09f), green);
            Box(traces, "Tarp_Floor", new Vector3(2.4f, 0.01f, 34.3f), new Vector3(1.4f, 0.02f, 1.1f), cloth, new Vector3(0f, 18f, 0f));
            Box(traces, "Pickaxe", new Vector3(-2.0f, 0.03f, 42.8f), new Vector3(0.05f, 0.05f, 0.9f), woodOld, new Vector3(0f, 25f, 0f));

            // ---- ремонтный верстак у восточной стены — записка Айгуль (z2_note_03)
            var rb = Group(props, "RepairBench");
            Solid(gallery, "RepairBench_Top", new Vector3(5.4f, 0.88f, 53f), new Vector3(0.9f, 0.08f, 2f), woodOld);
            foreach (var z in new[] { 52.15f, 53.85f })
            {
                Box(rb, "Leg", new Vector3(5.05f, 0.42f, z), new Vector3(0.07f, 0.84f, 0.07f), metalDark);
                Box(rb, "Leg", new Vector3(5.75f, 0.42f, z), new Vector3(0.07f, 0.84f, 0.07f), metalDark);
            }
            Box(rb, "Lantern_Broken", new Vector3(5.6f, 1.0f, 52.4f), new Vector3(0.18f, 0.22f, 0.18f), rust, new Vector3(0f, 0f, 80f));
            Box(rb, "Wrench", new Vector3(5.3f, 0.93f, 53.5f), new Vector3(0.05f, 0.02f, 0.35f), metal, new Vector3(0f, 30f, 0f));

            // ---- кристаллы и аномалии вдоль стен
            Crystals(props, "Crystal_W_1", new Vector3(-5.6f, 0f, 30.5f), new Vector3(0.4f, 1f, 0f), 6, 0.5f, crystal);
            Crystals(props, "Crystal_W_2", new Vector3(-5.6f, 0f, 44f), new Vector3(0.4f, 1f, 0f), 5, 0.4f, crystal);
            Crystals(props, "Crystal_E_1", new Vector3(5.6f, 0f, 33.8f), new Vector3(-0.4f, 1f, 0f), 7, 0.6f, crystal);
            Crystals(props, "Crystal_E_2", new Vector3(5.6f, 0f, 49.5f), new Vector3(-0.4f, 1f, 0f), 6, 0.5f, crystal);
            Crystals(props, "Crystal_Ceil", new Vector3(-2.5f, h - 0.05f, 40f), Vector3.down, 5, 0.35f, crystal);
            for (int i = 0; i < 6; i++)
                Box(props, "Seam_Gallery", new Vector3(i % 2 == 0 ? -5.96f : 5.96f, R(0.8f, 2.6f), 28f + i * 5.2f),
                    new Vector3(0.04f, 0.07f, R(1.5f, 3f)), seam, new Vector3(Ri(12f), 0f, 0f));

            // ---- дверь в инкубатор: усиленная, с подсветкой и знаком. Переход — [E], экран в темноту.
            var door = Group(props, "IncubatorDoor_Frame");
            Box(door, "Frame_L", new Vector3(-1.6f, 1.4f, 58.8f), new Vector3(0.3f, 2.8f, 0.4f), metalDark);
            Box(door, "Frame_R", new Vector3(1.6f, 1.4f, 58.8f), new Vector3(0.3f, 2.8f, 0.4f), metalDark);
            Box(door, "Frame_Top", new Vector3(0f, 2.9f, 58.8f), new Vector3(3.5f, 0.3f, 0.4f), metalDark);
            Box(door, "Glow_Top", new Vector3(0f, 3.12f, 58.75f), new Vector3(2.8f, 0.08f, 0.06f), crystal);
            for (int i = 0; i < 6; i++)
                Box(door, "Hazard", new Vector3(-1.25f + i * 0.5f, 2.9f, 58.58f), new Vector3(0.25f, 0.2f, 0.01f), i % 2 == 0 ? yellow : mark,
                    new Vector3(0f, 0f, 35f));
            for (int i = 0; i < 4; i++)
                Beam(door, "Door_Cable", new Vector3(1.85f + i * 0.08f, 3.4f, 58.9f), new Vector3(1.9f + i * 0.08f, 0.2f, 58.9f), 0.03f, metalDark,
                    false, true);
            Crystals(door, "Crystal_Door_L", new Vector3(-2.2f, 0f, 58.5f), new Vector3(0.3f, 1f, -0.2f), 7, 0.5f, crystal);
            Crystals(door, "Crystal_Door_R", new Vector3(2.3f, 0f, 58.5f), new Vector3(-0.3f, 1f, -0.2f), 6, 0.45f, crystal);
            Sign(door, "Sign_Incubator", "СЕКТОР В-3", new Vector3(0f, 3.35f, 58.97f - 0.4f), Vector3.back, 1.1f, 0.2f, 0.09f);
            NoShadows(door.gameObject);

            // ---- гермозатвор: рама и предупреждающий щит со стороны конторы
            Box(props, "Blast_Frame_L", new Vector3(-1.5f, 1.3f, 21.1f), new Vector3(0.2f, 2.6f, 0.4f), metalDark);
            Box(props, "Blast_Frame_R", new Vector3(1.5f, 1.3f, 21.1f), new Vector3(0.2f, 2.6f, 0.4f), metalDark);
            Box(props, "Blast_Frame_Top", new Vector3(0f, 2.6f, 21.1f), new Vector3(3.2f, 0.2f, 0.4f), metalDark);
        }

        private static void ShelfUnit(Transform p, Vector3 pos, float len)
        {
            var g = Group(p, "ShelfUnit");
            foreach (float dz in new[] { -len * 0.5f, len * 0.5f })
                foreach (float dx in new[] { -0.3f, 0.3f })
                    Box(g, "Upright", pos + new Vector3(dx, 1.0f, dz), new Vector3(0.05f, 2.0f, 0.05f), metalDark);
            for (int s = 0; s < 4; s++)
            {
                float y = 0.1f + s * 0.6f;
                Box(g, "Shelf", pos + new Vector3(0f, y, 0f), new Vector3(0.65f, 0.04f, len), metal);
                if (s == 3) continue;
                for (float z = -len * 0.5f + 0.2f; z < len * 0.5f - 0.2f; z += R(0.4f, 0.65f))
                {
                    float pick = R(0f, 1f);
                    if (pick < 0.55f)
                        Box(g, "Box", pos + new Vector3(Ri(0.05f), y + 0.17f, z), new Vector3(0.5f, 0.3f, 0.35f), pick < 0.25f ? metalDark : woodOld,
                            new Vector3(0f, Ri(6f), 0f));
                    else if (pick < 0.8f)
                        Cyl(g, "Can", pos + new Vector3(0f, y + 0.14f, z), new Vector3(0.2f, 0.12f, 0.2f), rust);
                    else
                        Crystals(g, "Sample", pos + new Vector3(0f, y + 0.02f, z), Vector3.up, 3, 0.12f, crystal);
                }
            }
            Solid(gallery, "ShelfUnit_Collider", pos + new Vector3(0f, 1.0f, 0f), new Vector3(0.7f, 2.0f, len), metal)
                .GetComponent<Renderer>().enabled = false;
        }

        private static void Tarp(Transform p, Vector3 pos, Vector3 size)
        {
            Box(p, "Tarp", pos + Vector3.up * size.y * 0.5f, size, cloth, new Vector3(0f, Ri(5f), 0f));
            Box(p, "Tarp_Hem", pos + new Vector3(0f, 0.04f, 0f), new Vector3(size.x + 0.15f, 0.08f, size.z + 0.12f), cloth, new Vector3(0f, 7f, 0f));
        }

        private static void Barrel(Vector3 pos)
        {
            var g = Group(props, "Barrel");
            Cyl(g, "Body", pos + Vector3.up * 0.45f, new Vector3(0.58f, 0.45f, 0.58f), rust, null, true);
            Cyl(g, "Ring", pos + Vector3.up * 0.3f, new Vector3(0.6f, 0.02f, 0.6f), metalDark);
            Cyl(g, "Ring", pos + Vector3.up * 0.65f, new Vector3(0.6f, 0.02f, 0.6f), metalDark);
            Box(g, "Hazard", pos + new Vector3(0f, 0.5f, -0.29f), new Vector3(0.2f, 0.2f, 0.01f), yellow, new Vector3(0f, 0f, 45f));
        }

        /// <summary>Связка банок на проволоке поперёк прохода: задел — звон, Слухач слышит.</summary>
        private static void NoiseCans(Vector3 floor)
        {
            var root = new GameObject("NoiseTrap_Cans", typeof(BoxCollider));
            root.transform.SetParent(logic, true);
            root.transform.position = floor + Vector3.up * 1.0f;
            var col = root.GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.6f, 2f, 0.6f);
            var hangPoint = new GameObject("Swing").transform;
            hangPoint.SetParent(root.transform, false);
            hangPoint.position = floor + Vector3.up * (GalleryH - 0.55f);
            Beam(props, "Wire", floor + new Vector3(-0.9f, GalleryH - 0.55f, 0f), floor + new Vector3(0.9f, GalleryH - 0.55f, 0f), 0.01f, metal);
            for (int i = 0; i < 5; i++)
            {
                var top = floor + new Vector3(-0.5f + i * 0.25f, GalleryH - 0.55f, Ri(0.05f));
                var bottom = top + Vector3.down * R(0.8f, 1.3f);
                var str = Beam(hangPoint, "String", top, bottom, 0.008f, metal);
                if (str != null) str.transform.SetParent(hangPoint, true);
                var can = Cyl(hangPoint, "Can", bottom + Vector3.down * 0.08f, new Vector3(0.09f, 0.08f, 0.09f), rust, new Vector3(Ri(20f), 0f, Ri(20f)));
                can.transform.SetParent(hangPoint, true);
            }
            var src = root.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.minDistance = 1.5f;
            src.maxDistance = 20f;
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/World/cans_rattle.wav");
            var trap = root.AddComponent<NoiseTrap>();
            Set(trap, "rattle", src);
            Set(trap, "swing", hangPoint);
            root.AddComponent<NoiseEmitter>();
            NoiseTraps.Add(root);
        }

        private static void GalleryCart(Vector3 pos, float yaw)
        {
            var g = Group(props, "GalleryCart");
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(Vector3 v) => pos + rot * v;
            var e = new Vector3(0f, yaw, 0f);
            Box(g, "Body", P(new Vector3(0f, 0.8f, 0f)), new Vector3(1.0f, 0.75f, 1.6f), rust, e);
            Box(g, "Rim", P(new Vector3(0f, 1.19f, 0f)), new Vector3(1.08f, 0.05f, 1.68f), metalDark, e);
            Ball(g, "Ore", P(new Vector3(0f, 1.15f, 0f)), new Vector3(0.9f, 0.3f, 1.45f), stone, e);
            Crystals(g, "Ore_Crystal", P(new Vector3(0.1f, 1.2f, 0.2f)), Vector3.up, 3, 0.25f, crystal);
            Hammers(g, P(new Vector3(-0.51f, 0.85f, 0f)), rot * Vector3.left, 0.22f, paper);
            foreach (var (x, z) in new[] { (-0.4f, 0.5f), (0.4f, 0.5f), (-0.4f, -0.5f), (0.4f, -0.5f) })
                Cyl(g, "Wheel", P(new Vector3(x, 0.24f, z)), new Vector3(0.44f, 0.04f, 0.44f), metalDark, new Vector3(0f, yaw, 90f));
            var b = Blocker(gallery, "Cart_Collider", P(new Vector3(0f, 0.65f, 0f)), new Vector3(1.1f, 1.3f, 1.75f));
            b.transform.rotation = rot;
        }

        // ------------------------------------------------------------ геймплей

        private static void BuildGameplay()
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            PlacePlayer(new Vector3(0f, 0.1f, 1.3f), 0f);

            Note(logic, "Journal_Z2", "z2_note_01", "read_journal", new Vector3(-6.1f, 0.82f, 9.45f), new Vector3(0f, 6f, 0f),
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
            // Знак на двери-аномалии: три кристалла жилы и фиолетовые швы.
            for (int i = 0; i < 3; i++)
            {
                var shard = Box(hinge, "Door_Glyph", new Vector3(-0.18f + i * 0.18f, 1.85f + (i == 1 ? 0.08f : 0f), 21.105f),
                    new Vector3(0.09f, 0.34f, 0.02f), seam, new Vector3(0f, 0f, (i - 1) * -22f));
                shard.transform.SetParent(hinge, true);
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

            // Дверь в инкубатор (Хор): закрытая двустворчатая, [E] — экран уходит в темноту, грузится Хор.
            var incGo = new GameObject("IncubatorDoor");
            incGo.transform.SetParent(logic, true);
            incGo.transform.position = new Vector3(0f, 0f, 58.7f);
            foreach (float x in new[] { -0.73f, 0.73f })
            {
                var leafInc = Box(incGo.transform, "Leaf", new Vector3(x, 1.38f, 58.62f), new Vector3(1.44f, 2.75f, 0.14f), metalDark, null, true);
                leafInc.transform.SetParent(incGo.transform, true);
                for (int i = 0; i < 4; i++)
                {
                    var rib = Box(incGo.transform, "Rib", new Vector3(x, 0.4f + i * 0.65f, 58.54f), new Vector3(1.3f, 0.06f, 0.03f), M("M_Metal_Rust"));
                    rib.transform.SetParent(incGo.transform, true);
                }
            }
            var seamInc = Box(incGo.transform, "Seam_Glow", new Vector3(0f, 1.38f, 58.54f), new Vector3(0.03f, 2.7f, 0.02f), crystal);
            seamInc.transform.SetParent(incGo.transform, true);
            foreach (var (dx, dy) in new[] { (0f, 0.22f), (-0.19f, -0.11f), (0.19f, -0.11f) })
            {
                var ring = Cyl(incGo.transform, "Symbol_Ring", new Vector3(dx, 2.0f + dy, 58.53f), new Vector3(0.26f, 0.01f, 0.26f), seam,
                    new Vector3(90f, 0f, 0f));
                ring.transform.SetParent(incGo.transform, true);
            }
            var tdoor = incGo.AddComponent<TransitionDoor>();
            Set(tdoor, "sceneName", "SC_Zone3_Choir");
            Set(tdoor, "requireFlag", "");
            Set(tdoor, "fadeSeconds", 1.2f);

            // Слухач: стоит посреди галереи, лицом ко входу. Слышит шаги, двери, щелчок фонаря.
            var listener = Object.FindFirstObjectByType<ListenerAI>(FindObjectsInactive.Include);
            if (listener != null)
            {
                listener.transform.root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                listener.transform.SetPositionAndRotation(new Vector3(0.4f, 0f, 44f), Quaternion.Euler(0f, 180f, 0f));
                var emitters = new List<Object>();
                var doorNoise = hinge.gameObject.AddComponent<NoiseEmitter>();
                emitters.Add(doorNoise);
                foreach (var trap in NoiseTraps) emitters.Add(trap.GetComponent<NoiseEmitter>());
                SetArray(listener, "worldEmitters", emitters);
                // Патруль: медленный обход центрального коридора с остановками «послушать».
                var patrolRoot = Group(logic, "ListenerPatrol");
                var points = new List<Object>();
                foreach (var pp in new[] { new Vector3(1.6f, 0f, 37.5f), new Vector3(1.6f, 0f, 50.5f), new Vector3(-1.5f, 0f, 50.5f), new Vector3(-1.5f, 0f, 37.5f) })
                {
                    var pt = new GameObject("PatrolPoint").transform;
                    pt.SetParent(patrolRoot, true);
                    pt.position = pp;
                    points.Add(pt);
                }
                SetArray(listener, "patrolPoints", points);
            }
            else Debug.LogError("[RebuildOffice] Слухач не найден в сцене — проверь SC_Zone2_Office");
        }

        // ------------------------------------------------------------ свет и пост

        private static void BuildLightAndPost()
        {
            var violet = new Color(0.49f, 0.3f, 1f);
            var red = new Color(1f, 0.16f, 0.1f);

            // Без питания: аварийная красная у входа, зелёная лампа бригадира, две резервные лампы над проходом
            // (мигают), фиолетовое свечение образцов и двери-аномалии, зелёные экраны. Фонарик — главный свет.
            Point(lights, "Emergency_Red", new Vector3(0f, 2.4f, 0.5f), red, 0.9f, 5f);
            Point(lights, "DeskLamp", new Vector3(-5.6f, 1.05f, 9.55f), new Color(0.75f, 1f, 0.6f), 1.6f, 4.5f, true);
            Point(lights, "Aigul_Lamp", new Vector3(-7.4f, 1.4f, 7.0f), new Color(1f, 0.78f, 0.5f), 0.9f, 3.5f, true);
            CeilingLamp(lights, "Aisle_Backup_A", new Vector3(0f, OfficeH - 0.9f, 9f), 0.9f, 7f, true, true);
            CeilingLamp(lights, "Aisle_Backup_B", new Vector3(0f, OfficeH - 0.9f, 17f), 0.7f, 6.5f, true);
            Point(lights, "Monitors_Glow", new Vector3(5.6f, 1.3f, 19.6f), new Color(0.4f, 1f, 0.55f), 0.7f, 3.5f);
            Point(lights, "AnomalyDoor_Glow", new Vector3(0f, 2.4f, 20.4f), violet, 2.4f, 8f, true);
            Point(lights, "AnomalyDoor_Floor_L", new Vector3(-1.85f, 0.4f, 20.3f), violet, 1.1f, 3f);
            Point(lights, "AnomalyDoor_Floor_R", new Vector3(1.9f, 0.4f, 20.3f), violet, 1.1f, 3f);
            CeilingLamp(lights, "Electrical_Dying", new Vector3(13.5f, 2.6f, 12.5f), 2.0f, 8f, true);
            MineLamp(lights, "WallLamp_Bench_Light", new Vector3(9.6f, 2.5f, 17.2f), 0.9f, 4.5f, false);

            // С питанием (power_on): подвесные промышленные лампы над проходом и рабочими зонами.
            CeilingLamp(powered, "Office_Lamp_Aisle_1", new Vector3(0f, OfficeH - 0.9f, 13f), 1.6f, 9f, false, true);
            CeilingLamp(powered, "Office_Lamp_W_1", new Vector3(-6.4f, OfficeH - 0.9f, 8.5f), 1.3f, 7f);
            CeilingLamp(powered, "Office_Lamp_W_2", new Vector3(-6.4f, OfficeH - 0.9f, 16f), 1.3f, 7f);
            CeilingLamp(powered, "Office_Lamp_E_1", new Vector3(6.2f, OfficeH - 0.9f, 9f), 1.3f, 7f);
            CeilingLamp(powered, "Office_Lamp_E_2", new Vector3(6.2f, OfficeH - 0.9f, 17.5f), 1.1f, 7f, true);
            CeilingLamp(powered, "LampRoom_Lamp", new Vector3(0f, 2.5f, 3f), 1.1f, 6f);
            Point(powered, "Blast_Warning", new Vector3(0f, 2.3f, 20.6f), new Color(1f, 0.6f, 0.15f), 1.2f, 4f);

            // Комната Слухача: редкие тёплые лампы, красные сигнальные на крепи, фиолетовые кристаллы.
            // Центр — полутёмный (там ходит Слухач), края читаются.
            MineLamp(lights, "Gallery_Lamp_Entry", new Vector3(-1.2f, GalleryH - 0.75f, 25.5f), 1.8f, 8f, false, true);
            MineLamp(lights, "Gallery_Lamp_Mid", new Vector3(0.6f, GalleryH - 0.75f, 40f), 1.0f, 7f, true);
            MineLamp(lights, "Gallery_Lamp_Bench", new Vector3(4.8f, 2.4f, 52f), 1.4f, 7f, true);
            foreach (var (name, pos) in new[] { ("Red_W_27", new Vector3(-5.3f, 2.3f, 27f)), ("Red_E_37", new Vector3(5.3f, 2.3f, 37f)),
                         ("Red_W_47", new Vector3(-5.3f, 2.3f, 47f)), ("Red_E_57", new Vector3(5.3f, 2.3f, 57f)) })
            {
                var g = Group(props, "RedLamp_" + name);
                Box(g, "Housing", pos, new Vector3(0.18f, 0.28f, 0.18f), metalDark);
                Box(g, "Glass", pos + Vector3.down * 0.02f, new Vector3(0.14f, 0.2f, 0.2f), M("M_Emissive_DangerRed"));
                Point(lights, "Gallery_" + name, pos + new Vector3(pos.x < 0 ? 0.25f : -0.25f, 0f, 0f), red, 0.9f, 4.5f);
            }
            // фонари на ящиках у обхода
            foreach (var pos in new[] { new Vector3(-3.4f, 1.1f, 27.3f + 0f), new Vector3(-3.4f, 0.9f, 43.1f) })
            {
                var g = Group(props, "Lantern");
                Box(g, "Base", pos + Vector3.up * 0.62f, new Vector3(0.16f, 0.04f, 0.16f), metalDark);
                Cyl(g, "Glass", pos + Vector3.up * 0.75f, new Vector3(0.12f, 0.1f, 0.12f), M("M_Emissive_WarmLamp"));
                Box(g, "Top", pos + Vector3.up * 0.88f, new Vector3(0.16f, 0.04f, 0.16f), metalDark);
                Point(lights, "Lantern_Light", pos + Vector3.up * 0.8f, new Color(1f, 0.7f, 0.4f), 0.7f, 3.5f);
            }
            Point(lights, "Crystal_W_1_Glow", new Vector3(-5.2f, 0.8f, 30.5f), violet, 1.0f, 4f);
            Point(lights, "Crystal_E_1_Glow", new Vector3(5.2f, 0.9f, 33.8f), violet, 1.0f, 4f);
            Point(lights, "Crystal_W_2_Glow", new Vector3(-5.2f, 0.8f, 44f), violet, 0.8f, 3.5f);
            Point(lights, "Crystal_E_2_Glow", new Vector3(5.2f, 0.9f, 49.5f), violet, 0.9f, 4f);
            Point(lights, "IncubatorDoor_Glow", new Vector3(0f, 2.6f, 58.2f), violet, 2.6f, 9f, true);
            Point(lights, "IncubatorDoor_Floor", new Vector3(0f, 0.5f, 57.8f), violet, 1.2f, 4f);

            Atmosphere(new Color(0.08f, 0.072f, 0.105f), 0.055f, new Color(0.045f, 0.038f, 0.05f));
            var profile = Profile($"{ZonesArtDir}/PP_Office.asset");
            Tune(profile, 0.45f, 14f, -4f, new Color(1f, 0.93f, 0.86f), 0.32f, 0.38f, 0.18f);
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
