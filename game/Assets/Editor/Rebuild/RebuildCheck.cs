using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Проверка пересобранной зоны без Play Mode:
    ///  — маршрут: капсула игрока (r 0.35, h 1.8) проходит по путевым точкам, под каждой есть пол;
    ///  — кадры: рендер с камер маршрута в PNG (с имитацией фонаря), чтобы посмотреть свет.
    /// Запуск: Jam → Rebuild Zones → Проверить Штольню, или -executeMethod ...RebuildCheck.Mine.
    /// </summary>
    public static class RebuildCheck
    {
        private const string ShotsDir = "Builds/RebuildShots";

        // Основной маршрут: левая ветка (за голосом) и правая (тишина).
        private static readonly Vector3[] MineLeft =
        {
            new Vector3(0f, 0f, -2.4f), new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, 7f), new Vector3(0f, 0f, 11f),
            new Vector3(0f, 0f, 17f), new Vector3(0f, 0f, 23f), new Vector3(-2.25f, 0f, 26f), new Vector3(-2.25f, 0f, 30f),
            new Vector3(-2.25f, 0f, 34.5f), new Vector3(-1.5f, 0f, 37f), new Vector3(0f, 0f, 40f),
        };
        private static readonly Vector3[] MineRight =
        {
            new Vector3(0f, 0f, 23f), new Vector3(2.25f, 0f, 26f), new Vector3(2.25f, 0f, 30f), new Vector3(2.25f, 0f, 34.5f),
            new Vector3(1.5f, 0f, 37f), new Vector3(0f, 0f, 40f),
        };

        private static readonly (string name, Vector3 pos, Vector3 look)[] MineShots =
        {
            ("01_start_forward", new Vector3(0f, 1.7f, -2.4f), new Vector3(0f, 1.4f, 6f)),
            ("02_start_back", new Vector3(0f, 1.7f, -2.4f), new Vector3(0f, 1.6f, -9f)),
            ("03_grotto_note", new Vector3(-1.5f, 1.7f, -1f), new Vector3(-5f, 1.3f, -0.5f)),
            ("04_neck", new Vector3(0f, 1.7f, 4f), new Vector3(0f, 1.4f, 16f)),
            ("05_gallery_ref", new Vector3(0.2f, 1.7f, 10.6f), new Vector3(-0.2f, 1.2f, 24f)),
            ("06_after_collapse_back", new Vector3(0f, 1.7f, 12f), new Vector3(0f, 1.2f, 6f)),
            ("07_split", new Vector3(0f, 1.7f, 21.5f), new Vector3(0f, 1.5f, 30f)),
            ("08_left_voice", new Vector3(-2.25f, 1.7f, 25.2f), new Vector3(-2.25f, 1.3f, 35f)),
            ("09_right_quiet", new Vector3(2.0f, 1.7f, 26f), new Vector3(3.5f, 1.3f, 29.2f)),
            ("10_door", new Vector3(0f, 1.7f, 36.8f), new Vector3(0f, 1.3f, 43f)),
            ("11_gallery_left", new Vector3(1.2f, 1.6f, 15f), new Vector3(-2.3f, 1.3f, 12f)),
            ("12_gallery_right", new Vector3(-1.2f, 1.6f, 10.8f), new Vector3(2f, 0.9f, 13f)),
        };

        // Контора: ламповая → центральный проход исследовательского сектора → гермозатвор → центр галереи к двери инкубатора;
        // ветки: в щитовую и боковой обход Слухача вдоль западной стены.
        private static readonly Vector3[] OfficeMain =
        {
            new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 13f),
            new Vector3(0f, 0f, 19.5f), new Vector3(0f, 0f, 23f), new Vector3(0f, 0f, 28f), new Vector3(0f, 0f, 36f),
            new Vector3(0f, 0f, 44f), new Vector3(0f, 0f, 52f), new Vector3(0f, 0f, 57.6f),
        };
        private static readonly Vector3[] OfficeSide =
        {
            new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 12f), new Vector3(9f, 0f, 12f), new Vector3(13.5f, 0f, 12f),
        };
        private static readonly Vector3[] OfficeBypass =
        {
            new Vector3(0f, 0f, 25f), new Vector3(-4.9f, 0f, 26.3f), new Vector3(-4.9f, 0f, 40f), new Vector3(-4.9f, 0f, 57f),
            new Vector3(0f, 0f, 57.8f),
        };
        private static readonly (string name, Vector3 pos, Vector3 look)[] OfficeShots =
        {
            ("01_lamproom", new Vector3(0f, 1.7f, 1.3f), new Vector3(-2.5f, 1.3f, 4f)),
            ("02_office_overview", new Vector3(0f, 1.7f, 6.8f), new Vector3(0f, 1.3f, 20f)),
            ("03_desk_foreman", new Vector3(-4.2f, 1.7f, 7.6f), new Vector3(-6.2f, 0.9f, 9.6f)),
            ("04_safe_tally", new Vector3(-6.8f, 1.7f, 18.4f), new Vector3(-9.6f, 1.4f, 18.6f)),
            ("05_aigul_research", new Vector3(-5.6f, 1.6f, 8.6f), new Vector3(-7.4f, 0.9f, 7.0f)),
            ("06_electrical", new Vector3(11f, 1.7f, 12f), new Vector3(16.5f, 1.4f, 12.5f)),
            ("07_anomaly_door", new Vector3(0.6f, 1.7f, 15f), new Vector3(0f, 1.5f, 21f)),
            ("08_east_side", new Vector3(-1f, 1.7f, 10f), new Vector3(6f, 1.2f, 16f)),
            ("09_gallery", new Vector3(0f, 1.7f, 25f), new Vector3(0f, 1.3f, 40f)),
            ("10_gallery_bypass", new Vector3(-4.9f, 1.7f, 26.5f), new Vector3(-4.6f, 1.3f, 40f)),
            ("11_gallery_end", new Vector3(0f, 1.7f, 46f), new Vector3(0f, 1.5f, 59f)),
            ("12_gallery_back", new Vector3(0f, 1.8f, 56f), new Vector3(0f, 1.2f, 30f)),
        };

        [MenuItem("Jam/Rebuild Zones/Проверить Контору")]
        public static void Office()
        {
            EditorSceneManager.OpenScene(RebuildOffice.ScenePath, OpenSceneMode.Single);
            int problems = Route("Контора/основной", OfficeMain) + Route("Контора/щитовая", OfficeSide) + Route("Контора/обход", OfficeBypass);
            Shots("office", OfficeShots);
            Ghost("office", new Vector3(-1.4f, 0f, 18.8f), new Vector3(1.8f, 1.7f, 13.2f), GameObject.Find("BlastDoor_Hinge"));
            Debug.Log(problems == 0
                ? "[RebuildCheck] Контора: маршрут чистый"
                : $"[RebuildCheck] Контора: проблем на маршруте — {problems}");
        }

        /// <summary>Кадр с призраком Алиби: поставить его в позу подсказки (как в игре) и снять с точки игрока.</summary>
        public static void Ghost(string prefix, Vector3 at, Vector3 eye, GameObject target)
        {
            var g = Object.FindFirstObjectByType<DeepBelow.Gameplay.AlibiGhost>(FindObjectsInactive.Include);
            if (g == null) { Debug.LogError("[RebuildCheck] нет AlibiGhost в сцене"); return; }
            var t = g.transform;
            Vector3 oldPos = t.position; Quaternion oldRot = t.rotation;
            Vector3 d = eye - at; d.y = 0f;
            t.SetPositionAndRotation(at, Quaternion.LookRotation(d.normalized));
            var rends = g.GetComponentsInChildren<Renderer>(true);
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Fade", 1f);
            foreach (var r in rends) { r.enabled = true; r.SetPropertyBlock(block); }
            var lamp = g.GetComponentInChildren<Light>(true);
            if (lamp != null) lamp.enabled = true;
            if (g.Bind()) g.Pose(eye, target != null ? target.transform.position : (Vector3?)null, 1f, Vector3.zero);
            Shots(prefix, new[] { ("99_alibi_ghost", eye, at + Vector3.up * 1.3f) });
            // Сцену не сохраняем — поза только для кадра.
            t.SetPositionAndRotation(oldPos, oldRot);
        }

        [MenuItem("Jam/Rebuild Zones/Проверить Штольню")]
        public static void Mine()
        {
            var scene = EditorSceneManager.OpenScene(RebuildMine.ScenePath, OpenSceneMode.Single);
            int problems = Route("Штольня/левая", MineLeft) + Route("Штольня/правая", MineRight);
            Shots("mine", MineShots);
            Ghost("mine", new Vector3(0f, 0f, 8f), new Vector3(0f, 1.7f, 2f), GameObject.Find("Lamp_Tunnel_Deep"));
            Debug.Log(problems == 0
                ? "[RebuildCheck] Штольня: маршрут чистый"
                : $"[RebuildCheck] Штольня: проблем на маршруте — {problems}");
        }

        /// <summary>Капсула игрока по отрезкам. Триггеры и сам игрок не мешают.</summary>
        public static int Route(string label, IList<Vector3> points)
        {
            Physics.SyncTransforms();
            var player = Object.FindFirstObjectByType<CharacterController>();
            var ignore = new HashSet<Collider>(player != null ? player.GetComponentsInChildren<Collider>(true) : new Collider[0]);
            // Завал до обвала в редакторе включён (выключается в Awake) — не считаем его преградой.
            foreach (var rf in Object.FindObjectsByType<DeepBelow.Gameplay.Rockfall>(FindObjectsSortMode.None))
                foreach (var c in rf.GetComponentsInChildren<Collider>(true)) ignore.Add(c);
            // Двери (гермозатвор, сейф) открываются в игре; Слухач ходит сам.
            foreach (var dr in Object.FindObjectsByType<DeepBelow.Gameplay.Door>(FindObjectsSortMode.None))
                foreach (var c in dr.GetComponentsInChildren<Collider>(true)) ignore.Add(c);
            foreach (var l in Object.FindObjectsByType<DeepBelow.Enemy.ListenerAI>(FindObjectsSortMode.None))
                foreach (var c in l.GetComponentsInChildren<Collider>(true)) ignore.Add(c);
            const float r = 0.35f;
            int problems = 0;
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                if (!Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var floor, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(floor.point.y - p.y) > 0.3f)
                {
                    Debug.LogError($"[RebuildCheck] {label}: нет пола в точке {i} {p}");
                    problems++;
                }
                if (i == 0) continue;
                var a = points[i - 1];
                var dir = p - a;
                var p1 = a + Vector3.up * (r + 0.35f);
                var p2 = a + Vector3.up * (1.8f - r);
                var hits = Physics.CapsuleCastAll(p1, p2, r, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => !ignore.Contains(h.collider) && h.distance > 0f).ToArray();
                foreach (var h in hits)
                {
                    Debug.LogError($"[RebuildCheck] {label}: отрезок {i - 1}→{i} упирается в '{FullName(h.collider.transform)}' на {h.distance:0.00} м");
                    problems++;
                }
            }
            return problems;
        }

        public static void Shots(string prefix, IList<(string name, Vector3 pos, Vector3 look)> shots)
        {
            Directory.CreateDirectory(ShotsDir);
            var camGo = new GameObject("__ShotCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            // имитация фонаря в руке: тёплый spot 45°, 3200K
            var torch = new GameObject("__ShotTorch", typeof(Light)).GetComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 45f;
            torch.color = new Color(1f, 0.8f, 0.6f);
            torch.intensity = 3f;
            torch.range = 14f;
            torch.shadows = LightShadows.Soft;
            torch.transform.SetParent(camGo.transform, false);
            torch.transform.localPosition = new Vector3(0.25f, -0.25f, 0.2f);

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            foreach (var s in shots)
            {
                camGo.transform.position = s.pos;
                camGo.transform.rotation = Quaternion.LookRotation(s.look - s.pos);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{ShotsDir}/{prefix}_{s.name}.png", tex.EncodeToPNG());
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"[RebuildCheck] кадры: {Path.GetFullPath(ShotsDir)}");
        }

        private static string FullName(Transform t) => t.parent == null ? t.name : FullName(t.parent) + "/" + t.name;
    }
}
