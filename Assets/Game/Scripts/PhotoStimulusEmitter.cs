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
        [SerializeField, Tooltip("单次按快门增加的警惕值基数（扣除大量时间）")]
        private float shutterBaseIntensity = 15f;

        [Header("持续刺激 (每秒)")]
        [SerializeField, Tooltip("镜头剧烈晃动时的警惕增加基数/秒（加速倒计时流逝）")]
        private float fastMovementIntensity = 8f;
        [SerializeField, Tooltip("镜头放大靠得很近时的警惕增加基数/秒（加速倒计时流逝）")]
        private float proximityIntensity = 5f;

        private PhotoCameraController cameraController;
        private PhotoCaptureService captureService;

        private void Awake()
        {
            cameraController = GetComponent<PhotoCameraController>();
            captureService = GetComponent<PhotoCaptureService>();
        }

        private void OnEnable()
        {
            // 监听底层拍照系统的快门请求
            cameraController.PhotoRequested += HandlePhotoRequested;
        }

        private void OnDisable()
        {
            cameraController.PhotoRequested -= HandlePhotoRequested;
        }

        private void Update()
        {
            if (!cameraController.IsPhotoMode)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            Vector3 cameraPosition = transform.position;

            // 1. 镜头靠近刺激 (CameraProximity)
            // CameraProximity01 已经是 0(最远) 到 1(最近) 的标准化值
            if (cameraController.CameraProximity01 > 0.1f)
            {
                float proximityStimulus = cameraController.CameraProximity01 * proximityIntensity * deltaTime;
                GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                    StimulusType.CameraProximity,
                    proximityStimulus,
                    cameraPosition
                ));
            }

            // 2. 镜头晃动刺激 (CameraFastMovement)
            float moveSpeed = cameraController.ActualMovementSpeed;
            if (moveSpeed > 0.5f) // 超过安全死区即视为晃动镜头
            {
                float movementStimulus = moveSpeed * fastMovementIntensity * deltaTime;
                GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                    StimulusType.CameraFastMovement,
                    movementStimulus,
                    cameraPosition
                ));
            }
        }

        private void HandlePhotoRequested()
        {
            // 发送一次性爆发的快门强刺激
            GlobalStimulusBroadcaster.Emit(new StimulusEvent(
                StimulusType.Shutter,
                shutterBaseIntensity,
                transform.position
            ));
        }
    }
}