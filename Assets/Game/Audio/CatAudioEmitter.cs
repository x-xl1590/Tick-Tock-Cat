using System.Collections;
using Game.Cats;
using Game.Cats.Animation;
using UnityEngine;

namespace Game.Audio
{
    public enum CatAudioRole
    {
        OrangeCat,
        BlackCat,
        FinaleCat
    }

    /// <summary>
    /// 把小猫动画和状态转换成音频事件。
    /// 当前首只橘猫自动使用入场与脚步，叫声可由 Animation Event 触发。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CatAnimationController))]
    public sealed class CatAudioEmitter : MonoBehaviour
    {
        [SerializeField] private CatAudioRole role = CatAudioRole.OrangeCat;
        [SerializeField, Min(0.05f)] private float footstepInterval = 0.28f;

        private CatAnimationController animationController;
        private CatController catController;
        private Coroutine footstepCoroutine;

        private void Awake()
        {
            animationController = GetComponent<CatAnimationController>();
            catController = GetComponentInParent<CatController>();
        }

        private void OnEnable()
        {
            animationController.ActionChanged += HandleActionChanged;
            if (catController != null)
            {
                catController.StateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            animationController.ActionChanged -= HandleActionChanged;
            if (catController != null)
            {
                catController.StateChanged -= HandleStateChanged;
            }

            StopFootsteps();
        }

        /// <summary>
        /// 可放到猫叫动画对应帧上的 Animation Event。
        /// </summary>
        public void AnimationEvent_PlayVocal()
        {
            if (role == CatAudioRole.OrangeCat)
            {
                AudioManager.Instance.PlayAtPosition(
                    AudioCueId.OrangeCatMeow,
                    transform.position);
            }
        }

        /// <summary>
        /// 供后续黑猫出生提示逻辑调用。
        /// </summary>
        public void PlayOmen()
        {
            AudioCueId cue = role == CatAudioRole.BlackCat
                ? AudioCueId.ShadowOmen
                : AudioCueId.FinaleOmen;
            AudioManager.Instance.PlayAtPosition(cue, transform.position);
        }

        /// <summary>
        /// 供后续终局猫回眸窗口逻辑调用。
        /// </summary>
        public void PlayHighlight()
        {
            if (role == CatAudioRole.FinaleCat)
            {
                AudioManager.Instance.PlayAtPosition(
                    AudioCueId.FinaleHighlight,
                    transform.position);
            }
        }

        private void HandleActionChanged(string actionTag)
        {
            if (actionTag == "Entrance")
            {
                AudioManager.Instance.PlayAtPosition(
                    GetEntranceCue(),
                    transform.position);
            }

            if (actionTag == "Walk")
            {
                StartFootsteps();
            }
            else
            {
                StopFootsteps();
            }
        }

        private void HandleStateChanged(
            CatStateType previousState,
            CatStateType nextState)
        {
            if (nextState != CatStateType.Removed)
            {
                return;
            }

            AudioCueId? exitCue = GetExitCue();
            if (exitCue.HasValue)
            {
                AudioManager.Instance.PlayAtPosition(
                    exitCue.Value,
                    transform.position);
            }
        }

        private void StartFootsteps()
        {
            if (footstepCoroutine == null)
            {
                footstepCoroutine = StartCoroutine(PlayFootsteps());
            }
        }

        private void StopFootsteps()
        {
            if (footstepCoroutine == null)
            {
                return;
            }

            StopCoroutine(footstepCoroutine);
            footstepCoroutine = null;
        }

        private IEnumerator PlayFootsteps()
        {
            WaitForSeconds delay = new WaitForSeconds(footstepInterval);
            while (true)
            {
                yield return delay;
                AudioManager.Instance.PlayAtPosition(
                    GetFootstepCue(),
                    transform.position);
            }
        }

        private AudioCueId GetEntranceCue()
        {
            switch (role)
            {
                case CatAudioRole.BlackCat:
                    return AudioCueId.BlackCatDash;
                case CatAudioRole.FinaleCat:
                    return AudioCueId.FinaleCatEntrance;
                default:
                    return AudioCueId.OrangeCatEntrance;
            }
        }

        private AudioCueId GetFootstepCue()
        {
            return role == CatAudioRole.BlackCat
                ? AudioCueId.BlackCatFootstep
                : AudioCueId.OrangeCatFootstep;
        }

        private AudioCueId? GetExitCue()
        {
            switch (role)
            {
                case CatAudioRole.BlackCat:
                    return AudioCueId.BlackCatExit;
                case CatAudioRole.FinaleCat:
                    return AudioCueId.FinaleCatExit;
                default:
                    return null;
            }
        }
    }
}
