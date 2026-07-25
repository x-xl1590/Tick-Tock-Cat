using System;
using System.Collections;
using UnityEngine;

namespace Game.Cats
{
    /// <summary>
    /// 控制稀有猫随机出现可清晰拍摄的“完美瞬间”。
    /// 本组件只负责拍摄状态和视觉模糊，不介入猫咪状态机与移动逻辑。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RareCatPhotoWindow : MonoBehaviour
    {
        private const float BlurredScoreMultiplier = 0.1f;
        private const float MinimumCycleDuration = 2.5f;
        private const float MaximumCycleDuration = 5f;
        private const float MinimumInitialBlurDuration = 0.5f;
        private const float MaximumInitialBlurDuration = 1.5f;
        private const float MinimumPerfectDuration = 0.12f;
        private const int GhostCount = 6;
        private const float MaximumGhostAlpha = 0.5f;
        private const float MinimumGhostAlpha = 0.2f;
        private const float VerticalJitter = 0.025f;
        private const float BlurredSourceAlphaMultiplier = 0.3f;

        [Header("完美瞬间")]
        [SerializeField, Range(0.01f, 0.5f),
         Tooltip("完美瞬间占运行时间的比例。例如 0.1 表示约 10% 的时间可清晰拍摄。")]
        private float perfectMomentRatio = 0.1f;

        [Header("模糊视觉")]
        [SerializeField, Range(0.05f, 0.5f),
         Tooltip("残影向左右展开的最大距离。数值越大，模糊效果越明显。")]
        private float blurSpread = 0.24f;

        private SpriteRenderer sourceRenderer;
        private SpriteRenderer[] ghostRenderers;
        private Coroutine windowCoroutine;
        private Color originalColor;

        public bool IsPerfectMoment { get; private set; }
        public bool IsBlurred => !IsPerfectMoment;
        public float CaptureScoreMultiplier =>
            IsPerfectMoment ? 1f : BlurredScoreMultiplier;
        public string CaptureActionTag =>
            IsPerfectMoment ? "PerfectMoment" : "Blurred";

        public event Action<bool> PerfectMomentChanged;

        private void Awake()
        {
            sourceRenderer = GetComponent<SpriteRenderer>();
            originalColor = sourceRenderer.color;
            CreateGhostRenderers();
            SetPerfectMoment(false, false);
        }

        private void OnEnable()
        {
            if (sourceRenderer == null)
            {
                return;
            }

            SetPerfectMoment(false, false);
            windowCoroutine = StartCoroutine(RunPhotoWindows());
        }

        private void LateUpdate()
        {
            if (!IsPerfectMoment)
            {
                SynchronizeGhostRenderers();
            }
        }

        private void OnDisable()
        {
            if (windowCoroutine != null)
            {
                StopCoroutine(windowCoroutine);
                windowCoroutine = null;
            }

            RestoreSourceVisual();
            SetGhostsActive(false);
        }

        private IEnumerator RunPhotoWindows()
        {
            // 出场时固定为模糊状态，避免生成后立刻进入完美瞬间。
            yield return new WaitForSeconds(
                UnityEngine.Random.Range(
                    MinimumInitialBlurDuration,
                    MaximumInitialBlurDuration));

            while (true)
            {
                float cycleDuration = UnityEngine.Random.Range(
                    MinimumCycleDuration,
                    MaximumCycleDuration);
                float perfectDuration = Mathf.Max(
                    MinimumPerfectDuration,
                    cycleDuration * perfectMomentRatio);
                perfectDuration = Mathf.Min(perfectDuration, cycleDuration);

                float totalBlurDuration = cycleDuration - perfectDuration;
                float blurBeforePerfect = UnityEngine.Random.Range(
                    0f,
                    totalBlurDuration);
                float blurAfterPerfect =
                    totalBlurDuration - blurBeforePerfect;

                if (blurBeforePerfect > 0f)
                {
                    yield return new WaitForSeconds(blurBeforePerfect);
                }

                SetPerfectMoment(true);
                yield return new WaitForSeconds(perfectDuration);
                SetPerfectMoment(false);

                if (blurAfterPerfect > 0f)
                {
                    yield return new WaitForSeconds(blurAfterPerfect);
                }
            }
        }

        private void SetPerfectMoment(bool isPerfect, bool notify = true)
        {
            bool changed = IsPerfectMoment != isPerfect;
            IsPerfectMoment = isPerfect;

            if (isPerfect)
            {
                RestoreSourceVisual();
                SetGhostsActive(false);
            }
            else
            {
                Color blurredColor = originalColor;
                blurredColor.a *= BlurredSourceAlphaMultiplier;
                sourceRenderer.color = blurredColor;
                SetGhostsActive(true);
                SynchronizeGhostRenderers();
            }

            if (changed && notify)
            {
                PerfectMomentChanged?.Invoke(isPerfect);
            }
        }

        private void CreateGhostRenderers()
        {
            ghostRenderers = new SpriteRenderer[GhostCount];

            for (int index = 0; index < GhostCount; index++)
            {
                GameObject ghost = new GameObject($"模糊残影_{index + 1}");
                ghost.layer = gameObject.layer;
                ghost.transform.SetParent(transform, false);
                ghostRenderers[index] = ghost.AddComponent<SpriteRenderer>();
            }
        }

        private void SynchronizeGhostRenderers()
        {
            if (sourceRenderer == null || ghostRenderers == null)
            {
                return;
            }

            for (int index = 0; index < ghostRenderers.Length; index++)
            {
                SpriteRenderer ghost = ghostRenderers[index];
                ghost.sprite = sourceRenderer.sprite;
                ghost.sharedMaterial = sourceRenderer.sharedMaterial;
                ghost.sortingLayerID = sourceRenderer.sortingLayerID;
                ghost.sortingOrder = sourceRenderer.sortingOrder - 1;
                ghost.flipX = sourceRenderer.flipX;
                ghost.flipY = sourceRenderer.flipY;
                ghost.maskInteraction = sourceRenderer.maskInteraction;
                ghost.spriteSortPoint = sourceRenderer.spriteSortPoint;
                ghost.enabled = sourceRenderer.enabled;

                float normalizedIndex =
                    (index + 1f) / ghostRenderers.Length;
                float direction = index % 2 == 0 ? -1f : 1f;
                float horizontalOffset =
                    blurSpread * normalizedIndex * direction;
                float verticalOffset = Mathf.Sin(
                    Time.time * 18f + index * 1.7f) *
                    VerticalJitter *
                    normalizedIndex;

                Color ghostColor = originalColor;
                ghostColor.a *= Mathf.Lerp(
                    MaximumGhostAlpha,
                    MinimumGhostAlpha,
                    normalizedIndex);
                ghost.color = ghostColor;
                ghost.transform.localPosition = new Vector3(
                    horizontalOffset,
                    verticalOffset,
                    0f);
            }
        }

        private void SetGhostsActive(bool active)
        {
            if (ghostRenderers == null)
            {
                return;
            }

            foreach (SpriteRenderer ghost in ghostRenderers)
            {
                if (ghost != null)
                {
                    ghost.gameObject.SetActive(active);
                }
            }
        }

        private void RestoreSourceVisual()
        {
            if (sourceRenderer != null)
            {
                sourceRenderer.color = originalColor;
            }
        }

        private void OnValidate()
        {
            perfectMomentRatio = Mathf.Clamp(
                perfectMomentRatio,
                0.01f,
                0.5f);
            blurSpread = Mathf.Clamp(blurSpread, 0.05f, 0.5f);
        }
    }
}
