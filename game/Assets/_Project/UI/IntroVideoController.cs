using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace DeepBelow.UI
{
    /// <summary>Проигрывает видео интро и по завершении грузит Штольню.</summary>
    public class IntroVideoController : MonoBehaviour
    {
        [SerializeField] private string nextScene = "SC_Zone1_Mine";
        [Tooltip("Если видео не загрузилось — ждать столько секунд и перейти.")]
        [SerializeField] private float fallbackSeconds = 5f;

        private VideoPlayer vp;
        private bool finished;

        private void Awake()
        {
            vp = GetComponent<VideoPlayer>();
            if (vp == null) { StartCoroutine(Fallback()); return; }
            vp.loopPointReached += OnFinished;
            vp.errorReceived += (p, msg) => { Debug.LogError("[IntroVideo] " + msg); StartCoroutine(Fallback()); };

            // В редакторе и билде резолвим абсолютный путь к StreamingAssets.
            if (vp != null && (string.IsNullOrEmpty(vp.url) || !vp.url.Contains("StreamingAssets")))
            {
                vp.url = System.IO.Path.Combine(Application.streamingAssetsPath, "intro.mp4");
            }
        }

        private void Start()
        {
            if (vp != null) vp.Play();
        }

        private void OnFinished(VideoPlayer source)
        {
            if (finished) return;
            finished = true;
            LoadNext();
        }

        private System.Collections.IEnumerator Fallback()
        {
            yield return new WaitForSecondsRealtime(fallbackSeconds);
            if (!finished) { finished = true; LoadNext(); }
        }

        private void LoadNext()
        {
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else Debug.LogError($"[IntroVideo] сцена {nextScene} не в Build Settings");
        }
    }
}
