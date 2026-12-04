using System.Collections.Generic;
using System.Linq;
using DeepBelow.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Общий набор для пересборки зон с нуля (Jam → Rebuild Zones).
    /// Геометрия из примитивов и существующих материалов, коллайдеры — чистые коробки,
    /// декор без коллайдеров. Один юнит = один метр (GAME_DESIGN §3).
    /// </summary>
    public static class ZoneKit
    {
        public const string ArtDir = "Assets/_Project/Art";
        public const string ZonesArtDir = "Assets/_Project/Art/Zones";

        public static System.Random Rng = new System.Random(5);

        // ------------------------------------------------------------ сцена

        /// <summary>
        /// Удаляет все корневые объекты, кроме систем (игрок, UI, звук, пауза, затемнение,
        /// объём пост-обработки) и тех, что вызывающий явно сохраняет.
        /// </summary>
        public static void ClearWorld(Scene scene, System.Func<GameObject, bool> keep)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (IsSystem(root) || (keep != null && keep(root))) continue;
                Object.DestroyImmediate(root);
            }
        }

        public static bool IsSystem(GameObject root)
        {
            return root.GetComponentInChildren<DeepBelow.Gameplay.PlayerMotor>(true) != null
                || root.GetComponentInChildren<DeepBelow.UI.UiOverlay>(true) != null
                || root.GetComponentInChildren<DeepBelow.UI.FadeUI>(true) != null
                || root.GetComponentInChildren<DeepBelow.UI.PauseController>(true) != null
                || root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null
                || root.GetComponentInChildren<DeepBelow.Audio.SceneAudioCue>(true) != null
                || root.GetComponentInChildren<DeepBelow.Audio.MusicDirector>(true) != null
                || root.GetComponentInChildren<DeepBelow.Core.CatchRespawner>(true) != null
                || root.GetComponentInChildren<DeepBelow.Enemy.ListenerAI>(true) != null
                || root.GetComponentInChildren<Volume>(true) != null;
        }

        /// <summary>Отцепляет объект от родителя, чтобы он пережил ClearWorld.</summary>
        public static GameObject Rescue(GameObject go)
        {
            if (go == null) return null;
            go.transform.SetParent(null, true);
            return go;
        }

        public static GameObject FindAnywhere(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
                var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(c => c.name == name);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        public static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------ материалы

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        /// <summary>Материал по имени из Art/ или Art/Zones/. Нет — серый, с ошибкой в консоли.</summary>
        public static Material M(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>($"{ArtDir}/{name}.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>($"{ZonesArtDir}/{name}.mat");
            if (m == null)
            {
                Debug.LogError($"[ZoneKit] нет материала {name}, ставлю M_Grey_Reference");
                m = AssetDatabase.LoadAssetAtPath<Material>($"{ArtDir}/M_Grey_Reference.mat");
            }
            Cache[name] = m;
            return m;
        }

        // ------------------------------------------------------------ объекты

        public static Transform Root(string name)
        {
            var go = new GameObject(name);
            return go.transform;
        }

        public static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Твёрдая коробка с коллайдером (пол, стена, потолок). Координаты мировые.</summary>
        public static GameObject Solid(Transform parent, string name, Vector3 center, Vector3 size, Material mat,
            Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            go.transform.localScale = size;
            if (euler.HasValue) go.transform.rotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            MakeStatic(go);
            return go;
        }

        /// <summary>Невидимый коллайдер.</summary>
        public static GameObject Blocker(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name, typeof(BoxCollider));
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            go.GetComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>Декор без коллайдера. Координаты мировые.</summary>
        public static GameObject Deco(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale,
            Material mat, Vector3? euler = null, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.rotation = Quaternion.Euler(euler.Value);
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            MakeStatic(go);
            return go;
        }

        public static GameObject Box(Transform p, string n, Vector3 pos, Vector3 scale, Material m, Vector3? e = null,
            bool collider = false) => Deco(p, n, PrimitiveType.Cube, pos, scale, m, e, collider);

        public static GameObject Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Material m, Vector3? e = null,
            bool collider = false) => Deco(p, n, PrimitiveType.Cylinder, pos, scale, m, e, collider);

        public static GameObject Ball(Transform p, string n, Vector3 pos, Vector3 scale, Material m, Vector3? e = null)
            => Deco(p, n, PrimitiveType.Sphere, pos, scale, m, e);

        /// <summary>Брус между двумя точками (крепь, кабель, перила).</summary>
        public static GameObject Beam(Transform p, string n, Vector3 a, Vector3 b, float thickness, Material m,
            bool collider = false, bool round = false)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return null;
            GameObject go;
            if (round)
            {
                go = Deco(p, n, PrimitiveType.Cylinder, mid, new Vector3(thickness, len * 0.5f, thickness), m, null, collider);
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
            else
            {
                go = Deco(p, n, PrimitiveType.Cube, mid, new Vector3(thickness, thickness, len), m, null, collider);
                go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(Vector3.Dot(dir.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up);
            }
            return go;
        }

        public static void MakeStatic(GameObject go)
        {
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic
                | StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        }

        public static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------ комнаты

        /// <summary>Пол: верх на высоте y, толщина 0.5.</summary>
        public static GameObject Floor(Transform p, string n, float x0, float x1, float z0, float z1, Material m, float y = 0f)
            => Solid(p, n, new Vector3((x0 + x1) * 0.5f, y - 0.25f, (z0 + z1) * 0.5f),
                new Vector3(Mathf.Abs(x1 - x0), 0.5f, Mathf.Abs(z1 - z0)), m);

        /// <summary>Потолок: низ на высоте h.</summary>
        public static GameObject Ceil(Transform p, string n, float x0, float x1, float z0, float z1, float h, Material m)
            => Solid(p, n, new Vector3((x0 + x1) * 0.5f, h + 0.25f, (z0 + z1) * 0.5f),
                new Vector3(Mathf.Abs(x1 - x0), 0.5f, Mathf.Abs(z1 - z0)), m);

        /// <summary>Стена вдоль оси X на линии z. inward = +1, если комната со стороны +z.</summary>
        public static GameObject WallX(Transform p, string n, float z, float x0, float x1, float h, int inward, Material m,
            float y0 = 0f)
            => Solid(p, n, new Vector3((x0 + x1) * 0.5f, (y0 + h) * 0.5f, z - inward * 0.5f),
                new Vector3(Mathf.Abs(x1 - x0), h - y0 + 0.5f, 1f), m);

        /// <summary>Стена вдоль оси Z на линии x. inward = +1, если комната со стороны +x.</summary>
        public static GameObject WallZ(Transform p, string n, float x, float z0, float z1, float h, int inward, Material m,
            float y0 = 0f)
            => Solid(p, n, new Vector3(x - inward * 0.5f, (y0 + h) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(1f, h - y0 + 0.5f, Mathf.Abs(z1 - z0)), m);

        /// <summary>Перемычка над проёмом в стене вдоль X.</summary>
        public static GameObject LintelX(Transform p, string n, float z, float x0, float x1, float yBottom, float yTop,
            Material m)
            => Solid(p, n, new Vector3((x0 + x1) * 0.5f, (yBottom + yTop) * 0.5f, z),
                new Vector3(Mathf.Abs(x1 - x0), yTop - yBottom, 1.02f), m);

        public static GameObject LintelZ(Transform p, string n, float x, float z0, float z1, float yBottom, float yTop,
            Material m)
            => Solid(p, n, new Vector3(x, (yBottom + yTop) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(1.02f, yTop - yBottom, Mathf.Abs(z1 - z0)), m);

        /// <summary>
        /// Каменная «шкура» стены: плоские глыбы без коллайдеров, утопленные в стену,
        /// выступают не больше 0.3 м. a→b — нижняя линия лица стены, inward — нормаль в комнату.
        /// </summary>
        public static void RockSkin(Transform p, Vector3 a, Vector3 b, Vector3 inward, float h, Material m,
            IList<Vector3> avoid = null, float avoidRadius = 1.1f, float step = 0.95f)
        {
            Vector3 along = b - a;
            float len = along.magnitude;
            if (len < 0.2f) return;
            int cols = Mathf.Max(1, Mathf.RoundToInt(len / step));
            int rows = Mathf.Max(1, Mathf.CeilToInt(h / 0.85f));
            inward = inward.normalized;
            for (int i = 0; i < cols; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    float t = (i + 0.5f + R(-0.25f, 0.25f)) / cols;
                    float y = (j + 0.5f) / rows * h + R(-0.12f, 0.12f);
                    Vector3 pos = a + along * t + Vector3.up * y - inward * R(0.12f, 0.28f);
                    if (avoid != null && avoid.Any(v => Vector3.Distance(new Vector3(v.x, pos.y, v.z), pos) < avoidRadius
                                                       && Mathf.Abs(v.y - pos.y) < avoidRadius * 1.4f)) continue;
                    var go = Deco(p, "Rock", PrimitiveType.Cube, pos,
                        new Vector3(R(0.7f, 1.25f), R(0.55f, 1.0f), R(0.45f, 0.7f)), m);
                    go.transform.rotation = Quaternion.LookRotation(inward)
                                            * Quaternion.Euler(R(-14f, 14f), R(-18f, 18f), R(-35f, 35f));
                }
            }
        }

        /// <summary>Глыбы на потолке, свисают не ниже h - 0.25.</summary>
        public static void CeilingSkin(Transform p, float x0, float x1, float z0, float z1, float h, Material m,
            float step = 1.3f)
        {
            for (float x = x0 + step * 0.5f; x < x1; x += step)
            for (float z = z0 + step * 0.5f; z < z1; z += step)
            {
                var pos = new Vector3(x + R(-0.3f, 0.3f), h + R(0.08f, 0.2f), z + R(-0.3f, 0.3f));
                var go = Deco(p, "CeilRock", PrimitiveType.Cube, pos,
                    new Vector3(R(0.8f, 1.4f), R(0.35f, 0.55f), R(0.8f, 1.4f)), m);
                go.transform.rotation = Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f));
            }
        }

        /// <summary>Мелкий щебень на полу у стены (без коллайдеров, высота до 0.25 м).</summary>
        public static void Rubble(Transform p, Vector3 center, float radius, int count, Material m)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = R(0f, Mathf.PI * 2f);
                float d = Mathf.Sqrt(R(0f, 1f)) * radius;
                float s = R(0.12f, 0.38f);
                var pos = center + new Vector3(Mathf.Cos(ang) * d, s * 0.3f, Mathf.Sin(ang) * d);
                var go = Deco(p, "Pebble", PrimitiveType.Cube, pos, new Vector3(s, s * R(0.5f, 0.8f), s * R(0.7f, 1.2f)), m);
                go.transform.rotation = Quaternion.Euler(R(-25f, 25f), R(0f, 360f), R(-25f, 25f));
                NoShadows(go);
            }
        }

        /// <summary>Лужа: тонкий диск с мокрым материалом.</summary>
        public static GameObject Puddle(Transform p, Vector3 pos, float w, float l, Material m)
        {
            var go = Deco(p, "Puddle", PrimitiveType.Cylinder, pos + Vector3.up * 0.006f, new Vector3(w, 0.004f, l), m,
                new Vector3(0f, R(0f, 180f), 0f));
            NoShadows(go);
            return go;
        }

        /// <summary>Кристаллическая гроздь: вытянутые повёрнутые кубы.</summary>
        public static Transform Crystals(Transform p, string n, Vector3 basePos, Vector3 up, int count, float size, Material m)
        {
            var g = Group(p, n);
            g.position = basePos;
            g.rotation = Quaternion.FromToRotation(Vector3.up, up);
            for (int i = 0; i < count; i++)
            {
                float s = size * R(0.45f, 1.0f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = "Shard";
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(R(-0.35f, 0.35f) * size, s * 0.9f, R(-0.35f, 0.35f) * size);
                go.transform.localRotation = Quaternion.Euler(R(-28f, 28f), R(0f, 360f), R(-28f, 28f)) * Quaternion.Euler(0, 45f, 0);
                go.transform.localScale = new Vector3(s * 0.28f, s * 1.9f, s * 0.28f);
                go.GetComponent<Renderer>().sharedMaterial = m;
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                MakeStatic(go);
            }
            return g;
        }

        // ------------------------------------------------------------ свет

        public static Light Point(Transform parent, string name, Vector3 pos, Color color, float intensity, float range,
            bool shadows = false)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.8f;
            l.renderMode = LightRenderMode.Auto;
            return l;
        }

        public static Light Spot(Transform parent, string name, Vector3 pos, Vector3 lookAt, Color color, float intensity,
            float range, float angle, bool shadows = false)
        {
            var l = Point(parent, name, pos, color, intensity, range, shadows);
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.5f;
            l.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized);
            return l;
        }

        /// <summary>Шахтная лампа: решётчатый плафон, колба и точечный свет. flicker — мигает.</summary>
        public static Light MineLamp(Transform p, string n, Vector3 pos, float intensity, float range, bool flicker,
            bool shadows = false)
        {
            var g = Group(p, n);
            g.position = pos;
            var cage = Cyl(g, "Cage", pos + Vector3.up * 0.06f, new Vector3(0.2f, 0.03f, 0.2f), M("M_Metal_Rust"));
            var bulb = Ball(g, "Bulb", pos - Vector3.up * 0.06f, new Vector3(0.16f, 0.2f, 0.16f), M("M_Emissive_WarmLamp"));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Beam(g, "Grill", pos + new Vector3(Mathf.Cos(a) * 0.1f, 0.05f, Mathf.Sin(a) * 0.1f),
                    pos + new Vector3(Mathf.Cos(a) * 0.1f, -0.17f, Mathf.Sin(a) * 0.1f), 0.015f, M("M_Metal_Rust"));
            }
            NoShadows(cage);
            NoShadows(bulb);
            var l = Point(g, "Light", pos - Vector3.up * 0.12f, new Color(1f, 0.66f, 0.3f), intensity, range, shadows);
            if (flicker)
            {
                var f = l.gameObject.AddComponent<LampFlicker>();
                var so = new SerializedObject(f);
                so.FindProperty("bulb").objectReferenceValue = bulb.GetComponent<Renderer>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return l;
        }

        public static void Atmosphere(Color fog, float density, Color ambient)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.35f;

            // Directional под землёй не нужен (GAME_DESIGN §7) — гасим, если остался в сцене.
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.intensity = 0.02f;
        }

        // ------------------------------------------------------------ пост-обработка

        public static VolumeProfile Profile(string path)
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            return p;
        }

        public static void Tune(VolumeProfile profile, float exposure, float contrast, float saturation, Color filter,
            float bloom, float vignette, float grain)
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
            bl.threshold.Override(0.9f);
            bl.intensity.Override(bloom);
            bl.scatter.Override(0.7f);

            var vig = GetOrAdd<Vignette>(profile);
            vig.active = true;
            vig.intensity.Override(vignette);
            vig.smoothness.Override(0.42f);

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

        public static void AssignVolume(VolumeProfile profile)
        {
            var volume = Object.FindFirstObjectByType<Volume>();
            if (volume == null) volume = new GameObject("Global Volume", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }

        // ------------------------------------------------------------ надписи и сериализация

        /// <summary>Надпись в мире (знак «V-5», цифры на дисках). Не текст игры — топоним из GAME_DESIGN.</summary>
        public static TextMesh Label(Transform p, string n, string text, Vector3 pos, Vector3 euler, float size, Color color)
        {
            var go = new GameObject(n, typeof(MeshRenderer), typeof(TextMesh));
            go.transform.SetParent(p, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            var tm = go.GetComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size / 96f * 10f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return tm;
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[ZoneKit] {target.GetType().Name}.{field} не найдено"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[ZoneKit] {target.GetType().Name}.{field} не найдено"); return; }
            prop.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[ZoneKit] {target.GetType().Name}.{field} не найдено"); return; }
            if (prop.propertyType == SerializedPropertyType.Integer) prop.intValue = (int)value;
            else prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, IList<Object> values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[ZoneKit] {target.GetType().Name}.{field} не найдено"); return; }
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInts(Object target, string field, IList<int> values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[ZoneKit] {target.GetType().Name}.{field} не найдено"); return; }
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) prop.GetArrayElementAtIndex(i).intValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Триггер-флаг (FlagTrigger) — коробка-триггер без рендера.</summary>
        public static GameObject FlagZone(Transform p, string name, string flag, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name, typeof(BoxCollider));
            go.transform.SetParent(p, true);
            go.transform.position = center;
            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var ft = go.AddComponent<DeepBelow.Gameplay.FlagTrigger>();
            Set(ft, "flagId", flag);
            return go;
        }

        /// <summary>Записка: листок с коллайдером для луча и компонентом Note.</summary>
        public static DeepBelow.Gameplay.Note Note(Transform p, string name, string noteId, string flag, Vector3 pos,
            Vector3 euler, Vector3? scale = null, string material = "M_Paper_Note")
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(p, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = scale ?? new Vector3(0.24f, 0.012f, 0.32f);
            go.GetComponent<Renderer>().sharedMaterial = M(material);
            var box = go.GetComponent<BoxCollider>();
            // Луч должен легко попадать в тонкий лист: коллайдер толще самого листа.
            var s = go.transform.localScale;
            box.size = new Vector3(1.4f, Mathf.Max(1f, 0.08f / Mathf.Max(0.001f, s.y)), 1.4f);
            var note = go.AddComponent<DeepBelow.Gameplay.Note>();
            Set(note, "noteId", noteId);
            Set(note, "promptId", "ui_prompt_read");
            Set(note, "flagOnRead", flag ?? "");
            return note;
        }

        public static DeepBelow.Core.Checkpoint Checkpoint(Transform p, string id, string zone, Vector3 pos, float yaw,
            CharacterController player)
        {
            var go = new GameObject("Checkpoint_" + id, typeof(BoxCollider));
            go.transform.SetParent(p, true);
            go.transform.position = pos;
            var box = go.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.4f, 2.2f, 1.6f);
            box.center = new Vector3(0f, 1.1f, 0f);
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(go.transform, false);
            spawn.localPosition = new Vector3(0f, 0.05f, 0f);
            spawn.rotation = Quaternion.Euler(0f, yaw, 0f);
            var cp = go.AddComponent<DeepBelow.Core.Checkpoint>();
            Set(cp, "checkpointId", id);
            Set(cp, "zone", zone);
            Set(cp, "spawnPoint", spawn);
            Set(cp, "player", player);
            return cp;
        }

        public static void PlacePlayer(Vector3 pos, float yaw)
        {
            var motor = Object.FindFirstObjectByType<DeepBelow.Gameplay.PlayerMotor>();
            if (motor == null) { Debug.LogError("[ZoneKit] нет игрока в сцене"); return; }
            motor.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        public static float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
    }
}
