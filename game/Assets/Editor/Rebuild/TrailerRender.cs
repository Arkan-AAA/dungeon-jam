using System.IO;
using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Кадры для трейлера: плавные проезды камеры по пересобранным зонам (PNG-последовательности 1920×1080, 24 к/с),
    /// с фонарём в руке и призраком Алиби, который проявляется и показывает рукой.
    /// Запуск: Jam → Rebuild Zones → Кадры для трейлера, или -executeMethod Jam.EditorTools.Rebuild.TrailerRender.All.
    /// </summary>
    public static class TrailerRender
    {
        private const string OutDir = "Builds/Trailer";
        private const int W = 1920, H = 1080, Fps = 24;

        private struct Shot
        {
            public string name, scene;
            public Vector3 from, to, lookFrom, lookTo;
            public float seconds;
            public bool torch;
            public Vector3? ghostAt;
            public string ghostPoint;
            public float ghostIn, ghostOut;
        }

        private static Shot S(string name, string scene, Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float seconds,
            bool torch = true, Vector3? ghost = null, string point = null, float gIn = 0.6f, float gOut = 99f) =>
            new Shot { name = name, scene = scene, from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, seconds = seconds,
                torch = torch, ghostAt = ghost, ghostPoint = point, ghostIn = gIn, ghostOut = gOut };

        private static Shot[] Shots => new[]
        {
            S("01_mine_tunnel", RebuildMine.ScenePath, new Vector3(0f, 1.7f, -2.4f), new Vector3(0f, 1.68f, 5f),
                new Vector3(0f, 1.4f, 10f), new Vector3(0f, 1.35f, 16f), 4f),
            S("02_mine_ghost", RebuildMine.ScenePath, new Vector3(0f, 1.7f, 1.5f), new Vector3(0f, 1.7f, 3.2f),
                new Vector3(0f, 1.5f, 8f), new Vector3(0f, 1.45f, 8f), 4f, true, new Vector3(0f, 0f, 8f), "Lamp_Tunnel_Deep", 0.8f, 3.1f),
            S("03_mine_junction", RebuildMine.ScenePath, new Vector3(0f, 1.7f, 20.5f), new Vector3(0.6f, 1.7f, 24.2f),
                new Vector3(-2f, 1.5f, 26.5f), new Vector3(-9f, 1.4f, 25.2f), 3.5f),
            S("04_office_desk", RebuildOffice.ScenePath, new Vector3(1.8f, 1.75f, 10.2f), new Vector3(0.9f, 1.6f, 12f),
                new Vector3(0f, 0.9f, 14f), new Vector3(0f, 0.9f, 14f), 3.5f),
            S("05_office_safe", RebuildOffice.ScenePath, new Vector3(-6.6f, 1.7f, 17.4f), new Vector3(-7.7f, 1.55f, 18.4f),
                new Vector3(-9.6f, 1.3f, 18.6f), new Vector3(-9.6f, 1.2f, 18.6f), 3.5f),
            S("06_office_gallery", RebuildOffice.ScenePath, new Vector3(0f, 1.7f, 24.5f), new Vector3(0f, 1.65f, 31f),
                new Vector3(0f, 1.3f, 44f), new Vector3(0.3f, 1.3f, 44f), 4f),
            S("07_choir_nave", RebuildChoir.ScenePath, new Vector3(0f, 1.7f, -14.5f), new Vector3(0f, 1.7f, -7f),
                new Vector3(0f, 3f, 8f), new Vector3(0f, 7f, 8f), 4.5f, false),
            S("08_choir_ghost", RebuildChoir.ScenePath, new Vector3(0f, 1.7f, -13.5f), new Vector3(0f, 1.7f, -12f),
                new Vector3(-1.5f, 1.4f, -7f), new Vector3(-2f, 1.4f, -7f), 4f, false, new Vector3(-2f, 0f, -7f), "Trigger_FoundIncubator", 0.6f, 3.2f),
            S("09_choir_incubator", RebuildChoir.ScenePath, new Vector3(-11.5f, 1.7f, 0.3f), new Vector3(-14.5f, 1.65f, 0.8f),
                new Vector3(-19.5f, 1.3f, 0.5f), new Vector3(-19.5f, 1.2f, 1.2f), 3.5f),
            S("10_choir_altars", RebuildChoir.ScenePath, new Vector3(0f, 1.7f, -1.5f), new Vector3(0f, 1.7f, 2.5f),
                new Vector3(0f, 2.8f, 11f), new Vector3(0f, 3.2f, 11f), 4.5f, false),
        };

        [MenuItem("Jam/Rebuild Zones/Кадры для трейлера")]
        public static void All()
        {
            string current = null;
            foreach (var s in Shots)
            {
                if (s.scene != current) { EditorSceneManager.OpenScene(s.scene, OpenSceneMode.Single); current = s.scene; }
                Render(s);
            }
            Debug.Log($"[TrailerRender] готово: {Path.GetFullPath(OutDir)}");
        }

        /// <summary>Перерендер выбранных проездов: -executeMethod ...TrailerRender.FromArgs -shots 03_mine_junction,10_choir_altars</summary>
        public static void FromArgs()
        {
            var args = System.Environment.GetCommandLineArgs();
            int k = System.Array.IndexOf(args, "-shots");
            var names = k >= 0 && k + 1 < args.Length ? args[k + 1].Split(',') : new string[0];
            string current = null;
            foreach (var s in Shots)
            {
                if (System.Array.IndexOf(names, s.name) < 0) continue;
                if (s.scene != current) { EditorSceneManager.OpenScene(s.scene, OpenSceneMode.Single); current = s.scene; }
                Render(s);
            }
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);

        private static void Render(Shot s)
        {
            string dir = $"{OutDir}/{s.name}";
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);

            var camGo = new GameObject("__TrailerCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            Light torch = null;
            if (s.torch)
            {
                torch = new GameObject("__TrailerTorch", typeof(Light)).GetComponent<Light>();
                torch.type = LightType.Spot;
                torch.spotAngle = 48f;
                torch.innerSpotAngle = 22f;
                torch.color = new Color(1f, 0.8f, 0.6f);
                torch.intensity = 3f;
                torch.range = 16f;
                torch.shadows = LightShadows.Soft;
                torch.transform.SetParent(camGo.transform, false);
                torch.transform.localPosition = new Vector3(0.25f, -0.25f, 0.2f);
            }

            AlibiGhost ghost = null;
            Renderer[] rends = null;
            Light ghostLamp = null;
            Vector3 gPos = default; Quaternion gRot = default;
            Vector3? point = null;
            var block = new MaterialPropertyBlock();
            if (s.ghostAt.HasValue)
            {
                ghost = Object.FindFirstObjectByType<AlibiGhost>(FindObjectsInactive.Include);
                if (ghost == null) Debug.LogError($"[TrailerRender] {s.name}: нет AlibiGhost в сцене");
                else
                {
                    gPos = ghost.transform.position; gRot = ghost.transform.rotation;
                    Vector3 d = s.from - s.ghostAt.Value; d.y = 0f;
                    ghost.transform.SetPositionAndRotation(s.ghostAt.Value, Quaternion.LookRotation(d.normalized));
                    rends = ghost.GetComponentsInChildren<Renderer>(true);
                    ghostLamp = ghost.GetComponentInChildren<Light>(true);
                    var target = string.IsNullOrEmpty(s.ghostPoint) ? null : GameObject.Find(s.ghostPoint);
                    if (target != null) point = target.transform.position;
                    ghost.Bind();
                }
            }

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            int frames = Mathf.RoundToInt(s.seconds * Fps);
            for (int i = 0; i < frames; i++)
            {
                float time = i / (float)Fps;
                float t = Ease(frames > 1 ? i / (float)(frames - 1) : 0f);
                Vector3 sway = new Vector3(Mathf.Sin(time * 1.3f) * 0.015f, Mathf.Sin(time * 2.1f) * 0.012f, 0f);
                Vector3 pos = Vector3.Lerp(s.from, s.to, t) + sway;
                Vector3 look = Vector3.Lerp(s.lookFrom, s.lookTo, t);
                camGo.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                if (torch != null) torch.intensity = 3f * (0.93f + 0.07f * Mathf.PerlinNoise(time * 6f, 0.3f));

                if (ghost != null)
                {
                    float fade = Mathf.Clamp01(time / Mathf.Max(0.01f, s.ghostIn)) * Mathf.Clamp01((s.ghostOut + 0.5f - time) / 0.5f);
                    float shown = fade * (fade < 0.95f ? Mathf.Lerp(0.6f, 1f, Mathf.PerlinNoise(time * 18f, 0.5f)) : 1f);
                    block.SetFloat("_Fade", shown);
                    foreach (var r in rends) { r.enabled = shown > 0.001f; r.SetPropertyBlock(block); }
                    if (ghostLamp != null) { ghostLamp.enabled = shown > 0.001f; ghostLamp.intensity = 1.1f * shown; }
                    ghost.Pose(pos, point, Mathf.Clamp01((time - 0.6f) / 0.8f), Vector3.zero);
                }

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{dir}/{i:0000}.png", tex.EncodeToPNG());
            }
            cam.targetTexture = null;
            if (ghost != null)
            {
                foreach (var r in rends) r.enabled = false;
                if (ghostLamp != null) ghostLamp.enabled = false;
                ghost.transform.SetPositionAndRotation(gPos, gRot);
            }
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log($"[TrailerRender] {s.name}: {frames} кадров");
        }
    }
}
