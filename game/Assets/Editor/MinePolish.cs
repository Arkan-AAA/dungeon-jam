using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jam.EditorTools
{
    /// <summary>Доводка Штольни: свет, туман, пост-обработка, коллизии, чистка дублей.</summary>
    public static class MinePolish
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // --- чистка дублей ---
            var doomed = new System.Collections.Generic.List<GameObject>();
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go == null) continue;
                if (!go.name.StartsWith("PointLight_Path_")) continue;
                if (!seen.Add(go.name)) doomed.Add(go);
            }
            foreach (var go in doomed) Object.DestroyImmediate(go);

            // --- старые коробки прочь ---
            foreach (var o in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (o.name.StartsWith("Cave_") || o.name.StartsWith("Corr_")) o.SetActive(false);

            // --- свет и атмосфера ---
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.022f, 0.026f, 0.042f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.055f;
            RenderSettings.fogColor = new Color(0.012f, 0.014f, 0.022f);

            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null) sun.gameObject.SetActive(false);

            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Point) continue;
                l.intensity = 1.6f;
                l.range = 4.5f;
                l.color = new Color(1f, 0.82f, 0.62f);
            }

            var player = GameObject.Find("Player");
            var camRoot = player != null ? player.transform.Find("CameraRoot") : null;
            var cam = camRoot != null ? camRoot.Find("Camera") : null;
            var flashlight = camRoot != null ? camRoot.Find("Flashlight") : null;
            if (flashlight != null)
            {
                var fl = flashlight.GetComponent<Light>();
                fl.type = LightType.Spot;
                fl.range = 26f;
                fl.spotAngle = 40f;
                fl.innerSpotAngle = 16f;
                fl.intensity = 34f;
                fl.color = new Color(0.95f, 0.96f, 1f);
                fl.shadows = LightShadows.Soft;
                fl.enabled = true;
                var flc = flashlight.GetComponent<DeepBelow.Gameplay.Flashlight>();
                if (flc != null)
                {
                    var so = new SerializedObject(flc);
                    var prop = so.FindProperty("startOn");
                    // B-05: фонарь не горит со старта, его включает подбор у камня.
                    if (prop != null) { prop.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                }
            }

            var camComp = cam != null ? cam.GetComponent<Camera>() : null;
            if (camComp != null)
            {
                camComp.nearClipPlane = 0.03f;
                camComp.farClipPlane = 80f;
                var data = camComp.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
            }

            // --- коллайдер-страховка: пол и стены по маршруту ---
            AssetDatabase.ImportAsset("Assets/_Project/World/Z1/PF_Cave_Tunnel.fbx", ImportAssetOptions.ForceUpdate);
            var meshes = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/World/Z1/PF_Cave_Tunnel.fbx").OfType<Mesh>().ToArray();
            foreach (var pair in new[] { ("CaveRock", "CaveRock"), ("CaveWood", "CaveWood"), ("CaveMetal", "CaveMetal") })
            {
                var go = GameObject.Find(pair.Item1);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Project/World/Z1/{pair.Item1}_Route.asset")
                    ?? meshes.FirstOrDefault(m => m.name.Replace("_", "").IndexOf(pair.Item2, System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (go == null || mesh == null) continue;
                if (pair.Item1 == "CaveWood") go.transform.localScale = new Vector3(1f, 1.25f, 1f);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mc = go.GetComponent<MeshCollider>();
                if (mc != null) mc.sharedMesh = mesh;
            }

            var old = GameObject.Find("CaveCollision");
            if (old != null) Object.DestroyImmediate(old);

            var pathAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/World/Z1/mine_path.json");
            if (pathAsset != null)
            {
                var data = JsonUtility.FromJson<PathData>(pathAsset.text);
                if (data?.samples != null)
                {
                    var root = new GameObject("CaveCollision");
                    foreach (var s in data.samples)
                    {
                        var rot = Quaternion.Euler(0f, s.angle, 0f);
                        Box(root.transform, new Vector3(s.x, -0.3f, s.z), rot, new Vector3(2.6f, 0.6f, s.r * 2f + 1.4f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var pos = new Vector3(s.x, 1.6f, s.z) + rot * new Vector3(0f, 0f, side * (s.r + 0.55f));
                            Box(root.transform, pos, rot, new Vector3(2.6f, 3.6f, 0.7f));
                        }
                    }
                }
            }

            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Rock_Cave.mat");
            if (rockMat != null)
            {
                rockMat.SetColor("_BaseColor", new Color(0.90f, 0.91f, 0.97f));
                rockMat.SetFloat("_Smoothness", 0.48f);
                rockMat.SetFloat("_BumpScale", 1.6f);
                EditorUtility.SetDirty(rockMat);
            }
            var woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Wood_Beam.mat");
            if (woodMat != null)
            {
                woodMat.SetColor("_BaseColor", new Color(0.47f, 0.45f, 0.41f));
                woodMat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(woodMat);
            }
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Art/PP_Mine.asset");
            if (profile != null && profile.TryGet<ColorAdjustments>(out var ca))
            {
                ca.postExposure.Override(-0.55f);
                ca.contrast.Override(35f);
                ca.saturation.Override(-25f);
                EditorUtility.SetDirty(profile);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[MinePolish] готово");
        }

        private static void Box(Transform parent, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var go = new GameObject("Box", typeof(BoxCollider));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.GetComponent<BoxCollider>().size = size;
        }

        [System.Serializable] private class PathSample { public float d, x, z, angle, r, h; }
        [System.Serializable] private class PathData { public PathSample[] samples; }
    }
}
