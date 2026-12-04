using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    public static class MineStorySetupPass
    {
        [MenuItem("Jam/Mine Story Setup Pass")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone1_Mine.unity", OpenSceneMode.Single);

            // WakeUpSequence на Player.
            var player = GameObject.Find("Player");
            if (player != null && player.GetComponent<DeepBelow.Gameplay.WakeUpSequence>() == null)
            {
                var wu = player.AddComponent<DeepBelow.Gameplay.WakeUpSequence>();
                var wuSo = new SerializedObject(wu);
                wuSo.FindProperty("zone").stringValue = "z1";
                var locked = wuSo.FindProperty("lockedWhileWaking");
                locked.arraySize = 3;
                locked.GetArrayElementAtIndex(0).objectReferenceValue = player.GetComponent<DeepBelow.Gameplay.PlayerMotor>();
                locked.GetArrayElementAtIndex(1).objectReferenceValue = player.GetComponent<DeepBelow.Gameplay.PlayerLook>();
                locked.GetArrayElementAtIndex(2).objectReferenceValue = player.GetComponent<DeepBelow.Gameplay.PlayerInteractor>();
                var cr = GameObject.Find("CameraRoot");
                if (cr != null) wuSo.FindProperty("cameraRoot").objectReferenceValue = cr.transform;
                wuSo.FindProperty("darknessTime").floatValue = 2.5f;
                wuSo.FindProperty("riseTime").floatValue = 3f;
                wuSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // FlashlightPickup: объект на земле рядом с игроком.
            if (GameObject.Find("FlashlightPickup") == null)
            {
                var flashlightComp = Object.FindFirstObjectByType<DeepBelow.Gameplay.Flashlight>();
                var pickup = new GameObject("FlashlightPickup", typeof(BoxCollider), typeof(DeepBelow.Gameplay.FlashlightPickup));
                pickup.transform.position = new Vector3(0.5f, 0.1f, -5.5f);
                var bc = pickup.GetComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(1.2f, 1f, 1.2f);
                var fp = pickup.GetComponent<DeepBelow.Gameplay.FlashlightPickup>();
                var fpSo = new SerializedObject(fp);
                fpSo.FindProperty("playerFlashlight").objectReferenceValue = flashlightComp;
                fpSo.FindProperty("flagOnPickup").stringValue = "picked_flashlight";
                fpSo.FindProperty("turnOnWhenPicked").boolValue = true;
                // Визуал — простой куб (фонарь).
                var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "Visual";
                visual.transform.SetParent(pickup.transform, false);
                visual.transform.localScale = new Vector3(0.25f, 0.15f, 0.5f);
                visual.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                var col = visual.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Metal_Rust.mat");
                var rend = visual.GetComponent<Renderer>(); if (rend != null && mat != null) rend.sharedMaterial = mat;
                fpSo.FindProperty("visual").objectReferenceValue = visual;
                fpSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Чекпоинт у двери в Контору.
            if (GameObject.Find("Checkpoint_OfficeDoor") == null)
            {
                var cp = new GameObject("Checkpoint_OfficeDoor");
                cp.transform.position = new Vector3(10.6f, 0.1f, 28f);
                // SaveSystem.Save вызывается через коллайдер? Добавим простой триггер-компонент не нужен; чекпоинт — это позиция.
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MineStorySetupPass] готово");
        }
    }
}
