using Game.Alert;
using UnityEngine;

namespace Game.Photography
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PhotoCameraController))]
    [RequireComponent(typeof(PhotoCaptureService))]
    public sealed class PhotoStimulusEmitter : MonoBehaviour
    {
        [Header("快门刺激")]
        [SerializeField, Tooltip("一次有效拍摄增加的基础警惕值，之后还会乘以猫咪敏感度和距离衰减")]
        private float shutterBaseIntensity = 15f;
        [SerializeField, Min(0f), Tooltip("两次有效拍摄间隔小于该值时，视为连续拍照")]
        private float repeatedShutterWindow = 1.5f;
        [SerializeField, Min(0f), Tooltip("连续拍照在普通快门之外额外增加的基础警惕值")]
        private float repeatedShutterBaseIntensity = 10f;

        [Header("持续刺激（每秒）")]
        [SerializeField, Tooltip("镜头快速移动时的基础警惕增长倍率")]
        private float fastMovementIntensity = 8f;
        [SerializeField, Tooltip("镜头拉近时的基础警惕增长值")]
        private float proximityIntensity = 5f;

        [Header("闪光灯预留")]
        [SerializeField, Min(0f), Tooltip("后续闪光灯功能调用 EmitFlash 时使用的基础警惕值")]
        private float flashBaseIntensity = 25f;

        private PhotoCameraController cameraController;
        private PhotoCaptureService captureService;
        private float lastAcceptedShutterTime =
            float.NegativeInfinity;

        private void Awake()
        {
            cameraController = GetComponent<PhotoCameraController>();
            captureService = GetComponent<PhotoCaptureService>();
        }

        private void OnEnable()
        {
            captureService.PhotoStarted += HandlePhotoStarted;
        }

        private void OnDisable()
        {
            captureService.PhotoStarted -= HandlePhotoStarted;
        }

        private void Update()
        {
            if (!cameraController.IsPhotoMode)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            Vector3 cameraPosition = transform.position;

            // 接近程度是 0（最远）到 1（最近）的标准化值。
            if (cameraController.CameraProximity01 > 0.1f)
            {
                float proximityStimulus =
                    cameraController.CameraProximity01 *
                    proximityIntensity *
                    deltaTime;
                GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                    StimulusType.CameraProximity,
                    proximityStimulus,
                    cameraPosition
                ));
            }

            float moveSpeed = cameraController.ActualMovementSpeed;
            if (moveSpeed > 0.5f)
            {
                float movementStimulus =
                    moveSpeed *
                    fastMovementIntensity *
                    deltaTime;
                GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                    StimulusType.CameraFastMovement,
                    movementStimulus,
                    cameraPosition
                ));
            }
        }

        /// <summary>
        /// 供后续闪光灯按钮或道具调用。
        /// </summary>
        public void EmitFlash()
        {
            GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                StimulusType.Flash,
                flashBaseIntensity,
                transform.position
            ));
        }

        private void HandlePhotoStarted()
        {
            float currentTime = Time.time;
            bool isRepeated =
                currentTime - lastAcceptedShutterTime <=
                repeatedShutterWindow;

            GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                StimulusType.Shutter,
                shutterBaseIntensity,
                transform.position
            ));

            if (isRepeated)
            {
                GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                    StimulusType.RepeatedShutter,
                    repeatedShutterBaseIntensity,
                    transform.position
                ));
            }

            lastAcceptedShutterTime = currentTime;
        }

        private void OnValidate()
        {
            shutterBaseIntensity = Mathf.Max(
                0f,
                shutterBaseIntensity);
            repeatedShutterWindow = Mathf.Max(
                0f,
                repeatedShutterWindow);
            repeatedShutterBaseIntensity = Mathf.Max(
                0f,
                repeatedShutterBaseIntensity);
            fastMovementIntensity = Mathf.Max(
                0f,
                fastMovementIntensity);
            proximityIntensity = Mathf.Max(
                0f,
                proximityIntensity);
            flashBaseIntensity = Mathf.Max(
                0f,
                flashBaseIntensity);
        }
    }
}
