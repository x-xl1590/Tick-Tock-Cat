using System;
using Game.Shop;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class PhotoCameraController : MonoBehaviour
{
    [Header("Photo Mode")]
    [SerializeField] private KeyCode togglePhotoModeKey = KeyCode.R;
    [SerializeField] private KeyCode captureKey = KeyCode.Space;

    [Header("Observation Mode (全局观测模式)")]
    [SerializeField, Tooltip("非拍照模式下的全局视野大小 (越大看得越全)")]
    private float observationSize = 10f;
    [SerializeField, Tooltip("镜头切换时的平滑过渡速度")]
    private float transitionSpeed = 8f;

    [Header("Movement (拍照模式下)")]
    [SerializeField, Min(0f)] private float moveSpeed = 6f;
    [SerializeField, Min(0f)] private float zoomSpeed = 1f;
    [SerializeField, Min(0.01f)] private float minOrthographicSize = 2.5f;
    [SerializeField, Min(0.01f)] private float maxOrthographicSize = 7.5f;

    [Header("超级镜头升级")]
    [SerializeField, Range(0.1f, 1f), Tooltip("购买后最小镜头尺寸倍率，越小可以拉得越近")]
    private float superLensMinimumSizeMultiplier = 0.7f;
    [SerializeField, Min(1f), Tooltip("购买后镜头移动速度倍率")]
    private float superLensMoveSpeedMultiplier = 1.25f;

    [Header("World Bounds")]
    [SerializeField, Tooltip("指定后会自动使用该背景的世界边界，避免手动尺寸与背景不一致")]
    private SpriteRenderer sceneBoundsRenderer;
    [SerializeField] private Vector2 boundsCenter = Vector2.zero;
    [SerializeField] private Vector2 boundsSize = new Vector2(30f, 18f);

    private Camera photoCamera;
    private bool isPhotoMode;

    // 用于平滑过渡的目标值
    private Vector3 targetPosition;
    private float targetOrthographicSize;
    private bool superLensApplied;
    private PlayerProgressService progressService;

    public bool IsPhotoMode => isPhotoMode;
    public Vector2 ActualMovementVelocity { get; private set; }
    public float ActualMovementSpeed => ActualMovementVelocity.magnitude;

    public float CameraProximity01
    {
        get
        {
            GetEffectiveZoomLimits(out float effectiveMin, out float effectiveMax);
            return Mathf.InverseLerp(effectiveMax, effectiveMin, photoCamera.orthographicSize);
        }
    }

    public event Action<bool> PhotoModeChanged;
    public event Action PhotoRequested;

    private void Awake()
    {
        photoCamera = GetComponent<Camera>();

        if (!photoCamera.orthographic)
        {
            Debug.LogError("需要正交相机(Orthographic)。", this);
            enabled = false;
            return;
        }

        // 初始化为全局观测模式，但仍必须遵守背景边界。
        isPhotoMode = false;
        GetActiveBounds(out Vector2 activeCenter, out _);
        targetOrthographicSize = GetClampedObservationSize();
        targetPosition = new Vector3(activeCenter.x, activeCenter.y, transform.position.z);

        // 游戏一开始直接硬切到全局视角，不需要平滑过渡
        photoCamera.orthographicSize = targetOrthographicSize;
        transform.position = targetPosition;
    }

    private void Update()
    {
        if (Input.GetKeyDown(togglePhotoModeKey))
        {
            SetPhotoMode(!isPhotoMode);
        }

        Vector2 positionBeforeFrame = transform.position;

        if (isPhotoMode)
        {
            // 拍照模式：玩家输入控制目标值，并受到严格的边界限制
            ApplyZoomInput();
            ApplyMovementInput();
            ClampTargetZoomAndPosition();

            if (Input.GetKeyDown(captureKey))
            {
                RequestPhoto();
            }
        }
        else
        {
            // 观测模式同样不能超出背景，避免启动后把画面拉得过远。
            GetActiveBounds(out Vector2 activeCenter, out _);
            targetOrthographicSize = GetClampedObservationSize();
            targetPosition = new Vector3(activeCenter.x, activeCenter.y, transform.position.z);
        }

        // 无论在哪种模式，相机都向着目标值平滑移动（Lerp）
        SmoothTransitionToTarget();

        // 计算供 AI 使用的真实物理速度
        float deltaTime = Time.deltaTime;
        ActualMovementVelocity = deltaTime > 0f
            ? ((Vector2)transform.position - positionBeforeFrame) / deltaTime
            : Vector2.zero;
    }

    private void OnEnable()
    {
        progressService = PlayerProgressService.Instance;
        progressService.ProgressChanged +=
            ApplySuperLensIfUnlocked;
        ApplySuperLensIfUnlocked();
    }

    private void OnDisable()
    {
        if (progressService != null)
        {
            progressService.ProgressChanged -=
                ApplySuperLensIfUnlocked;
        }
    }

    public void SetPhotoMode(bool enabled)
    {
        if (isPhotoMode == enabled) return;

        isPhotoMode = enabled;

        // 当进入拍照模式时，把当前相机的全局参数作为起点，防止跳跃
        if (isPhotoMode)
        {
            targetOrthographicSize = photoCamera.orthographicSize;
            targetPosition = transform.position;
            ClampTargetZoomAndPosition(); // 强制拉回拍照限制内
        }

        PhotoModeChanged?.Invoke(isPhotoMode);
    }

    public void RequestPhoto()
    {
        if (isPhotoMode) PhotoRequested?.Invoke();
    }

    private void ApplyMovementInput()
    {
        Vector2 input = Vector2.zero;
        if (Input.GetKey(KeyCode.A)) input.x -= 1f;
        if (Input.GetKey(KeyCode.D)) input.x += 1f;
        if (Input.GetKey(KeyCode.S)) input.y -= 1f;
        if (Input.GetKey(KeyCode.W)) input.y += 1f;

        input = Vector2.ClampMagnitude(input, 1f);
        targetPosition += (Vector3)(input * moveSpeed * Time.deltaTime);
    }

    private void ApplyZoomInput()
    {
        float scrollDelta = Input.mouseScrollDelta.y;
        if (!Mathf.Approximately(scrollDelta, 0f))
        {
            targetOrthographicSize -= scrollDelta * zoomSpeed;
        }
    }

    private void ClampTargetZoomAndPosition()
    {
        GetEffectiveZoomLimits(out float effectiveMin, out float effectiveMax);
        targetOrthographicSize = Mathf.Clamp(targetOrthographicSize, effectiveMin, effectiveMax);

        float halfHeight = targetOrthographicSize;
        float halfWidth = halfHeight * photoCamera.aspect;
        GetActiveBounds(out Vector2 activeCenter, out Vector2 activeSize);
        Vector2 halfBounds = activeSize * 0.5f;

        float minX = activeCenter.x - halfBounds.x + halfWidth;
        float maxX = activeCenter.x + halfBounds.x - halfWidth;
        float minY = activeCenter.y - halfBounds.y + halfHeight;
        float maxY = activeCenter.y + halfBounds.y - halfHeight;

        targetPosition.x = minX <= maxX
            ? Mathf.Clamp(targetPosition.x, minX, maxX)
            : activeCenter.x;
        targetPosition.y = minY <= maxY
            ? Mathf.Clamp(targetPosition.y, minY, maxY)
            : activeCenter.y;
    }

    private void SmoothTransitionToTarget()
    {
        photoCamera.orthographicSize = Mathf.Lerp(
            photoCamera.orthographicSize,
            targetOrthographicSize,
            Time.deltaTime * transitionSpeed);

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            Time.deltaTime * transitionSpeed);
    }

    private void GetEffectiveZoomLimits(out float effectiveMin, out float effectiveMax)
    {
        float safeAspect = Mathf.Max(0.01f, photoCamera.aspect);
        GetActiveBounds(out _, out Vector2 activeSize);
        float maximumSizeForHeight = activeSize.y * 0.5f;
        float maximumSizeForWidth = activeSize.x * 0.5f / safeAspect;
        float maximumSizeThatFits = Mathf.Max(0.01f, Mathf.Min(maximumSizeForHeight, maximumSizeForWidth));

        effectiveMax = Mathf.Min(maxOrthographicSize, maximumSizeThatFits);
        effectiveMin = Mathf.Min(minOrthographicSize, effectiveMax);
    }

    private void ApplySuperLensIfUnlocked()
    {
        if (superLensApplied ||
            progressService == null ||
            !progressService.IsSuperLensUnlocked)
        {
            return;
        }

        superLensApplied = true;
        moveSpeed *= Mathf.Max(1f, superLensMoveSpeedMultiplier);
        minOrthographicSize *= Mathf.Clamp(
            superLensMinimumSizeMultiplier,
            0.1f,
            1f);

        if (photoCamera != null)
        {
            ClampTargetZoomAndPosition();
        }
    }

    private float GetClampedObservationSize()
    {
        GetEffectiveZoomLimits(out float effectiveMin, out float effectiveMax);
        return Mathf.Clamp(observationSize, effectiveMin, effectiveMax);
    }

    private void GetActiveBounds(out Vector2 activeCenter, out Vector2 activeSize)
    {
        if (sceneBoundsRenderer != null)
        {
            Bounds rendererBounds = sceneBoundsRenderer.bounds;
            activeCenter = rendererBounds.center;
            activeSize = rendererBounds.size;
            return;
        }

        activeCenter = boundsCenter;
        activeSize = boundsSize;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        GetActiveBounds(out Vector2 activeCenter, out Vector2 activeSize);
        Gizmos.DrawWireCube(activeCenter, activeSize);
    }

    private void OnValidate()
    {
        superLensMinimumSizeMultiplier = Mathf.Clamp(
            superLensMinimumSizeMultiplier,
            0.1f,
            1f);
        superLensMoveSpeedMultiplier = Mathf.Max(
            1f,
            superLensMoveSpeedMultiplier);
    }
}
