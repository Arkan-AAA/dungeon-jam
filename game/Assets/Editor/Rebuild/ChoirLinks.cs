using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Jam.EditorTools.Rebuild.ZoneKit;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Хор собран AI-3 руками (PR #96). Сцену не перестраиваем — только дополняем то, без чего не работает сюжет:
    ///  — триггер found_incubator у инкубатора (FlagVoiceCue сцены играет z3_voice_incubator);
    ///  — табличка АРХИВ с насечками (записка z3_note_03, флаг read_stencil → z3_voice_final);
    ///  — призрак Алиби (AlibiGhostPass).
    /// Идемпотентно: свои объекты лежат в корне Choir_StoryLinks и пересоздаются.
    /// </summary>
    public static class ChoirLinks
    {
        private const string Root = "Choir_StoryLinks";

        [MenuItem("Jam/Rebuild Zones/3 — Хор: сюжетные связки и призрак")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(RebuildChoir.ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == Root) Object.DestroyImmediate(go);
            var root = new GameObject(Root).transform;

            // Инкубатор: зона по границам «Incubator • Reactor workshop».
            var inc = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name.StartsWith("Incubator") && t.name.Contains("Reactor"));
            bool hasIncTrigger = Object.FindObjectsByType<DeepBelow.Gameplay.FlagTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(f => new SerializedObject(f).FindProperty("flagId").stringValue == "found_incubator");
            if (inc != null && !hasIncTrigger)
            {
                var b = Bounds(inc);
                var size = new Vector3(Mathf.Max(3f, b.size.x * 0.8f), 3f, Mathf.Max(3f, b.size.z * 0.8f));
                FlagZone(root, "Trigger_FoundIncubator", "found_incubator", new Vector3(b.center.x, b.min.y + 1.5f, b.center.z), size);
            }
            else if (inc == null) Debug.LogWarning("[ChoirLinks] не нашёл инкубатор — Trigger_FoundIncubator не поставлен");

            // Табличка АРХИВ: на постаменте у прохода, между входом и алтарями, ближе к алтарям.
            bool hasStencil = Object.FindObjectsByType<DeepBelow.Gameplay.Note>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(n => new SerializedObject(n).FindProperty("noteId").stringValue == "z3_note_03");
            if (!hasStencil)
            {
                var entry = GameObject.Find("Checkpoint_ChoirEntry");
                var altars = new[] { "CoreChoice_EndA", "CapsuleChoice_EndB" }.Select(GameObject.Find).Where(g => g != null).ToArray();
                Vector3 a = entry != null ? entry.transform.position : Vector3.zero;
                Vector3 c = altars.Length > 0 ? altars.Aggregate(Vector3.zero, (s, g) => s + g.transform.position) / altars.Length : a + Vector3.forward * 20f;
                Vector3 dir = c - a; dir.y = 0f;
                Vector3 fwd = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                Vector3 basePos = Floor(a + dir * 0.7f + side * 2.6f);
                var mats = new { stone = M("M_Stone_Dark"), alloy = M("M_Alloy_Archive"), seam = M("M_Crystal_Seam_Emissive") };
                var g = Group(root, "ArchiveStencil");
                var yaw = Quaternion.LookRotation(-side).eulerAngles;   // лицом к проходу
                Solid(g, "Pedestal", basePos + Vector3.up * 0.55f, new Vector3(0.9f, 1.1f, 0.6f), mats.alloy, yaw);
                Box(g, "Plate", basePos + Vector3.up * 1.4f - side * 0.02f, new Vector3(0.8f, 0.55f, 0.04f), mats.alloy, yaw);
                Label(g, "Word", "АРХИВ", basePos + Vector3.up * 1.52f - side * 0.045f, yaw, 0.12f, new Color(0.85f, 0.8f, 0.7f));
                for (int i = 0; i < 9; i++)
                    Box(g, "Notch", basePos + Vector3.up * 1.3f - side * 0.045f + fwd * (-0.3f + i * 0.075f), new Vector3(0.012f, 0.14f, 0.01f),
                        mats.seam, yaw);
                Note(root, "Stencil_Archive", "z3_note_03", "read_stencil", basePos + Vector3.up * 1.4f - side * 0.06f, yaw,
                    new Vector3(0.8f, 0.55f, 0.02f));
                ZoneKit.Point(g, "Stencil_Glow", basePos + Vector3.up * 1.9f - side * 0.6f, new Color(0.49f, 0.3f, 1f), 0.8f, 3f);
            }

            AlibiGhostPass.SetupOpenScene(scene);
            Save(scene);
            Debug.Log("[ChoirLinks] Хор: found_incubator, табличка АРХИВ (read_stencil), призрак Алиби");
        }

        private static Vector3 Floor(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(p.x, 0f, p.z);
        }

        private static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 4f);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
