using System.Collections.Generic;
using System.Linq;
using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools.Rebuild
{
    /// <summary>
    /// Хор: записки (Note) лежат на полу — поднимаем каждую на ближайший стол/пульт/верстак
    /// (горизонтальный верх коллайдера на 0.6–1.2 м над полом, с местом под листок) в радиусе 4 м.
    /// Стола рядом нет — ставим небольшой деревянный стол у ближайшей стены и кладём на него.
    /// Табличка АРХИВ на постаменте (Stencil_Archive) не трогается. Идемпотентный: свои столы пересоздаёт.
    /// Запуск: Jam → Rebuild → Choir notes to tables, или -executeMethod Jam.EditorTools.Rebuild.ChoirNotesToTables.Run.
    /// </summary>
    public static class ChoirNotesToTables
    {
        public const string ScenePath = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";
        private const string TablesRoot = "ChoirNoteTables";
        private const float Radius = 4f;
        private const float Step = 0.2f;

        /// <summary>Итог последнего запуска: записка → куда легла (для кадров).</summary>
        public static readonly List<(string name, Vector3 pos, Vector3 normal)> Placed = new List<(string, Vector3, Vector3)>();

        [MenuItem("Jam/Rebuild/Choir notes to tables")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Placed.Clear();

            // Свои прошлые столы — заново (иначе записка «найдёт» стол, поставленный под неё же в прошлый раз, — это нормально,
            // но при смене правил старые столы остались бы лишними).
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == TablesRoot) Object.DestroyImmediate(go);
            Transform tables = null;

            var notes = Object.FindObjectsByType<Note>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(n => !IsStencil(n)).OrderBy(n => n.name).ToArray();
            Physics.SyncTransforms();

            foreach (Note note in notes)
            {
                Transform t = note.transform;
                Vector3 p = t.position;
                var own = note.GetComponentsInChildren<Collider>(true);
                var ownState = own.Select(c => c.enabled).ToArray();
                foreach (var c in own) c.enabled = false;
                Physics.SyncTransforms();

                float floorY = FloorUnder(p);
                bool found = FindTable(p, floorY, out Vector3 top, out Collider table);
                if (!found)
                {
                    if (tables == null) tables = new GameObject(TablesRoot).transform;
                    top = BuildTable(tables, note.name, p, floorY);
                    Physics.SyncTransforms();
                }

                for (int i = 0; i < own.Length; i++) own[i].enabled = ownState[i];

                // Плашмя на поверхность, чуть повернуть, +1 см над столом.
                Undo.RecordObject(t, "note to table");
                float yaw = t.eulerAngles.y + 12f;
                t.rotation = Quaternion.Euler(0f, yaw, 0f) * FlatRotation(t);
                Bounds b = WorldBounds(note.gameObject);
                float lift = b.size.y > 0f ? b.center.y - b.min.y : 0.005f;
                t.position = new Vector3(top.x, top.y + 0.01f + lift - (b.center.y - t.position.y), top.z);
                EnsureCollider(note.gameObject);
                Placed.Add((note.name, top, Vector3.up));
                Debug.Log($"[ChoirNotes] {note.name} ({NoteId(note)}): {p} → {t.position} на {(found ? table.name : "новый стол")} (пол {floorY:0.00})");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ChoirNotes] готово: {Placed.Count} записок");
        }

        private static bool IsStencil(Note n)
        {
            string id = NoteId(n);
            return n.name.Contains("Stencil") || id == "z3_note_03";
        }

        private static string NoteId(Note n) => new SerializedObject(n).FindProperty("noteId").stringValue;

        private static float FloorUnder(Vector3 p)
        {
            // Пол — самый нижний горизонтальный хит под запиской в пределах 3 м.
            var hits = Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore);
            float y = p.y;
            float best = float.MaxValue;
            foreach (var h in hits)
                if (h.normal.y > 0.7f && h.point.y < best) best = h.point.y;
            return best < float.MaxValue ? Mathf.Min(best, y) : y;
        }

        private static bool FindTable(Vector3 p, float floorY, out Vector3 top, out Collider table)
        {
            top = default; table = null;
            float bestD = float.MaxValue;
            for (float dx = -Radius; dx <= Radius; dx += Step)
            for (float dz = -Radius; dz <= Radius; dz += Step)
            {
                if (dx * dx + dz * dz > Radius * Radius) continue;
                var origin = new Vector3(p.x + dx, floorY + 1.6f, p.z + dz);
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit h, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float hgt = h.point.y - floorY;
                if (hgt < 0.6f || hgt > 1.2f || h.normal.y < 0.95f) continue;
                if (h.collider.GetComponentInParent<Note>() != null) continue;
                if (!Room(h.point, h.collider)) continue;
                // Достаёт ли до этого места игрок: должен быть свободный пол рядом (стоять ~0.8 м от края).
                if (!Reachable(h.point, floorY)) continue;
                float d = new Vector2(dx, dz).sqrMagnitude;
                if (d < bestD) { bestD = d; top = h.point; table = h.collider; }
            }
            return table != null;
        }

        /// <summary>Под листок 0.36×0.36 м: тот же уровень во все стороны и пусто над поверхностью.</summary>
        private static bool Room(Vector3 c, Collider col)
        {
            foreach (var o in new[] { new Vector3(0.18f, 0, 0.18f), new Vector3(-0.18f, 0, 0.18f), new Vector3(0.18f, 0, -0.18f), new Vector3(-0.18f, 0, -0.18f) })
            {
                if (!Physics.Raycast(c + o + Vector3.up * 0.3f, Vector3.down, out RaycastHit h, 0.4f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (Mathf.Abs(h.point.y - c.y) > 0.02f || h.normal.y < 0.95f) return false;
            }
            return !Physics.CheckBox(c + Vector3.up * 0.2f, new Vector3(0.18f, 0.17f, 0.18f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool Reachable(Vector3 top, float floorY)
        {
            for (int a = 0; a < 360; a += 30)
            {
                Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Vector3 stand = top + dir * 0.9f;
                stand.y = floorY;
                // Свободно под рост и с глаз видно точку на столе.
                if (Physics.CheckCapsule(stand + Vector3.up * 0.4f, stand + Vector3.up * 1.6f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(stand + Vector3.up * 0.3f, Vector3.down, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 eye = stand + Vector3.up * 1.6f;
                if (Physics.Linecast(eye, top + Vector3.up * 0.03f + (eye - top).normalized * 0.05f, ~0, QueryTriggerInteraction.Ignore)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Стол 1.0×0.6 м, верх на 0.82 м, у ближайшей стены (не дальше 3 м), иначе на месте записки.</summary>
        private static Vector3 BuildTable(Transform root, string noteName, Vector3 p, float floorY)
        {
            Vector3 eye = new Vector3(p.x, floorY + 1.0f, p.z);
            Vector3 pos = new Vector3(p.x, floorY, p.z);
            Vector3 face = Vector3.forward;
            float best = 3f;
            for (int a = 0; a < 360; a += 15)
            {
                Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                if (Physics.Raycast(eye, dir, out RaycastHit h, best, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f)
                {
                    best = h.distance;
                    pos = new Vector3(h.point.x, floorY, h.point.z) - dir * 0.4f;
                    face = -dir;
                }
            }
            var mat = ZoneKit.M("M_Z2_Wood_Furniture");
            var g = ZoneKit.Group(root, "Table_" + noteName);
            var yaw = Quaternion.LookRotation(face).eulerAngles;
            Quaternion q = Quaternion.Euler(yaw);
            ZoneKit.Box(g, "Top", pos + Vector3.up * 0.79f, new Vector3(1.0f, 0.06f, 0.6f), mat, yaw, true);
            foreach (var o in new[] { new Vector3(0.44f, 0, 0.24f), new Vector3(-0.44f, 0, 0.24f), new Vector3(0.44f, 0, -0.24f), new Vector3(-0.44f, 0, -0.24f) })
                ZoneKit.Box(g, "Leg", pos + q * o + Vector3.up * 0.38f, new Vector3(0.06f, 0.76f, 0.06f), mat, yaw, true);
            return pos + Vector3.up * 0.82f;
        }

        /// <summary>Поворот, при котором самая тонкая ось записки смотрит вверх (записка могла стоять/лежать).</summary>
        private static Quaternion FlatRotation(Transform t)
        {
            var mf = t.GetComponentInChildren<MeshFilter>();
            Vector3 s = mf != null ? Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale) : t.lossyScale;
            if (s.y <= s.x && s.y <= s.z) return Quaternion.identity;
            if (s.z <= s.x) return Quaternion.Euler(90f, 0f, 0f);
            return Quaternion.Euler(0f, 0f, 90f);
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static void EnsureCollider(GameObject go)
        {
            // Коллайдер взаимодействия сохраняем; если он был совсем плоский — даём лучу толщину.
            foreach (var bc in go.GetComponentsInChildren<BoxCollider>(true))
            {
                Vector3 s = bc.size;
                Vector3 ls = bc.transform.lossyScale;
                if (Mathf.Abs(s.y * ls.y) < 0.02f) s.y = 0.02f / Mathf.Max(0.0001f, Mathf.Abs(ls.y));
                bc.size = s;
            }
        }
    }
}
