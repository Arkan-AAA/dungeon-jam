using DeepBelow.Audio;
using UnityEngine;

namespace DeepBelow.Enemy
{
    /// <summary>
    /// Звук Слухача. Слепой охотник слышен раньше, чем виден:
    /// гул издалека, щелчки-эхолокация, когда он вслушивается, хрип вблизи,
    /// у игрока стучит сердце тем чаще, чем он ближе. Сорвался в погоню — визг и mus_pursuit;
    /// потерял — музыка возвращается к прежней. Поймал — погоня звучит до перезагрузки сцены.
    /// Источники 3D, громкость растёт с приближением (линейное затухание до maxDistance).
    /// </summary>
    public class ListenerAudio : MonoBehaviour
    {
        [SerializeField] private ListenerAI ai;
        [SerializeField] private ListenerAnimator animator;

        [Header("Клипы (tools/audio/listener_sfx.py)")]
        [SerializeField] private AudioClip drone;
        [SerializeField] private AudioClip breath;
        [SerializeField] private AudioClip clicks;
        [SerializeField] private AudioClip shriek;
        [SerializeField] private AudioClip step;
        [SerializeField] private AudioClip heartbeat;

        [Header("Слышимость, м")]
        [SerializeField] private float droneRange = 30f;
        [SerializeField] private float breathRange = 12f;
        [SerializeField] private float clicksRange = 20f;
        [SerializeField] private float heartbeatRange = 14f;

        [Header("Громкость")]
        [SerializeField] private float droneVolume = 0.55f;
        [SerializeField] private float breathVolume = 0.7f;
        [SerializeField] private float clicksVolume = 0.5f;
        [SerializeField] private float shriekVolume = 1f;
        [SerializeField] private float stepVolume = 0.6f;
        [SerializeField] private float heartbeatVolume = 0.45f;

        [Header("Музыка погони")]
        [SerializeField] private string pursuitTrack = "mus_pursuit";
        [Tooltip("Сколько секунд без погони, прежде чем музыка вернётся.")]
        [SerializeField] private float pursuitRelease = 3f;
        [SerializeField] private float shriekCooldown = 6f;

        private AudioSource droneSrc, breathSrc, clicksSrc, fxSrc, heartSrc;
        private Transform listener;
        private MusicDirector music;
        private string musicBefore;
        private bool pursuitOn;
        private float lastChaseAt = -999f;
        private float lastShriekAt = -999f;
        private float chase;

        /// <summary>Для тестов: громкость, с которой игрок сейчас слышит гул/хрип/сердце (0..1).</summary>
        public float Proximity { get; private set; }

        private void Awake()
        {
            if (ai == null) ai = GetComponentInParent<ListenerAI>();
            if (animator == null) animator = GetComponentInChildren<ListenerAnimator>();
            droneSrc = Loop3D("Drone", drone, droneRange, 2f);
            breathSrc = Loop3D("Breath", breath, breathRange, 1f);
            clicksSrc = Loop3D("Clicks", clicks, clicksRange, 1.5f);
            fxSrc = Make3D("Fx", clicksRange * 1.5f, 1.5f);
            heartSrc = gameObject.AddComponent<AudioSource>();
            heartSrc.playOnAwake = false;
            heartSrc.loop = true;
            heartSrc.spatialBlend = 0f;
            heartSrc.clip = heartbeat;
            heartSrc.volume = 0f;
        }

        private void OnEnable()
        {
            if (ai != null) ai.StateChanged += OnState;
            if (animator != null) animator.Footstep += OnFootstep;
        }

        private void OnDisable()
        {
            if (ai != null) ai.StateChanged -= OnState;
            if (animator != null) animator.Footstep -= OnFootstep;
            ReleasePursuit();
        }

        private void Start()
        {
            foreach (AudioSource s in new[] { droneSrc, breathSrc, clicksSrc, heartSrc })
            {
                if (s == null || s.clip == null) continue;
                s.time = Random.Range(0f, s.clip.length * 0.9f);   // чтобы петли не совпадали
                s.Play();
            }
        }

        private void Update()
        {
            if (listener == null || !listener.gameObject.activeInHierarchy)
            {
                var l = FindFirstObjectByType<AudioListener>();
                listener = l != null ? l.transform : null;
            }

            float dt = Time.deltaTime;
            ListenerState state = ai != null ? ai.State : ListenerState.Idle;
            bool chasing = state == ListenerState.Chase;
            chase = Mathf.MoveTowards(chase, chasing ? 1f : 0f, dt * 2f);
            if (chasing) lastChaseAt = Time.time;

            // Слушает — щёлкает; идёт на звук — реже; в погоне щелчки тонут в хрипе.
            float clicksMix = state == ListenerState.Idle ? 1f : state == ListenerState.Investigate ? 0.6f : 0.2f;
            Fade(droneSrc, droneVolume * Mathf.Lerp(1f, 1.25f, chase), dt);
            Fade(breathSrc, breathVolume * Mathf.Lerp(0.7f, 1f, chase), dt);
            Fade(clicksSrc, clicksVolume * clicksMix, dt);
            if (breathSrc != null) breathSrc.pitch = Mathf.Lerp(1f, 1.35f, chase);

            float dist = listener != null ? Vector3.Distance(listener.position, transform.position) : float.MaxValue;
            Proximity = Mathf.Clamp01(1f - dist / heartbeatRange);
            if (heartSrc != null)
            {
                float k = Proximity * Proximity;
                heartSrc.volume = Mathf.MoveTowards(heartSrc.volume, heartbeatVolume * Mathf.Max(k, chase * 0.6f), dt);
                heartSrc.pitch = Mathf.Lerp(0.8f, 1.7f, Mathf.Max(k, chase));
            }

            if (pursuitOn && Time.time - lastChaseAt > pursuitRelease) ReleasePursuit();
        }

        private void OnState(ListenerState s)
        {
            if (s != ListenerState.Chase) return;
            if (shriek != null && Time.time - lastShriekAt > shriekCooldown)
            {
                lastShriekAt = Time.time;
                fxSrc.pitch = Random.Range(0.92f, 1.06f);
                fxSrc.PlayOneShot(shriek, shriekVolume);
            }
            StartPursuit();
        }

        private void OnFootstep(int foot)
        {
            if (step == null || fxSrc == null) return;
            fxSrc.pitch = Random.Range(0.85f, 1.1f);
            fxSrc.PlayOneShot(step, stepVolume * Mathf.Lerp(0.6f, 1f, chase));
        }

        private void StartPursuit()
        {
            if (pursuitOn) return;
            music = PickMusic();
            if (music == null) return;
            musicBefore = music.PlayingId;
            music.Play(pursuitTrack, 0.8f);
            pursuitOn = true;
        }

        private void ReleasePursuit()
        {
            if (!pursuitOn) return;
            pursuitOn = false;
            if (music == null || !music.isActiveAndEnabled) return;   // сцена выгружается
            if (!string.IsNullOrEmpty(musicBefore) && music.HasTrack(musicBefore)) music.Play(musicBefore, 3f);
            else music.Stop();
        }

        /// <summary>В сцене может быть несколько MusicDirector (музыка, амбиент): берём тот, что сейчас играет и знает трек погони.</summary>
        private MusicDirector PickMusic()
        {
            MusicDirector fallback = null;
            foreach (MusicDirector md in FindObjectsByType<MusicDirector>(FindObjectsSortMode.None))
            {
                if (!md.isActiveAndEnabled || !md.HasTrack(pursuitTrack)) continue;
                if (!string.IsNullOrEmpty(md.PlayingId)) return md;
                if (fallback == null) fallback = md;
            }
            return fallback;
        }

        private static void Fade(AudioSource s, float target, float dt)
        {
            if (s != null) s.volume = Mathf.MoveTowards(s.volume, target, dt * 0.8f);
        }

        private AudioSource Loop3D(string name, AudioClip clip, float range, float min)
        {
            AudioSource s = Make3D(name, range, min);
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            return s;
        }

        private AudioSource Make3D(string name, float range, float min)
        {
            var go = new GameObject("Audio_" + name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.5f;
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = min;
            s.maxDistance = range;
            s.dopplerLevel = 0f;
            return s;
        }
    }
}
