using System.Collections.Generic;
using System.Linq;
using DeepBelow.Core;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Связывает три зоны в один маршрут: Штольня → Контора → Хор → конец демо.
    /// Запуск: Jam.EditorTools.LinkZones.Run
    /// </summary>
    public static class LinkZones
    {
        private const string Mine = "Assets/_Project/Scenes/SC_Zone1_Mine.unity";
        private const string Office = "Assets/_Project/Scenes/SC_Zone2_Office.unity";
        private const string Choir = "Assets/_Project/Scenes/SC_Zone3_Choir.unity";

        public static void Run()
        {
            SetBuildScenes();

            // --- Штольня: за дверью переход в Контору ---
            var mine = EditorSceneManager.OpenScene(Mine, OpenSceneMode.Single);
            foreach (var old in mine.GetRootGameObjects().Where(r => r.name == "DemoEndTrigger" || r.name == "Portal_ToOffice"))
                Object.DestroyImmediate(old);
            var toOffice = Portal("Portal_ToOffice", new Vector3(11.3f, 1.1f, 30f), new Vector3(1.7f, 2.2f, 1.9f), "SC_Zone2_Office", "");
            EditorSceneManager.MarkSceneDirty(mine);
            EditorSceneManager.SaveScene(mine);

            // --- Контора: за гермозатвором переход в Хор ---
            var office = EditorSceneManager.OpenScene(Office, OpenSceneMode.Single);
            foreach (var old in office.GetRootGameObjects().Where(r => r.name == "Portal_ToChoir"))
                Object.DestroyImmediate(old);
            Portal("Portal_ToChoir", new Vector3(0f, 1.1f, 55.9f), new Vector3(1.7f, 2.2f, 1.0f), "SC_Zone3_Choir", "power_on");

            // Игрок входит в Контору у входной двери и смотрит вглубь.
            var officePlayer = GameObject.Find("Player");
            if (officePlayer != null)
            {
                var controller = officePlayer.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                officePlayer.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 2.2f), Quaternion.Euler(0f, 0f, 0f));
                if (controller != null) controller.enabled = true;
            }
            EditorSceneManager.MarkSceneDirty(office);
            EditorSceneManager.SaveScene(office);

            // --- Хор: у ядра конец демо ---
            var choir = EditorSceneManager.OpenScene(Choir, OpenSceneMode.Single);
            foreach (var old in choir.GetRootGameObjects().Where(r => r.name == "ChoirEndTrigger"))
                Object.DestroyImmediate(old);
            var end = new GameObject("ChoirEndTrigger", typeof(BoxCollider), typeof(DemoEndTrigger));
            end.transform.position = new Vector3(0f, 1.2f, 14.6f);
            var box = end.GetComponent<BoxCollider>();
            box.size = new Vector3(4f, 2.4f, 2f);
            box.isTrigger = true;
            EditorSceneManager.MarkSceneDirty(choir);
            EditorSceneManager.SaveScene(choir);

            Debug.Log("[LinkZones] три зоны связаны");
        }

        private static GameObject Portal(string name, Vector3 position, Vector3 size, string scene, string flag)
        {
            var go = new GameObject(name, typeof(BoxCollider), typeof(ScenePortal));
            go.transform.position = position;
            var collider = go.GetComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            var portal = go.GetComponent<ScenePortal>();
            var so = new SerializedObject(portal);
            so.FindProperty("sceneName").stringValue = scene;
            so.FindProperty("requireFlag").stringValue = flag;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        private static void SetBuildScenes()
        {
            var wanted = new[]
            {
                "Assets/_Project/Scenes/SC_Boot.unity",
                "Assets/_Project/Scenes/SC_Menu.unity",
                "Assets/_Project/Scenes/SC_Intro.unity",
                "Assets/_Project/Scenes/SC_Zone1_Mine.unity",
                "Assets/_Project/Scenes/SC_Zone2_Office.unity",
                "Assets/_Project/Scenes/SC_Zone3_Choir.unity",
            };
            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in wanted)
                list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
