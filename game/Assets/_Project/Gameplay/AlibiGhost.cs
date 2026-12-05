using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Призрак Кайрата: проявляется в темноте, смотрит на игрока и показывает рукой, куда идти;
    /// в «пугалке» — резко возникает и исчезает, как только на него посмотрели или подошли.
    /// Поза ставится по костям Alibi.fbx (скелет MakeHuman), клипов нет.
    /// Когда и где появляться, решает AlibiGhostDirector.
    /// </summary>
    public class AlibiGhost : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Light lamp;
        [SerializeField] private AudioSource voice3D;
        [SerializeField] private AudioClip whisper;
        [SerializeField] private AudioClip hit;
        [Tooltip("Резкий удар, когда призрак проявляется на реплике (пугает, но не каждый раз подряд).")]
        [SerializeField] private AudioClip appearSting;
        [SerializeField] private float stingVolume = 0.85f;
        [Tooltip("Не чаще раза в столько секунд.")]
        [SerializeField] private float stingCooldown = 6f;

        [Header("Появление")]
        [SerializeField] private float fadeIn = 0.6f;
        [SerializeField] private float fadeOut = 0.8f;
        [Tooltip("Ближе этого игрок не подойдёт — призрак тает.")]
        [SerializeField] private float vanishDistance = 3f;
        [SerializeField] private float hover = 0.06f;

        public bool Visible => fade > 0.01f || showing;
        public bool IsScare { get; private set; }

        private enum Mode { Hidden, Hint, Scare }

        private struct Bone { public Transform t; public Quaternion bind; }

        private Bone neck1, neck2, head, spine1, spine3, jaw;
        private Bone armR1, armR2, foreR1, foreR2, wristR, armL1, armL2, foreL1, foreL2, wristL;
        private Quaternion headFaceLocal;   // направление лица в осях головы
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Color[][] baseColors;   // родные цвета материалов (полупрозрачные копии), по рендереру и слоту
        private float lampBase;
        private Vector3 modelBindLocal;

        private Mode mode;
        private bool showing;
        private float fade;
        private float until;
        private float pointWeight;
        private Vector3? pointAt;
        private Transform viewer;
        private float seenFor;
        private float twitchUntil;
        private Vector3 twitch;
        private bool bound;
        private AudioSource speech;          // реплика Голоса: по её громкости «говорит» (без своего звука)
        private readonly float[] speechSamples = new float[256];
        private float mouth;
        private float nextSting;

        private void Awake()
        {
            if (model == null) model = transform;
            renderers = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            baseColors = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                baseColors[i] = new Color[mats.Length];
                for (int k = 0; k < mats.Length; k++)
                    baseColors[i][k] = mats[k] != null && mats[k].HasProperty(BaseColorId) ? mats[k].GetColor(BaseColorId) : Color.white;
            }
            if (lamp != null) lampBase = lamp.intensity;
            bound = Bind();
            ApplyFade(0f);
        }

        public bool Bind()
        {
            neck1 = B("neck01"); neck2 = B("neck02"); head = B("head"); spine1 = B("spine01"); spine3 = B("spine03"); jaw = B("jaw");
            armR1 = B("upperarm01.R"); armR2 = B("upperarm02.R"); foreR1 = B("lowerarm01.R"); foreR2 = B("lowerarm02.R"); wristR = B("wrist.R");
            armL1 = B("upperarm01.L"); armL2 = B("upperarm02.L"); foreL1 = B("lowerarm01.L"); foreL2 = B("lowerarm02.L"); wristL = B("wrist.L");
            modelBindLocal = model.localPosition;
            if (head.t == null || armR1.t == null) { Debug.LogError("[AlibiGhost] нет костей скелета"); return false; }
            headFaceLocal = Quaternion.Inverse(head.t.rotation) * Quaternion.LookRotation(transform.forward, transform.up);
            return true;
        }

        /// <summary>Подсказка: стоит, смотрит на игрока, показывает на цель (если задана).</summary>
        public void ShowHint(Vector3 position, Vector3? target, float seconds, Transform player, AudioSource speaking = null)
        {
            bool appearing = !showing && fade < 0.05f;
            speech = speaking;
            Place(position, player);
            if (appearing) Sting(appearSting, position);
            mode = Mode.Hint;
            IsScare = false;
            pointAt = target;
            until = Time.time + seconds;
            showing = true;
            PlayLoop(whisper, 0.55f);
        }

        /// <summary>Пугалка: резко возникает, дёргается, исчезает от взгляда или через миг.</summary>
        public void Scare(Vector3 position, Transform player, float seconds = 1.6f)
        {
            speech = null;
            Place(position, player);
            mode = Mode.Scare;
            IsScare = true;
            pointAt = null;
            until = Time.time + seconds;
            showing = true;
            fade = 0.85f;   // без плавного проявления
            seenFor = 0f;
            Sting(hit != null ? hit : appearSting, position);   // отдельный источник: удар не обрывается, когда призрак тает
            PlayLoop(whisper, 0.8f);
        }

        public void Hide() => showing = false;

        /// <summary>Резкий звук появления: почти 2D, чтобы бил по ушам, а не терялся в глубине штольни.</summary>
        private void Sting(AudioClip clip, Vector3 position)
        {
            if (clip == null || Time.time < nextSting) return;
            nextSting = Time.time + stingCooldown;
            var go = new GameObject("AlibiSting");
            go.transform.position = position + Vector3.up * 1.5f;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = stingVolume;
            src.spatialBlend = 0.25f;
            src.priority = 16;
            src.pitch = Random.Range(0.94f, 1.06f);
            src.Play();
            Destroy(go, clip.length / src.pitch + 0.2f);
        }

        private void Place(Vector3 position, Transform player)
        {
            viewer = player;
            transform.position = position;
            Vector3 d = player != null ? player.position - position : transform.forward;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            pointWeight = 0f;
        }

        private void PlayLoop(AudioClip clip, float volume)
        {
            if (voice3D == null || clip == null) return;
            voice3D.clip = clip;
            voice3D.loop = true;
            voice3D.volume = volume;
            voice3D.time = Random.Range(0f, clip.length * 0.8f);
            voice3D.Play();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (showing && viewer != null)
            {
                float dist = Vector3.Distance(Flat(viewer.position), Flat(transform.position));
                if (dist < vanishDistance) showing = false;
                if (mode == Mode.Scare)
                {
                    // Посмотрел прямо — тает почти сразу.
                    Vector3 to = (transform.position + Vector3.up * 1.4f) - viewer.position;
                    if (Vector3.Angle(viewer.forward, to) < 9f) seenFor += dt;
                    if (seenFor > 0.15f) showing = false;
                }
            }
            if (showing && Time.time > until) showing = false;

            float target = showing ? 1f : 0f;
            float speed = showing ? 1f / Mathf.Max(0.01f, fadeIn) : 1f / Mathf.Max(0.01f, mode == Mode.Scare ? 0.12f : fadeOut);
            fade = Mathf.MoveTowards(fade, target, dt * speed);
            ApplyFade(fade);

            if (voice3D != null)
            {
                if (fade <= 0.001f && !showing && voice3D.isPlaying && voice3D.loop) voice3D.Stop();
            }

            // Медленно поворачивается к игроку.
            if (fade > 0.01f && viewer != null)
            {
                Vector3 d = viewer.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized), dt * 25f);
            }

            if (mode == Mode.Scare && Time.time > twitchUntil && Random.value < dt * 5f)
            {
                twitchUntil = Time.time + Random.Range(0.06f, 0.2f);
                twitch = new Vector3(Random.Range(-25f, 25f), Random.Range(-30f, 30f), Random.Range(-35f, 35f));
            }
            // «Говорит» в такт реплике: челюсть и голова от громкости голоса (свой звук не играет).
            float level = 0f;
            if (showing && speech != null && speech.isPlaying)
            {
                speech.GetOutputData(speechSamples, 0);
                float sum = 0f;
                foreach (float v in speechSamples) sum += v * v;
                level = Mathf.Clamp01(Mathf.Sqrt(sum / speechSamples.Length) * 9f);
            }
            mouth = Mathf.MoveTowards(mouth, level, dt * (level > mouth ? 18f : 9f));

            pointWeight = Mathf.MoveTowards(pointWeight, pointAt.HasValue && showing ? 1f : 0f, dt * 1.6f);
        }

        private void LateUpdate()
        {
            if (!bound || fade <= 0.001f) return;
            Pose(viewer != null ? viewer.position : transform.position + transform.forward * 3f + Vector3.up * 1.6f, pointAt, pointWeight, Time.time < twitchUntil ? twitch : Vector3.zero);
        }

        /// <summary>Поставить позу (можно звать в редакторе для проверки).</summary>
        public void Pose(Vector3 lookAt, Vector3? point, float pointW, Vector3 jerk)
        {
            foreach (Bone b in All()) if (b.t != null) b.t.localRotation = b.bind;
            model.localPosition = modelBindLocal + Vector3.up * (hover + Mathf.Sin(Time.time * 1.3f) * 0.03f);

            // Сутулый, голова опущена — пока не поднимет её на игрока.
            Rotate(spine1, transform.right, 6f + Mathf.Sin(Time.time * 0.7f) * 1.5f);
            Rotate(spine3, transform.forward, Mathf.Sin(Time.time * 0.45f) * 2f);
            // Дыхание и лёгкий перенос веса — живой человек, а не статуя.
            float breath = Mathf.Sin(Time.time * 1.6f);
            Rotate(spine3, transform.right, -breath * 1.2f);
            Rotate(armL1, transform.forward, -breath * 1.5f);
            Rotate(armR1, transform.forward, breath * 1.5f);
            Rotate(spine1, transform.forward, Mathf.Sin(Time.time * 0.3f) * 1.5f);

            // Голова — на игрока, до 70° от корпуса.
            Vector3 face = head.t.rotation * headFaceLocal * Vector3.forward;
            Vector3 want = (lookAt - head.t.position).normalized;
            Quaternion turn = Quaternion.FromToRotation(face, Vector3.RotateTowards(face, want, 70f * Mathf.Deg2Rad, 0f));
            if (neck1.t != null) neck1.t.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck1.t.rotation;
            face = head.t.rotation * headFaceLocal * Vector3.forward;
            turn = Quaternion.FromToRotation(face, Vector3.RotateTowards(face, want, 70f * Mathf.Deg2Rad, 0f));
            head.t.rotation = turn * head.t.rotation;
            if (mouth > 0.001f)
            {
                Rotate(jaw, transform.right, mouth * 16f);
                Rotate(head, transform.right, -mouth * 4f + Mathf.Sin(Time.time * 7.3f) * mouth * 2.5f);
            }
            if (jerk != Vector3.zero) head.t.rotation = Quaternion.Euler(jerk) * head.t.rotation;

            // Рука — на цель: та, что ближе к цели.
            if (point.HasValue && pointW > 0.001f)
            {
                Vector3 local = transform.InverseTransformPoint(point.Value);
                bool right = local.x >= 0f;
                Bone a1 = right ? armR1 : armL1, a2 = right ? armR2 : armL2, f1 = right ? foreR1 : foreL1, f2 = right ? foreR2 : foreL2, w = right ? wristR : wristL;
                Vector3 dir = (point.Value - a1.t.position);
                dir.y = Mathf.Clamp(dir.y, -dir.magnitude * 0.3f, dir.magnitude * 0.5f);
                dir.Normalize();
                foreach (Bone b in new[] { a1, a2, f1, f2, w }) Aim(b, dir, pointW);
            }
        }

        private static void Aim(Bone b, Vector3 dir, float w)
        {
            if (b.t == null) return;
            Quaternion full = Quaternion.FromToRotation(b.t.up, dir) * b.t.rotation;
            b.t.rotation = Quaternion.Slerp(b.t.rotation, full, w);
        }

        private static void Rotate(Bone b, Vector3 axis, float deg)
        {
            if (b.t != null) b.t.rotation = Quaternion.AngleAxis(deg, axis) * b.t.rotation;
        }

        private Bone[] All() => new[] { neck1, neck2, head, spine1, spine3, jaw, armR1, armR2, foreR1, foreR2, wristR, armL1, armL2, foreL1, foreL2, wristL };

        private void ApplyFade(float f)
        {
            if (renderers == null) return;
            // Неровное проявление: свечение «подрагивает», пока не набрало силу.
            float shown = f * (f < 0.95f ? Mathf.Lerp(0.6f, 1f, Mathf.PerlinNoise(Time.time * 18f, 0.5f)) : 1f);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer) continue;
                r.enabled = f > 0.001f;
                // Проявление — альфой родного цвета каждого материала (модель как есть, только полупрозрачная).
                Color[] cols = baseColors != null && i < baseColors.Length ? baseColors[i] : null;
                if (cols == null || cols.Length == 0)
                {
                    block.Clear();
                    block.SetFloat(FadeId, shown);
                    r.SetPropertyBlock(block);
                    continue;
                }
                for (int k = 0; k < cols.Length; k++)
                {
                    block.Clear();
                    Color c = cols[k];
                    c.a *= shown;
                    block.SetColor(BaseColorId, c);
                    block.SetFloat(FadeId, shown);
                    r.SetPropertyBlock(block, k);
                }
            }
            if (lamp != null)
            {
                lamp.enabled = f > 0.001f;
                lamp.intensity = lampBase * shown * Mathf.Lerp(0.5f, 1f, Mathf.PerlinNoise(Time.time * 9f, 2.3f));
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private Bone B(string name)
        {
            Transform t = Find(model, name);
            return new Bone { t = t, bind = t != null ? t.localRotation : Quaternion.identity };
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                Transform r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
