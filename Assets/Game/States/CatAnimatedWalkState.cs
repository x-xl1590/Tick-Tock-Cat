using Game.Cats.Animation;

namespace Game.Cats.States
{
    /// <summary>
    /// 支持起身、落座、伸懒腰和跳跃连接的行走状态实现。
    /// </summary>
    public sealed class CatAnimatedWalkState : ICatState
    {
        private readonly CatController cat;
        private readonly CatMovementController movement;
        private readonly CatAnimationController animationController;

        private CatNavigationLink currentLink;
        private float stretchTimeRemaining;
        private bool active;
        private bool shouldStretch;
        private bool stretchStarted;
        private bool destinationReached;

        public CatAnimatedWalkState(CatController catController)
        {
            cat = catController;
            movement = cat.GetComponent<CatMovementController>();
            animationController = cat.GetComponentInChildren<CatAnimationController>();
        }

        public void Enter()
        {
            active = true;
            destinationReached = false;
            stretchStarted = false;

            if (movement.CurrentNode == null)
            {
                cat.TryChangeState(CatStateType.Idle);
                return;
            }

            currentLink = movement.CurrentNode.GetRandomLink();
            if (currentLink == null || !currentLink.IsValid)
            {
                cat.TryChangeState(CatStateType.Idle);
                return;
            }

            movement.DestinationReached += HandleDestinationReached;

            if (currentLink.TraversalType == CatTraversalType.Jump)
            {
                shouldStretch = false;
                movement.MoveAlongLink(currentLink);
                animationController.PlayJumpTraversal(HandleJumpAnimationCompleted);
                return;
            }

            shouldStretch = animationController.ShouldPlayStretch();
            stretchTimeRemaining = shouldStretch
                ? animationController.GetRandomStretchDelay()
                : 0f;

            // 起身动画完成前保持原地不动。
            animationController.PlayStandUp(BeginWalking);
        }

        public void LogicUpdate(float deltaTime)
        {
            if (!active ||
                !shouldStretch ||
                stretchStarted ||
                !movement.IsMoving ||
                movement.IsPaused)
            {
                return;
            }

            stretchTimeRemaining -= deltaTime;
            if (stretchTimeRemaining > 0f)
            {
                return;
            }

            stretchStarted = true;
            movement.PauseMovement();
            animationController.PlayStretch(HandleStretchCompleted);
        }

        public void Exit()
        {
            active = false;
            movement.DestinationReached -= HandleDestinationReached;
            movement.StopMovement();
            animationController.CancelInterruptibleAnimation();
        }

        private void BeginWalking()
        {
            if (!active)
            {
                return;
            }

            movement.MoveAlongLink(currentLink);
            animationController.PlayWalk();
        }

        private void HandleStretchCompleted()
        {
            if (!active || movement.TargetNode == null)
            {
                return;
            }

            animationController.PlayWalk();
            movement.ResumeMovement();
        }

        private void HandleDestinationReached(CatNavigationNode node)
        {
            destinationReached = true;

            // 跳跃动画和抛物线位移都完成后，才允许进入落座过渡。
            if (currentLink.TraversalType == CatTraversalType.Jump &&
                animationController.IsBlockingLocomotion)
            {
                return;
            }

            FinishWalking();
        }

        private void HandleJumpAnimationCompleted()
        {
            if (active && destinationReached)
            {
                FinishWalking();
            }
        }

        private void FinishWalking()
        {
            if (!active)
            {
                return;
            }

            // 从走路回待机同样经过完整过渡动画。
            animationController.PlayWalkToIdle(ChangeToIdle);
        }

        private void ChangeToIdle()
        {
            if (active)
            {
                cat.TryChangeState(CatStateType.Idle);
            }
        }
    }
}
