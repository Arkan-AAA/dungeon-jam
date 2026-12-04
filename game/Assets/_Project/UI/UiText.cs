using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Ставит в Text строку из ui.json по ключу.</summary>
    [RequireComponent(typeof(Text))]
    public class UiText : MonoBehaviour
    {
        [SerializeField] private string key;

        public string Key { get => key; set { key = value; Apply(); } }

        private void Awake() => Apply();

        private void Apply()
        {
            var text = GetComponent<Text>();
            if (text != null && !string.IsNullOrEmpty(key)) text.text = UiStrings.Get(key);
        }
    }
}
