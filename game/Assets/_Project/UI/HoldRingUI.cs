using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Кольцо удержания вокруг прицела (выбор финала, удержание E). Создаёт себя само при первом вызове:
    /// сцену и префабы трогать не нужно. Без текста (GAME_DESIGN §6): кольцо заполняется по кругу,
    /// светлеет к концу и коротко вспыхивает, когда удержание завершено.
    /// </summary>
    public class HoldRingUI : MonoBehaviour
    {
        private static HoldRingUI instance;

        private Image track;
        private Image fill;
        private Image glow;
        private CanvasGroup group;
        private float target;
        private float shown;
        private float flash;

        private static readonly Color Amber = new Color(0.91f, 0.64f, 0.23f, 1f);   // #E8A33A — акцент меню
        private static readonly Color Violet = new Color(0.49f, 0.30f, 1f, 1f);    // #7C4DFF — жила

        /// <summary>Прогресс удержания 0..1. 0 — кольцо гаснет.</summary>
        public static void Show(float progress)
        {
            if (instance == null) Create();
            if (progress >= 1f && instance.target < 1f) instance.flash = 1f;
            instance.target = Mathf.Clamp01(progress);
        }

        private static void Create()
        {
            var go = new GameObject("HoldRingUI", typeof(Canvas), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            instance = go.AddComponent<HoldRingUI>();
            instance.group = go.GetComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            instance.group.interactable = false;

            Sprite ring = MakeRing(256, 0.78f, 1f);
            Sprite soft = MakeRing(256, 0.45f, 1f, true);
            instance.glow = MakeImage(go.transform, "Glow", soft, 150f, new Color(Violet.r, Violet.g, Violet.b, 0f));
            instance.track = MakeImage(go.transform, "Track", ring, 96f, new Color(1f, 1f, 1f, 0.18f));
            instance.fill = MakeImage(go.transform, "Fill", ring, 96f, Amber);
            instance.fill.type = Image.Type.Filled;
            instance.fill.fillMethod = Image.FillMethod.Radial360;
            instance.fill.fillOrigin = (int)Image.Origin360.Top;
            instance.fill.fillClockwise = true;
            instance.fill.fillAmount = 0f;
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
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

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // Заполнение идёт вслед за удержанием, сброс — быстро.
            shown = target >= shown ? Mathf.MoveTowards(shown, target, dt * 4f) : Mathf.MoveTowards(shown, target, dt * 6f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 1.6f);
            if (target >= 1f && flash <= 0.001f) target = 0f;   // выбор сделан — кольцо гаснет само
            bool active = shown > 0.001f || flash > 0.001f;
            group.alpha = Mathf.MoveTowards(group.alpha, active ? 1f : 0f, dt * 6f);
            if (!active && group.alpha <= 0f) return;

            fill.fillAmount = shown;
            fill.color = Color.Lerp(Amber, Color.Lerp(Amber, Color.white, 0.6f), shown * shown);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * (6f + shown * 10f)) * 0.04f * shown;
            fill.rectTransform.localScale = track.rectTransform.localScale = Vector3.one * (pulse + flash * 0.25f);
            var g = Violet;
            g.a = Mathf.Clamp01(shown * 0.55f + flash);
            glow.color = g;
            glow.rectTransform.localScale = Vector3.one * (0.8f + shown * 0.4f + flash * 0.8f);
        }
    }
}
