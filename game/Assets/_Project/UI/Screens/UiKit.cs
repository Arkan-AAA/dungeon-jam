using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Сборка интерфейса кодом в стиле игры: тёмный фон, антиква в заголовках,
    /// пункты меню слева, выбранный — тёплым цветом с чертой. Без префабов, чтобы
    /// меню и пауза не зависели от ручной разводки сцен.
    /// </summary>
    public static class UiKit
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;
        public const float LeftMargin = 170f;

        /// <summary>Холст поверх экрана с масштабом под 1920×1080.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Привязка к левому верхнему углу: x вправо, y вниз от верха.</summary>
        public static RectTransform PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform PlaceBottomLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform PlaceBottomRight(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Solid(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, Font font, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        /// <summary>
        /// Разрядка для заглавных надписей: у обычного Text нет межбуквенного интервала,
        /// поэтому между буквами ставим тонкие пробелы.
        /// </summary>
        public static string Spaced(string s, bool wide = false)
        {
            if (string.IsNullOrEmpty(s)) return s;
            string gap = wide ? "  " : " ";
            var sb = new StringBuilder(s.Length * 3);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1) sb.Append(s[i] == ' ' ? "  " : gap);
            }
            return sb.ToString();
        }

        /// <summary>Короткая фиолетовая черта под заголовком — как в трейлере.</summary>
        public static Image Rule(Transform parent, float x, float y)
        {
            var img = Solid("Rule", parent, UiTheme.Violet);
            PlaceTopLeft(img.rectTransform, x, y, 116f, 2f);
            return img;
        }

        /// <summary>Заголовок экрана: антиква, разрядка, черта под ним.</summary>
        public static Text Title(Transform parent, UiTheme theme, string text, float y, int size = 64)
        {
            var t = Label("Title", parent, Spaced(text, true), theme.serifLight, size, UiTheme.Bone);
            PlaceTopLeft(t.rectTransform, LeftMargin, y, 1400f, size * 1.4f);
            Rule(parent, LeftMargin + 4f, y + size * 1.4f + 10f);
            return t;
        }

        /// <summary>Пункт меню: текст, черта при выделении, звук. Возвращает кнопку.</summary>
        public static Button MenuItem(Transform parent, UiTheme theme, string text, float y, Action onClick, AudioSource sfx)
        {
            var rt = PlaceTopLeft(Rect("Item_" + text, parent), LeftMargin - 20f, y, 760f, 60f);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);   // невидимая зона клика
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            var label = Label("Label", rt, Spaced(text), theme.sans, 34, UiTheme.Bone);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(20f, 0f);

            var dash = Solid("Dash", rt, UiTheme.Amber);
            dash.rectTransform.anchorMin = dash.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dash.rectTransform.pivot = new Vector2(0f, 0.5f);
            dash.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            dash.rectTransform.sizeDelta = new Vector2(28f, 2f);

            var view = rt.gameObject.AddComponent<MenuItemView>();
            view.Init(label, dash, sfx, theme);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Строка настройки с ползунком 0..1 (или min..max) и числом справа.</summary>
        public static Slider SliderRow(Transform parent, UiTheme theme, string caption, float y, float min, float max,
            float value, Action<float> onChange, AudioSource sfx)
        {
            var row = PlaceTopLeft(Rect("Row_" + caption, parent), LeftMargin - 20f, y, 1100f, 52f);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var label = Label("Label", row, Spaced(caption), theme.sans, 26, UiTheme.Bone);
            PlaceTopLeft(label.rectTransform, 20f, 0f, 480f, 52f);

            var track = Rect("Slider", row);
            PlaceTopLeft(track, 540f, 16f, 420f, 20f);
            var bg = Solid("Track", track, new Color32(0x46, 0x42, 0x40, 0xFF));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, 2f);

            var fillArea = Rect("Fill Area", track);
            Stretch(fillArea);
            var fill = Solid("Fill", fillArea, UiTheme.Amber);
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.sizeDelta = new Vector2(0f, 3f);

            var handleArea = Rect("Handle Slide Area", track);
            Stretch(handleArea);
            var handle = Solid("Handle", handleArea, UiTheme.Bone);
            handle.rectTransform.sizeDelta = new Vector2(6f, 22f);
            handle.raycastTarget = true;

            var slider = track.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            // Клик мимо тонкой линии тоже двигает ползунок.
            var trackHit = track.gameObject.AddComponent<Image>();
            trackHit.color = new Color(0f, 0f, 0f, 0f);

            var number = Label("Value", row, "", theme.sans, 24, UiTheme.Dim);
            PlaceTopLeft(number.rectTransform, 990f, 0f, 100f, 52f);
            Action<float> show = x => number.text = Mathf.RoundToInt(Mathf.InverseLerp(min, max, x) * 100f).ToString();
            show(value);
            slider.onValueChanged.AddListener(x => { show(x); onChange?.Invoke(x); });

            var view = track.gameObject.AddComponent<MenuItemView>();
            view.Init(label, null, sfx, theme);
            return slider;
        }

        /// <summary>Строка с флажком: квадрат, внутри тёплая метка, когда включено.</summary>
        public static Toggle ToggleRow(Transform parent, UiTheme theme, string caption, float y, bool value,
            Action<bool> onChange, AudioSource sfx)
        {
            var row = PlaceTopLeft(Rect("Row_" + caption, parent), LeftMargin - 20f, y, 1100f, 52f);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            var label = Label("Label", row, Spaced(caption), theme.sans, 26, UiTheme.Bone);
            PlaceTopLeft(label.rectTransform, 20f, 0f, 480f, 52f);

            var box = Solid("Box", row, UiTheme.Bone);
            PlaceTopLeft(box.rectTransform, 540f, 14f, 24f, 24f);
            var inner = Solid("Inner", box.transform, UiTheme.Base);
            Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(2f, 2f);
            inner.rectTransform.offsetMax = new Vector2(-2f, -2f);
            var check = Solid("Check", box.transform, UiTheme.Amber);
            Stretch(check.rectTransform);
            check.rectTransform.offsetMin = new Vector2(6f, 6f);
            check.rectTransform.offsetMax = new Vector2(-6f, -6f);

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = hit;
            toggle.graphic = check;
            toggle.SetIsOnWithoutNotify(value);
            toggle.onValueChanged.AddListener(v =>
            {
                if (sfx != null && theme.click != null) sfx.PlayOneShot(theme.click, 0.6f);
                onChange?.Invoke(v);
            });

            var view = row.gameObject.AddComponent<MenuItemView>();
            view.Init(label, null, sfx, theme);
            return toggle;
        }

        /// <summary>Вертикальная навигация стрелками/геймпадом по списку в заданном порядке.</summary>
        public static void ChainNavigation(params Selectable[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Find(items, i, -1),
                    selectOnDown = Find(items, i, +1),
                };
                // Ползунок крутится влево-вправо, поэтому лево/право у него остаются пустыми.
                items[i].navigation = nav;
            }
        }

        private static Selectable Find(Selectable[] items, int from, int step)
        {
            for (int k = 1; k < items.Length; k++)
            {
                int j = ((from + step * k) % items.Length + items.Length) % items.Length;
                if (items[j] != null && items[j].interactable) return items[j];
            }
            return null;
        }

        /// <summary>Фон экрана: картинка «cover» + затемнение слева + виньетка.</summary>
        public static RawImage Backdrop(Transform parent, Texture texture, float leftDarkness = 0.92f)
        {
            var root = Stretch(Rect("Backdrop", parent));
            Stretch(Solid("Base", root, UiTheme.Base).rectTransform);

            var raw = Stretch(Rect("Image", root)).gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = texture != null ? new Color(0.62f, 0.6f, 0.6f, 1f) : new Color(0f, 0f, 0f, 0f);
            raw.raycastTarget = false;
            if (texture != null)
            {
                var fitter = raw.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = (float)texture.width / Mathf.Max(1, texture.height);
            }

            var shade = Stretch(Rect("LeftShade", root)).gameObject.AddComponent<RawImage>();
            shade.texture = Gradients.Horizontal(leftDarkness);
            shade.raycastTarget = false;
            var vignette = Stretch(Rect("Vignette", root)).gameObject.AddComponent<RawImage>();
            vignette.texture = Gradients.Vignette();
            vignette.raycastTarget = false;
            return raw;
        }
    }

    /// <summary>Текстуры градиентов, создаются один раз в памяти.</summary>
    public static class Gradients
    {
        private static Texture2D horizontal;
        private static float horizontalDark = -1f;
        private static Texture2D vignette;

        /// <summary>Тёмный слева, прозрачный к правой трети.</summary>
        public static Texture2D Horizontal(float darkness)
        {
            if (horizontal != null && Mathf.Approximately(horizontalDark, darkness)) return horizontal;
            horizontalDark = darkness;
            const int w = 256;
            horizontal = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ui_left_shade" };
            var c = UiTheme.Base;
            for (int x = 0; x < w; x++)
            {
                float k = Mathf.Clamp01(1.15f - x / (w * 0.58f));
                horizontal.SetPixel(x, 0, new Color(c.r, c.g, c.b, darkness * Mathf.SmoothStep(0f, 1f, k)));
            }
            horizontal.Apply();
            return horizontal;
        }

        public static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int s = 128;
            vignette = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ui_vignette" };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x / (s - 1f) - 0.5f) * 2f;
                float dy = (y / (s - 1f) - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                vignette.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 0.85f, d - 0.45f)));
            }
            vignette.Apply();
            return vignette;
        }
    }
}
