using UnityEngine;

namespace DeepBelow.Core
{
    /// <summary>
    /// Чекпоинт зоны: триггер сохраняет игру, а при загрузке сцены с этим чекпоинтом
    /// игрок ставится в spawnPoint (TECH §7.1, правило 1).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "cp_";
        [SerializeField] private string zone = "z2";
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private CharacterController player;

        public string Id => checkpointId;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            if (SaveSystem.Checkpoint != checkpointId || player == null) return;
            Transform spawn = spawnPoint != null ? spawnPoint : transform;
            // CharacterController перезаписывает позицию, пока включён.
            player.enabled = false;
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            player.enabled = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (player == null || other != player) return;
            if (SaveSystem.Checkpoint == checkpointId) return;
            GameState.Zone = zone;
            SaveSystem.Save(checkpointId);
        }
    }
}
