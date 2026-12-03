using DeepBelow.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// TASK-063: префаб паузы PF_PauseMenu, настройки в панели главного меню, пауза в сценах с игроком.
    /// Повторный запуск безопасен. Запуск: меню DeepBelow → Pause Setup или
    /// -executeMethod Jam.EditorTools.PauseSetup.Run
    /// </summary>
    public static class PauseSetup
    {
        private const string Scenes = "Assets/_Project/Scenes";
        public const string PrefabPath = "Assets/_Project/UI/PF_PauseMenu.prefab";
        private static readonly string[] PlayerScenes = { "SC_Zone1_Mine", "SC_Zone2_Office" };

        private static readonly Color Ink = new Color(0.92f, 0.88f, 0.82f);
        private static readonly Color Muted = new Color(0.62f, 0.60f, 0.56f);
        private static readonly Color Amber = new Color(0.85f, 0.62f, 0.34f);

        [MenuItem("DeepBelow/Pause Setup")]
        public static void Run()
        {
            var prefab = BuildPrefab();
            AddMenuSettings();
            LocalizeMenu();
            foreach (var name in PlayerScenes) PlaceInScene(name, prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[PauseSetup] готово");
        }

        // ---------- префаб ----------

        private static GameObject BuildPrefab()
        {
            var go = new GameObject("PF_PauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = Stretch(new GameObject("Root", typeof(RectTransform)), go.transform);
            var dim = DemoSetup.FullImage(root.transform, "Dim", null, new Color(0f, 0f, 0f, 0.78f));
            dim.raycastTarget = true;

            var main = Stretch(new GameObject("Main", typeof(RectTransform)), root.transform);
            Label(main.transform, "Title", "ui_pause_title", 46, new Vector2(0, 150), new Vector2(900, 70), Ink);
            Line(main.transform, new Vector2(0, 105));
            var cont = Button(main.transform, "ui_pause_continue", new Vector2(0, 30));
            var sett = Button(main.transform, "ui_pause_settings", new Vector2(0, -42));
            var menu = Button(main.transform, "ui_pause_to_menu", new Vector2(0, -114));

            var settings = new GameObject("Settings", typeof(RectTransform), typeof(Image), typeof(SettingsPanelUI));
            settings.transform.SetParent(root.transform, false);
            settings.GetComponent<RectTransform>().sizeDelta = new Vector2(820, 520);
            settings.GetComponent<Image>().color = new Color(0.015f, 0.015f, 0.02f, 0.96f);
            Label(settings.transform, "SettingsTitle", "ui_settings_title", 34, new Vector2(0, 205), new Vector2(600, 60), Ink);
            Label(settings.transform, "VolumeLabel", "ui_settings_volume", 20, new Vector2(0, 125), new Vector2(600, 32), Muted);
            var volume = Slider(settings.transform, "VolumeSlider", new Vector2(0, 85), 0f, 1f, 1f);
            var (sens, toggle) = AddSensitivityAndFullscreen(settings.transform);
            var back = Button(settings.transform, "ui_settings_back", new Vector2(0, -170));
            SetRefs(settings.GetComponent<SettingsPanelUI>(), ("sensitivitySlider", sens), ("fullscreenToggle", toggle), ("volumeSlider", volume));
            settings.SetActive(false);

            var pause = go.AddComponent<PauseMenu>();
            SetRefs(pause, ("continueButton", cont), ("settingsButton", sett), ("menuButton", menu), ("backButton", back));
            var so = new SerializedObject(pause);
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("mainPanel").objectReferenceValue = main;
            so.FindProperty("settingsPanel").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);

            var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            return saved;
        }

        // ---------- главное меню ----------

        private static void AddMenuSettings()
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/SC_Menu.unity", OpenSceneMode.Single);
            var panel = FindByName("SettingsPanel");
            if (panel == null) { Debug.LogError("[PauseSetup] в SC_Menu нет SettingsPanel"); return; }
            if (panel.GetComponent<SettingsPanelUI>() != null) return;   // уже сделано

            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(820, 520);
            Move(panel.transform, "SettingsTitle", new Vector2(0, 205), "ui_settings_title");
            Move(panel.transform, "VolumeLabel", new Vector2(0, 125), "ui_settings_volume");
            Move(panel.transform, "VolumeSlider", new Vector2(0, 85), null);
            Move(panel.transform, "BACK", new Vector2(0, -170), null);
            var backLabel = panel.transform.Find("BACK/Label");
            if (backLabel != null) Localize(backLabel.GetComponent<Text>(), "ui_settings_back");

            var (sens, toggle) = AddSensitivityAndFullscreen(panel.transform);
            var ui = panel.AddComponent<SettingsPanelUI>();
            SetRefs(ui, ("sensitivitySlider", sens), ("fullscreenToggle", toggle));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Кнопки и подсказка управления главного меню — из ui.json. Название игры и подпись джема не трогаем.</summary>
        public static void LocalizeMenu()
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/SC_Menu.unity", OpenSceneMode.Single);
            (string path, string key)[] map =
            {
                ("START GAME/Label", "ui_menu_new_game"),
                ("SETTINGS/Label", "ui_menu_settings"),
                ("QUIT/Label", "ui_menu_quit"),
                ("Footer", "ui_menu_controls"),
            };
            var canvas = FindByName("Canvas");
            if (canvas == null) { Debug.LogError("[PauseSetup] в SC_Menu нет Canvas"); return; }
            foreach (var (path, key) in map)
            {
                var t = canvas.transform.Find(path);
                if (t == null) { Debug.LogError($"[PauseSetup] в SC_Menu нет {path}"); continue; }
                Localize(t.GetComponent<Text>(), key);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ---------- сцены с игроком ----------

        private static void PlaceInScene(string sceneName, GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/{sceneName}.unity", OpenSceneMode.Single);
            if (Object.FindAnyObjectByType<DeepBelow.Gameplay.PlayerLook>() == null) return;
            if (Object.FindAnyObjectByType<PauseMenu>() != null) return;
            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ---------- элементы ----------

        private static (Slider, Toggle) AddSensitivityAndFullscreen(Transform parent)
        {
            Label(parent, "SensitivityLabel", "ui_settings_sensitivity", 20, new Vector2(0, 35), new Vector2(600, 32), Muted);
            var sens = Slider(parent, "SensitivitySlider", new Vector2(0, -5), 0.2f, 3f, 1f);

            var toggleGo = DefaultControls.CreateToggle(new DefaultControls.Resources());
            toggleGo.name = "FullscreenToggle";
            toggleGo.transform.SetParent(parent, false);
            var trt = toggleGo.GetComponent<RectTransform>();
            trt.sizeDelta = new Vector2(300, 32);
            trt.anchoredPosition = new Vector2(0, -70);
            var bg = toggleGo.transform.Find("Background") as RectTransform;
            if (bg != null) { bg.sizeDelta = new Vector2(26, 26); bg.anchoredPosition = new Vector2(13, -16); }
            var check = toggleGo.transform.Find("Background/Checkmark")?.GetComponent<Image>();
            if (check != null) check.color = Amber;
            var label = toggleGo.transform.Find("Label")?.GetComponent<Text>();
            if (label != null)
            {
                label.font = DemoSetup.Font();
                label.fontSize = 20;
                label.color = Muted;
                label.alignment = TextAnchor.MiddleLeft;
                var lrt = label.rectTransform;
                lrt.offsetMin = new Vector2(40, 0);
                Localize(label, "ui_settings_fullscreen");
            }
            return (sens, toggleGo.GetComponent<Toggle>());
        }

        private static Slider Slider(Transform parent, string name, Vector2 pos, float min, float max, float value)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = name;
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(460, 22);
            rt.anchoredPosition = pos;
            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            foreach (var img in go.GetComponentsInChildren<Image>())
                if (img.name == "Fill") img.color = Amber;
            return slider;
        }

        private static Button Button(Transform parent, string key, Vector2 pos)
        {
            var b = DemoSetup.MenuButton(parent, key, pos, null);
            Localize(b.GetComponentInChildren<Text>(), key);
            return b;
        }

        private static Text Label(Transform parent, string name, string key, int size, Vector2 pos, Vector2 sizeDelta, Color color)
        {
            var t = DemoSetup.MakeText(parent, name, string.Empty, size, pos, sizeDelta, color);
            Localize(t, key);
            return t;
        }

        private static void Line(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Rule", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260, 2);
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.82f, 0.60f, 0.33f, 0.75f);
            img.raycastTarget = false;
        }

        private static void Localize(Text text, string key)
        {
            if (text == null) return;
            text.text = UiStrings.Get(key);
            var ui = text.GetComponent<UiText>() ?? text.gameObject.AddComponent<UiText>();
            var so = new SerializedObject(ui);
            so.FindProperty("key").stringValue = key;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Move(Transform parent, string child, Vector2 pos, string key)
        {
            var t = parent.Find(child);
            if (t == null) return;
            ((RectTransform)t).anchoredPosition = pos;
            if (key != null) Localize(t.GetComponent<Text>(), key);
        }

        private static GameObject Stretch(GameObject go, Transform parent)
        {
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject FindByName(string name)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<RectTransform>())
                if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
            return null;
        }

        private static void SetRefs(Object target, params (string field, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in refs)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError($"[PauseSetup] нет поля {field} у {target.GetType().Name}"); continue; }
                p.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
