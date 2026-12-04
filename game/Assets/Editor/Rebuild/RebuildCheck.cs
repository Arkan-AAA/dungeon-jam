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
            new Vector3(0f, 0f, -2.4f), new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 14f),
            new Vector3(0f, 0f, 21f), new Vector3(0f, 0f, 25f), new Vector3(-8f, 0f, 25f), new Vector3(-12f, 0f, 25f),
            new Vector3(-12f, 0f, 33f), new Vector3(-12f, 0f, 40f), new Vector3(-4f, 0f, 40f), new Vector3(0f, 0f, 40f),
        };
        private static readonly Vector3[] MineRight =
        {
            new Vector3(0f, 0f, 25f), new Vector3(8f, 0f, 25f), new Vector3(12f, 0f, 25f), new Vector3(12f, 0f, 33f),
            new Vector3(12f, 0f, 40f), new Vector3(4f, 0f, 40f), new Vector3(0f, 0f, 40f),
        };

        private static readonly (string name, Vector3 pos, Vector3 look)[] MineShots =
        {
            ("01_start_forward", new Vector3(0f, 1.7f, -2.4f), new Vector3(0f, 1.4f, 6f)),
            ("02_start_back", new Vector3(0f, 1.7f, -2.4f), new Vector3(0f, 1.6f, -9f)),
            ("03_grotto_note", new Vector3(-1.5f, 1.7f, -1f), new Vector3(-5f, 1.3f, -0.5f)),
            ("04_tunnel_v5", new Vector3(0.3f, 1.7f, 5.5f), new Vector3(-0.3f, 1.3f, 16f)),
            ("05_tunnel_cart", new Vector3(0f, 1.7f, 14.5f), new Vector3(0.6f, 1.0f, 22f)),
            ("06_after_collapse_back", new Vector3(0f, 1.7f, 15f), new Vector3(0f, 1.2f, 10f)),
            ("07_junction", new Vector3(0f, 1.7f, 22.5f), new Vector3(0f, 1.6f, 28f)),
            ("08_left_voice", new Vector3(-7f, 1.7f, 25f), new Vector3(-12f, 1.4f, 32f)),
            ("09_right_quiet", new Vector3(12f, 1.7f, 26f), new Vector3(13f, 1.3f, 30f)),
            ("10_door", new Vector3(0f, 1.7f, 38.6f), new Vector3(0f, 1.3f, 43f)),
        };

        [MenuItem("Jam/Rebuild Zones/Проверить Штольню")]
        public static void Mine()
        {
            var scene = EditorSceneManager.OpenScene(RebuildMine.ScenePath, OpenSceneMode.Single);
            int problems = Route("Штольня/левая", MineLeft) + Route("Штольня/правая", MineRight);
            Shots("mine", MineShots);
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
