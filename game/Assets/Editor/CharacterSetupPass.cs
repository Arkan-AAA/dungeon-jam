using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jam.EditorTools
{
    /// <summary>
    /// Подключает 3D-модели рук игрока и Слушателя, добавляет недостающие двери.
    /// Идемпотентный: ищет ART_* и не дублирует.
    /// </summary>
    public static class CharacterSetupPass
    {
        private const string PlayerFbx = "Assets/_Project/Art/DeepBelowCharacters/Player/Player.fbx";
        private const string ListenerFbx = "Assets/_Project/Art/DeepBelowCharacters/Listener/Listener.fbx";

        [MenuItem("Jam/Character Setup Pass")]
        public static void Run()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerFbx);
            var listenerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ListenerFbx);
            if (playerPrefab == null) { Debug.LogError("Player.fbx не найден"); return; }
            if (listenerPrefab == null) { Debug.LogError("Listener.fbx не найден"); return; }

            foreach (var scenePath in new[]
            {
                "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
                "Assets/_Project/Scenes/SC_Zone2_Office.unity",
                "Assets/_Project/Scenes/SC_Zone3_Choir.unity"
            })
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                SetupPlayerHand(scene, playerPrefab);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            // Слушатель — только в галерее Конторы (объект Listener).
            var office = EditorSceneManager.OpenScene("Assets/_Project/Scenes/SC_Zone2_Office.unity", OpenSceneMode.Single);
            SetupListener(office, listenerPrefab);
            EditorSceneManager.MarkSceneDirty(office);
            EditorSceneManager.SaveScene(office);

            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterSetupPass] готово");
        }

        private static void SetupPlayerHand(Scene scene, GameObject prefab)
        {
            if (GameObject.Find("ART_PlayerHand") != null) return;
            var cameraRoot = GameObject.Find("CameraRoot");
            if (cameraRoot == null) { Debug.LogWarning("CameraRoot не найден в " + scene.name); return; }

            var hand = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            hand.name = "ART_PlayerHand";
            hand.transform.SetParent(cameraRoot.transform, false);
            // Правая рука в нижней части экрана, фонарь направлен вперёд.
            hand.transform.localPosition = new Vector3(0.30f, -0.40f, 0.60f);
            hand.transform.localRotation = Quaternion.Euler(348f, 1f, 250f);
            hand.transform.localScale = Vector3.one;

            // Скрываем служебные объекты из FBX (камера/свет превью).
            foreach (var t in hand.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Camera" || t.name == "Light" || t.name == "Cube") t.gameObject.SetActive(false);
            }
        }

        private static void SetupListener(Scene scene, GameObject prefab)
        {
            var listener = GameObject.Find("Listener");
            if (listener == null) { Debug.LogWarning("Listener не найден"); return; }
            if (listener.transform.Find("ART_ListenerModel") != null) return;

            // Убираем заглушку-куб.
            var visual = listener.transform.Find("Listener_Visual");
            if (visual != null) Object.DestroyImmediate(visual.gameObject);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "ART_ListenerModel";
            model.transform.SetParent(listener.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one;

            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Camera" || t.name == "Light" || t.name == "Cube") t.gameObject.SetActive(false);
            }
        }
    }
}
