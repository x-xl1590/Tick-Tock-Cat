using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 控制新手教程逐句显示。教程打开期间暂停游戏时间，
    /// 最后一句结束后关闭界面并恢复打开前的时间速度。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TutorialPanelController : MonoBehaviour
    {
        [Header("UI 组件")]
        [SerializeField, Tooltip("整个教程界面的根节点")]
        private GameObject panelRoot;

        [SerializeField, Tooltip("显示当前教程文字的旧版 UI Text")]
        private Text dialogueText;

        [SerializeField, Tooltip("显示当前教程配图的 Image")]
        private Image tutorialImage;

        [SerializeField, Tooltip("可选：显示当前进度，例如 1 / 3")]
        private Text progressText;

        [SerializeField, Tooltip("点击后显示下一句话的按钮，可使用覆盖整个 Panel 的透明按钮")]
        private Button continueButton;

        [SerializeField, Tooltip("可选：显示“点击继续”或“开始游戏”的提示文字")]
        private Text continueHintText;

        [Header("教程内容")]
        [SerializeField, TextArea(2, 5), Tooltip("按顺序填写每一句教程文字")]
        private List<string> tutorialLines = new List<string>();

        [SerializeField, Tooltip("按顺序填写每一页的配图，与教程文字使用相同下标")]
        private List<Sprite> tutorialSprites = new List<Sprite>();

        [SerializeField, Tooltip("普通页面底部显示的操作提示")]
        private string continueHint = "点击继续";

        [SerializeField, Tooltip("最后一页底部显示的操作提示")]
        private string finishHint = "开始游戏";

        [Header("播放设置")]
        [SerializeField, Tooltip("进入场景时自动显示教程")]
        private bool showOnStart = true;

        [SerializeField, Tooltip("勾选后，同一场景的教程完整关闭一次后不再自动出现")]
        private bool showOnlyFirstVisit = true;

        [SerializeField, Tooltip("可选：教程存档标识。留空时自动使用当前场景名称")]
        private string tutorialSaveId;

        [Header("可选事件")]
        [SerializeField, Tooltip("教程开始显示时触发")]
        private UnityEvent tutorialOpened;

        [SerializeField, Tooltip("教程关闭并恢复游戏时触发")]
        private UnityEvent tutorialClosed;

        private int currentLineIndex;
        private float previousTimeScale = 1f;
        private bool isOpen;
        private bool hasStarted;

        public bool IsOpen => isOpen;
        public int CurrentLineIndex => currentLineIndex;

        private void Awake()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }
        }

        private void OnEnable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(ShowNextLine);
            }
        }

        private void Start()
        {
            hasStarted = true;

            bool hasCompleted =
                showOnlyFirstVisit && HasCompletedTutorial();
            if (showOnStart && !hasCompleted)
            {
                OpenTutorial();
            }
            else
            {
                SetPanelVisible(false);
            }
        }

        private void OnDisable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(ShowNextLine);
            }

            // 切换场景或禁用组件时，避免游戏时间永久停留在 0。
            if (isOpen)
            {
                RestoreGameTime();
                isOpen = false;
            }
        }

        /// <summary>
        /// 从第一句话开始显示教程。
        /// </summary>
        public void OpenTutorial()
        {
            if (isOpen)
            {
                return;
            }

            if (tutorialLines == null || tutorialLines.Count == 0)
            {
                SetPanelVisible(false);
                return;
            }

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            currentLineIndex = 0;
            isOpen = true;

            SetPanelVisible(true);
            RefreshContent();
            // 以“第一次触发”为准记录，之后再次进入同一场景不再自动弹出。
            MarkTutorialCompleted();
            tutorialOpened?.Invoke();
        }

        /// <summary>
        /// 显示下一句话；当前已经是最后一句时关闭教程。
        /// 该方法也可以直接绑定到其他 Button 或 Event Trigger。
        /// </summary>
        public void ShowNextLine()
        {
            if (!isOpen)
            {
                return;
            }

            int nextIndex = currentLineIndex + 1;
            if (tutorialLines == null || nextIndex >= tutorialLines.Count)
            {
                CloseTutorial();
                return;
            }

            currentLineIndex = nextIndex;
            RefreshContent();
        }

        /// <summary>
        /// 立即关闭教程并恢复进入教程前的游戏时间。
        /// </summary>
        public void CloseTutorial()
        {
            if (!isOpen)
            {
                SetPanelVisible(false);
                return;
            }

            isOpen = false;
            RestoreGameTime();
            SetPanelVisible(false);
            tutorialClosed?.Invoke();
        }

        private void RefreshContent()
        {
            if (dialogueText != null)
            {
                dialogueText.text = tutorialLines[currentLineIndex] ??
                                    string.Empty;
            }

            RefreshImage();

            if (progressText != null)
            {
                progressText.text =
                    $"{currentLineIndex + 1} / {tutorialLines.Count}";
            }

            if (continueHintText != null)
            {
                bool isLastLine =
                    currentLineIndex >= tutorialLines.Count - 1;
                continueHintText.text =
                    isLastLine ? finishHint : continueHint;
            }
        }

        private void RefreshImage()
        {
            if (tutorialImage == null)
            {
                return;
            }

            Sprite currentSprite =
                tutorialSprites != null &&
                currentLineIndex < tutorialSprites.Count
                    ? tutorialSprites[currentLineIndex]
                    : null;

            tutorialImage.sprite = currentSprite;
            // 当前页没有配置图片时隐藏组件，避免继续显示上一页图片。
            tutorialImage.enabled = currentSprite != null;
        }

        private void RestoreGameTime()
        {
            Time.timeScale = previousTimeScale;
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot.activeSelf != visible)
            {
                panelRoot.SetActive(visible);
            }
        }

        private bool HasCompletedTutorial()
        {
            return PlayerPrefs.GetInt(
                GetTutorialSaveKey(),
                0) == 1;
        }

        private void MarkTutorialCompleted()
        {
            if (!showOnlyFirstVisit)
            {
                return;
            }

            PlayerPrefs.SetInt(GetTutorialSaveKey(), 1);
            PlayerPrefs.Save();
        }

        private string GetTutorialSaveKey()
        {
            string saveId = string.IsNullOrWhiteSpace(tutorialSaveId)
                ? SceneManager.GetActiveScene().name
                : tutorialSaveId.Trim();
            return $"TickTockCat.TutorialCompleted.{saveId}";
        }

        /// <summary>
        /// 供开发测试使用：在组件右键菜单中清除当前教程的完成记录。
        /// </summary>
        [ContextMenu("重置当前教程的首次进入记录")]
        public void ResetTutorialProgress()
        {
            PlayerPrefs.DeleteKey(GetTutorialSaveKey());
            PlayerPrefs.Save();
            Debug.Log(
                $"已重置教程记录：{GetTutorialSaveKey()}",
                this);
        }

        private void OnValidate()
        {
            // 运行前只整理空引用，不改动用户填写的文字内容。
            if (!hasStarted && tutorialLines == null)
            {
                tutorialLines = new List<string>();
            }

            if (!hasStarted && tutorialSprites == null)
            {
                tutorialSprites = new List<Sprite>();
            }

            if (tutorialSaveId != null)
            {
                tutorialSaveId = tutorialSaveId.Trim();
            }
        }
    }
}
