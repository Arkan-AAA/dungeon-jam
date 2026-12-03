using System;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.AI;

namespace DeepBelow.Enemy
{
    public enum ListenerState
    {
        Idle,
        Investigate,
        Chase,
    }

    /// <summary>
    /// Слухач (ADR-008): слепой, идёт только на звук. Idle → Investigate → Chase (TECH §5).
    /// Investigate — на любой услышанный шум; Chase — если, уже проверяя шум, услышал игрока.
    /// Догнал — GameEvents.PlayerCaught, дальше работает CatchRespawner.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ListenerAI : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private NoiseEmitter playerEmitter;
        [Tooltip("Остальные источники, которые он слышит: двери галереи и т.п.")]
        [SerializeField] private NoiseEmitter[] worldEmitters;

        [Header("Скорость, м/с")]
        [SerializeField] private float investigateSpeed = 3.6f;
        [SerializeField] private float chaseSpeed = 4.4f;

        [Header("Поведение")]
        [SerializeField] private float hearingInterval = 0.1f;
        [Tooltip("Сколько секунд погони без звука игрока, прежде чем он вернётся к проверке.")]
        [SerializeField] private float loseChaseAfter = 3f;
        [Tooltip("Сколько стоит и слушает на месте шума, прежде чем вернуться.")]
        [SerializeField] private float listenAtPointTime = 3f;
        [SerializeField] private float catchDistance = 1.2f;
        [Tooltip("Повторный звук игрока раньше этого срока после начала проверки погоню не запускает: один шаг — ещё не цель.")]
        [SerializeField] private float chaseConfirmTime = 1.5f;

        private NavMeshAgent agent;
        private Vector3 home;
        private Vector3 target;
        private float nextHearing;
        private float lastHeardPlayer;
        private float arrivedAt = -1f;
        private float investigateStartedAt;
        private bool caught;

        public ListenerState State { get; private set; } = ListenerState.Idle;

        /// <summary>Для звука и анимации (AI-2/AI-3).</summary>
        public event Action<ListenerState> StateChanged;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            home = transform.position;
        }

        private void Update()
        {
            if (caught) return;

            if (Time.time >= nextHearing)
            {
                nextHearing = Time.time + hearingInterval;
                Listen();
            }

            switch (State)
            {
                case ListenerState.Chase:
                    if (player != null) agent.SetDestination(player.position);
                    if (Time.time - lastHeardPlayer > loseChaseAfter) SetState(ListenerState.Investigate, target);
                    break;
                case ListenerState.Investigate:
                    UpdateInvestigate();
                    break;
            }

            if (State != ListenerState.Idle && player != null &&
                (player.position - transform.position).sqrMagnitude <= catchDistance * catchDistance)
            {
                Catch();
            }
        }

        private void Listen()
        {
            Vector3 here = transform.position;
            if (playerEmitter != null && playerEmitter.IsAudibleFrom(here))
            {
                lastHeardPlayer = Time.time;
                target = playerEmitter.transform.position;
                // Первый звук — проверить; звук во время проверки (не сразу) или погони — гнаться.
                bool confirmed = State == ListenerState.Chase ||
                                 (State == ListenerState.Investigate && Time.time - investigateStartedAt >= chaseConfirmTime);
                SetState(confirmed ? ListenerState.Chase : ListenerState.Investigate, target);
                return;
            }
            if (State == ListenerState.Chase || worldEmitters == null) return;

            NoiseEmitter loudest = null;
            float best = 0f;
            foreach (var emitter in worldEmitters)
            {
                if (emitter == null || !emitter.IsAudibleFrom(here)) continue;
                if (emitter.Level > best)
                {
                    best = emitter.Level;
                    loudest = emitter;
                }
            }
            if (loudest != null) SetState(ListenerState.Investigate, loudest.transform.position);
        }

        private void UpdateInvestigate()
        {
            if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.1f)
            {
                arrivedAt = -1f;
                return;
            }
            if (arrivedAt < 0f) arrivedAt = Time.time;
            if (Time.time - arrivedAt >= listenAtPointTime) SetState(ListenerState.Idle, home);
        }

        private void SetState(ListenerState next, Vector3 destination)
        {
            target = destination;
            agent.speed = next == ListenerState.Chase ? chaseSpeed : investigateSpeed;
            agent.SetDestination(destination);
            if (next != ListenerState.Investigate) arrivedAt = -1f;
            if (next == State) return;
            State = next;
            arrivedAt = -1f;
            if (next == ListenerState.Investigate) investigateStartedAt = Time.time;
            StateChanged?.Invoke(State);
        }

        private void Catch()
        {
            caught = true;
            agent.isStopped = true;
            GameEvents.RaisePlayerCaught(SaveSystem.Checkpoint);
        }
    }
}
