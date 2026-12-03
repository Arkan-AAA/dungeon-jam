using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Пролог: пять карточек, стрелки, Esc — пропустить.</summary>
    public class IntroCardsUI : MonoBehaviour
    {
        [SerializeField] private Text body;
        [SerializeField] private Text counter;
        [SerializeField] private Image background;
        [SerializeField] private Sprite[] backgrounds;
        [SerializeField] private string nextScene = "SC_Zone1_Mine";
        [SerializeField] private string[] pages;

        private int index;

        private void Awake()
        {
            if (pages == null || pages.Length == 0)
                pages = new[] { "Пролог не заполнен." };
            Show(0);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                kb.enterKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Prev();
            else if (kb.escapeKey.wasPressedThisFrame) Skip();
        }

        public void Next()
        {
            if (index >= pages.Length - 1) { Skip(); return; }
            Show(index + 1);
        }

        public void Prev()
        {
            if (index > 0) Show(index - 1);
        }

        public void Skip()
        {
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else Debug.LogError($"[Intro] сцена {nextScene} не в Build Settings");
        }

        private void Show(int i)
        {
            index = Mathf.Clamp(i, 0, pages.Length - 1);
            if (body != null) body.text = pages[index];
            if (background != null && backgrounds != null && index < backgrounds.Length)
            {
                background.sprite = backgrounds[index];
                background.color = Color.white;
            }
            if (counter != null) counter.text = $"{index + 1} / {pages.Length}";
        }
    }
}
