using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jam.EditorTools
{
    /// <summary>
    /// Сцена 1 «Штольня» (#94): пост-обработка, лампы по маршруту, спавн, детали.
    /// Повторный запуск пересобирает свои корни Z1_Lamps и Z1_Details с тем же результатом.
    /// Меш-коллайдеры CaveRock/CaveWood/CaveMetal не трогает (B-13/B-14): для лучей
    /// создаётся временная копия коллайдера и сразу удаляется.
    /// </summary>
    public static class MineScenePass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string ProfilePath = "Assets/_Project/Art/PP_Mine.asset";
        private const string LampPrefab = "Assets/_Project/World/Z1/PF_MineLamp_Point.prefab";
        private const string PathJson = "Assets/_Project/World/Z1/mine_path.json";
        private const int MaxLights = 25;

        [System.Serializable] private class PathSample { public float d, x, z, angle, r, h; }
        [System.Serializable] private class PathData { public PathSample[] samples; }

        private static PathSample[] path;
        private static GameObject probe;

        [MenuItem("Jam/Scene 1/Mine pass (#94)")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            path = JsonUtility.FromJson<PathData>(AssetDatabase.LoadAssetAtPath<TextAsset>(PathJson).text).samples;

            FillProfile();
            Atmosphere();
            MakeProbe();
            try
            {
                Lamps();
                Spawn();
                Details();
            }
            finally
            {
                if (probe != null) Object.DestroyImmediate(probe);
            }
            ReportNullMaterials();

            int lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(l => l.enabled);
            if (lights > MaxLights) Debug.LogError($"[MineScenePass] динамических источников {lights} > {MaxLights}");
            Debug.Log($"[MineScenePass] готово, источников света: {lights}; стены по лучу {wallHits}, мимо {wallMiss}");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        // ---------- пост-обработка ----------

        private static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var c))
            {
                c = p.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            c.active = true;
            return c;
        }

        private static void FillProfile()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (p == null) { Debug.LogError("[MineScenePass] нет " + ProfilePath); return; }

            var tm = Get<Tonemapping>(p);
            tm.mode.Override(TonemappingMode.ACES);

            var ca = Get<ColorAdjustments>(p);
            ca.postExposure.Override(0.8f);
            ca.contrast.Override(20f);
            ca.saturation.Override(-12f);
            ca.colorFilter.Override(new Color(0.98f, 0.98f, 1f));

            var lgg = Get<LiftGammaGain>(p);
            lgg.lift.Override(new Vector4(1f, 1f, 1.02f, 0f));
            lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0.04f));
            lgg.gain.Override(new Vector4(1f, 1f, 1f, 0f));

            var bloom = Get<Bloom>(p);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.72f));

            var vig = Get<Vignette>(p);
            vig.color.Override(Color.black);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);

            var grain = Get<FilmGrain>(p);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);
            grain.response.Override(0.8f);

            EditorUtility.SetDirty(p);

            var vol = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).FirstOrDefault(v => v.name == "Global Volume");
            if (vol != null) { vol.isGlobal = true; vol.weight = 1f; vol.sharedProfile = p; }
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private static void Atmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.068f, 0.067f, 0.074f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.042f;
            RenderSettings.fogColor = new Color(0.012f, 0.012f, 0.015f);
        }

        // ---------- лучи по пещере ----------

        private static void MakeProbe()
        {
            probe = new GameObject("AI1_TmpProbe") { hideFlags = HideFlags.HideAndDontSave };
            foreach (var n in new[] { "CaveRock", "CaveWood" })
            {
                var src = GameObject.Find(n);
                var mf = src != null ? src.GetComponent<MeshFilter>() : null;
                if (mf == null || mf.sharedMesh == null) continue;
                var child = new GameObject(n) { hideFlags = HideFlags.HideAndDontSave };
                child.transform.SetParent(probe.transform, false);
                child.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                child.transform.localScale = src.transform.lossyScale;
                child.layer = 31;
                child.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            Physics.SyncTransforms();
        }

        private const int ProbeMask = 1 << 31;

        private static bool Ray(Vector3 from, Vector3 dir, float max, out RaycastHit hit)
            => Physics.Raycast(from, dir, out hit, max, ProbeMask, QueryTriggerInteraction.Ignore);

        private static float Floor(Vector3 xz)
            => Ray(new Vector3(xz.x, 2.0f, xz.z), Vector3.down, 4f, out var h) ? h.point.y : 0f;

        /// <summary>Точка на маршруте на расстоянии d, направление и полуширина.</summary>
        private static void At(float d, out Vector3 pos, out Vector3 fwd, out float r)
        {
            int i = 0;
            while (i < path.Length - 2 && path[i + 1].d < d) i++;
            var a = path[i]; var b = path[i + 1];
            float t = Mathf.InverseLerp(a.d, b.d, d);
            pos = new Vector3(Mathf.Lerp(a.x, b.x, t), 0f, Mathf.Lerp(a.z, b.z, t));
            fwd = new Vector3(b.x - a.x, 0f, b.z - a.z).normalized;
            r = Mathf.Lerp(a.r, b.r, t);
        }

        private static int wallHits, wallMiss;

        private static Vector3 Wall(Vector3 centre, Vector3 side, float y, float fallback)
        {
            var from = new Vector3(centre.x, y, centre.z);
            if (Ray(from, side, 6f, out var h)) { wallHits++; return h.point; }
            wallMiss++;
            return from + side * fallback;
        }

        private static GameObject Root(string name)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            return new GameObject(name);
        }

        // ---------- лампы ----------

        private static void Lamps()
        {
            var root = Root("Z1_Lamps");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LampPrefab);
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Wood_Beam.mat");
            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Metal_Rust.mat");
            // d — по маршруту, side: +1 справа по ходу, −1 слева. Шаг ~5 м, чтобы в тумане
            // всегда была видна следующая лампа. Обвал (d≈10) и дверь (d≈58) подсвечены особо.
            var spots = new (float d, int side, float k)[]
            {
                (1.2f, 1, 0.9f), (4.5f, -1, 1f), (9.0f, 1, 1.1f), (14.5f, -1, 1f), (20.0f, 1, 1f), (25.5f, -1, 1f),
                (31.0f, 1, 1f), (36.5f, -1, 1f), (42.0f, 1, 1f), (47.0f, -1, 1f), (52.0f, 1, 1f), (56.5f, -1, 1.25f),
            };
            int n = 0;
            foreach (var s in spots)
            {
                At(s.d, out var c, out var fwd, out var r);
                var side = Vector3.Cross(Vector3.up, fwd) * s.side;
                var wall = Wall(c, side, 2.05f, r);
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                lamp.name = $"MineLamp_{n++:00}";
                var pos = wall - side * 0.42f;
                lamp.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-side));
                var l = lamp.GetComponent<Light>();
                l.intensity = 1.5f * s.k;
                l.range = 7f;
                l.shadows = LightShadows.None;

                // кронштейн из бруса и проволока к колбе
                var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(arm.GetComponent<Collider>());
                arm.name = "Bracket";
                arm.transform.SetParent(lamp.transform, false);
                arm.transform.localPosition = new Vector3(0f, 0.2f, -0.24f);
                arm.transform.localScale = new Vector3(0.07f, 0.07f, 0.56f);
                arm.GetComponent<MeshRenderer>().sharedMaterial = wood;
                var wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(wire.GetComponent<Collider>());
                wire.name = "Wire";
                wire.transform.SetParent(lamp.transform, false);
                wire.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                wire.transform.localScale = new Vector3(0.012f, 0.08f, 0.012f);
                wire.GetComponent<MeshRenderer>().sharedMaterial = metal;
            }

            // Ориентир у двери: тёплый свет над проёмом, виден из-за поворота.
            var door = GameObject.Find("Door_Z1");
            if (door != null)
            {
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                lamp.name = "MineLamp_Door";
                lamp.transform.position = new Vector3(9.0f, 2.35f, 31.1f);
                var l = lamp.GetComponent<Light>();
                l.intensity = 2.2f;
                l.range = 6.5f;
                l.shadows = LightShadows.None;
            }
        }

        // ---------- спавн ----------

        private static void Spawn()
        {
            // Спавн на 1.3 м вперёд от крепи входа; фонарь — на шаг впереди, в поле зрения.
            var player = GameObject.Find("Player");
            if (player != null) player.transform.position = new Vector3(0.12f, 0.1f, -5.2f);
            var pick = GameObject.Find("FlashlightPickup");
            if (pick != null) pick.transform.position = new Vector3(0.55f, Floor(new Vector3(0.55f, 0f, -3.9f)) + 0.08f, -3.9f);
        }

        // ---------- детали ----------

        private static void Details()
        {
            var root = Root("Z1_Details");
            var rock = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Rock_Cave.mat");
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Stone_Dark.mat");
            var plank = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Wood_Mine.mat");
            var boulder = GameObject.Find("Rockfall_Z1")?.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault()?.sharedMesh;
            var rnd = new System.Random(94);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            // Камни у стен: в стороне от тропы, утоплены в пол, без коллайдеров.
            var rocks = new GameObject("Rocks"); rocks.transform.SetParent(root.transform, false);
            for (float d = 1.5f; d < 58f; d += 1.6f)
            {
                At(d, out var c, out var fwd, out var r);
                int side = rnd.Next(2) == 0 ? -1 : 1;
                var sdir = Vector3.Cross(Vector3.up, fwd) * side;
                var wall = Wall(c, sdir, 0.35f, r);
                float s = R(0.16f, 0.42f);
                var p = wall - sdir * R(0.15f, 0.35f) + fwd * R(-0.5f, 0.5f);
                if (Vector3.Distance(new Vector3(p.x, 0, p.z), c) < 0.9f) continue;   // тропа свободна
                p.y = Floor(p) - s * 0.3f;
                var go = boulder != null ? new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer)) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                if (boulder != null) go.GetComponent<MeshFilter>().sharedMesh = boulder;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "Rock";
                go.transform.SetParent(rocks.transform, true);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360)));
                go.transform.localScale = new Vector3(s * R(0.8f, 1.3f), s * R(0.6f, 0.9f), s * R(0.8f, 1.3f));
                go.GetComponent<MeshRenderer>().sharedMaterial = rnd.Next(3) == 0 ? stone : rock;
            }

            // Брошенные доски у стен — прислонены, нижний край на полу.
            var planks = new GameObject("Planks"); planks.transform.SetParent(root.transform, false);
            foreach (var d in new[] { 5.5f, 17f, 28f, 39.5f, 50.5f })
            {
                At(d, out var c, out var fwd, out var r);
                int side = d > 30 ? 1 : -1;
                var sdir = Vector3.Cross(Vector3.up, fwd) * side;
                var wall = Wall(c, sdir, 0.6f, r);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "Plank";
                go.transform.SetParent(planks.transform, true);
                float len = R(1.1f, 1.5f), tilt = R(14f, 22f);
                var up = Quaternion.AngleAxis(tilt, fwd * side) * Vector3.up;
                var basePos = wall - sdir * (0.25f + Mathf.Sin(tilt * Mathf.Deg2Rad) * len * 0.5f);
                basePos.y = Floor(basePos);
                go.transform.position = basePos + up * len * 0.5f;
                go.transform.rotation = Quaternion.LookRotation(fwd, up);
                go.transform.localScale = new Vector3(0.16f, len, 0.045f);
                go.GetComponent<MeshRenderer>().sharedMaterial = plank;
            }

            // Пыль в луче фонаря: редкие медленные частицы, материал — как у пыли обвала.
            var dustSrc = GameObject.Find("Rockfall_Z1")?.transform.Find("Dust")?.GetComponent<ParticleSystemRenderer>();
            var dustMat = dustSrc != null ? dustSrc.sharedMaterial : null;
            if (dustMat != null)
            {
                foreach (var d in new[] { 4f, 18f, 32f, 46f })
                {
                    At(d, out var c, out var fwd, out var r);
                    var go = new GameObject("Dust_Motes");
                    go.transform.SetParent(root.transform, false);
                    go.transform.SetPositionAndRotation(c + Vector3.up * 1.4f, Quaternion.LookRotation(fwd));
                    var ps = go.AddComponent<ParticleSystem>();
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main;
                    main.loop = true; main.prewarm = true; main.playOnAwake = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
                    main.startColor = new Color(0.8f, 0.78f, 0.72f, 0.35f);
                    main.maxParticles = 120;
                    main.gravityModifier = 0.003f;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    var em = ps.emission; em.rateOverTime = 9f;
                    var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(r * 1.4f, 1.8f, 12f);
                    var noise = ps.noise; noise.enabled = true; noise.strength = 0.05f; noise.frequency = 0.25f;
                    var col = ps.colorOverLifetime; col.enabled = true;
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;
                    var pr = go.GetComponent<ParticleSystemRenderer>();
                    pr.sharedMaterial = dustMat;
                    pr.shadowCastingMode = ShadowCastingMode.Off;
                    pr.receiveShadows = false;
                }
            }
        }

        private static void ReportNullMaterials()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer) continue;
                if (r.sharedMaterials.Any(m => m == null))
                    Debug.LogWarning($"[MineScenePass] renderer без материала: {Path(r.transform)} active={r.gameObject.activeInHierarchy}");
            }
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
