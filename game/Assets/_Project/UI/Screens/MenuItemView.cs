using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Вид пункта меню: при наведении мышью пункт становится выбранным (одна подсветка на экран),
    /// выбранный — тёплый цвет, черта слева и сдвиг текста. Анимация на unscaled-времени, работает на паузе.
    /// </summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, ISubmitHandler, IPointerClickHandler
    {
        private Text label;
        private Image dash;
        private AudioSource sfx;
        private UiTheme theme;
        private Selectable selectable;
        private bool selected;
        private float k;
        private float baseX;

        public void Init(Text label, Image dash, AudioSource sfx, UiTheme theme)
        {
            this.label = label;
            this.dash = dash;
            this.sfx = sfx;
            this.theme = theme;
            selectable = GetComponent<Selectable>();
            if (label != null) baseX = label.rectTransform.offsetMin.x;
            Apply();
        }

        private void OnEnable()
        {
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            k = selected ? 1f : 0f;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (selectable == null || !selectable.IsInteractable() || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!selected && sfx != null && theme != null && theme.hover != null) sfx.PlayOneShot(theme.hover, 0.5f);
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData) => selected = false;

        public void OnSubmit(BaseEventData eventData) => Click();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (selectable is Button) Click();
        }

        private void Click()
        {
            if (selectable is Button && selectable.IsInteractable() && sfx != null && theme != null && theme.click != null)
                sfx.PlayOneShot(theme.click, 0.7f);
        }

        private void Update()
        {
            float target = selected ? 1f : 0f;
            if (Mathf.Approximately(k, target)) return;
            k = Mathf.MoveTowards(k, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        private void Apply()
        {
            bool on = selectable == null || selectable.IsInteractable();
            if (label != null)
            {
                label.color = on ? Color.Lerp(UiTheme.Bone, UiTheme.Amber, k) : UiTheme.Disabled;
                if (dash != null)
                {
                    var r = label.rectTransform;
                    r.offsetMin = new Vector2(baseX + 44f * k, r.offsetMin.y);
                }
            }
            if (dash != null)
            {
                dash.color = new Color(UiTheme.Amber.r, UiTheme.Amber.g, UiTheme.Amber.b, k);
                dash.rectTransform.sizeDelta = new Vector2(28f * k, 2f);
            }
        }

        /// <summary>Перерисовать после смены interactable (например, «Продолжить» без сохранения).</summary>
        public void Refresh() => Apply();
    }
}
