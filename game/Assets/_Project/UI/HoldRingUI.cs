using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Визуал удержания E (выбор финала). Создаёт себя сам при первом вызове: сцену и префабы трогать не нужно.
    /// Что видно при удержании:
    ///  • кольцо вокруг прицела с буквой E в центре — заполняется по кругу, пульсирует всё чаще;
    ///  • края экрана темнеют и окрашиваются в цвет выбора (фиолетовый — ядро, зелёный — капсула), затягивая взгляд к центру;
    ///  • камера чуть «приближается» (FOV −9° к концу);
    ///  • на завершении — вспышка цвета выбора на весь экран.
    /// Отпустил E — всё быстро гаснет и камера возвращается.
    /// </summary>
    public class HoldRingUI : MonoBehaviour
    {
        private static HoldRingUI instance;

        /// <summary>0..1 — насколько визуал удержания сейчас на экране (PromptUI прячет подсказку, пока он виден).</summary>
        public static float Visibility => instance != null && instance.group != null ? instance.group.alpha : 0f;

        private Image track;
        private Image fill;
        private Image glow;
        private Image vignette;
        private Image flashImg;
        private Text key;
        private CanvasGroup group;
        private float target;
        private float shown;
        private float flash;
        private Color tint = Violet;

        private Camera cam;
        private float baseFov;
        private const float FovZoom = 9f;

        private static readonly Color Amber = new Color(0.91f, 0.64f, 0.23f, 1f);   // #E8A33A — акцент меню
        private static readonly Color Violet = new Color(0.49f, 0.30f, 1f, 1f);    // #7C4DFF — жила
        private static readonly Color Bone = new Color(0.89f, 0.85f, 0.80f, 1f);    // #E2DACC

        /// <summary>Прогресс удержания 0..1. 0 — визуал гаснет.</summary>
        public static void Show(float progress) => Show(progress, instance != null ? instance.tint : Violet);

        /// <summary>Прогресс удержания 0..1 и цвет выбора (края экрана, свечение, вспышка).</summary>
        public static void Show(float progress, Color choiceColor)
        {
            if (instance == null) Create();
            choiceColor.a = 1f;
            instance.tint = choiceColor;
            if (progress >= 1f && instance.target < 1f) instance.flash = 1f;
            instance.target = Mathf.Clamp01(progress);
        }

        private static void Create()
        {
            var go = new GameObject("HoldRingUI", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            instance = go.AddComponent<HoldRingUI>();
            instance.group = go.GetComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            instance.group.interactable = false;

            Sprite vig = MakeVignette(256);
            instance.vignette = MakeImage(go.transform, "Vignette", vig, Vector2.zero, Color.clear, true);
            instance.flashImg = MakeImage(go.transform, "Flash", null, Vector2.zero, Color.clear, true);

            Sprite ring = MakeRing(256, 0.80f, 1f);
            Sprite soft = MakeRing(256, 0.45f, 1f, true);
            Sprite disc = MakeDisc(128);
            instance.glow = MakeImage(go.transform, "Glow", soft, new Vector2(230f, 230f), Color.clear);
            MakeImage(go.transform, "Backing", disc, new Vector2(118f, 118f), new Color(0f, 0f, 0f, 0.45f));
            instance.track = MakeImage(go.transform, "Track", ring, new Vector2(140f, 140f), new Color(1f, 1f, 1f, 0.22f));
            instance.fill = MakeImage(go.transform, "Fill", ring, new Vector2(140f, 140f), Amber);
            instance.fill.type = Image.Type.Filled;
            instance.fill.fillMethod = Image.FillMethod.Radial360;
            instance.fill.fillOrigin = (int)Image.Origin360.Top;
            instance.fill.fillClockwise = true;
            instance.fill.fillAmount = 0f;

            // Буква клавиши в центре кольца — не текст игры, а значок клавиши (как [E] на подсказке).
            var kgo = new GameObject("Key", typeof(RectTransform), typeof(Text));
            kgo.transform.SetParent(go.transform, false);
            var krt = (RectTransform)kgo.transform;
            krt.anchorMin = krt.anchorMax = new Vector2(0.5f, 0.5f);
            krt.sizeDelta = new Vector2(120f, 120f);
            var k = kgo.GetComponent<Text>();
            k.font = UiTheme.Load().sans;
            k.fontSize = 54;
            k.fontStyle = FontStyle.Bold;
            k.alignment = TextAnchor.MiddleCenter;
            k.text = "E";
            k.color = Bone;
            k.raycastTarget = false;
            instance.key = k;
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 size, Color color, bool stretch = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            if (stretch)
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = size;
            }
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Кольцо (или мягкое свечение) процедурной текстурой — ассеты не нужны.</summary>
        private static Sprite MakeRing(int size, float inner, float outer, bool soft = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a;
                if (soft) a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) / 0.28f) * Mathf.Clamp01((outer - r) * 8f);
                else
                {
                    float edge = 1.5f / c;   // сглаживание краёв
                    a = Mathf.Clamp01((r - inner) / edge) * Mathf.Clamp01((outer - r) / edge);
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeDisc(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((1f - r) * c / 1.5f) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Виньетка: прозрачный центр, плотные края (растягивается на весь экран).</summary>
        private static Sprite MakeVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0 центр, ~1.41 угол
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.35f) / 0.85f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // Заполнение идёт вслед за удержанием, сброс — быстро.
            shown = target >= shown ? Mathf.MoveTowards(shown, target, dt * 4f) : Mathf.MoveTowards(shown, target, dt * 6f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 1.2f);
            if (target >= 1f && flash <= 0.001f) target = 0f;   // выбор сделан — визуал гаснет сам
            bool active = shown > 0.001f || flash > 0.001f;
            group.alpha = Mathf.MoveTowards(group.alpha, active ? 1f : 0f, dt * 6f);
            ApplyFov(active);
            if (!active && group.alpha <= 0f) return;

            float s2 = shown * shown;
            fill.fillAmount = shown;
            fill.color = Color.Lerp(Amber, Color.Lerp(Amber, Color.white, 0.6f), s2);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * (5f + shown * 14f)) * 0.05f * shown;
            fill.rectTransform.localScale = track.rectTransform.localScale = Vector3.one * (pulse + flash * 0.3f);

            key.color = Color.Lerp(Bone, Color.white, s2);
            key.rectTransform.localScale = Vector3.one * (0.92f + 0.08f * pulse + flash * 0.4f);

            var g = tint;
            g.a = Mathf.Clamp01(shown * 0.7f + flash);
            glow.color = g;
            glow.rectTransform.localScale = Vector3.one * (0.8f + shown * 0.5f + flash * 1.2f);

            // Края экрана: тёмные с оттенком выбора, к концу почти закрывают периферию.
            var v = Color.Lerp(Color.black, tint, 0.18f + 0.14f * s2);
            v.a = Mathf.Clamp01(shown * 0.9f + flash * 0.4f);
            vignette.color = v;
            vignette.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, shown);

            var f = Color.Lerp(tint, Color.white, 0.5f);
            f.a = flash * flash * 0.85f;
            flashImg.color = f;
        }

        /// <summary>Камера чуть приближается при удержании и возвращается после.</summary>
        private void ApplyFov(bool active)
        {
            if (active)
            {
                if (cam == null)
                {
                    cam = Camera.main;
                    if (cam == null) return;
                    baseFov = cam.fieldOfView;
                }
                cam.fieldOfView = baseFov - FovZoom * Mathf.SmoothStep(0f, 1f, shown);
            }
            else if (cam != null)
            {
                cam.fieldOfView = baseFov;
                cam = null;
            }
        }
    }
}
