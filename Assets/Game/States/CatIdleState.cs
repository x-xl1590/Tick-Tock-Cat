using UnityEngine;

namespace Game.Cats.States
{
    public class CatIdleState : ICatState
    {
        private readonly CatController cat;
        private float idleTimeRemaining;

        public CatIdleState(CatController catController)
        {
            cat = catController;
        }

        public void Enter()
        {
            // 从 Definition 中读取配置的时长
            idleTimeRemaining = Random.Range(
                cat.Definition.MinIdleDuration,
                cat.Definition.MaxIdleDuration);

            // TODO: 调用动画系统播放 Idle
        }

        public void LogicUpdate(float deltaTime)
        {
            idleTimeRemaining -= deltaTime;
            if (idleTimeRemaining <= 0f)
            {
                // 发呆结束，请求切换到行走状态
                cat.TryChangeState(CatStateType.Walking);
            }
        }

        public void Exit()
        {
            // 如果发呆被打断（比如被拍照闪光灯吓到），在这里清理
        }
    }
}