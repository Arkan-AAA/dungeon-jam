using System.Reflection;
using DeepBelow.Gameplay;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

namespace Jam.EditorTools
{
    /// <summary>
    /// B-05 и B-06 в Штольне: пробуждение (WakeUpSequence), фонарь у камня (FlashlightPickup),
    /// тряска камеры при обвале (CameraShake на onCollapse). Повторный запуск безопасен.
    /// Вызывается из DemoSetup.FixZone1; отдельно — меню DeepBelow → Mine Story Setup или
    /// -executeMethod Jam.EditorTools.MineStorySetup.Run
    /// </summary>
    public static class MineStorySetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string WakeName = "WakeUp_Z1";
        private const string PickupName = "FlashlightPickup_Z1";
        private const string StoneName = "WakeStone_Z1";
        // Плоский камень справа от старта (игрок — (0, 0.1, -6.5), взгляд в +Z), фонарь лежит на нём.
        // Высота по грудь: к фонарю на полу пришлось бы смотреть почти вниз, а луч взаимодействия упирается в капсулу игрока.
        private static readonly Vector3 StoneSpot = new Vector3(1.45f, 0f, -5.3f);
        private static readonly Vector3 StoneSize = new Vector3(1.0f, 0.9f, 0.9f);

        [MenuItem("DeepBelow/Mine Story Setup")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Apply();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MineStorySetup] готово");
        }

        /// <summary>Работает в уже открытой сцене Штольни.</summary>
        public static void Apply()
        {
            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[MineStorySetup] нет Player"); return; }
            var camRoot = player.transform.Find("CameraRoot");
            var cam = camRoot != null ? camRoot.Find("Camera") : null;
            var flashlight = player.GetComponentInChildren<Flashlight>(true);   // компонент висит на CameraRoot/Flashlight

            // Фонарь не горит со старта: его включает подбор.
            Set(flashlight, "startOn", false);

            // --- пробуждение ---
            var old = GameObject.Find(WakeName);
            if (old != null) Object.DestroyImmediate(old);
            var wake = new GameObject(WakeName).AddComponent<WakeUpSequence>();
            var so = new SerializedObject(wake);
            so.FindProperty("zone").stringValue = "z1";
            so.FindProperty("cameraRoot").objectReferenceValue = camRoot;
            var locked = so.FindProperty("lockedWhileWaking");
            Behaviour[] toLock = { player.GetComponent<PlayerMotor>(), player.GetComponent<PlayerLook>(), player.GetComponent<PlayerInteractor>() };
            locked.arraySize = toLock.Length;
            for (int i = 0; i < toLock.Length; i++) locked.GetArrayElementAtIndex(i).objectReferenceValue = toLock[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- камень и фонарь на нём ---
            old = GameObject.Find(StoneName);
            if (old != null) Object.DestroyImmediate(old);
            float floor = FloorY(StoneSpot);
            var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = StoneName;
            stone.transform.position = new Vector3(StoneSpot.x, floor + StoneSize.y * 0.5f - 0.05f, StoneSpot.z);
            stone.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            stone.transform.localScale = StoneSize;
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Rock_Cave.mat");
            if (rockMat != null) stone.GetComponent<MeshRenderer>().sharedMaterial = rockMat;
            stone.isStatic = true;

            old = GameObject.Find(PickupName);
            if (old != null) Object.DestroyImmediate(old);
            var pickup = new GameObject(PickupName, typeof(BoxCollider), typeof(FlashlightPickup));
            pickup.transform.position = new Vector3(StoneSpot.x - 0.15f, floor + StoneSize.y - 0.05f + 0.04f, StoneSpot.z - 0.1f);
            var box = pickup.GetComponent<BoxCollider>();
            box.isTrigger = true;                       // ходьбе не мешает, луч взаимодействия его видит
            box.size = new Vector3(0.6f, 0.4f, 0.6f);
            box.center = new Vector3(0f, 0.1f, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(pickup.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual.transform, false);
            body.transform.localRotation = Quaternion.Euler(0f, 35f, 90f);
            body.transform.localScale = new Vector3(0.07f, 0.11f, 0.07f);
            var head = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(visual.transform, false);
            head.transform.localRotation = body.transform.localRotation;
            head.transform.localPosition = body.transform.localRotation * new Vector3(0f, 0.12f, 0f);
            head.transform.localScale = new Vector3(0.1f, 0.03f, 0.1f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.35f, 0.33f, 0.30f));
            mat.SetFloat("_Metallic", 0.6f);
            mat.SetFloat("_Smoothness", 0.5f);
            const string matPath = "Assets/_Project/Materials/M_FlashlightPickup.mat";
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            head.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Слабый отблеск, чтобы фонарь было видно в темноте до подбора; гаснет вместе с Visual.
            var glint = new GameObject("Glint", typeof(Light));
            glint.transform.SetParent(visual.transform, false);
            glint.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var gl = glint.GetComponent<Light>();
            gl.type = LightType.Point;
            gl.range = 1.6f;
            gl.intensity = 0.8f;
            gl.color = new Color(1f, 0.78f, 0.52f);
            gl.shadows = LightShadows.None;

            so = new SerializedObject(pickup.GetComponent<FlashlightPickup>());
            so.FindProperty("playerFlashlight").objectReferenceValue = flashlight;
            so.FindProperty("visual").objectReferenceValue = visual;
            so.FindProperty("promptId").stringValue = "ui_prompt_take";
            so.FindProperty("flagOnPickup").stringValue = "picked_flashlight";
            so.FindProperty("turnOnWhenPicked").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- тряска при обвале ---
            if (cam != null)
            {
                var shake = cam.GetComponent<CameraShake>() ?? cam.gameObject.AddComponent<CameraShake>();
                foreach (var trigger in Object.FindObjectsByType<CollapseTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var field = typeof(CollapseTrigger).GetField("onCollapse", BindingFlags.NonPublic | BindingFlags.Instance);
                    var evt = field.GetValue(trigger) as UnityEvent;
                    if (evt == null) { evt = new UnityEvent(); field.SetValue(trigger, evt); }
                    for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
                        if (evt.GetPersistentTarget(i) is CameraShake) UnityEventTools.RemovePersistentListener(evt, i);
                    UnityEventTools.AddVoidPersistentListener(evt, shake.Shake);
                    EditorUtility.SetDirty(trigger);
                }
            }
            else Debug.LogError("[MineStorySetup] нет CameraRoot/Camera");
        }

        private static float FloorY(Vector3 spot)
        {
            var hits = Physics.RaycastAll(new Vector3(spot.x, 3f, spot.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
                if (h.collider.GetComponentInParent<CharacterController>() == null && h.point.y < 1.2f && h.point.y > best) best = h.point.y;
            return float.IsNegativeInfinity(best) ? 0f : best;
        }

        private static void Set(Object target, string field, bool value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) return;
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
