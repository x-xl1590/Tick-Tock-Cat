using System.IO;
using Game.Photography;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [DisallowMultipleComponent]
    public class PhotoResultWindow : MonoBehaviour
    {
        [Header("核心引用")]
        [SerializeField, Tooltip("场景中的拍照服务模块")]
        private PhotoCaptureService captureService;

        [SerializeField, Tooltip("整个结算界面的根节点（用于整体隐藏/显示）")]
        private GameObject uiRoot;

        [Header("UI 组件")]
        [SerializeField, Tooltip("用来显示拍下照片的 UI Image 组件")]
        private Image photoPreview;

        [SerializeField, Tooltip("用来显示评价和猫咪状态的 Text 组件")]
        private Text evaluationText;

        [SerializeField, Tooltip("关闭/继续按钮")]
        private Button continueButton;

        // 用于临时存放加载进内存的图片，关闭时必须手动销毁以防内存泄漏
        private Texture2D temporaryTexture;

        private void OnEnable()
        {
            if (captureService != null)
            {
                captureService.PhotoCompleted += ShowResult;
            }
            continueButton.onClick.AddListener(CloseWindow);

            // 游戏启动时默认隐藏结算界面
            uiRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (captureService != null)
            {
                captureService.PhotoCompleted -= ShowResult;
            }
            continueButton.onClick.RemoveListener(CloseWindow);
        }

        /// <summary>
        /// 收到拍照完成事件，弹出界面
        /// </summary>
        private void ShowResult(string filePath, PhotoContext context)
        {
            // 1. 暂停游戏时间（包括所有猫咪的移动和倒计时）
            Time.timeScale = 0f;
            uiRoot.SetActive(true);

            // 2. 从硬盘读取刚才拍下的 PNG，并转化为 UI Sprite
            LoadAndDisplayImage(filePath);

            // 3. 解析照片数据并生成反馈文本
            GenerateEvaluationText(context);
        }

        private void LoadAndDisplayImage(string filePath)
        {
            if (!File.Exists(filePath)) return;

            // 读取文件字节
            byte[] fileData = File.ReadAllBytes(filePath);

            // 创建一个临时的 Texture2D（尺寸随便填，LoadImage 会自动覆盖正确的尺寸）
            temporaryTexture = new Texture2D(2, 2);
            temporaryTexture.LoadImage(fileData);

            // 将 Texture2D 转化为 UI 可以使用的 Sprite
            Sprite sprite = Sprite.Create(
                temporaryTexture,
                new Rect(0, 0, temporaryTexture.width, temporaryTexture.height),
                new Vector2(0.5f, 0.5f)
            );

            photoPreview.sprite = sprite;
        }

        private void GenerateEvaluationText(PhotoContext context)
        {
            if (context.CatsInFrame.Count == 0)
            {
                evaluationText.text = "什么都没拍到...\n下次要瞄准一点哦！";
                return;
            }

            string info = $"太棒了！抓拍到了 {context.CatsInFrame.Count} 只小猫！\n\n";

            foreach (var catInfo in context.CatsInFrame)
            {
                info += $"【{catInfo.Cat.Definition.DisplayName}】\n";

                // 动作状态
                info += $"当前行为: {catInfo.CurrentState}\n";

                // 面积占比
                float percentage = catInfo.VisibilityPercentage * 100f;
                info += $"画面占比: {percentage:F1}%\n";

                // 完整度评级
                if (catInfo.IsFullyInFrame)
                {
                    info += "构图评价: 完美！全身入镜！\n\n";
                }
                else if (percentage > 50f)
                {
                    info += "构图评价: 不错，大半个身子都在。\n\n";
                }
                else
                {
                    info += "构图评价: 只拍到了一个小角落...\n\n";
                }
            }

            info += "（照片数据已打包，等待传入相册系统）";
            evaluationText.text = info;
        }

        private void CloseWindow()
        {
            // 1. 隐藏 UI
            uiRoot.SetActive(false);

            // 2. 彻底清理动态生成的图片资源（极其重要，否则拍几张照片内存就爆了）
            if (photoPreview.sprite != null)
            {
                Destroy(photoPreview.sprite);
                photoPreview.sprite = null;
            }
            if (temporaryTexture != null)
            {
                Destroy(temporaryTexture);
                temporaryTexture = null;
            }

            // 3. 恢复游戏时间
            Time.timeScale = 1f;
        }
    }
}