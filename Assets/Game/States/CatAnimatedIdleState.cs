using Game.Cats.Animation;
using UnityEngine;

namespace Game.Cats.States
{
    /// <summary>
    /// 支持出场等待和舔毛动作的待机状态实现。
    /// </summary>
    public sealed class CatAnimatedIdleState : ICatState
    {
        private readonly CatController cat;
        private readonly CatAnimationController animationController;
        private float idleTimeRemaining;
        private int consecutiveIdleActionCount;

        public CatAnimatedIdleState(CatController catController)
        {
            cat = catController;
            animationController = cat.GetComponentInChildren<CatAnimationController>();
        }

        public void Enter()
        {
            consecutiveIdleActionCount = 0;
            ResetIdleTimer();

            if (!animationController.IsBlockingLocomotion)
            {
                animationController.PlayIdle();
            }
        }

        public void LogicUpdate(float deltaTime)
        {
            // 跳跃出场和舔毛完整播放前，待机计时不前进。
            if (animationController.IsBlockingLocomotion)
            {
                return;
            }

            idleTimeRemaining -= deltaTime;
            if (idleTimeRemaining > 0f)
            {
                return;
            }

            if (animationController.TryChooseIdleSpecialAction(
                    out CatIdleSpecialAction selectedAction))
            {
                PlayIdleSpecialAction(selectedAction);
                return;
            }

            cat.TryChangeState(CatStateType.Walking);
        }

        public void Exit()
        {
            animationController.CancelInterruptibleAnimation();
        }

        private void PlayIdleSpecialAction(
            CatIdleSpecialAction selectedAction)
        {
            consecutiveIdleActionCount++;

            switch (selectedAction)
            {
                case CatIdleSpecialAction.Clear:
                    animationController.PlayClear(
                        HandleIdleSpecialActionCompleted);
                    break;
                case CatIdleSpecialAction.Relax:
                    animationController.PlayRelax(
                        HandleIdleSpecialActionCompleted);
                    break;
                default:
                    animationController.PlayGroom(
                        HandleIdleSpecialActionCompleted);
                    break;
            }
        }

        private void HandleIdleSpecialActionCompleted()
        {
            if (cat.RuntimeState.CurrentState != CatStateType.Idle)
            {
                return;
            }

            if (consecutiveIdleActionCount <
                    animationController.MaxConsecutiveIdleActions &&
                animationController.TryChooseIdleSpecialAction(
                    out CatIdleSpecialAction nextAction))
            {
                PlayIdleSpecialAction(nextAction);
                return;
            }

            consecutiveIdleActionCount = 0;
            ResetIdleTimer();
            animationController.PlayIdle();
        }

        private void ResetIdleTimer()
        {
            idleTimeRemaining = Random.Range(
                cat.Definition.MinIdleDuration,
                cat.Definition.MaxIdleDuration);
        }
    }
}
