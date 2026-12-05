using System;
using DeepBelow.Core;
using DeepBelow.Enemy;
using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Когда показывать призрак Кайрата.
    /// Подсказка: заговорил Голос (источник реплик VoiceDirector играет клип с id из списка) —
    /// призрак проявляется впереди игрока на пути к цели реплики и показывает туда рукой.
    /// Пугалка: изредка (не чаще раза в minScareInterval) резко возникает сбоку в темноте.
    /// Не во время погони Слухача, не поверх реплики, не после выбора финала.
    /// API VoiceDirector не трогаем: смотрим только на его AudioSource.
    /// </summary>
    public class AlibiGhostDirector : MonoBehaviour
    {
        [Serializable]
        public class Hint
        {
            public string voiceId;
            [Tooltip("Куда показывает. Пусто — просто стоит и смотрит на игрока.")]
            public Transform target;
        }

        [SerializeField] private AlibiGhost ghost;
        [Tooltip("AudioSource, в котором VoiceDirector играет реплики.")]
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private Hint[] hints;

        [Header("Подсказка")]
        [SerializeField] private float hintMinSeconds = 2.5f;
        [SerializeField] private float hintMaxSeconds = 16f;
        [SerializeField] private float hintDistance = 6f;

        [Header("Пугалки")]
        [SerializeField] private bool scares = true;
        [SerializeField] private float minScareInterval = 40f;
        [SerializeField] private float maxScareInterval = 75f;
        [Tooltip("Первая пугалка не раньше, чем через столько секунд после входа в зону.")]
        [SerializeField] private float firstScareDelay = 35f;

        private Transform player;
        private ListenerAI listener;
        private AudioClip lastClip;
        private float nextScareAt;
        private float lastGhostAt = -999f;

        /// <summary>Для тестов.</summary>
        public int HintsShown { get; private set; }
        public int ScaresShown { get; private set; }
        public float NextScareAt { get => nextScareAt; set => nextScareAt = value; }

        private void Start()
        {
            listener = FindFirstObjectByType<ListenerAI>();
            if (voiceSource == null)
            {
                // Сцену могли пересобрать: VoiceDirector и его AudioSource живут на одном объекте (WireAudio).
                var vd = FindFirstObjectByType<DeepBelow.Narrative.VoiceDirector>();
                if (vd != null) voiceSource = vd.GetComponent<AudioSource>();
            }
            nextScareAt = Time.time + firstScareDelay + UnityEngine.Random.Range(0f, 15f);
        }

        private void Update()
        {
            if (ghost == null) return;
            if (player == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                player = cam.transform;
            }
            if (EndingManager.ChosenEnding != null) { ghost.Hide(); return; }
            bool chase = listener != null && listener.State == ListenerState.Chase;
            if (chase && ghost.Visible) ghost.Hide();

            // --- подсказка вместе с репликой ---
            AudioClip clip = voiceSource != null && voiceSource.isPlaying ? voiceSource.clip : null;
            if (clip != null && clip != lastClip && !chase)
            {
                Hint hint = Find(clip.name);
                if (hint != null) ShowHint(hint, clip.length);
            }
            lastClip = clip;

            // --- пугалка ---
            if (!scares || chase || clip != null || ghost.Visible) return;
            if (Time.time < nextScareAt || Time.time - lastGhostAt < minScareInterval) return;
            if (TryScareSpot(out Vector3 spot))
            {
                ghost.Scare(spot, player);
                ScaresShown++;
                lastGhostAt = Time.time;
                nextScareAt = Time.time + UnityEngine.Random.Range(minScareInterval, maxScareInterval);
            }
            else nextScareAt = Time.time + 0.7f;   // места нет — попробуем чуть позже
        }

        private Hint Find(string clipName)
        {
            if (hints == null) return null;
            foreach (Hint h in hints)
                if (h != null && !string.IsNullOrEmpty(h.voiceId) && clipName.StartsWith(h.voiceId, StringComparison.Ordinal)) return h;
            return null;
        }

        private void ShowHint(Hint hint, float clipLength)
        {
            Vector3 eye = player.position;
            Vector3 dir = hint.target != null ? hint.target.position - eye : player.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = player.forward;
            dir.Normalize();
            float dist = hint.target != null
                ? Mathf.Clamp(Vector3.Distance(Flat(eye), Flat(hint.target.position)) * 0.6f, 3.6f, hintDistance)
                : hintDistance * 0.8f;
            if (!FindSpot(eye, dir, dist, 35f, out Vector3 spot)) return;
            // Стоит всю реплику и тает сразу после неё.
            float seconds = Mathf.Clamp(clipLength - voiceSource.time + 0.2f, hintMinSeconds, hintMaxSeconds);
            ghost.ShowHint(spot, hint.target != null ? hint.target.position : (Vector3?)null, seconds, player, voiceSource);
            HintsShown++;
            lastGhostAt = Time.time;
        }

        private bool TryScareSpot(out Vector3 spot)
        {
            // Сбоку от взгляда, на краю луча фонаря.
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Vector3 fwd = player.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) { spot = default; return false; }
            Vector3 dir = Quaternion.Euler(0f, side * UnityEngine.Random.Range(18f, 30f), 0f) * fwd.normalized;
            return FindSpot(player.position, dir, UnityEngine.Random.Range(4.5f, 7f), 20f, out spot);
        }

        /// <summary>Точка на полу, свободная под рост и видимая игроку, на расстоянии ~dist по направлению dir (с поиском по углу).</summary>
        private bool FindSpot(Vector3 eye, Vector3 dir, float dist, float spread, out Vector3 spot)
        {
            float[] angles = { 0f, 12f, -12f, spread, -spread };
            float[] scales = { 1f, 0.75f, 0.55f };
            foreach (float s in scales)
            foreach (float a in angles)
            {
                Vector3 p = eye + Quaternion.Euler(0f, a, 0f) * dir * dist * s;
                // Пол под точкой (навмеш есть не во всех зонах — ищем лучом).
                if (!Physics.Raycast(new Vector3(p.x, eye.y + 0.2f, p.z), Vector3.down, out RaycastHit floor, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (floor.normal.y < 0.7f) continue;
                Vector3 feet = floor.point;
                if (Vector3.Distance(Flat(feet), Flat(eye)) < 3.4f) continue;
                // Место под рост и видно игроку.
                if (Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.6f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 chest = feet + Vector3.up * 1.3f;
                if (Physics.Linecast(eye, chest, ~0, QueryTriggerInteraction.Ignore)) continue;
                spot = feet;
                return true;
            }
            spot = default;
            return false;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
