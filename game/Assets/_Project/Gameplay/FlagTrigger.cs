using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Ставит флаг, когда игрок входит в зону. Срабатывает один раз.
    /// Пример: вход в галерею, flagId = "met_listener" (TASK-074).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class FlagTrigger : MonoBehaviour
    {
        [SerializeField] private string flagId = "met_listener";

        private bool triggered;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || other.GetComponentInParent<PlayerMotor>() == null) return;
            triggered = true;
            if (string.IsNullOrEmpty(flagId))
            {
                Debug.LogError("[FlagTrigger] не задан flagId", this);
                return;
            }
            GameState.SetFlag(flagId);
        }
    }
}
