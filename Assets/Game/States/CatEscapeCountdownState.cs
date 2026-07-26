using UnityEngine;

namespace Game.Cats.States
{
    public class CatEscapeCountdownState : ICatState
    {
        private readonly CatController cat;

        public CatEscapeCountdownState(CatController catController)
        {
            cat = catController;
        }

        public void Enter()
        {
            // 兼容旧场景或旧调用：倒计时就是警惕值的显示，不再启动第二段计时。
            cat.GetComponent<CatMovementController>().StopMovement();
        }

        public void LogicUpdate(float deltaTime)
        {
            // 下一帧进入逃跑，避免在状态 Enter 中嵌套切换状态机。
            cat.TryChangeState(CatStateType.Fleeing);
        }

        public void Exit()
        {
        }
    }
}
