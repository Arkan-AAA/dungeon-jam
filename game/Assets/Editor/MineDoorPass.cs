using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Сужает туннель в конце Штольни к двери в Контору и оформляет дверь.
    /// Запуск: Jam → Mine Door Pass.
    /// </summary>
    public static class MineDoorPass
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string RockMat = "Assets/_Project/Art/M_Rock_Cave.mat";
        private const string MetalMat = "Assets/_Project/Art/M_Metal_Rust.mat";
        private const string GlowMat = "Assets/_Project/Art/M_Crystal_Emissive.mat";

        [MenuItem("Jam/Mine Door Pass")]
        public static void Run()
        {
            var rock = AssetDatabase.LoadAssetAtPath<Material>(RockMat);
            var metal = AssetDatabase.LoadAssetAtPath<Material>(MetalMat);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GlowMat);
            if (rock == null || metal == null || glow == null) { Debug.LogError("materials missing"); return; }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var root = GameObject.Find("ART_MineDoor");
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("ART_MineDoor");

            float doorX = 10.6f;
            float doorZ = 30.0f;

            // Сужающиеся стены туннеля: от z=24 до z=30, x от ±12 до ±1.6 вокруг двери.
            int steps = 8;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1);
                float z = 24f + t * 5.5f;
                float half = Mathf.Lerp(11f, 1.7f, t * t);
                float h = Mathf.Lerp(3.6f, 2.6f, t);
                // Левая стена
                Box(root.transform, "WallL_" + i, new Vector3(doorX - half, h * 0.5f, z), new Vector3(0.6f, h, 1.0f), rock, new Vector3(0f, 0f, 8f * (1 - t)));
                // Правая стена
                Box(root.transform, "WallR_" + i, new Vector3(doorX + half, h * 0.5f, z), new Vector3(0.6f, h, 1.0f), rock, new Vector3(0f, 0f, -8f * (1 - t)));
                // Потолок-перекрытие
                Box(root.transform, "Ceil_" + i, new Vector3(doorX, h + 0.15f, z), new Vector3(half * 2f + 0.6f, 0.35f, 1.0f), rock);
            }

            // Арка над дверью.
            Arch(root.transform, "DoorArch", new Vector3(doorX, 2.3f, doorZ - 0.1f), 1.5f, 0.3f, 0.45f, 7, rock);

            // Косяки.
            Box(root.transform, "JambL", new Vector3(doorX - 1.05f, 1.25f, doorZ - 0.1f), new Vector3(0.35f, 2.5f, 0.5f), rock);
            Box(root.transform, "JambR", new Vector3(doorX + 1.05f, 1.25f, doorZ - 0.1f), new Vector3(0.35f, 2.5f, 0.5f), rock);
            Box(root.transform, "Lintel", new Vector3(doorX, 2.62f, doorZ - 0.1f), new Vector3(2.4f, 0.35f, 0.55f), rock);

            // Свет над дверью.
            var lightGo = new GameObject("DoorLight", typeof(Light));
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.position = new Vector3(doorX, 2.9f, doorZ - 0.6f);
            var l = lightGo.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.85f, 0.6f);
            l.intensity = 4.5f;
            l.range = 8f;
            l.shadows = LightShadows.Soft;

            // Кристаллы по бокам двери.
            CrystalCluster(root.transform, new Vector3(doorX - 1.1f, 0.1f, doorZ - 0.4f), 4, 0.35f, glow);
            CrystalCluster(root.transform, new Vector3(doorX + 1.1f, 0.1f, doorZ - 0.4f), 4, 0.35f, glow);
            CrystalCluster(root.transform, new Vector3(doorX, 0.1f, doorZ - 0.9f), 3, 0.3f, glow);

            // Руническая полоса над дверью.
            Box(root.transform, "RuneStrip", new Vector3(doorX, 2.62f, doorZ - 0.4f), new Vector3(1.8f, 0.1f, 0.03f), glow);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MineDoorPass] готово");
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            var col = go.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
            var r = go.GetComponent<Renderer>(); if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void Arch(Transform parent, string prefix, Vector3 center, float radius, float thickness, float depth, int segments, Material mat)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * i / segments;
                float a1 = Mathf.PI * (i + 1) / segments;
                float am = (a0 + a1) * 0.5f;
                float len = radius * (a1 - a0) * 1.1f;
                var p = center + new Vector3(Mathf.Cos(am) * radius, Mathf.Sin(am) * radius, 0f);
                Box(parent, prefix + "_" + i, p, new Vector3(len, thickness, depth), mat, new Vector3(0f, 0f, am * Mathf.Rad2Deg + 90f));
            }
        }

        private static Transform CrystalCluster(Transform parent, Vector3 center, int count, float size, Material mat)
        {
            var root = new GameObject("CrystalCluster").transform;
            root.SetParent(parent, false);
            root.localPosition = center;
            var rng = new System.Random((int)(center.x * 73f + center.z * 31f + count * 17));
            for (int i = 0; i < count; i++)
            {
                float ang = i * (360f / count) * Mathf.Deg2Rad + (float)rng.NextDouble() * 0.4f;
                float rad = (float)rng.NextDouble() * size * 0.6f;
                float h = size * (0.6f + (float)rng.NextDouble() * 1.4f);
                Box(root, "Shard_" + i, new Vector3(Mathf.Cos(ang) * rad, h * 0.5f, Mathf.Sin(ang) * rad),
                    new Vector3(size * 0.18f, h, size * 0.18f), mat,
                    new Vector3((float)rng.NextDouble() * 18f - 9f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 18f - 9f));
            }
            return root;
        }
    }
}
