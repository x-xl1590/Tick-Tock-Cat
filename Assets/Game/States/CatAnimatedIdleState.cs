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

        public CatAnimatedIdleState(CatController catController)
        {
            cat = catController;
            animationController = cat.GetComponentInChildren<CatAnimationController>();
        }

        public void Enter()
        {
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

            if (animationController.ShouldPlayGroom())
            {
                animationController.PlayGroom(HandleGroomCompleted);
                return;
            }

            cat.TryChangeState(CatStateType.Walking);
        }

        public void Exit()
        {
            animationController.CancelInterruptibleAnimation();
        }

        private void HandleGroomCompleted()
        {
            if (cat.RuntimeState.CurrentState != CatStateType.Idle)
            {
                return;
            }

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
