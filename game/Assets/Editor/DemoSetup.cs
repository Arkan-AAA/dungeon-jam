using System.Linq;
using DeepBelow.Core;
using DeepBelow.Gameplay;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jam.EditorTools
{
    /// <summary>
    /// Собирает SC_Menu и чинит ссылки в SC_Zone1_Mine. Только для джема.
    /// Запуск: -executeMethod Jam.EditorTools.DemoSetup.RunAll
    /// </summary>
    public static class DemoSetup
    {
        private const string Scenes = "Assets/_Project/Scenes";

        public static void RunAll()
        {
            ConfigurePlayer();
            RenderSettings.ambientLight = new Color(0.05f, 0.045f, 0.05f);
            ImportIntroFrames();
            BuildMenu();
            BuildIntro();
            FixZone1();
            AssetDatabase.SaveAssets();
            Debug.Log("[DemoSetup] готово");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        private static Font Font()
        {
            // Свой шрифт с кириллицей: встроенный LegacyRuntime в билде показывает пустые буквы.
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/NotoSans-Light.ttf");
            if (font == null) font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/DejaVuSans.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Text MakeText(Transform parent, string name, string value, int size,
            Vector2 pos, Vector2 sizeDelta, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = pos;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Font();
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            return text;
        }

        private static Button MakeButton(Transform parent, string label, Vector2 pos)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420, 64);
            rt.anchoredPosition = pos;

            var image = go.GetComponent<Image>();
            image.color = new Color(0.10f, 0.09f, 0.12f, 0.95f);

            var text = MakeText(go.transform, "Label", label, 28, Vector2.zero,
                new Vector2(420, 64), new Color(0.92f, 0.90f, 0.86f));
            text.raycastTarget = false;

            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.22f, 0.16f, 0.10f);
            colors.pressedColor = new Color(0.30f, 0.22f, 0.12f);
            colors.disabledColor = new Color(0.16f, 0.16f, 0.18f, 0.6f);
            button.colors = colors;
            return button;
        }

        private static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image FullImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Button MenuButton(Transform parent, string label, Vector2 pos,
            UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(440, 70);
            rt.anchoredPosition = pos;

            var image = go.GetComponent<Image>();
            image.color = new Color(0.03f, 0.03f, 0.04f, 1f);

            var text = MakeText(go.transform, "Label", label, 29, Vector2.zero,
                new Vector2(440, 70), new Color(0.97f, 0.95f, 0.91f));
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(go.transform, false);
            var art = accent.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0.5f);
            art.anchorMax = new Vector2(0f, 0.5f);
            art.pivot = new Vector2(0f, 0.5f);
            art.anchoredPosition = new Vector2(14f, 0f);
            art.sizeDelta = new Vector2(3f, 22f);
            accent.GetComponent<Image>().color = new Color(0.85f, 0.62f, 0.34f, 0.9f);
            accent.GetComponent<Image>().raycastTarget = false;

            foreach (var edge in new[] { 1f, -1f })
            {
                var line = new GameObject(edge > 0f ? "EdgeTop" : "EdgeBottom", typeof(RectTransform), typeof(Image));
                line.transform.SetParent(go.transform, false);
                var ert = line.GetComponent<RectTransform>();
                ert.anchorMin = new Vector2(0f, edge > 0f ? 1f : 0f);
                ert.anchorMax = new Vector2(1f, edge > 0f ? 1f : 0f);
                ert.pivot = new Vector2(0.5f, edge > 0f ? 1f : 0f);
                ert.anchoredPosition = Vector2.zero;
                ert.sizeDelta = new Vector2(0f, 1f);
                var edgeImage = line.GetComponent<Image>();
                edgeImage.color = new Color(0.85f, 0.68f, 0.45f, 0.55f);
                edgeImage.raycastTarget = false;
            }

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.42f);
            colors.highlightedColor = new Color(1f, 0.86f, 0.62f, 0.66f);
            colors.pressedColor = new Color(1f, 0.90f, 0.72f, 0.80f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.02f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        public static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.tag = "MainCamera";

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var eventSystem = Object.FindFirstObjectByType<EventSystem>();

            FullImage(canvasGo.transform, "Background",
                LoadSprite("Assets/_Project/Art/UI/menu_bg.png"), new Color(0.66f, 0.66f, 0.70f));
            FullImage(canvasGo.transform, "Dim", null, new Color(0f, 0f, 0f, 0.18f));
            FullImage(canvasGo.transform, "Vignette",
                LoadSprite("Assets/_Project/Art/UI/menu_vignette.png"), Color.white);

            var title = MakeText(canvasGo.transform, "Title", "D E E P   B E L O W", 86,
                new Vector2(0, 300), new Vector2(1700, 130), new Color(0.93f, 0.89f, 0.82f));
            var serif = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/UI/Fonts/NotoSerif-Light.ttf");
            if (serif != null) title.font = serif;
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);

            var line = new GameObject("Rule", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(canvasGo.transform, false);
            var lrt = line.GetComponent<RectTransform>();
            lrt.sizeDelta = new Vector2(360, 2);
            lrt.anchoredPosition = new Vector2(0, 232);
            line.GetComponent<Image>().color = new Color(0.82f, 0.60f, 0.33f, 0.75f);

            MakeText(canvasGo.transform, "Subtitle", "DUNGEON GAME JAM SU 2026", 19,
                new Vector2(0, 196), new Vector2(900, 32), new Color(0.58f, 0.55f, 0.50f));

            var menu = canvasGo.AddComponent<MenuController>();

            var start = MenuButton(canvasGo.transform, "НАЧАТЬ ИГРУ", new Vector2(0, 72), menu.NewGame);
            MenuButton(canvasGo.transform, "НАСТРОЙКИ", new Vector2(0, -16), menu.OpenSettings);
            MenuButton(canvasGo.transform, "ВЫХОД", new Vector2(0, -104), menu.Quit);

            // --- панель настроек ---
            var panel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(820, 470);
            prt.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.015f, 0.015f, 0.02f, 1f);

            MakeText(panel.transform, "SettingsTitle", "НАСТРОЙКИ", 34, new Vector2(0, 175),
                new Vector2(600, 60), new Color(0.92f, 0.88f, 0.82f));
            MakeText(panel.transform, "VolumeLabel", "ГРОМКОСТЬ", 20, new Vector2(0, 95),
                new Vector2(600, 32), new Color(0.62f, 0.60f, 0.56f));

            var sliderGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderGo.name = "VolumeSlider";
            sliderGo.transform.SetParent(panel.transform, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(460, 22);
            srt.anchoredPosition = new Vector2(0, 40);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            foreach (var img in sliderGo.GetComponentsInChildren<Image>())
                if (img.name == "Fill") img.color = new Color(0.85f, 0.62f, 0.34f);

            MenuButton(panel.transform, "НАЗАД", new Vector2(0, -160), menu.CloseSettings);

            panel.SetActive(false);

            var so = new SerializedObject(menu);
            so.FindProperty("group").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
            so.FindProperty("settingsPanel").objectReferenceValue = panel;
            so.FindProperty("volumeSlider").objectReferenceValue = slider;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (eventSystem != null) eventSystem.firstSelectedGameObject = start.gameObject;

            MakeText(canvasGo.transform, "Footer",
                "WASD  MOVE      MOUSE  LOOK      F  FLASHLIGHT      E  INTERACT",
                18, new Vector2(0, -470), new Vector2(1600, 32), new Color(0.42f, 0.40f, 0.38f));

            EditorSceneManager.SaveScene(scene, $"{Scenes}/SC_Menu.unity");
        }

        private static void ImportIntroFrames()
        {
            const string dir = "Assets/_Project/Art/Intro";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Intro");
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        public static void BuildIntro()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.025f, 0.04f);
            camGo.tag = "MainCamera";

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.01f, 0.008f, 0.012f);

            MakeText(canvasGo.transform, "Caption", "ПРОЛОГ", 22, new Vector2(0, 430),
                new Vector2(600, 40), new Color(0.45f, 0.42f, 0.40f));

            var bgImage = bg.GetComponent<Image>();

            var body = MakeText(canvasGo.transform, "Body",
                "", 42, new Vector2(0, 60), new Vector2(1400, 320),
                new Color(0.92f, 0.90f, 0.86f));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            var bs = body.gameObject.AddComponent<Shadow>();
            bs.effectColor = new Color(0f, 0f, 0f, 0.85f);
            bs.effectDistance = new Vector2(2, -2);

            var counter = MakeText(canvasGo.transform, "Counter", "1 / 5", 22,
                new Vector2(0, -400), new Vector2(200, 40), new Color(0.40f, 0.38f, 0.36f));
            MakeText(canvasGo.transform, "Hint", "→ дальше · ← назад · Esc пропустить", 20,
                new Vector2(0, -450), new Vector2(900, 40), new Color(0.38f, 0.36f, 0.34f));

            var intro = canvasGo.AddComponent<IntroCardsUI>();
            var so = new SerializedObject(intro);
            so.FindProperty("group").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("counter").objectReferenceValue = counter;
            so.FindProperty("background").objectReferenceValue = bgImage;
            var sprites = so.FindProperty("backgrounds");
            var spritePaths = new[]
            {
                "Assets/_Project/Art/Intro/intro_01.png", "Assets/_Project/Art/Intro/intro_02.png",
                "Assets/_Project/Art/Intro/intro_03.png", "Assets/_Project/Art/Intro/intro_04.png",
                "Assets/_Project/Art/Intro/intro_05.png"
            };
            sprites.arraySize = spritePaths.Length;
            for (int i = 0; i < spritePaths.Length; i++)
                sprites.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(spritePaths[i]);
            var pages = so.FindProperty("pages");
            string[] lines =
            {
                "Мне было двенадцать, когда шахта забрала четырнадцать человек.",
                "Мой брат был старшим на смене. Алиби Ахметов, горный инженер.",
                "Он поднял меня наверх и сказал: \u00abЯ скоро\u00bb.",
                "В протоколе написали, что меня там не было. Так было проще.",
                "Десять лет я ждал звонка.\nСегодня телефон зазвонил."
            };
            pages.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
                pages.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, $"{Scenes}/SC_Intro.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{Scenes}/SC_Boot.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Menu.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Intro.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Zone1_Mine.unity", true),
            };
        }

        public static void FixZone1()
        {
            var scene = EditorSceneManager.OpenScene($"{Scenes}/SC_Zone1_Mine.unity", OpenSceneMode.Single);
            CleanupGenerated();

            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[DemoSetup] нет Player"); return; }

            player.transform.position = new Vector3(0f, 0.1f, -6.5f);
            player.transform.rotation = Quaternion.identity;

            var cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 1.8f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0f, 0.9f, 0f);
            }

            var cube = GameObject.Find("Cube_Reference");
            if (cube != null) cube.SetActive(false);

            var camRoot = player.transform.Find("CameraRoot");
            var camera = camRoot != null ? camRoot.Find("Camera") : null;

            SetRef(player.GetComponent<PlayerMotor>(), "cameraRoot", camRoot);
            SetRef(player.GetComponent<PlayerLook>(), "cameraRoot", camRoot);
            SetRef(player.GetComponent<PlayerInteractor>(), "rayOrigin", camera);
            var flashlight = player.GetComponent<Flashlight>();
            var lamp = camRoot != null ? camRoot.Find("Flashlight")?.GetComponent<Light>() : null;
            SetRef(flashlight, "lamp", lamp);
            if (lamp != null)
            {
                lamp.type = LightType.Spot;
                lamp.range = 30f;
                lamp.spotAngle = 66f;
                lamp.intensity = 13f;
                lamp.color = new Color(1f, 0.82f, 0.62f);
                lamp.innerSpotAngle = 34f;
                lamp.enabled = true;
            }
            SetBool(flashlight, "startOn", true);

            if (camRoot != null) camRoot.localPosition = new Vector3(0f, 1.7f, 0f);
            if (camera != null) camera.localPosition = Vector3.zero;

            AddOverlay(player);
            AddFadeOverlay();
            SetupCaveLayout();
            AddPostProcessing();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{Scenes}/SC_Boot.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Menu.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Intro.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/SC_Zone1_Mine.unity", true),
            };
        }

        private static readonly string[] GeneratedRoots =
        {
            "CaveRock", "CaveWood", "CaveMetal", "CaveTunnel", "CaveProps", "CaveBeams",
            "EndWall", "DemoEndTrigger", "Fade", "UI", "Prompt", "Subtitle",
            "MineLamp", "Global Volume", "CaveCollision"
        };

        private static void CleanupGenerated()
        {
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (GeneratedRoots.Contains(go.name)) Object.DestroyImmediate(go);
        }

        private static void SetupCaveLayout()
        {
            string[] hidePrefixes = { "Cave_", "Corr_" };
            foreach (var o in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (hidePrefixes.Any(p => o.name.StartsWith(p))) o.SetActive(false);

            AddCaveMeshes();
            AddCaveCollision();

            MoveByName("Door_Z1", new Vector3(10.55f, 0f, 30f), Quaternion.identity);
            MoveByName("Note_Z1", new Vector3(-2.95f, 1.4f, -1f), Quaternion.Euler(0, -90, 0));
            MoveByName("CollapseZone", new Vector3(0f, 1.2f, 2.5f), Quaternion.identity);
            MoveByName("Rubble_Z1", new Vector3(0f, 1.2f, 0.6f), Quaternion.identity);
            MoveByName("PointLight_Cave", new Vector3(0f, 3.1f, -1.5f), Quaternion.identity);
            MoveByName("PointLight_Corridor", new Vector3(-8f, 2.3f, 14f), Quaternion.identity);

            Vector3[] lamps =
            {
                new Vector3(-3.5f, 2.3f, 7f),
                new Vector3(-10f, 2.3f, 21f),
                new Vector3(-4f, 2.3f, 29f),
                new Vector3(7.5f, 2.3f, 30f)
            };
            int k = 0;
            foreach (var pos in lamps)
            {
                var lg = new GameObject($"PointLight_Path_{k++}", typeof(Light));
                lg.transform.position = pos;
                var light = lg.GetComponent<Light>();
                light.type = LightType.Point;
                light.intensity = 0.85f;
                light.range = 6.5f;
                light.color = new Color(1f, 0.74f, 0.48f);
                if (light.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>() == null)
                    light.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            }

            var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/World/Z1/PF_MineLamp_Point.prefab");
            if (lampPrefab != null)
            {
                Vector3[] lampSpots = { new Vector3(0f, 2.7f, 0f), new Vector3(-9.7f, 2.2f, 21f), new Vector3(9.2f, 2.2f, 30f) };
                foreach (var spot in lampSpots)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab);
                    instance.name = "MineLamp";
                    instance.transform.position = spot;
                }
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.19f, 0.185f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.012f, 0.011f, 0.014f);

            var trigger = new GameObject("DemoEndTrigger", typeof(BoxCollider), typeof(DemoEndTrigger));
            trigger.transform.position = new Vector3(11.45f, 1f, 30f);
            var bc = trigger.GetComponent<BoxCollider>();
            bc.size = new Vector3(1.6f, 2.2f, 2.4f);
            bc.isTrigger = true;
        }

        private static void AddPostProcessing()
        {
            const string path = "Assets/_Project/Art/PP_Mine.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            var tone = GetOrAdd<Tonemapping>(profile);
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            var ca = GetOrAdd<ColorAdjustments>(profile);
            ca.active = true;
            ca.postExposure.Override(-0.45f);
            ca.contrast.Override(22f);
            ca.saturation.Override(-16f);
            ca.colorFilter.Override(new Color(1f, 0.95f, 0.88f));

            var vig = GetOrAdd<Vignette>(profile);
            vig.active = true;
            vig.intensity.Override(0.42f);
            vig.smoothness.Override(0.35f);

            var grain = GetOrAdd<FilmGrain>(profile);
            grain.active = true;
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.28f);

            var bloom = GetOrAdd<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.6f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var camera = Object.FindFirstObjectByType<Camera>();
            if (camera != null)
            {
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                EditorUtility.SetDirty(data);
            }

            var volumeGo = new GameObject("Global Volume", typeof(Volume));
            var volume = volumeGo.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var component))
                component = profile.Add<T>(true);
            return component;
        }

        private static void MoveByName(string name, Vector3 position, Quaternion rotation)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                var found = Resources.FindObjectsOfTypeAll<Transform>()
                    .FirstOrDefault(t => t.name == name && t.gameObject.scene == SceneManager.GetActiveScene());
                if (found != null) go = found.gameObject;
            }
            if (go == null) { Debug.LogWarning($"[DemoSetup] нет {name}"); return; }
            go.transform.position = position;
            go.transform.rotation = rotation;
        }

        private static void AddCaveMeshes()
        {
            const string fbx = "Assets/_Project/World/Z1/PF_Cave_Tunnel.fbx";
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToArray();
            if (meshes.Length == 0) { Debug.LogError("[DemoSetup] нет мешей шахты"); return; }

            var rockMat = MakeMaterial("Assets/_Project/Art/M_Rock_Cave.mat",
                "Assets/_Project/Art/T_Rock_Cave_Albedo.png",
                "Assets/_Project/Art/T_Rock_Cave_Normal.png", 0.3f);
            var woodMat = MakeMaterial("Assets/_Project/Art/M_Wood_Beam.mat",
                "Assets/_Project/Art/T_Wood_Beam_Albedo.png",
                "Assets/_Project/Art/T_Wood_Beam_Normal.png", 0.22f);
            var metalMat = MakeMaterial("Assets/_Project/Art/M_Metal_Rust.mat",
                "Assets/_Project/Art/T_Metal_Rust_Albedo.png", null, 0.42f);

            if (rockMat != null) rockMat.SetColor("_BaseColor", new Color(0.82f, 0.82f, 0.84f));
            if (woodMat != null) woodMat.SetColor("_BaseColor", new Color(0.55f, 0.52f, 0.47f));
            SpawnMesh("CaveRock", FindMesh(meshes, "CaveRock"), rockMat, true);
            SpawnMesh("CaveWood", FindMesh(meshes, "CaveWood"), woodMat, true);
            SpawnMesh("CaveMetal", FindMesh(meshes, "CaveMetal"), metalMat, true);
        }

        [System.Serializable] private class PathSample { public float d, x, z, angle, r, h; }
        [System.Serializable] private class PathData { public PathSample[] samples; }

        private static void AddCaveCollision()
        {
            const string path = "Assets/_Project/World/Z1/mine_path.json";
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (asset == null) { Debug.LogWarning("[DemoSetup] нет mine_path.json"); return; }
            var data = JsonUtility.FromJson<PathData>(asset.text);
            if (data?.samples == null || data.samples.Length == 0) return;

            var root = new GameObject("CaveCollision");
            foreach (var sm in data.samples)
            {
                var rot = Quaternion.Euler(0f, sm.angle, 0f);
                CollisionBox(root.transform, new Vector3(sm.x, -0.25f, sm.z), rot,
                    new Vector3(2.4f, 0.5f, sm.r * 2f + 1.2f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var pos = new Vector3(sm.x, 1.5f, sm.z) + rot * new Vector3(0f, 0f, side * (sm.r + 0.45f));
                    CollisionBox(root.transform, pos, rot, new Vector3(2.4f, 3.4f, 0.6f));
                }
            }

            var first = data.samples[0];
            var last = data.samples[data.samples.Length - 1];
            var rf = Quaternion.Euler(0f, first.angle, 0f);
            var rl = Quaternion.Euler(0f, last.angle, 0f);
            CollisionBox(root.transform, new Vector3(first.x, 1.5f, first.z) + rf * new Vector3(-0.8f, 0f, 0f),
                rf, new Vector3(0.6f, 4f, first.r * 2f));
            CollisionBox(root.transform, new Vector3(last.x, 1.5f, last.z) + rl * new Vector3(0.8f, 0f, 0f),
                rl, new Vector3(0.6f, 4f, last.r * 2f));
        }

        private static void CollisionBox(Transform parent, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var go = new GameObject("Box", typeof(BoxCollider));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.GetComponent<BoxCollider>().size = size;
        }

        private static Mesh FindMesh(Mesh[] meshes, string name)
        {
            var mesh = meshes.FirstOrDefault(m => m.name.Replace("_", "").IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0);
            if (mesh == null) Debug.LogWarning($"[DemoSetup] нет меша {name}");
            return mesh;
        }

        private static void SpawnMesh(string name, Mesh mesh, Material material, bool collider)
        {
            if (mesh == null) return;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.transform.position = Vector3.zero;
            Debug.Log($"[DemoSetup] {name}: verts {mesh.vertexCount}, bounds {mesh.bounds.size}");
        }

        private static Material MakeMaterial(string matPath, string albedoPath, string normalPath, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = shader;

            SetupTexture(albedoPath, false);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);

            if (!string.IsNullOrEmpty(normalPath))
            {
                SetupTexture(normalPath, true);
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetFloat("_BumpScale", 1f);
                }
            }

            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetupTexture(string path, bool normal)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            var wantType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != wantType) { ti.textureType = wantType; dirty = true; }
            if (!normal && !ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        private static void FixDoorAndEnd()
        {
            var floor = GameObject.Find("Corr_B_Floor");
            if (floor != null)
            {
                var t = floor.transform;
                var p = t.localPosition; t.localPosition = new Vector3(10.5f, p.y, p.z);
                var sc = t.localScale; t.localScale = new Vector3(18f, sc.y, sc.z);
            }

            var wall = GameObject.Find("Corr_B_Wall_End");
            if (wall != null) wall.transform.localPosition = new Vector3(19.5f, 1.3f, 18f);

            var leaf = GameObject.Find("Door_Leaf");
            if (leaf != null && leaf.GetComponent<Collider>() == null)
            {
                var box = leaf.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 2.1f, 0.08f);
            }

            var end = new GameObject("DemoEndTrigger", typeof(BoxCollider), typeof(DemoEndTrigger));
            end.transform.position = new Vector3(18f, 1f, 18f);
            var bc = end.GetComponent<BoxCollider>();
            bc.size = new Vector3(2f, 2f, 3f);
            bc.isTrigger = true;
        }

        private static void AddFadeOverlay()
        {
            var canvasGo = new GameObject("Fade", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var img = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(canvasGo.transform, false);
            var rt = img.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            img.GetComponent<Image>().color = Color.black;
            img.GetComponent<Image>().raycastTarget = false;

            var fade = canvasGo.AddComponent<FadeInOnStart>();
            var so = new SerializedObject(fade);
            so.FindProperty("group").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddOverlay(GameObject player)
        {
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UiOverlay));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var prompt = MakeText(canvasGo.transform, "Prompt", "", 28, new Vector2(0, 130),
                new Vector2(900, 60), new Color(0.95f, 0.92f, 0.86f));
            var subtitle = MakeText(canvasGo.transform, "Subtitle", "", 26, new Vector2(0, 40),
                new Vector2(1500, 200), new Color(0.92f, 0.90f, 0.86f), TextAnchor.LowerCenter);
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;

            var overlay = canvasGo.GetComponent<UiOverlay>();
            var so = new SerializedObject(overlay);
            so.FindProperty("player").objectReferenceValue = player.GetComponent<PlayerInteractor>();
            so.FindProperty("promptText").objectReferenceValue = prompt;
            so.FindProperty("subtitleText").objectReferenceValue = subtitle;
            so.ApplyModifiedPropertiesWithoutUndo();

        }

        private static void SetBool(Component component, string field, bool value)
        {
            if (component == null) return;
            var so = new SerializedObject(component);
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRef(Component component, string field, Object value)
        {
            if (component == null) return;
            var so = new SerializedObject(component);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogWarning($"[DemoSetup] нет поля {field}"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
