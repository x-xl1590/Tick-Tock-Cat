namespace Game.Cats.States
{
    public interface ICatState
    {
        /// <summary>
        /// 进入该状态时调用一次，用于初始化动画、计时器或获取目标。
        /// </summary>
        void Enter();

        /// <summary>
        /// 状态持续期间每帧调用，处理移动、等待或检测逻辑。
        /// </summary>
        void LogicUpdate(float deltaTime);

        /// <summary>
        /// 退出该状态时调用一次，用于清理临时数据或重置动画。
        /// </summary>
        void Exit();
    }
}