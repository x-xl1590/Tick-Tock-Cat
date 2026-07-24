using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Cats.States
{
    [DisallowMultipleComponent]
    public sealed class CatStateMachine : MonoBehaviour
    {
        private ICatState currentState;
        private readonly Dictionary<Type, ICatState> states = new Dictionary<Type, ICatState>();

        /// <summary>
        /// 当状态发生改变时触发，方便 UI 或调试工具监听。
        /// </summary>
        public event Action<ICatState> OnStateChanged;

        public ICatState CurrentState => currentState;

        private void Update()
        {
            // 只有在存在当前状态时才执行更新逻辑
            currentState?.LogicUpdate(Time.deltaTime);
        }

        /// <summary>
        /// 注册一个状态实例。建议在 Awake 或 Start 中一次性注册所有可能的状态。
        /// </summary>
        public void RegisterState(ICatState state)
        {
            Type type = state.GetType();
            if (!states.ContainsKey(type))
            {
                states.Add(type, state);
            }
            else
            {
                Debug.LogWarning($"[CatStateMachine] 状态 {type.Name} 已存在，请勿重复注册。");
            }
        }

        /// <summary>
        /// 切换到指定类型的状态。
        /// </summary>
        /// <typeparam name="T">实现了 ICatState 的具体状态类</typeparam>
        public void ChangeState<T>() where T : ICatState
        {
            Type type = typeof(T);
            if (!states.TryGetValue(type, out ICatState nextState))
            {
                Debug.LogError($"[CatStateMachine] 试图切换到未注册的状态: {type.Name}");
                return;
            }

            // 防止重复进入相同状态（除非有特殊逻辑要求强制重置）
            if (currentState == nextState)
            {
                return;
            }

            currentState?.Exit();
            currentState = nextState;
            currentState.Enter();

            OnStateChanged?.Invoke(currentState);
        }

        /// <summary>
        /// 强制清空当前状态（例如猫咪已被销毁或移出场景时）
        /// </summary>
        public void ClearState()
        {
            currentState?.Exit();
            currentState = null;
        }
    }
}