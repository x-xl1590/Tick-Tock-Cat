using System;
using System.Collections.Generic;
using Game.Cats.Animation;
using UnityEngine;

namespace Game.Cats.States
{
    [DisallowMultipleComponent]
    public sealed class CatStateMachine : MonoBehaviour
    {
        private ICatState currentState;
        private readonly Dictionary<Type, ICatState> states =
            new Dictionary<Type, ICatState>();

        /// <summary>
        /// 状态发生改变时触发，方便 UI 或调试工具监听。
        /// </summary>
        public event Action<ICatState> OnStateChanged;

        public ICatState CurrentState => currentState;

        private void Update()
        {
            currentState?.LogicUpdate(Time.deltaTime);
        }

        /// <summary>
        /// 注册一个状态实例。
        /// </summary>
        public void RegisterState(ICatState state)
        {
            Type type = state.GetType();
            if (states.ContainsKey(type))
            {
                Debug.LogWarning(
                    $"[CatStateMachine] 状态 {type.Name} 已存在，请勿重复注册。",
                    this);
                return;
            }

            states.Add(type, CreateAnimationAwareState(state));
        }

        /// <summary>
        /// 现有 CatController 仍注册旧状态类型。这里保留原类型作为索引，
        /// 但在存在动画控制器时换成支持动画阶段的新实现，避免破坏现有调用。
        /// </summary>
        private ICatState CreateAnimationAwareState(ICatState state)
        {
            if (GetComponentInChildren<CatAnimationController>() == null)
            {
                return state;
            }

            CatController cat = GetComponent<CatController>();
            if (state is CatIdleState)
            {
                return new CatAnimatedIdleState(cat);
            }

            if (state is CatWalkState)
            {
                return new CatAnimatedWalkState(cat);
            }

            if (state is CatFleeState)
            {
                return new CatAnimatedFleeState(cat);
            }

            return state;
        }

        /// <summary>
        /// 切换到指定类型的状态。
        /// </summary>
        /// <typeparam name="T">实现了 ICatState 的具体状态类。</typeparam>
        public void ChangeState<T>() where T : ICatState
        {
            Type type = typeof(T);
            if (!states.TryGetValue(type, out ICatState nextState))
            {
                Debug.LogError(
                    $"[CatStateMachine] 试图切换到未注册的状态：{type.Name}",
                    this);
                return;
            }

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
        /// 强制清空当前状态，例如猫咪已被销毁或移出场景时。
        /// </summary>
        public void ClearState()
        {
            currentState?.Exit();
            currentState = null;
        }
    }
}
