using System;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.AI;

namespace DeepBelow.Enemy
{
    /// <summary>
    /// Процедурная анимация Слухача на скелете Listener.fbx (клип ходьбы в FBX почти неподвижен).
    /// Каждая кость направляется по оси Y в нужную сторону в координатах тела, поэтому не зависит
    /// от того, как кости повёрнуты в исходнике. Ступни прижимаются к полу сдвигом модели по высоте.
    /// Состояния: Idle — стоит и вслушивается, наклоняя голову; Investigate — крадётся;
    /// Chase — бежит, тянет руки; поймал — рывок вперёд.
    /// </summary>
    public class ListenerAnimator : MonoBehaviour
    {
        [Tooltip("ИИ Слухача; пусто — ищется у родителя.")]
        [SerializeField] private ListenerAI ai;
        [Tooltip("Корень модели (дочерний объект с Listener_Rig). Его высота подстраивается под ступни.")]
        [SerializeField] private Transform model;

        [Header("Шаг")]
        [SerializeField] private float strideLength = 1.1f;     // м на полный цикл
        [SerializeField] private float creepSwing = 22f;        // градусы маха бедра
        [SerializeField] private float chaseSwing = 32f;
        [SerializeField] private float kneeLift = 55f;

        [Header("Поза")]
        [SerializeField] private float idleLean = 24f;
        [SerializeField] private float creepLean = 34f;
        [SerializeField] private float chaseLean = 46f;
        [SerializeField] private float listenTilt = 32f;
        [SerializeField] private float twitchChance = 0.35f;    // рывков головы в секунду

        /// <summary>Фаза шага 0..1 (для звука шагов). Событие — касание пола левой (0) или правой (1) ногой.</summary>
        public float Phase => phase;
        public event Action<int> Footstep;

        private struct Bone
        {
            public Transform t;
            public Quaternion bindLocal;
        }

        private Bone pelvis, spine, chest, neck, head;
        private Bone clavL, armL, foreL, handL, clavR, armR, foreR, handR;
        private Bone thighL, shinL, footL, thighR, shinR, footR;
        private Quaternion footBindL, footBindR;   // поворот ступни относительно корня в позе «стоя»
        private float groundOffset;                  // высота ступни над корнем в позе «стоя»
        private Vector3 modelBindLocal;

        private NavMeshAgent agent;
        private Vector3 lastPos;
        private float phase;
        private float speedSmoothed;
        private float chaseBlend, listenBlend, lungeBlend;
        private float twitchUntil;
        private Vector3 twitchAngles;
        private float breath;
        private bool caught;
        private int lastFoot = -1;
        private bool ready;

        private void Awake()
        {
            if (ai == null) ai = GetComponentInParent<ListenerAI>();
            agent = ai != null ? ai.GetComponent<NavMeshAgent>() : GetComponentInParent<NavMeshAgent>();
            if (model == null) model = transform;
            ready = Bind();
            lastPos = transform.position;
        }

        private void OnEnable() => GameEvents.PlayerCaught += OnCaught;
        private void OnDisable() => GameEvents.PlayerCaught -= OnCaught;

        private void OnCaught(string _)
        {
            caught = true;
            lungeBlend = 0f;
        }

        /// <summary>Найти кости и запомнить позу «стоя». false — скелета нет.</summary>
        public bool Bind()
        {
            Transform rig = Find(model, "Listener_Rig");
            if (rig == null) { Debug.LogError("[ListenerAnimator] нет Listener_Rig"); return false; }
            pelvis = B(rig, "Pelvis"); spine = B(rig, "Spine"); chest = B(rig, "Chest");
            neck = B(rig, "Neck"); head = B(rig, "Head");
            clavL = B(rig, "Clavicle.L"); armL = B(rig, "UpperArm.L"); foreL = B(rig, "Forearm.L"); handL = B(rig, "Hand.L");
            clavR = B(rig, "Clavicle.R"); armR = B(rig, "UpperArm.R"); foreR = B(rig, "Forearm.R"); handR = B(rig, "Hand.R");
            thighL = B(rig, "Thigh.L"); shinL = B(rig, "Shin.L"); footL = B(rig, "Foot.L");
            thighR = B(rig, "Thigh.R"); shinR = B(rig, "Shin.R"); footR = B(rig, "Foot.R");
            if (pelvis.t == null || head.t == null || footL.t == null || footR.t == null) return false;
            modelBindLocal = model.localPosition;

            // В исходнике поза шага: одна ступня на носке, другая на пятке. Носок стопы — ось -right кости;
            // доворачиваем, чтобы носок лёг горизонтально, и запоминаем это как «плоскую стопу».
            footBindL = FlatFoot(footL.t);
            footBindR = FlatFoot(footR.t);

            // Поза «стоя» без шага: замеряем, где ступни относительно корня.
            Pose(0f, 0f, 0f, 0f, 0f, 0f, 0f, Vector3.zero, false);
            groundOffset = Mathf.Min(LocalY(footL.t.position), LocalY(footR.t.position));
            Restore();
            return true;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Скорость — по реальному смещению (агент или что угодно двигает корень).
            Vector3 delta = transform.position - lastPos;
            lastPos = transform.position;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            speedSmoothed = Mathf.Lerp(speedSmoothed, speed, 1f - Mathf.Exp(-8f * dt));

            ListenerState state = ai != null ? ai.State : ListenerState.Idle;
            bool chasing = state == ListenerState.Chase;
            bool standing = speedSmoothed < 0.25f;
            chaseBlend = Mathf.MoveTowards(chaseBlend, chasing ? 1f : 0f, dt * 2.5f);
            listenBlend = Mathf.MoveTowards(listenBlend, standing && !chasing ? 1f : 0f, dt * 1.5f);
            if (caught) lungeBlend = Mathf.MoveTowards(lungeBlend, 1f, dt * 6f);

            phase = Mathf.Repeat(phase + speedSmoothed * dt / strideLength, 1f);
            int foot = phase < 0.5f ? 0 : 1;
            if (foot != lastFoot && speedSmoothed > 0.3f) Footstep?.Invoke(foot);
            lastFoot = foot;

            float gait = Mathf.Clamp01(speedSmoothed / 1.2f);
            float swing = Mathf.Lerp(creepSwing, chaseSwing, chaseBlend) * gait;
            float lean = Mathf.Lerp(Mathf.Lerp(idleLean, creepLean, gait), chaseLean, chaseBlend);
            float reach = Mathf.Lerp(15f, 50f, chaseBlend);
            breath += dt * Mathf.Lerp(0.35f, 1.4f, chaseBlend);

            // Рывки головы: слепой ловит звук.
            float twitchRate = twitchChance * (1f + 2f * listenBlend);
            if (Time.time > twitchUntil && UnityEngine.Random.value < twitchRate * dt)
            {
                twitchUntil = Time.time + UnityEngine.Random.Range(0.25f, 0.7f);
                twitchAngles = new Vector3(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(-35f, 35f), UnityEngine.Random.Range(-20f, 20f));
            }
            Vector3 twitch = Time.time < twitchUntil ? twitchAngles : Vector3.zero;

            float tilt = listenTilt * listenBlend * Mathf.Sin(Time.time * 0.6f);
            Pose(phase * Mathf.PI * 2f, swing, lean, reach, tilt, Mathf.Sin(breath * Mathf.PI * 2f), lungeBlend, twitch, true);

            Ground();
        }

        /// <summary>Поставить ниже стоящую ступню на пол.</summary>
        public void Ground()
        {
            float lowest = Mathf.Min(LocalY(footL.t.position), LocalY(footR.t.position));
            model.localPosition = modelBindLocal + Vector3.up * (groundOffset - lowest);
        }

        /// <summary>Для настройки из редактора: задать корень модели и найти кости.</summary>
        public bool Setup(Transform modelRoot)
        {
            model = modelRoot;
            ready = Bind();
            return ready;
        }

        /// <summary>Поставить позу. Можно звать в редакторе для проверки.</summary>
        public void Pose(float cycle, float swing, float lean, float reach, float tilt, float breathe, float lunge, Vector3 twitch, bool jitter)
        {
            Restore();
            Vector3 R = transform.right, U = transform.up, F = transform.forward;
            Vector3 Dir(float forwardDeg, float sideDeg, Vector3 baseDir)
            {
                Quaternion q = Quaternion.AngleAxis(forwardDeg, R) * Quaternion.AngleAxis(sideDeg, F);
                return q * baseDir;
            }
            Vector3 down = -U;

            // --- корпус: сгорбленный, грудь вперёд, дыхание ---
            lean += lunge * 20f;
            Aim(pelvis, Dir(lean * 0.25f, 0f, U));
            Aim(spine, Dir(lean * 0.6f + breathe * 1.5f, 0f, U));
            Aim(chest, Dir(lean + breathe * 3f, 0f, U));
            Aim(neck, Dir(lean * 1.3f + 20f, 0f, U));
            // Голова: смотрит вперёд-вниз, наклон «вслушивается», рывки.
            float headPitch = lean * 0.9f + 5f + twitch.x - lunge * 25f;
            Aim(head, Dir(headPitch, tilt + twitch.z, U));
            if (twitch.y != 0f) head.t.rotation = Quaternion.AngleAxis(twitch.y, U) * head.t.rotation;

            // --- ноги ---
            float sL = swing * Mathf.Sin(cycle);
            float sR = -sL;
            float kL = 8f + kneeLift * Mathf.Max(0f, Mathf.Cos(cycle)) * (swing > 1f ? 1f : 0f);
            float kR = 8f + kneeLift * Mathf.Max(0f, -Mathf.Cos(cycle)) * (swing > 1f ? 1f : 0f);
            Leg(thighL, shinL, footL, footBindL, sL, kL, 4f, R, F, down);
            Leg(thighR, shinR, footR, footBindR, sR, kR, -4f, R, F, down);

            // --- руки: висят вперёд, в погоне тянутся к жертве ---
            float armSwing = swing * 0.6f;
            float jit = jitter ? Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 8f - 4f : 0f;
            float armBase = reach + lean * 0.4f + lunge * 30f;
            Arm(armL, foreL, handL, Mathf.Min(85f, armBase + armSwing * Mathf.Sin(cycle + Mathf.PI) + jit), 10f, R, F, down);
            Arm(armR, foreR, handR, Mathf.Min(85f, armBase + armSwing * Mathf.Sin(cycle) - jit), -10f, R, F, down);
        }

        private void Leg(Bone thigh, Bone shin, Bone foot, Quaternion footBind, float swingDeg, float kneeDeg, float splay, Vector3 R, Vector3 F, Vector3 down)
        {
            Vector3 thighDir = Quaternion.AngleAxis(-swingDeg, R) * Quaternion.AngleAxis(splay, F) * down;
            Aim(thigh, thighDir);
            Vector3 shinDir = Quaternion.AngleAxis(-(swingDeg - kneeDeg), R) * Quaternion.AngleAxis(splay * 0.5f, F) * down;
            Aim(shin, shinDir);
            if (foot.t != null)
            {
                float toe = Mathf.Clamp(swingDeg - kneeDeg, -30f, 30f) * 0.4f;
                foot.t.rotation = Quaternion.AngleAxis(-toe, R) * transform.rotation * footBind;
            }
        }

        private void Arm(Bone upper, Bone fore, Bone hand, float forwardDeg, float sideDeg, Vector3 R, Vector3 F, Vector3 down)
        {
            Vector3 upDir = Quaternion.AngleAxis(-forwardDeg, R) * Quaternion.AngleAxis(sideDeg, F) * down;
            Aim(upper, upDir);
            Vector3 foreDir = Quaternion.AngleAxis(-(forwardDeg + 25f), R) * Quaternion.AngleAxis(sideDeg * 0.3f, F) * down;
            Aim(fore, foreDir);
            Aim(hand, Quaternion.AngleAxis(-(forwardDeg + 35f), R) * down);
        }

        private static void Aim(Bone b, Vector3 dir)
        {
            if (b.t == null) return;
            b.t.rotation = Quaternion.FromToRotation(b.t.up, dir) * b.t.rotation;
        }

        private void Restore()
        {
            foreach (var b in new[] { pelvis, spine, chest, neck, head, clavL, armL, foreL, handL, clavR, armR, foreR, handR, thighL, shinL, footL, thighR, shinR, footR })
                if (b.t != null) b.t.localRotation = b.bindLocal;
            model.localPosition = modelBindLocal;
        }

        private Quaternion FlatFoot(Transform foot)
        {
            Quaternion local = Quaternion.Inverse(transform.rotation) * foot.rotation;
            Vector3 toe = local * Vector3.left;
            Vector3 flat = new Vector3(toe.x, 0f, toe.z);
            if (flat.sqrMagnitude < 1e-4f) return local;
            return Quaternion.FromToRotation(toe, flat.normalized) * local;
        }

        private float LocalY(Vector3 world) => transform.InverseTransformPoint(world).y;

        private static Bone B(Transform root, string name)
        {
            var t = Find(root, name);
            return new Bone { t = t, bindLocal = t != null ? t.localRotation : Quaternion.identity };
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
