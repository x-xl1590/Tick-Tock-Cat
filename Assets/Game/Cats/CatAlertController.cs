using System;
using Game.Alert;
using UnityEngine;

namespace Game.Cats
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CatController))]
    public sealed class CatAlertController : MonoBehaviour
    {
        private CatController cat;

        /// <summary>
        /// 当警惕值发生变化时触发（UI 可以据此计算并显示剩余倒计时）。
        /// 参数: (当前警惕值, 警惕上限)
        /// </summary>
        public event Action<float, float> AlertChanged;

        /// <summary>
        /// 警惕值爆表（倒计时归零）时触发
        /// </summary>
        public event Action AlertMaxed;

        private void Awake()
        {
            cat = GetComponent<CatController>();
        }
        // 在 CatAlertController.cs 中加入以下代码：

        private void OnEnable()
        {
            // 竖起耳朵监听全服的刺激信号
            GlobalStimulusBroadcaster.StimulusEmitted += ReceiveStimulus;
        }

        private void OnDisable()
        {
            // 销毁或离场时取消监听，防止内存泄漏
            GlobalStimulusBroadcaster.StimulusEmitted -= ReceiveStimulus;
        }
        private void Update()
        {
            if (!cat.IsInitialized) return;

            // 状态限制：如果已经在准备逃跑或离场，停止自然计时
            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing ||
                currentState == CatStateType.Removed)
            {
                return;
            }

            // 【核心修改】：警惕值随时间自动上升，模拟倒计时流逝
            // 注：虽然配置里变量名暂定为 alertRecoveryRate，但此时它的实际作用是“每秒自然增长率”
            float naturalIncrease = cat.Definition.AlertRecoveryRate * Time.deltaTime;

            if (naturalIncrease > 0f)
            {
                float newAlert = cat.RuntimeState.CurrentAlert + naturalIncrease;
                ApplyAlertChange(newAlert);
            }
        }

        /// <summary>
        /// 暴露给外部（相机系统、广播系统）的受激接口
        /// </summary>
        public void ReceiveStimulus(StimulusEvent stimulus)
        {
            if (!cat.IsInitialized) return;

            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing)
            {
                return;
            }

            // 1. 根据刺激类型，查找敏感度乘区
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

            // 2. 外部刺激会进一步大幅增加警惕值（相当于大幅扣除倒计时时间）
            float alertIncrease = stimulus.BaseIntensity * sensitivity;
            float newAlert = cat.RuntimeState.CurrentAlert + alertIncrease;

            ApplyAlertChange(newAlert);
        }

        /// <summary>
        /// 统一处理警惕值写入与爆表判定
        /// </summary>
        private void ApplyAlertChange(float newAlert)
        {
            if (cat.RuntimeState.SetAlert(newAlert, cat.Definition.AlertMaximum))
            {
                // 广播数值更新，UI 会把 (AlertMaximum - CurrentAlert) 换算成秒数显示
                AlertChanged?.Invoke(cat.RuntimeState.CurrentAlert, cat.Definition.AlertMaximum);

                // 爆表判定（倒计时归零）
                if (cat.RuntimeState.CurrentAlert >= cat.Definition.AlertMaximum)
                {
                    AlertMaxed?.Invoke();

                    // 强制大脑切入逃跑状态
                    cat.TryChangeState(CatStateType.EscapeCountdown);
                }
            }
        }
    }
}