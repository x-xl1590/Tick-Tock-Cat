using UnityEngine;

[CreateAssetMenu(
    fileName = "New Cat Definition",
    menuName = "Tick Tock Cat/小猫配置")]
public sealed class CatDefinition : ScriptableObject
{
    [Header("身份")]
    [SerializeField, Tooltip("用于存档和照片记录的稳定唯一标识。创建后尽量不要修改。")]
    private string catId = "cat_id";

    [SerializeField] private string displayName = "未命名小猫";
    [SerializeField] private GameObject prefab;
    [SerializeField] private Sprite portrait;

    [Header("移动")]
    [SerializeField, Min(0f)] private float moveSpeed = 1.5f;
    [SerializeField, Min(0f)] private float minIdleDuration = 1.5f;
    [SerializeField, Min(0f)] private float maxIdleDuration = 3f;

    [Header("警惕")]
    [SerializeField, Min(1f)] private float alertMaximum = 100f;
    [SerializeField, Min(0f)] private float alertRecoveryRate = 2f;
    [SerializeField, HideInInspector]
    private float escapeCountdownDuration = 10f;

    [Header("刺激敏感度")]
    [SerializeField, Min(0.01f), Tooltip(
        "相机刺激影响这只猫的最大二维世界距离；越靠近猫，刺激越强。")]
    private float cameraStimulusRadius = 8f;
    [SerializeField, Min(0f)] private float cameraProximitySensitivity = 1f;
    [SerializeField, Min(0f)] private float cameraMovementSensitivity = 1f;
    [SerializeField, Min(0f)] private float shutterSensitivity = 1f;
    [SerializeField, Min(0f)] private float flashSensitivity = 1f;

    [Header("基础评分")]
    [SerializeField, Min(0)] private int basePhotoScore = 100;
    [SerializeField, Min(0.01f)] private float rarityMultiplier = 1f;

    public string CatId => catId;
    public string DisplayName => displayName;
    public GameObject Prefab => prefab;
    public Sprite Portrait => portrait;
    public float MoveSpeed => moveSpeed;
    public float MinIdleDuration => minIdleDuration;
    public float MaxIdleDuration => maxIdleDuration;
    public float AlertMaximum => alertMaximum;
    public float AlertRecoveryRate => alertRecoveryRate;
    public float CameraStimulusRadius =>
        cameraStimulusRadius > 0.01f
            ? cameraStimulusRadius
            : 8f;
    public float CameraProximitySensitivity => cameraProximitySensitivity;
    public float CameraMovementSensitivity => cameraMovementSensitivity;
    public float ShutterSensitivity => shutterSensitivity;
    public float FlashSensitivity => flashSensitivity;
    public int BasePhotoScore => basePhotoScore;
    public float RarityMultiplier => rarityMultiplier;

    /// <summary>
    /// 在编辑器修改配置时修正无效值，避免运行阶段到处重复防御。
    /// </summary>
    private void OnValidate()
    {
        catId = string.IsNullOrWhiteSpace(catId) ? "cat_id" : catId.Trim();
        displayName = string.IsNullOrWhiteSpace(displayName)
            ? "未命名小猫"
            : displayName.Trim();

        moveSpeed = Mathf.Max(0f, moveSpeed);
        minIdleDuration = Mathf.Max(0f, minIdleDuration);
        maxIdleDuration = Mathf.Max(minIdleDuration, maxIdleDuration);
        alertMaximum = Mathf.Max(1f, alertMaximum);
        alertRecoveryRate = Mathf.Max(0f, alertRecoveryRate);
        escapeCountdownDuration = Mathf.Max(0f, escapeCountdownDuration);

        cameraStimulusRadius =
            cameraStimulusRadius > 0.01f
                ? cameraStimulusRadius
                : 8f;
        cameraProximitySensitivity = Mathf.Max(0f, cameraProximitySensitivity);
        cameraMovementSensitivity = Mathf.Max(0f, cameraMovementSensitivity);
        shutterSensitivity = Mathf.Max(0f, shutterSensitivity);
        flashSensitivity = Mathf.Max(0f, flashSensitivity);

        basePhotoScore = Mathf.Max(0, basePhotoScore);
        rarityMultiplier = Mathf.Max(0.01f, rarityMultiplier);
    }
}
