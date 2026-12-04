using System.Collections.Generic;
using System.Linq;
using DeepBelow.Core;
using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Jam.EditorTools.Rebuild.ZoneKit;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Штольня «Пятая вертикаль», собранная с нуля (STORY §8.2, GAME_DESIGN §2.2–2.3, ref_01, ref_03).
    ///
    /// Маршрут (+Z — вглубь):
    ///   Грот пробуждения (камень, каска, фонарь, записка спасателя, заваленный старый ствол за спиной)
    ///   → штольня с крепью, рельсами, вагонеткой и знаком «V-5» → обвал за спиной
    ///   → развилка: слева жила светится и зовёт голос (followed_voice_1), справа тихий штрек
    ///     с насечками Архива на камне (ignored_voice_1) → обе ветки сходятся в зале у двери в Контору.
    ///
    /// Сохраняет: игрока, UI, звук, паузу, затемнение, объём, а также Rockfall_Z1, CollapseZone,
    /// Door_Z1 со всеми ссылками (FlashlightPickup удаляется: герой уже с фонарём). Остальное пересоздаётся.
    /// </summary>
    public static class RebuildMine
    {
        public const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private static readonly string[] Kept = { "Rockfall_Z1", "CollapseZone", "Door_Z1" };

        private static Material rock, stone, wood, woodOld, metal, metalDark, crystal, seam, puddle, cold, paper, yellow;
        private static Transform world, geo, skin, props, lights, logic;
        private static readonly List<Vector3> Avoid = new List<Vector3>();

        [MenuItem("Jam/Rebuild Zones/1 — Штольня")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[RebuildMine] выйди из Play Mode"); return; }
            Rng = new System.Random(1987);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var kept = Kept.Select(n => Rescue(FindAnywhere(scene, n))).Where(g => g != null).ToList();
            ClearWorld(scene, r => kept.Contains(r));
            foreach (var n in Kept)
                if (kept.All(k => k.name != n)) Debug.LogError($"[RebuildMine] не найден {n} — проверь сцену");

            LoadMaterials();
            world = Root("World_Z1");
            geo = Group(world, "Geometry");
            skin = Group(world, "RockSkin");
            props = Group(world, "Props");
            lights = Group(world, "Lights");
            logic = Root("Gameplay_Z1");

            Avoid.Clear();
            Avoid.Add(new Vector3(-5f, 1.4f, -0.5f));   // записка спасателя
            Avoid.Add(new Vector3(-1.6f, 1.5f, 8f));    // знак V-5
            Avoid.Add(new Vector3(13.5f, 1.3f, 30f));   // насечки Архива
            Avoid.Add(new Vector3(0f, 1.2f, 42f));      // дверь

            BuildGrotto();
            BuildTunnel();
            BuildJunction();
            BuildBranches();
            BuildDoorHall();
            BuildGameplay(kept);
            BuildLightAndPost();

            AlibiGhostPass.SetupOpenScene(scene);   // призрак Алиби на репликах Голоса
            Save(scene);
            Debug.Log($"[RebuildMine] Штольня пересобрана: {world.GetComponentsInChildren<Transform>().Length} объектов мира, "
                      + $"{Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} источников света");
        }

        private static void LoadMaterials()
        {
            rock = M("M_Rock_Cave");
            stone = M("M_Stone_Dark");
            wood = M("M_Wood_Beam");
            woodOld = M("M_Wood_Mine");
            metal = M("M_Metal_Rust");
            metalDark = M("M_Z2_Metal_Dark");
            crystal = M("M_Crystal_Emissive");
            seam = M("M_Crystal_Seam_Emissive");
            puddle = M("M_Z2_Puddle");
            cold = M("M_Emissive_ColdArchive");
            paper = M("M_Paper_Note");
            yellow = M("M_Z2_Yellow");
        }

        // ------------------------------------------------------------ helpers

        private static void SkinX(float z, float x0, float x1, float h, int inward)
            => RockSkin(skin, new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), new Vector3(0f, 0f, inward), h,
                Rng.NextDouble() < 0.5 ? rock : stone, Avoid);

        private static void SkinZ(float x, float z0, float z1, float h, int inward)
            => RockSkin(skin, new Vector3(x, 0f, z0), new Vector3(x, 0f, z1), new Vector3(inward, 0f, 0f), h,
                Rng.NextDouble() < 0.5 ? rock : stone, Avoid);

        private static void Room(string n, float x0, float x1, float z0, float z1, float h)
        {
            Floor(geo, n + "_Floor", x0, x1, z0, z1, stone);
            Ceil(geo, n + "_Ceiling", x0, x1, z0, z1, h, rock);
            CeilingSkin(skin, x0, x1, z0, z1, h, rock);
        }

        /// <summary>Рама крепи поперёк штольни, идущей вдоль Z. broken — сломанный верхняк.</summary>
        private static void CribZ(float z, float halfWidth, float h, bool broken = false)
        {
            var g = Group(props, $"Crib_{z:0.#}");
            float px = halfWidth - 0.2f;
            Solid(g, "Post_L", new Vector3(-px, h * 0.5f - 0.05f, z), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            Solid(g, "Post_R", new Vector3(px, h * 0.5f - 0.05f, z), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            if (broken)
            {
                Beam(g, "Cap_Broken_A", new Vector3(-px - 0.1f, h - 0.15f, z), new Vector3(0.1f, h - 0.42f, z + 0.15f), 0.24f, wood);
                Beam(g, "Cap_Broken_B", new Vector3(px + 0.1f, h - 0.15f, z), new Vector3(0.35f, h - 0.3f, z - 0.1f), 0.24f, wood);
            }
            else
            {
                Box(g, "Cap", new Vector3(0f, h - 0.15f, z), new Vector3(halfWidth * 2f - 0.05f, 0.24f, 0.26f), wood);
                Beam(g, "Brace_L", new Vector3(-px, h - 0.65f, z), new Vector3(-px + 0.45f, h - 0.27f, z), 0.12f, woodOld);
                Beam(g, "Brace_R", new Vector3(px, h - 0.65f, z), new Vector3(px - 0.45f, h - 0.27f, z), 0.12f, woodOld);
            }
            // затяжка: доски над верхняком
            for (int i = -2; i <= 2; i++)
                Box(g, "Lagging", new Vector3(i * 0.55f + Ri(0.06f), h - 0.02f, z + 1f), new Vector3(0.26f, 0.05f, 2.05f), woodOld,
                    new Vector3(0f, Ri(2f), Ri(2f)));
        }

        /// <summary>Рама крепи поперёк выработки, идущей вдоль X.</summary>
        private static void CribX(float x, float zCenter, float halfWidth, float h)
        {
            var g = Group(props, $"CribX_{x:0.#}_{zCenter:0.#}");
            float pz = halfWidth - 0.2f;
            Solid(g, "Post_A", new Vector3(x, h * 0.5f - 0.05f, zCenter - pz), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            Solid(g, "Post_B", new Vector3(x, h * 0.5f - 0.05f, zCenter + pz), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            Box(g, "Cap", new Vector3(x, h - 0.15f, zCenter), new Vector3(0.26f, 0.24f, halfWidth * 2f - 0.05f), wood);
        }

        private static void RailsZ(float x, float z0, float z1, bool broken = false)
        {
            var g = Group(props, $"Rails_Z_{x:0.#}_{z0:0}");
            float len = z1 - z0;
            if (!broken)
            {
                Box(g, "Rail_L", new Vector3(x - 0.36f, 0.09f, (z0 + z1) * 0.5f), new Vector3(0.06f, 0.08f, len), metal);
                Box(g, "Rail_R", new Vector3(x + 0.36f, 0.09f, (z0 + z1) * 0.5f), new Vector3(0.06f, 0.08f, len), metal);
            }
            for (float z = z0 + 0.35f; z < z1; z += 0.7f)
            {
                if (broken && Rng.NextDouble() < 0.4) continue;
                Box(g, "Sleeper", new Vector3(x + Ri(0.04f), 0.03f, z), new Vector3(1.05f, 0.07f, 0.2f), woodOld,
                    new Vector3(0f, broken ? Ri(18f) : Ri(2.5f), 0f));
            }
            NoShadows(g.gameObject);
        }

        private static void RailsX(float z, float x0, float x1)
        {
            var g = Group(props, $"Rails_X_{z:0.#}_{x0:0}");
            float len = Mathf.Abs(x1 - x0);
            float cx = (x0 + x1) * 0.5f;
            Box(g, "Rail_L", new Vector3(cx, 0.09f, z - 0.36f), new Vector3(len, 0.08f, 0.06f), metal);
            Box(g, "Rail_R", new Vector3(cx, 0.09f, z + 0.36f), new Vector3(len, 0.08f, 0.06f), metal);
            for (float x = Mathf.Min(x0, x1) + 0.35f; x < Mathf.Max(x0, x1); x += 0.7f)
                Box(g, "Sleeper", new Vector3(x, 0.03f, z + Ri(0.04f)), new Vector3(0.2f, 0.07f, 1.05f), woodOld,
                    new Vector3(0f, Ri(2.5f), 0f));
            NoShadows(g.gameObject);
        }

        /// <summary>Провисающий кабель вдоль Z.</summary>
        private static void CableZ(float x, float y, float z0, float z1)
        {
            var g = Group(props, $"Cable_{x:0.#}_{z0:0}");
            for (float z = z0; z < z1 - 0.1f; z += 2f)
            {
                float zEnd = Mathf.Min(z + 2f, z1);
                var mid = new Vector3(x, y - 0.18f, (z + zEnd) * 0.5f);
                Beam(g, "Cable", new Vector3(x, y, z), mid, 0.035f, metalDark, false, true);
                Beam(g, "Cable", mid, new Vector3(x, y, zEnd), 0.035f, metalDark, false, true);
                Box(g, "Hook", new Vector3(x, y + 0.06f, z), new Vector3(0.04f, 0.14f, 0.04f), metal);
            }
            NoShadows(g.gameObject);
        }

        private static float Ri(float a) => R(-a, a);

        /// <summary>Ржавая вагонетка с номером (ref_01). Коллайдер — одна коробка.</summary>
        private static void Cart(Vector3 pos, float yaw, string number, bool tipped = false)
        {
            var g = Group(props, "MineCart_" + number);
            g.position = pos;
            g.rotation = Quaternion.Euler(tipped ? 0f : 0f, yaw, tipped ? 14f : 0f);
            Transform t = g;
            void Part(string n, Vector3 lp, Vector3 s, Material m, PrimitiveType type = PrimitiveType.Cube, Vector3? e = null)
            {
                var go = Deco(t, n, type, t.TransformPoint(lp), s, m);
                go.transform.rotation = t.rotation * Quaternion.Euler(e ?? Vector3.zero);
            }
            Part("Bottom", new Vector3(0f, 0.42f, 0f), new Vector3(0.9f, 0.06f, 1.5f), metal);
            Part("Side_L", new Vector3(-0.47f, 0.78f, 0f), new Vector3(0.05f, 0.7f, 1.6f), metal, PrimitiveType.Cube, new Vector3(0f, 0f, -7f));
            Part("Side_R", new Vector3(0.47f, 0.78f, 0f), new Vector3(0.05f, 0.7f, 1.6f), metal, PrimitiveType.Cube, new Vector3(0f, 0f, 7f));
            Part("End_F", new Vector3(0f, 0.78f, 0.78f), new Vector3(1.0f, 0.7f, 0.05f), metal);
            Part("End_B", new Vector3(0f, 0.78f, -0.78f), new Vector3(1.0f, 0.7f, 0.05f), metal);
            Part("Rim_F", new Vector3(0f, 1.14f, 0.8f), new Vector3(1.06f, 0.05f, 0.07f), metalDark);
            Part("Rim_B", new Vector3(0f, 1.14f, -0.8f), new Vector3(1.06f, 0.05f, 0.07f), metalDark);
            Part("Ore", new Vector3(0f, 0.95f, 0f), new Vector3(0.82f, 0.25f, 1.4f), stone, PrimitiveType.Sphere);
            Part("Axle_F", new Vector3(0f, 0.25f, 0.5f), new Vector3(0.06f, 0.5f, 0.06f), metalDark, PrimitiveType.Cylinder, new Vector3(0f, 0f, 90f));
            Part("Axle_B", new Vector3(0f, 0.25f, -0.5f), new Vector3(0.06f, 0.5f, 0.06f), metalDark, PrimitiveType.Cylinder, new Vector3(0f, 0f, 90f));
            foreach (var (x, z) in new[] { (-0.38f, 0.5f), (0.38f, 0.5f), (-0.38f, -0.5f), (0.38f, -0.5f) })
                Part("Wheel", new Vector3(x, 0.24f, z), new Vector3(0.44f, 0.04f, 0.44f), metalDark, PrimitiveType.Cylinder, new Vector3(0f, 0f, 90f));
            var label = Label(g, "Number", number, t.TransformPoint(new Vector3(0f, 0.82f, -0.81f)),
                (t.rotation * Quaternion.Euler(0f, 0f, 0f)).eulerAngles, 0.22f, new Color(0.82f, 0.78f, 0.66f));
            label.transform.rotation = t.rotation;
            var col = new GameObject("Collider", typeof(BoxCollider));
            col.transform.SetParent(g, false);
            col.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            col.GetComponent<BoxCollider>().size = new Vector3(1.05f, 1.2f, 1.7f);
        }

        /// <summary>Каска с налобной лампой — память о брате (GAME_DESIGN §4).</summary>
        private static void Helmet(Vector3 pos, float yaw)
        {
            var g = Group(props, "Helmet_Alibi");
            g.position = pos;
            g.rotation = Quaternion.Euler(-12f, yaw, 6f);
            var dome = Ball(g, "Dome", pos + Vector3.up * 0.1f, new Vector3(0.3f, 0.24f, 0.34f), yellow);
            dome.transform.rotation = g.rotation;
            var brim = Cyl(g, "Brim", pos + Vector3.up * 0.03f, new Vector3(0.38f, 0.012f, 0.42f), yellow);
            brim.transform.rotation = g.rotation;
            var lamp = Cyl(g, "Lamp", g.TransformPoint(new Vector3(0f, 0.13f, 0.17f)), new Vector3(0.08f, 0.025f, 0.08f), metal);
            lamp.transform.rotation = g.rotation * Quaternion.Euler(80f, 0f, 0f);
        }

        // ------------------------------------------------------------ грот пробуждения

        private static void BuildGrotto()
        {
            const float h = 3.4f;
            Room("Grotto", -5f, 5f, -5f, 4.5f, h);
            WallZ(geo, "Grotto_W", -5f, -5f, 4.5f, h, +1, rock);
            WallZ(geo, "Grotto_E", 5f, -5f, 4.5f, h, -1, rock);
            WallX(geo, "Grotto_S_L", -5f, -5f, -0.7f, h, +1, rock);
            WallX(geo, "Grotto_S_R", -5f, 0.7f, 5f, h, +1, rock);
            LintelX(geo, "Grotto_S_Lintel", -5.5f, -0.7f, 0.7f, 2.5f, h + 0.5f, rock);
            WallX(geo, "Grotto_N_L", 4.5f, -5f, -1.6f, h, -1, rock);
            WallX(geo, "Grotto_N_R", 4.5f, 1.6f, 5f, h, -1, rock);
            LintelX(geo, "Grotto_N_Lintel", 5f, -1.6f, 1.6f, 2.6f, h + 0.5f, rock);

            SkinZ(-5f, -5f, 4.5f, h, +1);
            SkinZ(5f, -5f, 4.5f, h, -1);
            SkinX(-5f, -5f, -0.7f, h, +1);
            SkinX(-5f, 0.7f, 5f, h, +1);
            SkinX(4.5f, -5f, -1.6f, h, -1);
            SkinX(4.5f, 1.6f, 5f, h, -1);

            // Старый ствол за спиной: узкая щель, завал, сверху сочится серый свет. Выйти нельзя.
            Floor(geo, "Shaft_Floor", -0.7f, 0.7f, -9f, -5f, stone);
            Ceil(geo, "Shaft_Ceiling", -0.7f, 0.7f, -9f, -5f, 2.5f, rock);
            WallZ(geo, "Shaft_W", -0.7f, -9f, -5f, 2.5f, +1, rock);
            WallZ(geo, "Shaft_E", 0.7f, -9f, -5f, 2.5f, -1, rock);
            WallX(geo, "Shaft_End", -9f, -0.7f, 0.7f, 2.5f, +1, rock);
            var cave = Group(props, "Shaft_Collapse");
            for (int i = 0; i < 9; i++)
            {
                float z = R(-8.6f, -6.4f);
                float s = R(0.5f, 1.0f);
                var b = Deco(cave, "Boulder", PrimitiveType.Cube, new Vector3(R(-0.4f, 0.4f), R(0.2f, 1.6f), z),
                    new Vector3(s, s * 0.8f, s), Rng.NextDouble() < 0.5 ? rock : stone);
                b.transform.rotation = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360));
            }
            Beam(cave, "OldPost", new Vector3(-0.45f, 0f, -6.2f), new Vector3(0.3f, 2.2f, -6.6f), 0.2f, woodOld);
            Box(props, "Daylight_Slit", new Vector3(0f, 2.3f, -8.4f), new Vector3(0.35f, 0.05f, 0.9f), cold);
            Blocker(logic, "Shaft_Barrier", new Vector3(0f, 1.3f, -5.6f), new Vector3(1.6f, 2.8f, 0.4f));

            // Камень, на котором герой очнулся, каска брата рядом.
            var slab = Solid(props, "WakeStone", new Vector3(-0.2f, 0.18f, -3.6f), new Vector3(1.8f, 0.36f, 1.1f), stone,
                new Vector3(0f, 8f, 2f));
            slab.name = "WakeStone";
            Helmet(new Vector3(-1.3f, 0.05f, -2.7f), 150f);
            Rubble(props, new Vector3(-3.6f, 0f, -3.4f), 1.2f, 12, rock);
            Rubble(props, new Vector3(3.8f, 0f, 1.5f), 1.0f, 9, stone);
            Rubble(props, new Vector3(3.2f, 0f, -4.0f), 0.9f, 7, rock);
            Puddle(props, new Vector3(2.2f, 0f, -0.8f), 1.6f, 1.1f, puddle);
            Puddle(props, new Vector3(-2.0f, 0f, 2.4f), 1.1f, 0.8f, puddle);

            // Доска с запиской спасателя на западной стене.
            Box(props, "NoteBoard", new Vector3(-4.86f, 1.35f, -0.5f), new Vector3(0.06f, 0.75f, 0.95f), woodOld);
            Box(props, "NoteBoard_Nail", new Vector3(-4.8f, 1.66f, -0.5f), new Vector3(0.03f, 0.03f, 0.03f), metal);

            // Первые кристаллы: тихая жила у потолка и в углу — фиолетовый как ориентир.
            Crystals(props, "Crystal_Grotto_NE", new Vector3(4.6f, 2.6f, 3.0f), new Vector3(-1f, -0.4f, -0.3f), 6, 0.45f, crystal);
            Crystals(props, "Crystal_Grotto_W", new Vector3(-3.9f, 0f, 3.6f), Vector3.up, 5, 0.35f, crystal);
            Box(props, "Seam_Grotto", new Vector3(4.82f, 2.1f, 1.2f), new Vector3(0.05f, 0.12f, 3.2f), seam, new Vector3(18f, 0f, 0f));
        }

        // ------------------------------------------------------------ штольня

        private static void BuildTunnel()
        {
            const float h = 2.6f;
            Room("Tunnel", -1.6f, 1.6f, 4.5f, 22f, h);
            WallZ(geo, "Tunnel_W", -1.6f, 4.5f, 22f, h, +1, rock);
            WallZ(geo, "Tunnel_E", 1.6f, 4.5f, 22f, h, -1, rock);
            SkinZ(-1.6f, 4.5f, 22f, h, +1);
            SkinZ(1.6f, 4.5f, 22f, h, -1);

            foreach (float z in new[] { 6f, 8f, 10f, 14f, 16f, 18f, 20f }) CribZ(z, 1.6f, h);
            CribZ(12f, 1.6f, h, broken: true);
            RailsZ(0f, 4.6f, 24.6f);
            CableZ(1.25f, 2.42f, 5f, 22f);

            // Знак «V-5» на камне слева (ref_01): плита, трафарет, черта.
            Box(props, "V5_Slab", new Vector3(-1.5f, 1.45f, 8f), new Vector3(0.12f, 1.1f, 0.95f), stone, new Vector3(0f, 0f, -4f));
            Label(props, "V5_Stencil", "V-5", new Vector3(-1.43f, 1.58f, 8f), new Vector3(0f, -90f, 0f), 0.42f,
                new Color(0.86f, 0.83f, 0.72f));
            Box(props, "V5_Underline", new Vector3(-1.435f, 1.22f, 8f), new Vector3(0.01f, 0.05f, 0.6f),
                M("M_Z2_Paper"));

            Cart(new Vector3(1.05f, 0f, 17.2f), 0f, "07");
            Rubble(props, new Vector3(-1.1f, 0f, 9.5f), 0.5f, 6, rock);
            Rubble(props, new Vector3(1.15f, 0f, 14.6f), 0.45f, 5, stone);
            Rubble(props, new Vector3(-1.15f, 0f, 19.5f), 0.5f, 6, rock);
            for (float z = 6.5f; z < 21f; z += R(2.2f, 3.4f))
                Puddle(props, new Vector3(R(-0.6f, 0.6f), 0f, z), R(0.6f, 1.3f), R(0.5f, 1.2f), puddle);

            // Сталактиты из крепи (ref_01): ржавые потёки над головой, выше 2.25 м.
            for (int i = 0; i < 5; i++)
            {
                var s = Box(props, "Drip", new Vector3(R(-0.9f, 0.9f), 2.38f, R(6f, 21f)), new Vector3(0.06f, 0.22f, 0.06f), rock,
                    new Vector3(0f, R(0, 90), 180f));
                NoShadows(s);
            }
        }

        // ------------------------------------------------------------ развилка

        private static void BuildJunction()
        {
            const float h = 3.2f;
            Room("Junction", -4f, 4f, 22f, 28f, h);
            WallX(geo, "Junction_S_L", 22f, -4f, -1.6f, h, +1, rock);
            WallX(geo, "Junction_S_R", 22f, 1.6f, 4f, h, +1, rock);
            LintelX(geo, "Junction_S_Lintel", 21.5f, -1.6f, 1.6f, 2.6f, h + 0.5f, rock);
            WallX(geo, "Junction_N", 28f, -4f, 4f, h, -1, rock);
            WallZ(geo, "Junction_W_S", -4f, 22f, 23.5f, h, +1, rock);
            WallZ(geo, "Junction_W_N", -4f, 26.5f, 28f, h, +1, rock);
            LintelZ(geo, "Junction_W_Lintel", -4.5f, 23.5f, 26.5f, 2.6f, h + 0.5f, rock);
            WallZ(geo, "Junction_E_S", 4f, 22f, 23.5f, h, -1, rock);
            WallZ(geo, "Junction_E_N", 4f, 26.5f, 28f, h, -1, rock);
            LintelZ(geo, "Junction_E_Lintel", 4.5f, 23.5f, 26.5f, 2.6f, h + 0.5f, rock);

            SkinX(22f, -4f, -1.6f, h, +1);
            SkinX(22f, 1.6f, 4f, h, +1);
            SkinX(28f, -4f, 4f, h, -1);
            SkinZ(-4f, 22f, 23.5f, h, +1);
            SkinZ(-4f, 26.5f, 28f, h, +1);
            SkinZ(4f, 22f, 23.5f, h, -1);
            SkinZ(4f, 26.5f, 28f, h, -1);

            // Поворотный круг для вагонеток и брошенный инструмент.
            Cyl(props, "Turntable", new Vector3(0f, 0.02f, 25f), new Vector3(1.9f, 0.025f, 1.9f), metalDark);
            Box(props, "Pick_Handle", new Vector3(2.9f, 0.05f, 26.8f), new Vector3(0.05f, 0.05f, 0.9f), woodOld, new Vector3(0f, 32f, 0f));
            Box(props, "Pick_Head", new Vector3(3.15f, 0.06f, 27.2f), new Vector3(0.5f, 0.05f, 0.06f), metal, new Vector3(0f, 32f, 0f));
            Cyl(props, "Barrel", new Vector3(-3.3f, 0.45f, 27.3f), new Vector3(0.6f, 0.45f, 0.6f), metal, null, true);
            Box(props, "Crate", new Vector3(3.2f, 0.3f, 22.7f), new Vector3(0.8f, 0.6f, 0.6f), woodOld, new Vector3(0f, 12f, 0f), true);
            Rubble(props, new Vector3(-3.2f, 0f, 22.8f), 0.6f, 7, rock);

            // Указатели: выцветшая стрелка на северной стене — к стволу (налево), правый штрек заколочен.
            var paint = M("M_Z2_Paper");
            Box(props, "Arrow_Shaft", new Vector3(-2.6f, 2.0f, 27.47f), new Vector3(0.9f, 0.07f, 0.02f), paint);
            Box(props, "Arrow_Head_A", new Vector3(-2.98f, 2.08f, 27.47f), new Vector3(0.28f, 0.07f, 0.02f), paint, new Vector3(0f, 0f, 40f));
            Box(props, "Arrow_Head_B", new Vector3(-2.98f, 1.92f, 27.47f), new Vector3(0.28f, 0.07f, 0.02f), paint, new Vector3(0f, 0f, -40f));
            Beam(props, "Boarded_A", new Vector3(3.7f, 0.9f, 23.6f), new Vector3(3.7f, 1.9f, 26.4f), 0.08f, woodOld);
            Beam(props, "Boarded_B", new Vector3(3.7f, 1.9f, 23.6f), new Vector3(3.7f, 0.9f, 26.4f), 0.08f, woodOld);
        }

        // ------------------------------------------------------------ две ветки

        private static void BuildBranches()
        {
            const float h = 2.6f;

            // ЛЕВАЯ — голос. Рельсы, жила светится всё ярче.
            Room("Left_Drift", -13.5f, -4f, 23.5f, 26.5f, h);
            Room("Left_Leg", -13.5f, -10.5f, 26.5f, 38f, h);
            WallX(geo, "Left_Drift_S", 23.5f, -13.5f, -4f, h, +1, rock);
            WallX(geo, "Left_Drift_N", 26.5f, -10.5f, -4f, h, -1, rock);
            WallZ(geo, "Left_Outer", -13.5f, 23.5f, 42f, 3f, +1, rock);
            WallZ(geo, "Left_Inner", -10.5f, 26.5f, 38f, h, -1, rock);
            SkinX(23.5f, -13.5f, -4f, h, +1);
            SkinX(26.5f, -10.5f, -4f, h, -1);
            SkinZ(-13.5f, 23.5f, 38f, h, +1);
            SkinZ(-10.5f, 26.5f, 38f, h, -1);
            foreach (float x in new[] { -5.5f, -7.5f, -9.5f }) CribX(x, 25f, 1.5f, h);
            foreach (float z in new[] { 29f, 31f, 33f, 35f, 37f }) CribAtX(-12f, z, 1.5f, h);
            RailsX(25f, -4f, -12.6f);
            RailsZ(-12f, 25.4f, 38f);
            for (int i = 0; i < 4; i++)
            {
                float z = 27.5f + i * 2.6f;
                Crystals(props, $"Crystal_Voice_{i}", new Vector3(-13.35f, R(0.3f, 1.6f), z), new Vector3(1f, 0.25f, 0f),
                    5 + i, 0.3f + i * 0.06f, crystal);
            }
            Box(props, "Seam_Left_A", new Vector3(-8f, 1.9f, 23.56f), new Vector3(5f, 0.1f, 0.05f), seam, new Vector3(0f, 0f, 6f));
            Box(props, "Seam_Left_B", new Vector3(-13.44f, 1.3f, 32f), new Vector3(0.05f, 0.08f, 9f), seam, new Vector3(-5f, 0f, 0f));
            Cart(new Vector3(-9f, 0f, 41.2f), 90f, "11", tipped: true);
            Rubble(props, new Vector3(-11f, 0f, 27.4f), 0.5f, 6, rock);

            // ПРАВАЯ — тишина. Старый штрек без рельсов, обвалившаяся затяжка, насечки Архива.
            Room("Right_Drift", 4f, 13.5f, 23.5f, 26.5f, h);
            Room("Right_Leg", 10.5f, 13.5f, 26.5f, 38f, h);
            WallX(geo, "Right_Drift_S", 23.5f, 4f, 13.5f, h, +1, rock);
            WallX(geo, "Right_Drift_N", 26.5f, 4f, 10.5f, h, -1, rock);
            WallZ(geo, "Right_Outer", 13.5f, 23.5f, 42f, 3f, -1, rock);
            WallZ(geo, "Right_Inner", 10.5f, 26.5f, 38f, h, +1, rock);
            SkinX(23.5f, 4f, 13.5f, h, +1);
            SkinX(26.5f, 4f, 10.5f, h, -1);
            SkinZ(13.5f, 23.5f, 38f, h, -1);
            SkinZ(10.5f, 26.5f, 38f, h, +1);
            foreach (float x in new[] { 6f, 9f }) CribX(x, 25f, 1.5f, h);
            foreach (float z in new[] { 29f, 33f, 37f }) CribAtX(12f, z, 1.5f, h);
            RailsX25Broken();
            RailsZ(12f, 26.6f, 38f, broken: true);
            Beam(props, "Fallen_Cap", new Vector3(10.7f, 2.3f, 31.2f), new Vector3(13.2f, 1.55f, 30.6f), 0.24f, wood);
            Rubble(props, new Vector3(12.8f, 0f, 30.8f), 0.7f, 10, rock);

            // Насечки Архива на камне (STORY §3.1): три ряда зарубок. Предвестник шифра в Конторе.
            var marks = Group(props, "ArchiveTally_Mine");
            Box(marks, "TallyStone", new Vector3(13.42f, 1.3f, 30f), new Vector3(0.1f, 1.0f, 1.4f), stone);
            for (int row = 0; row < 3; row++)
            {
                int count = new[] { 5, 3, 7 }[row];
                for (int i = 0; i < count; i++)
                {
                    float z = 29.45f + i * 0.15f;
                    float y = 1.62f - row * 0.3f;
                    Box(marks, "Notch", new Vector3(13.36f, y, z), new Vector3(0.02f, 0.2f, 0.025f), seam,
                        new Vector3(0f, 0f, i % 5 == 4 ? 35f : 0f));
                }
            }
            NoShadows(marks.gameObject);
            Box(props, "LunchTin", new Vector3(11.2f, 0.07f, 35.2f), new Vector3(0.28f, 0.14f, 0.2f), metal, new Vector3(0f, 25f, 0f));
            Box(props, "Glove", new Vector3(11.5f, 0.03f, 35.5f), new Vector3(0.12f, 0.04f, 0.22f), M("M_Z2_Cloth"), new Vector3(0f, -40f, 0f));
        }

        private static void RailsX25Broken()
        {
            var g = Group(props, "Rails_Right_Broken");
            for (float x = 4.4f; x < 12.5f; x += 0.7f)
            {
                if (Rng.NextDouble() < 0.45) continue;
                Box(g, "Sleeper", new Vector3(x, 0.03f, 25f + Ri(0.15f)), new Vector3(0.2f, 0.07f, 1.05f), woodOld,
                    new Vector3(0f, Ri(20f), 0f));
            }
            Box(g, "Rail_Bent", new Vector3(7.4f, 0.09f, 24.7f), new Vector3(3.2f, 0.08f, 0.06f), metal, new Vector3(0f, 6f, 4f));
            NoShadows(g.gameObject);
        }

        /// <summary>Рама крепи поперёк выработки вдоль Z, центр выработки на x.</summary>
        private static void CribAtX(float x, float z, float halfWidth, float h)
        {
            var g = Group(props, $"Crib_{x:0.#}_{z:0.#}");
            float px = halfWidth - 0.2f;
            Solid(g, "Post_L", new Vector3(x - px, h * 0.5f - 0.05f, z), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            Solid(g, "Post_R", new Vector3(x + px, h * 0.5f - 0.05f, z), new Vector3(0.22f, h - 0.1f, 0.22f), wood);
            Box(g, "Cap", new Vector3(x, h - 0.15f, z), new Vector3(halfWidth * 2f - 0.05f, 0.24f, 0.26f), wood);
        }

        // ------------------------------------------------------------ зал у двери

        private static void BuildDoorHall()
        {
            const float h = 3.0f;
            Room("DoorHall", -13.5f, 13.5f, 38f, 42f, h);
            WallX(geo, "DoorHall_S", 38f, -10.5f, 10.5f, h, +1, rock);
            LintelX(geo, "DoorHall_S_Lintel_L", 37.5f, -13.5f, -10.5f, 2.6f, h + 0.5f, rock);
            LintelX(geo, "DoorHall_S_Lintel_R", 37.5f, 10.5f, 13.5f, 2.6f, h + 0.5f, rock);
            WallX(geo, "DoorHall_N_L", 42f, -13.5f, -1.3f, h, -1, rock);
            WallX(geo, "DoorHall_N_R", 42f, 1.3f, 13.5f, h, -1, rock);
            LintelX(geo, "DoorHall_N_Lintel", 42.5f, -1.3f, 1.3f, 2.4f, h + 0.5f, rock);
            SkinX(38f, -10.5f, 10.5f, h, +1);
            SkinX(42f, -13.5f, -1.3f, h, -1);
            SkinX(42f, 1.3f, 13.5f, h, -1);

            // Альков за дверью: короткий тамбур, в нём портал в Контору.
            Floor(geo, "Alcove_Floor", -1.6f, 1.6f, 42f, 45.5f, stone);
            Ceil(geo, "Alcove_Ceiling", -1.6f, 1.6f, 42f, 45.5f, 2.6f, rock);
            WallZ(geo, "Alcove_W", -1.6f, 42f, 45.5f, 2.6f, +1, M("M_Z2_Concrete"));
            WallZ(geo, "Alcove_E", 1.6f, 42f, 45.5f, 2.6f, -1, M("M_Z2_Concrete"));
            WallX(geo, "Alcove_End", 45.5f, -1.6f, 1.6f, 2.6f, -1, M("M_Z2_Concrete"));

            // Дверная коробка: бетонный портал в скале, стальная обвязка (контора строилась позже).
            var frame = Group(props, "DoorFrame_Z1");
            Box(frame, "Jamb_L", new Vector3(-1.42f, 1.25f, 41.9f), new Vector3(0.22f, 2.5f, 0.3f), M("M_Z2_Concrete"), null, true);
            Box(frame, "Jamb_R", new Vector3(1.42f, 1.25f, 41.9f), new Vector3(0.22f, 2.5f, 0.3f), M("M_Z2_Concrete"), null, true);
            Box(frame, "Header", new Vector3(0f, 2.55f, 41.9f), new Vector3(3.06f, 0.3f, 0.32f), M("M_Z2_Concrete"));
            Box(frame, "Steel_Top", new Vector3(0f, 2.42f, 41.73f), new Vector3(2.7f, 0.06f, 0.04f), metalDark);
            Box(frame, "Plaque", new Vector3(0f, 2.85f, 41.72f), new Vector3(0.9f, 0.22f, 0.02f), metal);
            Box(frame, "Threshold", new Vector3(0f, 0.03f, 42f), new Vector3(2.6f, 0.06f, 0.5f), metalDark);

            // Жила прорастает вокруг двери: Архив уже здесь.
            Crystals(props, "Crystal_Door_L", new Vector3(-2.3f, 0f, 41.6f), Vector3.up, 6, 0.4f, crystal);
            Crystals(props, "Crystal_Door_R", new Vector3(2.4f, 0.3f, 41.7f), new Vector3(0.2f, 1f, -0.3f), 4, 0.3f, crystal);
            Box(props, "Seam_Door", new Vector3(0f, 2.75f, 41.97f), new Vector3(4.5f, 0.06f, 0.05f), seam, new Vector3(0f, 0f, 4f));

            // Вдоль зала — вентиляционная труба и бочки.
            Beam(props, "VentPipe", new Vector3(-13f, 2.6f, 38.6f), new Vector3(13f, 2.6f, 38.6f), 0.4f, metalDark, false, true);
            Cyl(props, "Barrel_A", new Vector3(-8f, 0.45f, 41.3f), new Vector3(0.6f, 0.45f, 0.6f), metal, null, true);
            Cyl(props, "Barrel_B", new Vector3(-7.3f, 0.45f, 41.4f), new Vector3(0.6f, 0.45f, 0.6f), metal, null, true);
            Box(props, "Crate_A", new Vector3(8f, 0.35f, 41.2f), new Vector3(0.9f, 0.7f, 0.8f), woodOld, new Vector3(0f, -8f, 0f), true);
            Box(props, "Crate_B", new Vector3(8.1f, 0.95f, 41.2f), new Vector3(0.7f, 0.5f, 0.6f), woodOld, new Vector3(0f, 14f, 0f), true);
            Rubble(props, new Vector3(-12.6f, 0f, 39f), 0.6f, 6, rock);
            Rubble(props, new Vector3(12.6f, 0f, 39.2f), 0.6f, 6, rock);
            Puddle(props, new Vector3(-4f, 0f, 40f), 1.8f, 1f, puddle);
            Puddle(props, new Vector3(5f, 0f, 39.6f), 1.2f, 0.8f, puddle);
        }

        // ------------------------------------------------------------ геймплей

        private static void BuildGameplay(List<GameObject> kept)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var cc = player != null ? player.GetComponent<CharacterController>() : null;

            PlacePlayer(new Vector3(0f, 0.1f, -2.4f), 0f);

            GameObject Get(string n) => kept.FirstOrDefault(k => k.name == n);

            // Герой очнулся уже с фонарём (nikto, 5 дек): подбора нет, фонарь включён, F работает сразу.
            foreach (var fp in Object.FindObjectsByType<FlashlightPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(fp.gameObject);
            foreach (var fl in Object.FindObjectsByType<Flashlight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                fl.enabled = true;
                var so = new SerializedObject(fl);
                so.FindProperty("startOn").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // Флаг picked_flashlight нужен голосу Офиса (requires) — ставим его сразу на точке пробуждения.
            FlagZone(logic, "Trigger_HasFlashlight", "picked_flashlight", new Vector3(0f, 1.2f, -2.4f), new Vector3(4f, 3f, 4f));

            var rockfall = Get("Rockfall_Z1");
            if (rockfall != null)
            {
                rockfall.transform.SetParent(logic, true);
                rockfall.transform.SetPositionAndRotation(new Vector3(0f, 0f, 13f), Quaternion.identity);
            }
            var collapse = Get("CollapseZone");
            if (collapse != null)
            {
                collapse.transform.SetParent(logic, true);
                collapse.transform.SetPositionAndRotation(new Vector3(0f, 1.2f, 13f), Quaternion.identity);
                // Завал должен перекрыть всю ширину штольни (3.2 м).
                var blocker = rockfall != null ? rockfall.transform.Find("Blocker") : null;
                var bc = blocker != null ? blocker.GetComponent<BoxCollider>() : null;
                if (bc != null) bc.size = new Vector3(3.4f, 2.6f, bc.size.z);
                var box = collapse.GetComponent<BoxCollider>();
                if (box != null) box.size = new Vector3(3.2f, 2.6f, 1f);
            }

            var door = Get("Door_Z1");
            if (door != null)
            {
                door.transform.SetParent(logic, true);
                door.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                door.transform.position = Vector3.zero;
                var leaf = door.GetComponentsInChildren<Renderer>(true).FirstOrDefault();
                if (leaf != null)
                {
                    var b = leaf.bounds;
                    var shift = new Vector3(-b.center.x, -b.min.y + 0.02f, 42.25f - b.center.z);
                    door.transform.position += shift;
                }
            }

            Note(logic, "Note_Z1", "z1_note_01", "read_note_1", new Vector3(-4.8f, 1.38f, -0.5f), new Vector3(0f, 0f, 90f));

            FlagZone(logic, "FollowedVoice1Trigger", "followed_voice_1", new Vector3(-12f, 1.2f, 31f), new Vector3(3f, 2.4f, 1f));
            FlagZone(logic, "IgnoredVoice1Trigger", "ignored_voice_1", new Vector3(12f, 1.2f, 31f), new Vector3(3f, 2.4f, 1f));
            FlagZone(logic, "DoorTrigger", "reached_door_z1", new Vector3(0f, 1f, 40.3f), new Vector3(6f, 2f, 1.6f));
            Checkpoint(logic, "cp_mine_door", "z1", new Vector3(0f, 0.05f, 39.4f), 0f, cc);

            // Переход в Контору — через дверь: [E] у двери, дверь не открывается, экран уходит в темноту.
            if (door != null)
            {
                foreach (var d in door.GetComponentsInChildren<Door>(true)) Object.DestroyImmediate(d);
                var td = door.AddComponent<TransitionDoor>();
                Set(td, "sceneName", "SC_Zone2_Office");
                Set(td, "requireFlag", "");
                Set(td, "fadeSeconds", 1.1f);
                if (door.GetComponentInChildren<Collider>(true) == null)
                {
                    var leafR = door.GetComponentsInChildren<Renderer>(true).FirstOrDefault();
                    if (leafR != null) leafR.gameObject.AddComponent<BoxCollider>();
                }
            }

            // Пробуждение: лежит, кашляет в темноте, поднимает голову (STORY §8.2, 0:50).
            if (player != null)
            {
                var wake = new GameObject("WakeUp").AddComponent<WakeUpSequence>();
                wake.transform.SetParent(logic, false);
                var locks = new List<Object>
                {
                    player, player.GetComponent<PlayerLook>(), player.GetComponent<PlayerInteractor>()
                };
                SetArray(wake, "lockedWhileWaking", locks.Where(o => o != null).ToList());
                var camRoot = player.transform.Find("CameraRoot");
                Set(wake, "cameraRoot", camRoot);
                Set(wake, "zone", "z1");
            }
        }

        // ------------------------------------------------------------ свет и пост

        private static void BuildLightAndPost()
        {
            var violet = new Color(0.49f, 0.3f, 1f);
            var grey = new Color(0.62f, 0.68f, 0.78f);

            // Грот: серый свет из завала, фиолетовая жила. Тёплый — только фонарь.
            Spot(lights, "Daylight_Shaft", new Vector3(0f, 2.3f, -8.3f), new Vector3(0f, 0f, -3.5f), grey, 2.2f, 9f, 55f, true);
            Point(lights, "Crystal_Grotto_NE", new Vector3(4.1f, 2.4f, 2.8f), violet, 1.4f, 5.5f);
            Point(lights, "Crystal_Grotto_W", new Vector3(-3.7f, 0.6f, 3.4f), violet, 0.9f, 3.5f);

            // Штольня: ровная лампа у V-5, мигающая в глубине («иди на свет»).
            MineLamp(lights, "Lamp_Tunnel_A", new Vector3(0.6f, 2.2f, 9.9f), 1.1f, 6.5f, false);
            MineLamp(lights, "Lamp_Tunnel_Deep", new Vector3(-0.5f, 2.2f, 19.9f), 1.6f, 7.5f, true, true);

            // Развилка: лампа над поворотным кругом.
            MineLamp(lights, "Lamp_Junction", new Vector3(0f, 2.8f, 25f), 1.3f, 7f, false, true);

            // Левая ветка: жила разгорается, свет зовёт.
            Point(lights, "Voice_Glow_A", new Vector3(-8f, 1.7f, 24f), violet, 1.0f, 4.5f);
            Point(lights, "Voice_Glow_B", new Vector3(-12.9f, 1.0f, 30f), violet, 1.4f, 5f);
            Point(lights, "Voice_Glow_C", new Vector3(-12.9f, 1.2f, 35.5f), violet, 1.8f, 5.5f);

            // Правая ветка: почти темно, только еле живая лампа и свечение насечек.
            MineLamp(lights, "Lamp_Right_Dying", new Vector3(12f, 2.2f, 34f), 0.45f, 4.5f, true);
            Point(lights, "Tally_Glow", new Vector3(13f, 1.3f, 30f), violet, 0.5f, 2.2f);

            // Зал у двери.
            MineLamp(lights, "Lamp_Door_L", new Vector3(-2.4f, 2.5f, 41.4f), 1.2f, 6f, false);
            MineLamp(lights, "Lamp_Door_R", new Vector3(2.4f, 2.5f, 41.4f), 1.0f, 6f, true);
            Point(lights, "Door_Crystal", new Vector3(-2.2f, 0.8f, 41.2f), violet, 1.0f, 3.5f);
            Point(lights, "Office_Leak", new Vector3(0f, 1.3f, 44.6f), new Color(1f, 0.78f, 0.5f), 1.6f, 4f);

            Atmosphere(new Color(0.078f, 0.075f, 0.102f), 0.055f, new Color(0.035f, 0.032f, 0.042f));
            var profile = Profile($"{ArtDir}/PP_Mine.asset");
            Tune(profile, 0.35f, 14f, -12f, new Color(1f, 0.95f, 0.88f), 0.35f, 0.38f, 0.16f);
            AssignVolume(profile);
        }
    }
}
