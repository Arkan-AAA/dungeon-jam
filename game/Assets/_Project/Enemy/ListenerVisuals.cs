using UnityEngine;

namespace DeepBelow.Enemy
{
    /// <summary>
    /// Свечение Слухача: аметистовые наросты пульсируют в такт «вслушиванию», в погоне — чаще и ярче;
    /// фиолетовый свет у головы выдаёт его в темноте раньше, чем он подойдёт вплотную.
    /// Наросты-кристаллы на спине, голове и предплечьях строятся процедурно при старте.
    /// </summary>
    public class ListenerVisuals : MonoBehaviour
    {
        [SerializeField] private ListenerAI ai;
        [SerializeField] private SkinnedMeshRenderer body;
        [Tooltip("Номер материала аметиста на теле.")]
        [SerializeField] private int crystalMaterialIndex = 3;
        [SerializeField] private Material crystalMaterial;
        [SerializeField] private Color glow = new Color(0.55f, 0.12f, 1f);
        [SerializeField] private float idleIntensity = 1.4f;
        [SerializeField] private float chaseIntensity = 4f;
        [SerializeField] private Light headLight;
        [SerializeField] private bool buildShards = true;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock block;
        private Renderer[] shardRenderers = new Renderer[0];
        private float chase;
        private float flash;
        private float lightBase;

        private void Awake()
        {
            if (ai == null) ai = GetComponentInParent<ListenerAI>();
            if (body == null) body = GetComponentInChildren<SkinnedMeshRenderer>();
            if (crystalMaterial == null && body != null && body.sharedMaterials.Length > crystalMaterialIndex)
                crystalMaterial = body.sharedMaterials[crystalMaterialIndex];
            block = new MaterialPropertyBlock();
            if (headLight != null) lightBase = headLight.intensity;
            if (buildShards) BuildShards();
        }

        private void OnEnable() { if (ai != null) ai.StateChanged += OnState; }
        private void OnDisable() { if (ai != null) ai.StateChanged -= OnState; }

        private void OnState(ListenerState s)
        {
            if (s == ListenerState.Chase) flash = 1f;   // вспышка — «услышал»
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool chasing = ai != null && ai.State == ListenerState.Chase;
            chase = Mathf.MoveTowards(chase, chasing ? 1f : 0f, dt * 2f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 1.5f);

            float rate = Mathf.Lerp(0.5f, 2.2f, chase);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * rate * Mathf.PI * 2f);
            pulse = pulse * pulse;
            float k = Mathf.Lerp(idleIntensity, chaseIntensity, chase) * Mathf.Lerp(0.45f, 1f, pulse) + flash * 4f;
            Color c = glow * k;

            if (body != null)
            {
                body.GetPropertyBlock(block, crystalMaterialIndex);
                block.SetColor(EmissionId, c);
                body.SetPropertyBlock(block, crystalMaterialIndex);
            }
            block.Clear();
            block.SetColor(EmissionId, c);
            foreach (Renderer r in shardRenderers)
                if (r != null) r.SetPropertyBlock(block);
            block.Clear();

            if (headLight != null)
                headLight.intensity = lightBase * Mathf.Lerp(0.6f, 1.3f, chase) * Mathf.Lerp(0.7f, 1f, pulse) + flash * lightBase;
        }

        // --- кристаллы ---

        private struct ShardSpec
        {
            public string bone; public Vector3 pos; public Vector3 euler; public float len, width;
            public ShardSpec(string b, Vector3 p, Vector3 e, float l, float w) { bone = b; pos = p; euler = e; len = l; width = w; }
        }

        // Позиции — в осях кости (Y — вдоль кости). Подобраны по рендерам модели.
        private static readonly ShardSpec[] Shards =
        {
            new ShardSpec("Chest", new Vector3(0.00f, 0.10f, -0.14f), new Vector3(-55f, 0f, 0f), 0.16f, 0.045f),
            new ShardSpec("Chest", new Vector3(0.07f, 0.05f, -0.13f), new Vector3(-50f, 0f, -25f), 0.12f, 0.035f),
            new ShardSpec("Chest", new Vector3(-0.07f, 0.04f, -0.13f), new Vector3(-50f, 0f, 25f), 0.11f, 0.035f),
            new ShardSpec("Chest", new Vector3(0.03f, 0.16f, -0.11f), new Vector3(-35f, 0f, -10f), 0.09f, 0.03f),
            new ShardSpec("Spine", new Vector3(0.02f, 0.08f, -0.08f), new Vector3(-60f, 0f, 10f), 0.09f, 0.03f),
            new ShardSpec("Head", new Vector3(0.05f, 0.12f, -0.06f), new Vector3(-30f, 0f, -30f), 0.07f, 0.022f),
            new ShardSpec("Head", new Vector3(-0.04f, 0.13f, -0.07f), new Vector3(-35f, 0f, 25f), 0.06f, 0.02f),
            new ShardSpec("Forearm.L", new Vector3(-0.04f, 0.12f, 0f), new Vector3(0f, 0f, 70f), 0.06f, 0.02f),
            new ShardSpec("Forearm.R", new Vector3(0.04f, 0.12f, 0f), new Vector3(0f, 0f, -70f), 0.06f, 0.02f),
        };

        private void BuildShards()
        {
            if (crystalMaterial == null) return;
            Mesh mesh = ShardMesh();
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (ShardSpec s in Shards)
            {
                Transform bone = FindDeep(transform, s.bone);
                if (bone == null) continue;
                var go = new GameObject("Shard_" + s.bone);
                go.transform.SetParent(bone, false);
                go.transform.localPosition = s.pos;
                go.transform.localRotation = Quaternion.Euler(s.euler);
                go.transform.localScale = new Vector3(s.width, s.len, s.width) / Mathf.Max(0.0001f, bone.lossyScale.x);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = crystalMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                list.Add(r);
            }
            shardRenderers = list.ToArray();
        }

        /// <summary>Шестигранный кристалл: основание на 0, остриё на 1 по Y.</summary>
        private static Mesh ShardMesh()
        {
            const int n = 6;
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 b0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), b1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 m0 = b0 * 0.9f + Vector3.up * 0.55f, m1 = b1 * 0.9f + Vector3.up * 0.55f;
                Vector3 tip = Vector3.up;
                // грань-столбик
                int k = v.Count;
                v.AddRange(new[] { b0, b1, m1, m0 });
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
                // остриё
                k = v.Count;
                v.AddRange(new[] { m0, m1, tip });
                t.AddRange(new[] { k, k + 2, k + 1 });
            }
            var mesh = new Mesh { name = "ListenerShard" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                Transform r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
