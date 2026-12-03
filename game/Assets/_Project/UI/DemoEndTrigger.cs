using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Конец демо-среза: игрок прошёл дверь.</summary>
    public class DemoEndTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) DemoEndUI.Show();
        }
    }
}
