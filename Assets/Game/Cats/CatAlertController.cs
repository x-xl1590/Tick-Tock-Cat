using System;
using Game.Alert;
using Game.Cats.Animation;
using UnityEngine;

namespace Game.Cats
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CatController))]
    public sealed class CatAlertController : MonoBehaviour
    {
        private CatController cat;
        private CatAnimationController animationController;
        private bool escapeQueued;

        /// <summary>
        /// 警惕值变化时触发。参数为当前值和上限。
        /// </summary>
        public event Action<float, float> AlertChanged;

        /// <summary>
        /// 警惕值达到上限时触发。
        /// </summary>
        public event Action AlertMaxed;

        private void Awake()
        {
            cat = GetComponent<CatController>();
            animationController = GetComponentInChildren<CatAnimationController>();
        }

        private void OnEnable()
        {
            GlobalStimulusBroadcaster.StimulusEmitted += ReceiveStimulus;
        }

        private void OnDisable()
        {
            GlobalStimulusBroadcaster.StimulusEmitted -= ReceiveStimulus;
            if (animationController != null)
            {
                animationController.AnimationCompleted -= HandleLockedAnimationCompleted;
            }
        }

        private void Update()
        {
            if (!cat.IsInitialized)
            {
                return;
            }

            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing ||
                currentState == CatStateType.Removed)
            {
                return;
            }

            // 当前配置字段名仍为恢复率，但现有玩法把它作为每秒自然增长值使用。
            float naturalIncrease =
                cat.Definition.AlertRecoveryRate * Time.deltaTime;
            if (naturalIncrease > 0f)
            {
                ApplyAlertChange(cat.RuntimeState.CurrentAlert + naturalIncrease);
            }
        }

        /// <summary>
        /// 接收相机、快门和闪光灯等外部刺激。
        /// </summary>
        public void ReceiveStimulus(StimulusEvent stimulus)
        {
            if (!cat.IsInitialized)
            {
                return;
            }

            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing)
            {
                return;
            }

            float sensitivity = 1f;
            switch (stimulus.Type)
            {
                case StimulusType.Shutter:
                case StimulusType.RepeatedShutter:
                    sensitivity = cat.Definition.ShutterSensitivity;
                    break;
                case StimulusType.Flash:
                    sensitivity = cat.Definition.FlashSensitivity;
                    break;
                case StimulusType.CameraProximity:
                    sensitivity = cat.Definition.CameraProximitySensitivity;
                    break;
                case StimulusType.CameraFastMovement:
                    sensitivity = cat.Definition.CameraMovementSensitivity;
                    break;
            }

            float alertIncrease = stimulus.BaseIntensity * sensitivity;
            ApplyAlertChange(cat.RuntimeState.CurrentAlert + alertIncrease);
        }

        private void ApplyAlertChange(float newAlert)
        {
            if (!cat.RuntimeState.SetAlert(newAlert, cat.Definition.AlertMaximum))
            {
                return;
            }

            AlertChanged?.Invoke(
                cat.RuntimeState.CurrentAlert,
                cat.Definition.AlertMaximum);

            if (cat.RuntimeState.CurrentAlert >= cat.Definition.AlertMaximum)
            {
                AlertMaxed?.Invoke();
                RequestEscapeCountdown();
            }
        }

        private void RequestEscapeCountdown()
        {
            // 舔毛和伸懒腰不可打断：警惕满后先排队，动作结束再逃离。
            if (animationController != null && animationController.IsUninterruptible)
            {
                if (!escapeQueued)
                {
                    escapeQueued = true;
                    animationController.AnimationCompleted +=
                        HandleLockedAnimationCompleted;
                }

                return;
            }

            escapeQueued = false;
            cat.TryChangeState(CatStateType.EscapeCountdown);
        }

        private void HandleLockedAnimationCompleted()
        {
            animationController.AnimationCompleted -= HandleLockedAnimationCompleted;
            escapeQueued = false;

            if (cat.IsInitialized &&
                cat.RuntimeState.CurrentAlert >= cat.Definition.AlertMaximum)
            {
                RequestEscapeCountdown();
            }
        }
    }
}
