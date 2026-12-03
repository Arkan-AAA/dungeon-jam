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
            cam.backgroundColor = new Color(0.03f, 0.025f, 0.035f);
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

            // Фон — первый кадр пролога, притемнённый.
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Intro/intro_01.png");
            bgImg.color = new Color(0.30f, 0.30f, 0.34f);

            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(canvasGo.transform, false);
            var dimRt = dim.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero; dimRt.offsetMax = Vector2.zero;
            var dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.55f);
            dimImg.sprite = null;

            var title = MakeText(canvasGo.transform, "Title", "ПОЮЩИЙ ПЛАСТ", 92, new Vector2(0, 320),
                new Vector2(1400, 120), new Color(0.94f, 0.87f, 0.73f));
            var ts = title.gameObject.AddComponent<Shadow>();
            ts.effectColor = new Color(0f, 0f, 0f, 0.8f);
            ts.effectDistance = new Vector2(3, -3);

            MakeText(canvasGo.transform, "Subtitle", "DEEP BELOW", 26, new Vector2(0, 238),
                new Vector2(800, 40), new Color(0.62f, 0.56f, 0.50f));

            var menu = canvasGo.AddComponent<MenuController>();

            var start = MakeButton(canvasGo.transform, "Начать игру", new Vector2(0, 40));
            var settings = MakeButton(canvasGo.transform, "Настройки", new Vector2(0, -40));
            var quit = MakeButton(canvasGo.transform, "Выход", new Vector2(0, -120));
            settings.interactable = false;

            UnityEventTools.AddPersistentListener(start.onClick, menu.NewGame);
            UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);

            var so = new SerializedObject(menu);
            so.FindProperty("group").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();

            if (eventSystem != null) eventSystem.firstSelectedGameObject = start.gameObject;

            MakeText(canvasGo.transform, "Footer", "WASD — идти · мышь — смотреть · F — фонарь · E — действие",
                20, new Vector2(0, -440), new Vector2(1400, 40), new Color(0.45f, 0.43f, 0.40f));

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
                lamp.range = 18f;
                lamp.spotAngle = 50f;
                lamp.intensity = 3.5f;
                lamp.color = new Color(1f, 0.82f, 0.62f);
                lamp.enabled = true;
            }
            SetBool(flashlight, "startOn", true);

            if (camRoot != null) camRoot.localPosition = new Vector3(0f, 1.7f, 0f);
            if (camera != null) camera.localPosition = Vector3.zero;

            AddOverlay(player);
            AddFadeOverlay();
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

        private static void SetupCaveLayout()
        {
            string[] hidePrefixes =
            {
                "Cave_Floor","Cave_Ceiling","Cave_Wall",
                "Corr_A_Floor","Corr_A_Ceiling","Corr_A_Wall",
                "Corr_B_Floor","Corr_B_Ceiling","Corr_B_Wall","Corr_Wall"
            };
            foreach (var o in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (hidePrefixes.Any(p => o.name.StartsWith(p))) o.SetActive(false);

            AddCaveTunnel();

            MoveByName("Door_Z1", new Vector3(6f, 0f, 24f), Quaternion.identity);
            MoveByName("Note_Z1", new Vector3(-1.4f, 1.2f, 6f), Quaternion.Euler(0, 90, 0));
            MoveByName("CollapseZone", new Vector3(0f, 1f, 9f), Quaternion.identity);
            MoveByName("Rubble_Z1", new Vector3(0f, 0.5f, 9f), Quaternion.identity);
            MoveByName("PointLight_Cave", new Vector3(0f, 2.8f, 2f), Quaternion.identity);
            MoveByName("PointLight_Corridor", new Vector3(-6f, 2.8f, 16f), Quaternion.identity);

            Vector3[] lamps =
            {
                new Vector3(0f, 2.5f, 2f), new Vector3(0f, 2.5f, 8f),
                new Vector3(-5f, 2.5f, 12f), new Vector3(-10f, 2.5f, 16f),
                new Vector3(-10f, 2.5f, 22f), new Vector3(2f, 2.5f, 24f),
                new Vector3(5f, 2.5f, 24f)
            };
            int k = 0;
            foreach (var pos in lamps)
            {
                var lg = new GameObject($"PointLight_Path_{k++}", typeof(Light));
                lg.transform.position = pos;
                var light = lg.GetComponent<Light>();
                light.type = LightType.Point;
                light.intensity = 1.4f;
                light.range = 10f;
                light.color = new Color(1f, 0.82f, 0.62f);
                if (light.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>() == null)
                    light.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            }

            var end = new GameObject("EndWall", typeof(BoxCollider));
            end.transform.position = new Vector3(7.2f, 1.3f, 24f);
            end.GetComponent<BoxCollider>().size = new Vector3(0.4f, 3f, 3f);

            var trigger = new GameObject("DemoEndTrigger", typeof(BoxCollider), typeof(DemoEndTrigger));
            trigger.transform.position = new Vector3(9f, 1f, 24f);
            var bc = trigger.GetComponent<BoxCollider>();
            bc.size = new Vector3(2f, 2f, 3f);
            bc.isTrigger = true;
        }

        private static void MoveByName(string name, Vector3 position, Quaternion rotation)
        {
            var go = GameObject.Find(name);
            if (go == null) { Debug.LogWarning($"[DemoSetup] нет {name}"); return; }
            go.transform.position = position;
            go.transform.rotation = rotation;
        }

        private static void AddCaveTunnel()
        {
            const string fbx = "Assets/_Project/World/Z1/PF_Cave_Tunnel.fbx";
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToArray();
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/M_Stone_Dark.mat");
            if (meshes.Length == 0) { Debug.LogError("[DemoSetup] нет меша пещеры"); return; }

            var go = new GameObject("CaveTunnel", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.GetComponent<MeshFilter>().sharedMesh = meshes[0];
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.GetComponent<MeshCollider>().sharedMesh = meshes[0];
            go.transform.position = Vector3.zero;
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
