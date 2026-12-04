using System.Collections.Generic;
using DeepBelow.Core;
using DeepBelow.Enemy;
using DeepBelow.Gameplay;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Три привычки игрока → три реакции (TASK-034). Текстов здесь нет (ADR-002):
    /// что именно происходит, вешается на UnityEvent в сцене (реплика, свет, гул).
    /// Фонарик — частые переключения; бег — громкий шум дольше N секунд;
    /// чтение — разные прочитанные документы (флаги read_*).
    /// </summary>
    public class ArchiveReactor : MonoBehaviour
    {
        private static readonly string[] KnownReadFlags =
        {
            "read_note_1", "read_note_2", "read_journal", "read_protocol"
        };

        [Header("Источники на игроке")]
        [SerializeField] private Flashlight flashlight;
        [SerializeField] private NoiseEmitter noise;

        [Header("Пороги")]
        [Tooltip("Сколько раз переключить фонарик, чтобы сработала реакция.")]
        [SerializeField] private int flashlightToggles = 3;
        [Tooltip("Уровень шума, который считаем бегом (у бега 2.5).")]
        [SerializeField] private float runNoise = 2f;
        [Tooltip("Сколько секунд подряд шуметь бегом.")]
        [SerializeField] private float runSeconds = 1.5f;
        [Tooltip("Сколько разных документов прочитать.")]
        [SerializeField] private int readFlags = 2;

        [Header("Реакции (каждая срабатывает один раз)")]
        [SerializeField] private UnityEvent onFlashlight;
        [SerializeField] private UnityEvent onRun;
        [SerializeField] private UnityEvent onRead;

        private readonly HashSet<string> readSeen = new HashSet<string>();
        private bool flashlightDone;
        private bool runDone;
        private bool readDone;
        private bool toggleSeeded;
        private bool wasOn;
        private int toggles;
        private float loudTime;

        private void OnEnable()
        {
            // После загрузки сейва часть документов уже прочитана, событий не будет.
            foreach (string id in KnownReadFlags)
            {
                if (GameState.HasFlag(id)) readSeen.Add(id);
            }
            CheckRead();
            GameEvents.FlagSet += OnFlagSet;
        }

        private void OnDisable()
        {
            GameEvents.FlagSet -= OnFlagSet;
        }

        private void Update()
        {
            TrackFlashlight();
            TrackRun();
        }

        private void TrackFlashlight()
        {
            if (flashlight == null || flashlightDone) return;
            bool on = flashlight.IsOn;
            if (!toggleSeeded)
            {
                // Первый кадр — не переключение: запоминаем исходное состояние.
                wasOn = on;
                toggleSeeded = true;
                return;
            }
            if (on == wasOn) return;
            wasOn = on;
            toggles++;
            if (toggles >= flashlightToggles) Fire(ref flashlightDone, onFlashlight);
        }

        private void TrackRun()
        {
            if (noise == null || runDone) return;
            loudTime = noise.Level >= runNoise ? loudTime + Time.deltaTime : 0f;
            if (loudTime >= runSeconds) Fire(ref runDone, onRun);
        }

        private void OnFlagSet(string id)
        {
            if (readDone || string.IsNullOrEmpty(id) || !id.StartsWith("read_")) return;
            readSeen.Add(id);
            CheckRead();
        }

        private void CheckRead()
        {
            if (readDone || readSeen.Count < readFlags) return;
            Fire(ref readDone, onRead);
        }

        private static void Fire(ref bool done, UnityEvent reaction)
        {
            done = true;
            reaction?.Invoke();
        }
    }
}
