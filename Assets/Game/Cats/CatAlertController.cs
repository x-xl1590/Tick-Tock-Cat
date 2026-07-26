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
        private float foodSlowUntil;
        private float foodAlertGrowthMultiplier = 1f;

        /// <summary>
        /// 警惕值变化时触发。参数为当前值和上限。
        /// </summary>
        public event Action<float, float> AlertChanged;

        /// <summary>
        /// 警惕值达到上限时触发。
        /// </summary>
        public event Action AlertMaxed;

        /// <summary>
        /// 当前自然警惕增长速度，供倒计时 UI 计算剩余时间。
        /// </summary>
        public float CurrentNaturalGrowthRate
        {
            get
            {
                if (cat == null || !cat.IsInitialized)
                {
                    return 0f;
                }

                float multiplier =
                    Time.time < foodSlowUntil
                        ? foodAlertGrowthMultiplier
                        : 1f;
                return cat.Definition.AlertRecoveryRate *
                       multiplier;
            }
        }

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
                CurrentNaturalGrowthRate *
                Time.deltaTime;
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
                currentState == CatStateType.Fleeing ||
                currentState == CatStateType.Removed)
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

            float distanceMultiplier =
                GetCameraDistanceMultiplier(stimulus);
            float alertIncrease =
                stimulus.BaseIntensity *
                sensitivity *
                distanceMultiplier;
            ApplyAlertChange(cat.RuntimeState.CurrentAlert + alertIncrease);
        }

        /// <summary>
        /// 使用猫粮：立即降低警惕，并在一段时间内减慢自然警惕增长。
        /// 已经进入逃跑流程的猫不会被猫粮强行拉回。
        /// </summary>
        public bool ApplyCatFoodEffect(
            float alertReductionRatio,
            float slowDuration,
            float growthMultiplier)
        {
            if (!cat.IsInitialized)
            {
                return false;
            }

            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing ||
                currentState == CatStateType.Removed)
            {
                return false;
            }

            float safeDuration = Mathf.Max(0f, slowDuration);
            float safeMultiplier = Mathf.Clamp01(growthMultiplier);
            if (Time.time >= foodSlowUntil)
            {
                foodAlertGrowthMultiplier = safeMultiplier;
                foodSlowUntil = Time.time + safeDuration;
            }
            else
            {
                foodAlertGrowthMultiplier = Mathf.Min(
                    foodAlertGrowthMultiplier,
                    safeMultiplier);
                foodSlowUntil += safeDuration;
            }

            float reduction =
                cat.Definition.AlertMaximum *
                Mathf.Clamp01(alertReductionRatio);
            ApplyAlertChange(
                cat.RuntimeState.CurrentAlert - reduction);
            return true;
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
                RequestFlee();
            }
        }

        private void RequestFlee()
        {
            // 不可打断动作结束后再逃跑，避免动画在中途被走路循环覆盖。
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
            cat.TryChangeState(CatStateType.Fleeing);
        }

        private void HandleLockedAnimationCompleted()
        {
            animationController.AnimationCompleted -= HandleLockedAnimationCompleted;
            escapeQueued = false;

            if (cat.IsInitialized &&
                cat.RuntimeState.CurrentState != CatStateType.Fleeing &&
                cat.RuntimeState.CurrentState != CatStateType.Removed &&
                cat.RuntimeState.CurrentAlert >= cat.Definition.AlertMaximum)
            {
                RequestFlee();
            }
        }

        private float GetCameraDistanceMultiplier(
            StimulusEvent stimulus)
        {
            switch (stimulus.Type)
            {
                case StimulusType.CameraProximity:
                case StimulusType.CameraFastMovement:
                case StimulusType.Shutter:
                case StimulusType.RepeatedShutter:
                case StimulusType.Flash:
                    float distance = Vector2.Distance(
                        transform.position,
                        stimulus.Position);
                    return Mathf.Clamp01(
                        1f -
                        distance /
                        cat.Definition.CameraStimulusRadius);
                default:
                    return 1f;
            }
        }
    }
}
