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
    ///   Грот пробуждения (метка старта, лампа, камень, каска, записка спасателя, заваленный ствол за спиной)
    ///   → горловина (обвал за спиной) → галерея по референсу nikto: красная крепь, лампы в решётках, рельсы
    ///     с изгибом, вагонетка с рудой, стол под брезентом, «ОПАСНО ОБВАЛ», щиток, кристаллы, лужи
    ///   → раздвоение вокруг целика: слева рельсы и жила зовёт голос (followed_voice_1), справа тихий штрек
    ///     с насечками Архива (ignored_voice_1) → обе стороны сходятся в зале у двери в Контору.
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
            LoadRefMaterials();
            world = Root("World_Z1");
            geo = Group(world, "Geometry");
            skin = Group(world, "RockSkin");
            props = Group(world, "Props");
            lights = Group(world, "Lights");
            logic = Root("Gameplay_Z1");

            Avoid.Clear();
            Avoid.Add(new Vector3(-5f, 1.4f, -0.5f));   // записка спасателя
            Avoid.Add(new Vector3(-2.3f, 1.5f, 15.6f)); // знак V-5
            Avoid.Add(new Vector3(-2.3f, 1.6f, 12.4f)); // табличка «ОПАСНО ОБВАЛ»
            Avoid.Add(new Vector3(-2.3f, 1.9f, 22.6f)); // стрелка
            Avoid.Add(new Vector3(3.5f, 1.3f, 29.2f));  // насечки Архива
            Avoid.Add(new Vector3(0f, 1.2f, 42f));      // дверь

            BuildGrotto();
            BuildTunnel();
            BuildJunction();
            BuildBranches();
            BuildDoorHall();
            BuildGameplay(kept);
            BuildLightAndPost();

            AlibiGhostPass.SetupOpenScene(scene);   // призрак Кайрата на репликах Голоса
            WorldTextDepthPass.SetupOpenScene();   // надписи не просвечивают сквозь стены
            MovingPartsPass.SetupOpenScene();     // двери, сейф, диски и обвал должны двигаться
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
            StartMarker(new Vector3(0f, 0f, -2.0f));
            Lantern("Lantern_Start", new Vector3(0.85f, 0f, -1.2f), 1.1f, 3.6f);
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

        // ------------------------------------------------------------ штольня по референсу (nikto, 5 дек)
        //
        //   горловина z 4.5–10 (узко, здесь обвал за спиной) → галерея z 10–24 (красная крепь, лампы, вагонетка,
        //   стол под брезентом, знак «ОПАСНО ОБВАЛ», кристаллы) → раздвоение вокруг скального целика z 24–36
        //   (слева рельсы и разгорающаяся жила — голос, справа тихий штрек с насечками Архива) → зал у двери z 36–42.

        private const float GalleryH = 3.4f;

        private static Material redWood, redPaint, whitePaint, mark, cloth, glassWarm;

        /// <summary>Материал, которого нет в проекте: создаём один раз рядом с остальными (ничего не удаляем).</summary>
        private static Material EnsureMat(string name, Color color, float smooth)
        {
            string path = $"{ArtDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void LoadRefMaterials()
        {
            redWood = EnsureMat("M_Z1_Wood_Red", new Color(0.36f, 0.06f, 0.045f), 0.22f);
            redPaint = EnsureMat("M_Z1_Paint_Red", new Color(0.62f, 0.07f, 0.06f), 0.3f);
            whitePaint = EnsureMat("M_Z1_Paint_White", new Color(0.78f, 0.75f, 0.68f), 0.15f);
            mark = M("M_Z2_Mark");
            cloth = M("M_Z2_Cloth");
            glassWarm = M("M_Emissive_WarmLamp");
        }

        /// <summary>Красная рама крепи поперёк выработки вдоль Z (ref: красные стойки, подкосы, скобы).</summary>
        private static void RedFrame(float z, float x0, float x1, float h, bool lagging = true)
        {
            var g = Group(props, $"Frame_{z:0.#}_{x0:0.#}");
            float pl = x0 + 0.2f, pr = x1 - 0.2f, cx = (x0 + x1) * 0.5f;
            Solid(g, "Post_L", new Vector3(pl, h * 0.5f - 0.05f, z), new Vector3(0.26f, h - 0.1f, 0.26f), redWood);
            Solid(g, "Post_R", new Vector3(pr, h * 0.5f - 0.05f, z), new Vector3(0.26f, h - 0.1f, 0.26f), redWood);
            Box(g, "Cap", new Vector3(cx, h - 0.2f, z), new Vector3(x1 - x0 - 0.05f, 0.3f, 0.3f), redWood);
            Beam(g, "Brace_L", new Vector3(pl, h - 0.85f, z), new Vector3(pl + 0.6f, h - 0.33f, z), 0.16f, redWood);
            Beam(g, "Brace_R", new Vector3(pr, h - 0.85f, z), new Vector3(pr - 0.6f, h - 0.33f, z), 0.16f, redWood);
            foreach (float x in new[] { pl, pr })
            {
                Box(g, "Bracket", new Vector3(x, h - 0.2f, z - 0.16f), new Vector3(0.34f, 0.36f, 0.02f), metalDark);
                Box(g, "Bracket_Foot", new Vector3(x, 0.15f, z - 0.14f), new Vector3(0.3f, 0.3f, 0.02f), metalDark);
                Box(g, "Wear", new Vector3(x + 0.135f * Mathf.Sign(cx - x), R(0.6f, 1.6f), z), new Vector3(0.01f, R(0.3f, 0.6f), 0.18f), woodOld);
            }
            if (lagging)
                for (float x = x0 + 0.4f; x < x1 - 0.3f; x += 0.55f)
                    Box(g, "Lagging", new Vector3(x + Ri(0.05f), h - 0.02f, z + 1.2f), new Vector3(0.26f, 0.05f, 2.4f), woodOld,
                        new Vector3(0f, Ri(2f), Ri(2f)));
        }

        /// <summary>Рельсы по ломаной: плавный изгиб к двери (ref: рельсы ведут взгляд).</summary>
        private static void RailsPath(string n, params Vector3[] pts)
        {
            var g = Group(props, n);
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 dir = (b - a); dir.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, dir.normalized);
                float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                foreach (float s in new[] { -0.36f, 0.36f })
                    Box(g, "Rail", (a + b) * 0.5f + side * s + Vector3.up * 0.09f, new Vector3(0.06f, 0.08f, dir.magnitude + 0.05f), metal,
                        new Vector3(0f, yaw, 0f));
                for (float t = 0.35f; t < dir.magnitude; t += 0.7f)
                    Box(g, "Sleeper", a + dir.normalized * t + Vector3.up * 0.03f, new Vector3(1.05f, 0.07f, 0.2f), woodOld,
                        new Vector3(0f, yaw + Ri(3f), 0f));
            }
            NoShadows(g.gameObject);
        }

        /// <summary>Керосиновая лампа на полу/столе — тёплое пятно (ref: фонарь у старта, лампа у брезента).</summary>
        private static void Lantern(string n, Vector3 pos, float intensity = 0.9f, float range = 3.2f)
        {
            var g = Group(props, n);
            Cyl(g, "Base", pos + Vector3.up * 0.03f, new Vector3(0.2f, 0.03f, 0.2f), metal);
            Cyl(g, "Glass", pos + Vector3.up * 0.17f, new Vector3(0.14f, 0.11f, 0.14f), glassWarm);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                Beam(g, "Guard", pos + new Vector3(Mathf.Cos(a) * 0.085f, 0.05f, Mathf.Sin(a) * 0.085f),
                    pos + new Vector3(Mathf.Cos(a) * 0.085f, 0.3f, Mathf.Sin(a) * 0.085f), 0.012f, metalDark);
            }
            Cyl(g, "Cap", pos + Vector3.up * 0.32f, new Vector3(0.17f, 0.025f, 0.17f), metal);
            Beam(g, "Handle", pos + new Vector3(-0.07f, 0.34f, 0f), pos + new Vector3(0.07f, 0.34f, 0f), 0.01f, metalDark);
            Beam(g, "Handle_Top", pos + new Vector3(-0.07f, 0.34f, 0f), pos + new Vector3(0f, 0.42f, 0f), 0.01f, metalDark);
            Beam(g, "Handle_Top2", pos + new Vector3(0.07f, 0.34f, 0f), pos + new Vector3(0f, 0.42f, 0f), 0.01f, metalDark);
            NoShadows(g.gameObject);
            Point(lights, n + "_Light", pos + Vector3.up * 0.2f, new Color(1f, 0.62f, 0.28f), intensity, range);
        }

        private static void CrateBox(string n, Vector3 pos, Vector3 size, float yaw, bool collider = true)
        {
            var g = Group(props, n);
            Box(g, "Body", pos + Vector3.up * size.y * 0.5f, size, woodOld, new Vector3(0f, yaw, 0f), collider);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            foreach (float k in new[] { -0.5f, 0.5f })
            {
                Box(g, "Slat_H", pos + rot * new Vector3(0f, size.y * 0.5f, k * size.z + Mathf.Sign(k) * 0.012f),
                    new Vector3(size.x * 1.01f, 0.08f, 0.02f), wood, new Vector3(0f, yaw, 0f));
                Box(g, "Slat_D", pos + rot * new Vector3(0f, size.y * 0.5f, k * size.z + Mathf.Sign(k) * 0.014f),
                    new Vector3(0.07f, size.y * 1.1f, 0.02f), wood, new Vector3(0f, yaw, 40f));
            }
        }

        private static void Planks(string n, Vector3 foot, Vector3 top, int count)
        {
            var g = Group(props, n);
            Vector3 side = Vector3.Cross(Vector3.up, (top - foot).normalized).normalized;
            for (int i = 0; i < count; i++)
            {
                Vector3 o = side * (i * 0.24f + Ri(0.04f));
                Beam(g, "Plank", foot + o, top + o + new Vector3(Ri(0.08f), Ri(0.15f), Ri(0.08f)), 0.05f, woodOld);
            }
        }

        /// <summary>Табличка «ОПАСНО / ОБВАЛ» на стене (ref: DANGER CAVE-IN RISK). Лицом в +X (западная стена).</summary>
        private static void DangerSign(Vector3 pos)
        {
            var g = Group(props, "Sign_CaveIn");
            const float yaw = 90f;
            Box(g, "Board", pos, new Vector3(0.03f, 0.75f, 0.95f), whitePaint, new Vector3(0f, 0f, 0f));
            Box(g, "Band", pos + new Vector3(0.02f, 0.22f, 0f), new Vector3(0.01f, 0.22f, 0.8f), redPaint);
            Label(g, "Word_Danger", "ОПАСНО", pos + new Vector3(0.035f, 0.22f, 0f), new Vector3(0f, yaw - 180f, 0f), 0.14f,
                new Color(0.95f, 0.93f, 0.88f));
            Label(g, "Word_CaveIn", "ОБВАЛ", pos + new Vector3(0.035f, -0.05f, -0.12f), new Vector3(0f, yaw - 180f, 0f), 0.13f,
                new Color(0.08f, 0.07f, 0.07f));
            // треугольник с камнями
            Box(g, "Tri_A", pos + new Vector3(0.025f, -0.12f, 0.3f), new Vector3(0.01f, 0.03f, 0.3f), metalDark, new Vector3(60f, 0f, 0f));
            Box(g, "Tri_B", pos + new Vector3(0.025f, -0.12f, 0.3f), new Vector3(0.01f, 0.03f, 0.3f), metalDark, new Vector3(-60f, 0f, 0f));
            Box(g, "Tri_C", pos + new Vector3(0.025f, -0.25f, 0.3f), new Vector3(0.01f, 0.03f, 0.3f), metalDark);
            Box(g, "Rust", pos + new Vector3(0.02f, -0.3f, -0.3f), new Vector3(0.005f, 0.12f, 0.2f), metal);
            for (int i = 0; i < 4; i++)
                Box(g, "Bolt", pos + new Vector3(0.025f, i < 2 ? 0.33f : -0.33f, i % 2 == 0 ? 0.43f : -0.43f),
                    new Vector3(0.02f, 0.03f, 0.03f), metal);
        }

        /// <summary>Щиток на стойке с жёлтым треугольником (ref: электрощит).</summary>
        private static void ElectricBox(Vector3 pos, float yaw)
        {
            var g = Group(props, "ElectricBox");
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Box(g, "Box", pos, new Vector3(0.42f, 0.55f, 0.18f), metalDark, new Vector3(0f, yaw, 0f));
            Box(g, "Warn", pos + rot * new Vector3(0f, 0.05f, 0.095f), new Vector3(0.16f, 0.14f, 0.01f), yellow, new Vector3(0f, yaw, 45f));
            Beam(g, "Conduit", pos + Vector3.down * 0.27f, pos + Vector3.down * 1.4f + rot * new Vector3(0f, 0f, 0.02f), 0.035f, metalDark, false, true);
            Beam(g, "Conduit_Up", pos + Vector3.up * 0.27f, pos + Vector3.up * 1.0f, 0.035f, metalDark, false, true);
        }

        /// <summary>Стол под брезентом с мотком верёвки и лампой (ref: правый передний план).</summary>
        private static void TarpTable(Vector3 pos, float yaw)
        {
            var g = Group(props, "TarpTable");
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Box(g, "Top", pos + Vector3.up * 0.82f, new Vector3(1.3f, 0.06f, 0.75f), woodOld, new Vector3(0f, yaw, 0f), true);
            foreach (var (x, z) in new[] { (-0.58f, -0.3f), (0.58f, -0.3f), (-0.58f, 0.3f), (0.58f, 0.3f) })
                Box(g, "Leg", pos + rot * new Vector3(x, 0.4f, z), new Vector3(0.07f, 0.8f, 0.07f), woodOld, new Vector3(0f, yaw, 0f));
            Box(g, "Tarp_Top", pos + Vector3.up * 0.865f, new Vector3(1.4f, 0.02f, 0.85f), cloth, new Vector3(0f, yaw, 1.5f));
            Box(g, "Tarp_Front", pos + rot * new Vector3(0f, 0.55f, -0.43f), new Vector3(1.38f, 0.62f, 0.02f), cloth, new Vector3(4f, yaw, 0f));
            Box(g, "Tarp_Side", pos + rot * new Vector3(-0.7f, 0.5f, 0f), new Vector3(0.02f, 0.72f, 0.8f), cloth, new Vector3(0f, yaw, -5f));
            Box(g, "Tarp_Corner", pos + rot * new Vector3(0.62f, 0.25f, -0.44f), new Vector3(0.3f, 0.4f, 0.02f), cloth, new Vector3(-8f, yaw + 20f, 10f));
            // моток верёвки — кольцо из коротких отрезков
            var c = pos + rot * new Vector3(0.15f, 0.9f, 0.05f);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 10; i++)
                {
                    float a0 = i * Mathf.PI * 0.2f, a1 = (i + 1) * Mathf.PI * 0.2f, r = 0.22f - ring * 0.03f;
                    Beam(g, "Rope", c + new Vector3(Mathf.Cos(a0) * r, ring * 0.025f, Mathf.Sin(a0) * r),
                        c + new Vector3(Mathf.Cos(a1) * r, ring * 0.025f, Mathf.Sin(a1) * r), 0.03f, cloth, false, true);
                }
            NoShadows(g.gameObject);
        }

        /// <summary>Метка старта на полу: пунктирный круг и шеврон по направлению пути (ref: п.1).</summary>
        private static void StartMarker(Vector3 c)
        {
            var g = Group(props, "StartMarker");
            for (int i = 0; i < 14; i++)
            {
                if (i == 0 || i == 13) continue;   // разрыв по ходу
                float a = i * Mathf.PI * 2f / 14f + Mathf.PI * 0.5f;
                var p = c + new Vector3(Mathf.Cos(a) * 0.75f, 0.012f, Mathf.Sin(a) * 0.75f);
                Box(g, "Dash", p, new Vector3(0.05f, 0.005f, 0.22f), mark, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }
            Box(g, "Chevron_L", c + new Vector3(-0.12f, 0.012f, 0.05f), new Vector3(0.06f, 0.005f, 0.42f), mark, new Vector3(0f, 40f, 0f));
            Box(g, "Chevron_R", c + new Vector3(0.12f, 0.012f, 0.05f), new Vector3(0.06f, 0.005f, 0.42f), mark, new Vector3(0f, -40f, 0f));
            NoShadows(g.gameObject);
        }

        /// <summary>Стрелка на доске (ref: п.12) — ненавязчивый указатель к двери. Лицом в +X или -X.</summary>
        private static void ArrowBoard(string n, Vector3 pos, bool facePlusX, float tilt)
        {
            var g = Group(props, n);
            float yaw = facePlusX ? 90f : -90f;
            float s = facePlusX ? 1f : -1f;
            Box(g, "Board", pos, new Vector3(0.04f, 0.32f, 1.1f), woodOld, new Vector3(0f, 0f, tilt));
            Box(g, "Shaft", pos + new Vector3(0.025f * s, 0f, -0.05f), new Vector3(0.005f, 0.06f, 0.6f), whitePaint, new Vector3(0f, 0f, tilt));
            Box(g, "Head_A", pos + new Vector3(0.025f * s, 0.05f, 0.27f), new Vector3(0.005f, 0.06f, 0.22f), whitePaint, new Vector3(-40f, 0f, tilt));
            Box(g, "Head_B", pos + new Vector3(0.025f * s, -0.05f, 0.27f), new Vector3(0.005f, 0.06f, 0.22f), whitePaint, new Vector3(40f, 0f, tilt));
            Beam(g, "Nail_Post", pos + Vector3.down * 0.15f, pos + Vector3.down * 1.3f, 0.07f, woodOld);
        }

        private static void BuildTunnel()
        {

            // ---- горловина (здесь обвал за спиной)
            const float nh = 2.8f;
            Room("Neck", -1.6f, 1.6f, 4.5f, 10f, nh);
            WallZ(geo, "Neck_W", -1.6f, 4.5f, 10f, nh, +1, rock);
            WallZ(geo, "Neck_E", 1.6f, 4.5f, 10f, nh, -1, rock);
            SkinZ(-1.6f, 4.5f, 10f, nh, +1);
            SkinZ(1.6f, 4.5f, 10f, nh, -1);
            RedFrame(5.4f, -1.6f, 1.6f, nh);
            RedFrame(9.6f, -1.6f, 1.6f, nh, false);
            Planks("Planks_Neck", new Vector3(1.35f, 0f, 6.2f), new Vector3(1.5f, 1.9f, 6.6f), 3);
            Rubble(props, new Vector3(-1.2f, 0f, 6.5f), 0.45f, 6, rock);

            // ---- галерея
            float h = GalleryH;
            Room("Gallery", -2.4f, 2.4f, 10f, 24f, h);
            WallX(geo, "Gallery_S_L", 10f, -2.4f, -1.6f, h, +1, rock);
            WallX(geo, "Gallery_S_R", 10f, 1.6f, 2.4f, h, +1, rock);
            LintelX(geo, "Gallery_S_Lintel", 10f, -1.6f, 1.6f, nh, h + 0.5f, rock);
            WallZ(geo, "Gallery_W", -2.4f, 10f, 24f, h, +1, rock);
            WallZ(geo, "Gallery_E", 2.4f, 10f, 24f, h, -1, rock);
            SkinZ(-2.4f, 10f, 24f, h, +1);
            SkinZ(2.4f, 10f, 24f, h, -1);
            foreach (float z in new[] { 11f, 14.5f, 18f, 21.5f }) RedFrame(z, -2.4f, 2.4f, h);

            RailsPath("Rails_Main",
                new Vector3(0.1f, 0f, 4.8f), new Vector3(0.2f, 0f, 10f), new Vector3(0.35f, 0f, 14f), new Vector3(0.15f, 0f, 18f),
                new Vector3(-0.5f, 0f, 21.5f), new Vector3(-1.5f, 0f, 24f), new Vector3(-2.25f, 0f, 26.5f),
                new Vector3(-2.25f, 0f, 34f), new Vector3(-1.3f, 0f, 37f), new Vector3(0f, 0f, 41.5f));
            CableZ(2.05f, 3.05f, 10.5f, 24f);
            CableZ(-2.05f, 2.95f, 14f, 22f);

            // Левая сторона: знак обвала, щиток, кристаллы у стойки, бочка и ящик под тряпкой, прислонённые доски.
            DangerSign(new Vector3(-2.33f, 1.65f, 12.4f));
            ElectricBox(new Vector3(-2.05f, 1.75f, 10.8f), 180f);
            Crystals(props, "Crystal_Frame_L", new Vector3(-1.95f, 0f, 11.6f), new Vector3(0.3f, 1f, 0.1f), 7, 0.5f, crystal);
            Planks("Planks_Left", new Vector3(-1.8f, 0f, 12.6f), new Vector3(-2.3f, 1.8f, 12.9f), 3);
            Cyl(props, "Barrel_Red", new Vector3(-1.85f, 0.45f, 16.3f), new Vector3(0.6f, 0.45f, 0.6f), redPaint, null, true);
            CrateBox("Crate_Cloth", new Vector3(-1.85f, 0f, 17.2f), new Vector3(0.7f, 0.6f, 0.6f), 8f);
            Box(props, "Crate_Cloth_Rag", new Vector3(-1.75f, 0.62f, 17.15f), new Vector3(0.55f, 0.04f, 0.5f), cloth, new Vector3(4f, 20f, -10f));
            Box(props, "Fence_Rail", new Vector3(-2.0f, 0.75f, 19.8f), new Vector3(0.06f, 0.06f, 2.4f), woodOld);
            for (float z = 18.8f; z < 21f; z += 1.1f)
                Box(props, "Fence_Post", new Vector3(-2.0f, 0.4f, z), new Vector3(0.08f, 0.8f, 0.08f), woodOld);
            Crystals(props, "Crystal_Wall_L", new Vector3(-2.25f, 1.5f, 20.2f), new Vector3(1f, 0.4f, 0f), 5, 0.32f, crystal);
            ArrowBoard("Arrow_Gallery", new Vector3(-2.3f, 1.9f, 22.6f), true, 4f);

            // Знак «V-5» на камне (ref_01) — в галерее, слева.
            Box(props, "V5_Slab", new Vector3(-2.3f, 1.45f, 15.6f), new Vector3(0.12f, 0.9f, 0.85f), stone, new Vector3(0f, 0f, -4f));
            Label(props, "V5_Stencil", "V-5", new Vector3(-2.23f, 1.55f, 15.6f), new Vector3(0f, -90f, 0f), 0.36f,
                new Color(0.86f, 0.83f, 0.72f));

            // Правая сторона: стол под брезентом с лампой, ящики, вагонетка с рудой, прислонённые доски.
            TarpTable(new Vector3(1.75f, 0f, 12.6f), 90f);
            Lantern("Lantern_Table", new Vector3(1.6f, 0f, 11.6f), 0.8f, 3f);
            CrateBox("Crate_R_A", new Vector3(1.95f, 0f, 13.8f), new Vector3(0.65f, 0.7f, 0.65f), -6f);
            CrateBox("Crate_R_B", new Vector3(1.95f, 0.7f, 13.8f), new Vector3(0.5f, 0.45f, 0.5f), 12f, false);
            Planks("Planks_Right", new Vector3(2.0f, 0f, 16.4f), new Vector3(2.3f, 2.1f, 16.0f), 4);
            Cart(new Vector3(1.6f, 0f, 19.6f), 3f, "07");
            Rubble(props, new Vector3(1.9f, 0f, 21.2f), 0.5f, 7, rock);
            Crystals(props, "Crystal_Wall_R", new Vector3(2.3f, 2.2f, 22.8f), new Vector3(-1f, -0.2f, 0f), 5, 0.3f, crystal);

            // Лужи с отражениями жилы.
            foreach (var p in new[] { new Vector3(-1.2f, 0f, 13.4f), new Vector3(-1.0f, 0f, 18.2f), new Vector3(1.0f, 0f, 22.5f), new Vector3(-0.6f, 0f, 8f) })
                Puddle(props, p, R(0.7f, 1.3f), R(0.6f, 1.2f), puddle);
        }

        private static void BuildJunction()
        {
            // ---- раздвоение вокруг целика
            float h = GalleryH;
            Room("Split", -3.6f, 3.6f, 24f, 36f, h);
            WallX(geo, "Split_S_L", 24f, -3.6f, -2.4f, h, +1, rock);
            WallX(geo, "Split_S_R", 24f, 2.4f, 3.6f, h, +1, rock);
            WallZ(geo, "Split_W", -3.6f, 24f, 42f, h, +1, rock);
            WallZ(geo, "Split_E", 3.6f, 24f, 42f, h, -1, rock);
            SkinX(24f, -3.6f, -2.4f, h, +1);
            SkinX(24f, 2.4f, 3.6f, h, +1);
            SkinZ(-3.6f, 24f, 42f, h, +1);
            SkinZ(3.6f, 24f, 42f, h, -1);

            // Целик: скальный столб посередине, обе стороны обходят его и сходятся у двери.
            Solid(geo, "Pillar", new Vector3(0f, h * 0.5f, 30f), new Vector3(1.8f, h, 9f), rock);
            SkinZ(-0.9f, 25.5f, 34.5f, h, -1);
            SkinZ(0.9f, 25.5f, 34.5f, h, +1);
            SkinX(25.5f, -0.9f, 0.9f, h, -1);
            SkinX(34.5f, -0.9f, 0.9f, h, +1);
            Box(props, "Pillar_Seam", new Vector3(-0.95f, 1.6f, 29f), new Vector3(0.05f, 0.1f, 6f), seam, new Vector3(-6f, 0f, 0f));

            // ЛЕВО — голос: рельсы, жила разгорается к выходу.
            foreach (float z in new[] { 27f, 31f, 35f }) RedFrame(z, -3.6f, -0.9f, h, false);
            for (int i = 0; i < 4; i++)
            {
                float z = 26.5f + i * 2.4f;
                Crystals(props, $"Crystal_Voice_{i}", new Vector3(-3.45f, R(0.2f, 1.5f), z), new Vector3(1f, 0.25f, 0f),
                    5 + i, 0.3f + i * 0.07f, crystal);
            }
            Box(props, "Seam_Left", new Vector3(-3.52f, 1.3f, 30f), new Vector3(0.05f, 0.08f, 9f), seam, new Vector3(-5f, 0f, 0f));

            // ПРАВО — тишина: без рельсов, доски-мостки, обломанная затяжка, насечки Архива.
            foreach (float z in new[] { 27f, 33f }) RedFrame(z, 0.9f, 3.6f, h, false);
            for (float z = 25f; z < 35.5f; z += 0.45f)
            {
                if (Rng.NextDouble() < 0.2) continue;
                Box(props, "Walk_Board", new Vector3(2.25f + Ri(0.05f), 0.03f, z), new Vector3(1.1f, 0.05f, 0.36f), woodOld,
                    new Vector3(0f, Ri(5f), 0f));
            }
            Beam(props, "Fallen_Cap", new Vector3(1.0f, 2.6f, 30.8f), new Vector3(3.5f, 1.6f, 30.2f), 0.26f, redWood);
            Rubble(props, new Vector3(3.2f, 0f, 30.6f), 0.5f, 8, rock);

            var marks = Group(props, "ArchiveTally_Mine");
            Box(marks, "TallyStone", new Vector3(3.52f, 1.3f, 29.2f), new Vector3(0.1f, 1.0f, 1.4f), stone);
            for (int row = 0; row < 3; row++)
            {
                int count = new[] { 5, 3, 7 }[row];
                for (int i = 0; i < count; i++)
                {
                    float z = 28.65f + i * 0.15f;
                    float y = 1.62f - row * 0.3f;
                    Box(marks, "Notch", new Vector3(3.46f, y, z), new Vector3(0.02f, 0.2f, 0.025f), seam,
                        new Vector3(0f, 0f, i % 5 == 4 ? 35f : 0f));
                }
            }
            NoShadows(marks.gameObject);
            Box(props, "LunchTin", new Vector3(1.4f, 0.07f, 33.6f), new Vector3(0.28f, 0.14f, 0.2f), metal, new Vector3(0f, 25f, 0f));
            Box(props, "Glove", new Vector3(1.6f, 0.03f, 33.9f), new Vector3(0.12f, 0.04f, 0.22f), cloth, new Vector3(0f, -40f, 0f));
            Planks("Planks_Split", new Vector3(3.3f, 0f, 25.2f), new Vector3(3.5f, 2.0f, 25.6f), 3);

            Puddle(props, new Vector3(-2.2f, 0f, 32.5f), 1.2f, 0.9f, puddle);
            Puddle(props, new Vector3(2.4f, 0f, 27.5f), 0.9f, 0.7f, puddle);
        }

        private static void BuildBranches() { }

        // ------------------------------------------------------------ зал у двери

        private static void BuildDoorHall()
        {
            float h = GalleryH;
            Room("DoorHall", -3.6f, 3.6f, 36f, 42f, h);
            WallX(geo, "DoorHall_N_L", 42f, -3.6f, -1.3f, h, -1, rock);
            WallX(geo, "DoorHall_N_R", 42f, 1.3f, 3.6f, h, -1, rock);
            LintelX(geo, "DoorHall_N_Lintel", 42.5f, -1.3f, 1.3f, 2.4f, h + 0.5f, rock);
            SkinX(42f, -3.6f, -1.3f, h, -1);
            SkinX(42f, 1.3f, 3.6f, h, -1);
            RedFrame(38.5f, -3.6f, 3.6f, h);

            // Альков за дверью: короткий тамбур, в нём портал в Контору.
            Floor(geo, "Alcove_Floor", -1.6f, 1.6f, 42f, 45.5f, stone);
            Ceil(geo, "Alcove_Ceiling", -1.6f, 1.6f, 42f, 45.5f, 2.6f, rock);
            WallZ(geo, "Alcove_W", -1.6f, 42f, 45.5f, 2.6f, +1, M("M_Z2_Concrete"));
            WallZ(geo, "Alcove_E", 1.6f, 42f, 45.5f, 2.6f, -1, M("M_Z2_Concrete"));
            WallX(geo, "Alcove_End", 45.5f, -1.6f, 1.6f, 2.6f, -1, M("M_Z2_Concrete"));

            // Дверная арка: бетонный портал в скале, стальная обвязка, лампа над дверью (ref: дверь в конце со светом).
            var frame = Group(props, "DoorFrame_Z1");
            Box(frame, "Jamb_L", new Vector3(-1.42f, 1.25f, 41.9f), new Vector3(0.22f, 2.5f, 0.3f), M("M_Z2_Concrete"), null, true);
            Box(frame, "Jamb_R", new Vector3(1.42f, 1.25f, 41.9f), new Vector3(0.22f, 2.5f, 0.3f), M("M_Z2_Concrete"), null, true);
            Box(frame, "Header", new Vector3(0f, 2.55f, 41.9f), new Vector3(3.06f, 0.3f, 0.32f), M("M_Z2_Concrete"));
            Box(frame, "Steel_Top", new Vector3(0f, 2.42f, 41.73f), new Vector3(2.7f, 0.06f, 0.04f), metalDark);
            Box(frame, "Threshold", new Vector3(0f, 0.03f, 42f), new Vector3(2.6f, 0.06f, 0.5f), metalDark);
            Beam(frame, "Arch_L", new Vector3(-1.6f, 2.4f, 41.85f), new Vector3(-0.7f, 2.95f, 41.85f), 0.25f, M("M_Z2_Concrete"));
            Beam(frame, "Arch_R", new Vector3(1.6f, 2.4f, 41.85f), new Vector3(0.7f, 2.95f, 41.85f), 0.25f, M("M_Z2_Concrete"));
            Box(frame, "Arch_Top", new Vector3(0f, 2.98f, 41.85f), new Vector3(1.5f, 0.25f, 0.25f), M("M_Z2_Concrete"));

            Crystals(props, "Crystal_Door_L", new Vector3(-2.4f, 0f, 41.5f), Vector3.up, 6, 0.42f, crystal);
            Crystals(props, "Crystal_Door_R", new Vector3(2.6f, 0.3f, 41.6f), new Vector3(0.2f, 1f, -0.3f), 4, 0.3f, crystal);
            Box(props, "Seam_Door", new Vector3(0f, 3.2f, 41.97f), new Vector3(5f, 0.06f, 0.05f), seam, new Vector3(0f, 0f, 4f));

            Cyl(props, "Barrel_A", new Vector3(-3.0f, 0.45f, 40.9f), new Vector3(0.6f, 0.45f, 0.6f), metal, null, true);
            Cyl(props, "Barrel_B", new Vector3(-3.05f, 0.45f, 40.15f), new Vector3(0.6f, 0.45f, 0.6f), redPaint, null, true);
            CrateBox("Crate_Door", new Vector3(2.95f, 0f, 40.9f), new Vector3(0.8f, 0.7f, 0.7f), -8f);
            Rubble(props, new Vector3(-3.1f, 0f, 37f), 0.5f, 6, rock);
            Rubble(props, new Vector3(3.1f, 0f, 37.4f), 0.5f, 6, rock);
            Puddle(props, new Vector3(-1.4f, 0f, 39.6f), 1.5f, 0.9f, puddle);
            CableZ(-3.2f, 3.0f, 24.5f, 41.5f);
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
                rockfall.transform.SetPositionAndRotation(new Vector3(0f, 0f, 7.2f), Quaternion.identity);
            }
            var collapse = Get("CollapseZone");
            if (collapse != null)
            {
                collapse.transform.SetParent(logic, true);
                collapse.transform.SetPositionAndRotation(new Vector3(0f, 1.2f, 9.2f), Quaternion.identity);
                // Завал должен перекрыть всю ширину штольни (3.2 м).
                var blocker = rockfall != null ? rockfall.transform.Find("Blocker") : null;
                var bc = blocker != null ? blocker.GetComponent<BoxCollider>() : null;
                if (bc != null) bc.size = new Vector3(3.4f, 2.8f, bc.size.z);
                var box = collapse.GetComponent<BoxCollider>();
                if (box != null) box.size = new Vector3(3.2f, 2.6f, 1f);
                SetupCollapseRumble(collapse, rockfall);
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

            FlagZone(logic, "FollowedVoice1Trigger", "followed_voice_1", new Vector3(-2.25f, 1.2f, 29f), new Vector3(2.7f, 2.4f, 1f));
            FlagZone(logic, "IgnoredVoice1Trigger", "ignored_voice_1", new Vector3(2.25f, 1.2f, 29f), new Vector3(2.7f, 2.4f, 1f));
            FlagZone(logic, "DoorTrigger", "reached_door_z1", new Vector3(0f, 1f, 40.3f), new Vector3(7f, 2f, 1.6f));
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

            // Горловина и галерея: лампы в решётках на верхняках красной крепи, мигающая в глубине.
            MineLamp(lights, "Lamp_Neck", new Vector3(0f, 2.35f, 5.4f), 0.8f, 5f, true);
            MineLamp(lights, "Lamp_Tunnel_A", new Vector3(-1.2f, 2.95f, 11f), 1.4f, 7f, false, true);
            MineLamp(lights, "Lamp_Tunnel_Mid", new Vector3(0.9f, 2.95f, 14.5f), 0.9f, 6f, false);
            MineLamp(lights, "Lamp_Tunnel_Deep", new Vector3(-0.6f, 2.95f, 21.5f), 1.3f, 7f, true, true);
            Point(lights, "Crystal_Frame_L", new Vector3(-1.6f, 0.7f, 11.8f), violet, 1.5f, 4.5f);
            Point(lights, "Crystal_Wall_L", new Vector3(-1.8f, 1.7f, 20.2f), violet, 0.9f, 4f);
            Point(lights, "Crystal_Wall_R", new Vector3(1.8f, 2.2f, 22.6f), violet, 0.9f, 4f);

            // Раздвоение: слева жила разгорается и зовёт, справа почти темно.
            Point(lights, "Voice_Glow_A", new Vector3(-2.9f, 1.0f, 27f), violet, 1.0f, 4.5f);
            Point(lights, "Voice_Glow_B", new Vector3(-2.9f, 1.2f, 31f), violet, 1.5f, 5f);
            Point(lights, "Voice_Glow_C", new Vector3(-2.9f, 1.3f, 34.5f), violet, 1.9f, 5.5f);
            MineLamp(lights, "Lamp_Right_Dying", new Vector3(2.25f, 2.95f, 33f), 0.45f, 4.5f, true);
            Point(lights, "Tally_Glow", new Vector3(3.1f, 1.3f, 29.2f), violet, 0.5f, 2.2f);

            // Зал у двери: одна лампа над аркой, кристаллы, тёплый свет из-за двери.
            MineLamp(lights, "Lamp_Door", new Vector3(0f, 2.75f, 41.5f), 1.4f, 6.5f, false, true);
            MineLamp(lights, "Lamp_Hall", new Vector3(2.2f, 2.95f, 38.5f), 0.7f, 5f, true);
            Point(lights, "Door_Crystal", new Vector3(-2.2f, 0.8f, 41.1f), violet, 1.1f, 3.5f);
            Point(lights, "Office_Leak", new Vector3(0f, 1.3f, 44.6f), new Color(1f, 0.78f, 0.5f), 1.6f, 4f);

            Atmosphere(new Color(0.078f, 0.075f, 0.102f), 0.055f, new Color(0.035f, 0.032f, 0.042f));
            var profile = Profile($"{ArtDir}/PP_Mine.asset");
            Tune(profile, 0.35f, 14f, -12f, new Color(1f, 0.95f, 0.88f), 0.35f, 0.38f, 0.16f);
            AssignVolume(profile);
        }

        /// <summary>
        /// Обвал должен грохотать: свой 2D-источник гула на всю громкость, удар камней 3D на завале,
        /// тряска CameraRoot сильнее и дольше. Раньше оба поля смотрели на один источник без клипа.
        /// </summary>
        private static void SetupCollapseRumble(GameObject collapse, GameObject rockfall)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/mine_collapse.ogg");
            var trigger = collapse.GetComponent<CollapseTrigger>();
            if (trigger == null) return;

            var rumbleT = collapse.transform.Find("Rumble_2D");
            var rumbleGo = rumbleT != null ? rumbleT.gameObject : null;
            if (rumbleGo == null)
            {
                rumbleGo = new GameObject("Rumble_2D");
                rumbleGo.transform.SetParent(collapse.transform, false);
            }
            var rumble = rumbleGo.GetComponent<AudioSource>();
            if (rumble == null) rumble = rumbleGo.AddComponent<AudioSource>();
            rumble.clip = clip;
            rumble.playOnAwake = false;
            rumble.loop = false;
            rumble.volume = 1f;
            rumble.spatialBlend = 0f;
            rumble.priority = 0;

            var cameraRoot = Object.FindObjectsByType<PlayerLook>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Select(l => new SerializedObject(l).FindProperty("cameraRoot").objectReferenceValue as Transform)
                .FirstOrDefault(t => t != null);

            var so = new SerializedObject(trigger);
            so.FindProperty("rumble").objectReferenceValue = rumble;
            so.FindProperty("cameraRoot").objectReferenceValue = cameraRoot;
            so.FindProperty("shakeDuration").floatValue = 3f;
            so.FindProperty("shakeMagnitude").floatValue = 0.22f;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (cameraRoot != null && cameraRoot.GetComponent<CameraShake>() == null)
                cameraRoot.gameObject.AddComponent<CameraShake>();

            var fall = rockfall != null ? rockfall.GetComponent<Rockfall>() : null;
            if (fall != null)
            {
                var fso = new SerializedObject(fall);
                var impact = fso.FindProperty("impact").objectReferenceValue as AudioSource;
                if (impact == null || impact == rumble)
                {
                    impact = rockfall.GetComponent<AudioSource>();
                    if (impact == null) impact = rockfall.AddComponent<AudioSource>();
                    fso.FindProperty("impact").objectReferenceValue = impact;
                    fso.ApplyModifiedPropertiesWithoutUndo();
                }
                impact.clip = clip;
                impact.playOnAwake = false;
                impact.volume = 1f;
                impact.spatialBlend = 0.6f;
                impact.minDistance = 4f;
                impact.maxDistance = 40f;
            }
        }
    }
}
