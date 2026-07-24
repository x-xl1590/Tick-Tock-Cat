using UnityEngine;

namespace Game.Cats.States
{
    public class CatEscapeCountdownState : ICatState
    {
        private readonly CatController cat;
        private float prepTimer;

        public CatEscapeCountdownState(CatController catController)
        {
            cat = catController;
        }

        public void Enter()
        {
            // 停下脚步（如果它正在走的话）
            cat.GetComponent<CatMovementController>().StopMovement();

            // 假设我们给它 1 秒钟的受惊/准备逃跑动画时间
            prepTimer = 1f;

            Debug.Log($"[{cat.gameObject.name}] 警惕值爆表！准备逃跑...");

            // TODO: 调用动画系统播放受惊（Surprised/Alerted）动画
        }

        public void LogicUpdate(float deltaTime)
        {
            prepTimer -= deltaTime;
            if (prepTimer <= 0f)
            {
                // 准备动作结束，正式进入逃离状态
                cat.TryChangeState(CatStateType.Fleeing);
            }
        }

        public void Exit()
        {
            // 清理逻辑
        }
    }
}