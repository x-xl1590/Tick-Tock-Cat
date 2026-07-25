using System.Collections;
using System.Collections.Generic;
using Game.Photography;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Audio
{
    /// <summary>
    /// 全局音频入口。负责从配置表选取 AudioClip，并连接现有场景事件。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        private const string CatalogResourcePath =
            "Audio/TickTockCatAudioCatalog";

        private static AudioManager instance;

        private readonly Dictionary<AudioCueId, float> lastPlayedTimes =
            new Dictionary<AudioCueId, float>();
        private readonly List<PhotoCameraController> boundCameras =
            new List<PhotoCameraController>();
        private readonly List<PhotoCaptureService> boundCaptureServices =
            new List<PhotoCaptureService>();

        private AudioCatalog catalog;
        private AudioSource musicSource;
        private AudioSource ambienceSource;
        private AudioSource effectsSource;
        private Coroutine sceneBindingCoroutine;

        public static AudioManager Instance
        {
            get
            {
                EnsureInstance();
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (instance != null)
            {
                return;
            }

            AudioManager existing = FindObjectOfType<AudioManager>();
            if (existing != null)
            {
                instance = existing;
                return;
            }

            GameObject managerObject = new GameObject("AudioManager");
            instance = managerObject.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            catalog = Resources.Load<AudioCatalog>(CatalogResourcePath);
            if (catalog == null)
            {
                Debug.LogError(
                    $"找不到音频目录 Resources/{CatalogResourcePath}。",
                    this);
            }

            musicSource = CreateSource("Music");
            ambienceSource = CreateSource("Ambience");
            effectsSource = CreateSource("Effects");
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            ConfigureSceneAudio(SceneManager.GetActiveScene().name);
            BeginSceneBinding();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnbindSceneEvents();
        }

        public void PlayOneShot(AudioCueId id)
        {
            if (!TryPrepareCue(id, out AudioCueDefinition cue))
            {
                return;
            }

            AudioClip clip = cue.GetRandomClip();
            if (clip == null)
            {
                Debug.LogWarning($"音频“{id}”没有配置 AudioClip。", catalog);
                return;
            }

            effectsSource.PlayOneShot(clip, cue.Volume);
        }

        public void PlayAtPosition(AudioCueId id, Vector3 position)
        {
            if (!TryPrepareCue(id, out AudioCueDefinition cue))
            {
                return;
            }

            AudioClip clip = cue.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            GameObject temporaryObject =
                new GameObject($"Audio_{id}");
            temporaryObject.transform.position = position;

            AudioSource source = temporaryObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.volume = cue.Volume;
            source.spatialBlend = cue.SpatialBlend;
            // 2D 场景中相机通常位于 Z=-10，扩大近距离范围以避免猫咪声音过小。
            source.minDistance = 8f;
            source.maxDistance = 35f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.Play();

            StartCoroutine(DestroyTemporarySource(
                temporaryObject,
                clip.length + 0.1f));
        }

        public void PlayLoop(AudioCueId id)
        {
            if (catalog == null ||
                !catalog.TryGet(id, out AudioCueDefinition cue))
            {
                return;
            }

            AudioClip clip = cue.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            AudioSource targetSource =
                cue.Category == AudioCueCategory.Ambience
                    ? ambienceSource
                    : musicSource;

            if (targetSource.isPlaying && targetSource.clip == clip)
            {
                return;
            }

            targetSource.Stop();
            targetSource.clip = clip;
            targetSource.volume = cue.Volume;
            targetSource.loop = cue.Loop;
            targetSource.Play();
        }

        public Coroutine PlayDelayed(AudioCueId id, float delay)
        {
            return StartCoroutine(PlayDelayedRoutine(id, delay));
        }

        public void RestoreCurrentSceneLoops()
        {
            ConfigureSceneAudio(SceneManager.GetActiveScene().name);
        }

        private AudioSource CreateSource(string sourceName)
        {
            GameObject sourceObject = new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);

            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private bool TryPrepareCue(
            AudioCueId id,
            out AudioCueDefinition cue)
        {
            cue = null;
            if (catalog == null || !catalog.TryGet(id, out cue))
            {
                return false;
            }

            if (lastPlayedTimes.TryGetValue(id, out float lastPlayedTime) &&
                Time.unscaledTime - lastPlayedTime < cue.MinimumInterval)
            {
                return false;
            }

            lastPlayedTimes[id] = Time.unscaledTime;
            return true;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UnbindSceneEvents();
            ConfigureSceneAudio(scene.name);
            BeginSceneBinding();
        }

        private void ConfigureSceneAudio(string sceneName)
        {
            if (sceneName == "Start Scene")
            {
                ambienceSource.Stop();
                PlayLoop(AudioCueId.TitleMusic);
                return;
            }

            if (sceneName == "SampleScene")
            {
                musicSource.Stop();
                PlayLoop(AudioCueId.Ambience);
                return;
            }

            musicSource.Stop();
            ambienceSource.Stop();
        }

        private void BeginSceneBinding()
        {
            if (sceneBindingCoroutine != null)
            {
                StopCoroutine(sceneBindingCoroutine);
            }

            sceneBindingCoroutine = StartCoroutine(BindSceneNextFrame());
        }

        private IEnumerator BindSceneNextFrame()
        {
            yield return null;

            Button[] buttons = FindObjectsOfType<Button>(true);
            foreach (Button button in buttons)
            {
                if (button.GetComponent<AudioButtonFeedback>() == null)
                {
                    button.gameObject.AddComponent<AudioButtonFeedback>();
                }
            }

            PhotoCameraController[] cameras =
                FindObjectsOfType<PhotoCameraController>(true);
            foreach (PhotoCameraController cameraController in cameras)
            {
                cameraController.PhotoRequested += HandlePhotoRequested;
                boundCameras.Add(cameraController);
            }

            PhotoCaptureService[] captureServices =
                FindObjectsOfType<PhotoCaptureService>(true);
            foreach (PhotoCaptureService captureService in captureServices)
            {
                captureService.PhotoCompleted += HandlePhotoCompleted;
                boundCaptureServices.Add(captureService);
            }

            sceneBindingCoroutine = null;
        }

        private void UnbindSceneEvents()
        {
            foreach (PhotoCameraController cameraController in boundCameras)
            {
                if (cameraController != null)
                {
                    cameraController.PhotoRequested -= HandlePhotoRequested;
                }
            }

            foreach (PhotoCaptureService captureService in boundCaptureServices)
            {
                if (captureService != null)
                {
                    captureService.PhotoCompleted -= HandlePhotoCompleted;
                }
            }

            boundCameras.Clear();
            boundCaptureServices.Clear();
        }

        private void HandlePhotoRequested()
        {
            PlayOneShot(AudioCueId.CameraShutter);
        }

        private void HandlePhotoCompleted(
            string filePath,
            PhotoContext context)
        {
            AudioCueId resultCue = AudioCueId.PhotoMiss;
            if (context != null && context.CatsInFrame.Count > 0)
            {
                resultCue =
                    context.Record != null && context.Record.rating == "S"
                        ? AudioCueId.BestMoment
                        : AudioCueId.PhotoSuccess;
            }

            PlayDelayed(resultCue, 0.12f);
        }

        private IEnumerator PlayDelayedRoutine(
            AudioCueId id,
            float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            PlayOneShot(id);
        }

        private static IEnumerator DestroyTemporarySource(
            GameObject sourceObject,
            float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (sourceObject != null)
            {
                Destroy(sourceObject);
            }
        }
    }
}
