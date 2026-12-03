using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Заглушка финала демо-среза: надпись и освобождение курсора.</summary>
    public static class DemoEndUI
    {
        public static void Show()
        {
            UiOverlay.Current?.ShowSubtitle("КОНЕЦ ДЕМО\nEsc — выход", 999f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
