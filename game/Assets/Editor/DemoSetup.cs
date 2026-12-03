using System.Linq;
using DeepBelow.Gameplay;
using DeepBelow.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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

        private static Font Font() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

        public static void BuildMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.035f, 0.05f);
            camGo.tag = "MainCamera";

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var eventGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var eventSystem = eventGo.GetComponent<EventSystem>();
            var uiModule = eventGo.GetComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.05f, 0.045f, 0.06f);

            MakeText(canvasGo.transform, "Title", "ПОЮЩИЙ ПЛАСТ", 84, new Vector2(0, 320),
                new Vector2(1200, 120), new Color(0.93f, 0.86f, 0.72f));
            MakeText(canvasGo.transform, "Subtitle", "DEEP BELOW", 26, new Vector2(0, 240),
                new Vector2(800, 60), new Color(0.55f, 0.50f, 0.45f));

            var menu = canvasGo.AddComponent<MenuController>();

            var cont = MakeButton(canvasGo.transform, "Продолжить", new Vector2(0, 80));
            var newGame = MakeButton(canvasGo.transform, "Новая игра", new Vector2(0, 0));
            var prologue = MakeButton(canvasGo.transform, "Пролог", new Vector2(0, -80));
            var settings = MakeButton(canvasGo.transform, "Настройки", new Vector2(0, -160));
            var quit = MakeButton(canvasGo.transform, "Выход", new Vector2(0, -240));
            settings.interactable = false;

            UnityEventTools.AddPersistentListener(cont.onClick, menu.Continue);
            UnityEventTools.AddPersistentListener(newGame.onClick, menu.NewGame);
            UnityEventTools.AddPersistentListener(prologue.onClick, menu.Prologue);
            UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
            eventSystem.firstSelectedGameObject = newGame.gameObject;

            var so = new SerializedObject(menu);
            so.FindProperty("continueButton").objectReferenceValue = cont;
            so.FindProperty("prologueButton").objectReferenceValue = prologue;
            so.ApplyModifiedPropertiesWithoutUndo();

            MakeText(canvasGo.transform, "Footer", "WASD — идти · мышь — смотреть · F — фонарь · E — действие",
                20, new Vector2(0, -420), new Vector2(1400, 40), new Color(0.40f, 0.38f, 0.36f));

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

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            var counter = MakeText(canvasGo.transform, "Counter", "1 / 5", 22,
                new Vector2(0, -400), new Vector2(200, 40), new Color(0.40f, 0.38f, 0.36f));
            MakeText(canvasGo.transform, "Hint", "→ дальше · ← назад · Esc пропустить", 20,
                new Vector2(0, -450), new Vector2(900, 40), new Color(0.38f, 0.36f, 0.34f));

            var intro = canvasGo.AddComponent<IntroCardsUI>();
            var so = new SerializedObject(intro);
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

            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[DemoSetup] нет Player"); return; }

            player.transform.position = new Vector3(0f, 0.1f, 0f);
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
            var lamp = camera != null ? camera.Find("Flashlight")?.GetComponent<Light>() : null;
            SetRef(flashlight, "lamp", lamp);
            if (lamp != null)
            {
                lamp.type = LightType.Spot;
                lamp.range = 10f;
                lamp.spotAngle = 50f;
                lamp.intensity = 1.3f;
                lamp.color = new Color(1f, 0.82f, 0.62f);
                lamp.enabled = true;
            }
            SetBool(flashlight, "startOn", true);

            if (camRoot != null) camRoot.localPosition = new Vector3(0f, 1.7f, 0f);
            if (camera != null) camera.localPosition = Vector3.zero;

            AddOverlay(player);
            FixDoorAndEnd();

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
