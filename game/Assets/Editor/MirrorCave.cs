using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Пещера из Blender пришла зеркально по X: видимый штрек не совпадал с коллизиями,
    /// дверью и запиской. Здесь строится отражённая копия мешей — карта сравнивается с маршрутом.
    /// Запуск: -executeMethod Jam.EditorTools.MirrorCave.Run
    /// </summary>
    public static class MirrorCave
{
        private const string FbxPath = "Assets/_Project/World/Z1/PF_Cave_Tunnel.fbx";
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";

        public static void Run()
        {
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            var source = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Mesh>().ToArray();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (var pair in new[] { ("CaveRock", "CaveRock"), ("CaveWood", "CaveWood"), ("CaveMetal", "CaveMetal") })
            {
                var mesh = source.FirstOrDefault(m => m.name.Replace("_", "").IndexOf(pair.Item2, System.StringComparison.OrdinalIgnoreCase) >= 0);
                var go = GameObject.Find(pair.Item1);
                if (mesh == null || go == null) { Debug.LogError($"[MirrorCave] нет {pair.Item2}"); continue; }

                var flipped = Flip(mesh);
                flipped.name = pair.Item1 + "_Route";
                var path = $"Assets/_Project/World/Z1/{flipped.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(flipped, path);

                go.GetComponent<MeshFilter>().sharedMesh = flipped;
                var collider = go.GetComponent<MeshCollider>();
                if (collider != null) collider.sharedMesh = flipped;
                Debug.Log($"[MirrorCave] {pair.Item1}: {flipped.vertexCount} вершин → {path}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static Mesh Flip(Mesh source)
        {
            var mesh = new Mesh();
            mesh.indexFormat = source.indexFormat;

            var vertices = source.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i].x = -vertices[i].x;
            mesh.SetVertices(vertices);

            var normals = source.normals;
            for (int i = 0; i < normals.Length; i++) normals[i].x = -normals[i].x;
            mesh.SetNormals(normals);

            var tangents = source.tangents;
            for (int i = 0; i < tangents.Length; i++) tangents[i].w = -tangents[i].w;
            mesh.SetTangents(tangents);

            mesh.SetUVs(0, source.uv);
            if (source.uv2.Length > 0) mesh.SetUVs(1, source.uv2);

            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var triangles = source.GetTriangles(sub);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                }
                if (sub == 0) mesh.SetTriangles(triangles, 0);
                else mesh.SetTriangles(triangles, sub, false);
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
