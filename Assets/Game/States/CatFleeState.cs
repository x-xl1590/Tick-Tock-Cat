using UnityEngine;

namespace Game.Cats.States
{
    public class CatFleeState : ICatState
    {
        private readonly CatController cat;
        private readonly CatMovementController movement;

        // 记录刚刚走过的节点，防止慌不择路时反复折返跑
        private CatNavigationNode previousNode;

        public CatFleeState(CatController catController)
        {
            cat = catController;
            movement = cat.GetComponent<CatMovementController>();
        }

        public void Enter()
        {
            Debug.Log($"[{cat.gameObject.name}] 正在逃离现场！");
            previousNode = null;

            // 订阅到达事件
            movement.DestinationReached += OnDestinationReached;

            // 开始寻找第一条逃跑路线
            FindNextFleeNode();

            // TODO: 调用动画系统播放快速奔跑（Run）动画
        }

        public void LogicUpdate(float deltaTime)
        {
            // 纯物理驱动，等待到达事件
        }

        public void Exit()
        {
            movement.DestinationReached -= OnDestinationReached;
            movement.StopMovement();
        }

        /// <summary>
        /// 寻找下一步的逃跑节点
        /// </summary>
        private void FindNextFleeNode()
        {
            CatNavigationLink exitLink = null;

            // 1. 优先：寻找直接相连的 Exit 节点
            foreach (var link in movement.CurrentNode.Links)
            {
                if (link != null && link.IsValid && link.TargetNode.NodeType == CatNodeType.Exit)
                {
                    exitLink = link;
                    break;
                }
            }

            // 2. 次选：如果没看到出口，找一个没走过的正常节点继续跑
            if (exitLink == null)
            {
                foreach (var link in movement.CurrentNode.Links)
                {
                    if (link != null && link.IsValid && link.TargetNode != previousNode)
                    {
                        exitLink = link;
                        break;
                    }
                }
            }

            // 3. 兜底：如果实在走投无路（进了死胡同），允许回头或者随机找路
            if (exitLink == null)
            {
                exitLink = movement.CurrentNode.GetRandomLink();
            }

            // 4. 异常处理：如果没有配置任何连接线
            if (exitLink == null)
            {
                Debug.LogWarning($"[{cat.gameObject.name}] 逃跑时无路可走，强制离场。");
                cat.TryChangeState(CatStateType.Removed);
                return;
            }

            // 记录当前节点，然后向新目标开跑
            previousNode = movement.CurrentNode;
            movement.MoveToNode(exitLink.TargetNode);
        }

        private void OnDestinationReached(CatNavigationNode node)
        {
            // 核心修复点：到达节点后，必须检查它是不是真正的 Exit
            if (node.NodeType == CatNodeType.Exit)
            {
                // 真正到达出口，正式移除猫咪
                Debug.Log($"[{cat.gameObject.name}] 成功抵达出口，离场！");
                cat.TryChangeState(CatStateType.Removed);
            }
            else
            {
                // 还没到出口，继续接力寻找下一个节点
                FindNextFleeNode();
            }
        }
    }
}