using UnityEngine;

public class PhotographyHUD : MonoBehaviour
{
    [SerializeField, Tooltip("拖入挂载了 PhotoCameraController 的相机物体")]
    private PhotoCameraController cameraController;

    [SerializeField, Tooltip("拖入包含取景框、提示词的 UI 根节点")]
    private GameObject hudRoot;

    private void OnEnable()
    {
        if (cameraController != null)
        {
            // 订阅模式切换事件
            cameraController.PhotoModeChanged += OnPhotoModeChanged;

            // 初始化时强制同步一次状态
            OnPhotoModeChanged(cameraController.IsPhotoMode);
        }
    }

    private void OnDisable()
    {
        if (cameraController != null)
        {
            cameraController.PhotoModeChanged -= OnPhotoModeChanged;
        }
    }

    private void OnPhotoModeChanged(bool isPhotoMode)
    {
        // 如果进入拍照模式，显示 UI；否则隐藏
        if (hudRoot != null)
        {
            hudRoot.SetActive(isPhotoMode);
        }
    }
}