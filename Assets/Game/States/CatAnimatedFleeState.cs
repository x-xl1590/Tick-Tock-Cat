using Game.Cats.Animation;
using UnityEngine;

namespace Game.Cats.States
{
    /// <summary>
    /// 带动画表现的逃跑状态。首版复用走路动画，后续可替换为独立的奔跑动画。
    /// </summary>
    public sealed class CatAnimatedFleeState : ICatState
    {
        private readonly CatController cat;
        private readonly CatMovementController movement;
        private readonly CatAnimationController animationController;
        private CatNavigationNode previousNode;

        public CatAnimatedFleeState(CatController catController)
        {
            cat = catController;
            movement = cat.GetComponent<CatMovementController>();
            animationController =
                cat.GetComponentInChildren<CatAnimationController>();
        }

        public void Enter()
        {
            Debug.Log($"[{cat.gameObject.name}] 正在逃离现场！", cat);
            previousNode = null;
            movement.DestinationReached += HandleDestinationReached;

            // 当前没有独立奔跑素材，逃跑移动暂时复用走路循环动画。
            animationController.PlayWalk();
            FindNextFleeLink();
        }

        public void LogicUpdate(float deltaTime)
        {
        }

        public void Exit()
        {
            movement.DestinationReached -= HandleDestinationReached;
            movement.StopMovement();
            animationController.CancelInterruptibleAnimation();
        }

        private void FindNextFleeLink()
        {
            if (movement.CurrentNode == null)
            {
                Debug.LogWarning(
                    $"[{cat.gameObject.name}] 逃跑时没有当前节点，强制离场。",
                    cat);
                cat.TryChangeState(CatStateType.Removed);
                return;
            }

            CatNavigationLink selectedLink = FindDirectExitLink();
            if (selectedLink == null)
            {
                selectedLink = FindForwardLink();
            }

            if (selectedLink == null)
            {
                selectedLink = movement.CurrentNode.GetRandomLink(true);
            }

            if (selectedLink == null)
            {
                Debug.LogWarning(
                    $"[{cat.gameObject.name}] 逃跑时无路可走，强制离场。",
                    cat);
                cat.TryChangeState(CatStateType.Removed);
                return;
            }

            previousNode = movement.CurrentNode;
            movement.MoveAlongLink(selectedLink);
        }

        private CatNavigationLink FindDirectExitLink()
        {
            foreach (CatNavigationLink link in movement.CurrentNode.Links)
            {
                if (link != null &&
                    link.IsValid &&
                    link.TargetNode.NodeType == CatNodeType.Exit)
                {
                    return link;
                }
            }

            return null;
        }

        private CatNavigationLink FindForwardLink()
        {
            foreach (CatNavigationLink link in movement.CurrentNode.Links)
            {
                if (link != null &&
                    link.IsValid &&
                    link.TargetNode != previousNode)
                {
                    return link;
                }
            }

            return null;
        }

        private void HandleDestinationReached(CatNavigationNode node)
        {
            if (node.NodeType == CatNodeType.Exit)
            {
                Debug.Log($"[{cat.gameObject.name}] 成功抵达出口，离场！", cat);
                cat.TryChangeState(CatStateType.Removed);
                return;
            }

            // 到达中间节点后保持走路循环动画，继续寻找出口。
            animationController.PlayWalk();
            FindNextFleeLink();
        }
    }
}
