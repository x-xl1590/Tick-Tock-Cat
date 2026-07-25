using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Audio
{
    /// <summary>
    /// 运行时自动添加到场景按钮，统一提供点击和悬停反馈。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class AudioButtonFeedback : MonoBehaviour, IPointerEnterHandler
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            button.onClick.AddListener(PlayClick);
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(PlayClick);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            AudioManager.Instance.PlayOneShot(AudioCueId.ButtonHover);
        }

        private void PlayClick()
        {
            AudioManager.Instance.PlayOneShot(AudioCueId.ButtonClick);
        }
    }
}
