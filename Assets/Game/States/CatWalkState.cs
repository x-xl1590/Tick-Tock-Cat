using UnityEngine;

namespace Game.Cats.States
{
    public class CatWalkState : ICatState
    {
        private readonly CatController cat;
        private readonly CatMovementController movement;

        public CatWalkState(CatController catController)
        {
            cat = catController;
            movement = cat.GetComponent<CatMovementController>();
        }

        public void Enter()
        {
            CatNavigationLink nextLink = movement.CurrentNode.GetRandomLink();

            if (nextLink == null || !nextLink.IsValid)
            {
                // 如果无路可走，立刻切回 Idle
                cat.TryChangeState(CatStateType.Idle);
                return;
            }

            // 订阅到达事件，并通知腿开始移动
            movement.DestinationReached += OnDestinationReached;
            movement.MoveToNode(nextLink.TargetNode);

            // TODO: 调用动画系统播放 Walk
        }

        public void LogicUpdate(float deltaTime)
        {
            // Walk 状态的 Update 里不需要写任何逻辑，全靠事件驱动
        }

        public void Exit()
        {
            // 无论是因为到达目的地自然退出，还是被拍照惊吓强制打断，
            // 都要确保取消订阅并刹车。
            movement.DestinationReached -= OnDestinationReached;
            movement.StopMovement();
        }

        private void OnDestinationReached(CatNavigationNode node)
        {
            // 抵达目标，请求切回发呆状态
            cat.TryChangeState(CatStateType.Idle);
        }
    }
}