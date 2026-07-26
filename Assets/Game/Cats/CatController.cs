using System;
using UnityEngine;
using Game.Cats.Animation;
using Game.Cats.States;
[DisallowMultipleComponent]
[RequireComponent(typeof(CatStateMachine))]
public sealed class CatController : MonoBehaviour
{
    [Header("配置")]
    [SerializeField] private CatDefinition definition;

    [SerializeField, Tooltip("用于区分本局中的不同猫实例，场景内应保持唯一。")]
    private string instanceId;

    [Header("调试")]
    [SerializeField] private bool logInitialization = true;

    private CatRuntimeState runtimeState;

    public CatDefinition Definition => definition;
    public CatRuntimeState RuntimeState => runtimeState;
    public bool IsInitialized => runtimeState != null;

    private CatStateMachine stateMachine;// 新增状态机引用
    /// <summary>
    /// 小猫实例成功读取配置并创建本局状态后触发。
    /// </summary>
    public event Action<CatController> Initialized;
    public event Action<CatStateType, CatStateType> StateChanged;

    /// <summary>
    /// 最近距离拍到正在行走的猫时，暂停移动并播放不可打断的受惊动画。
    /// 动画结束后才正式进入逃离状态，避免逃跑循环覆盖受惊动画。
    /// </summary>
    public bool TryTriggerCloseRangeScare()
    {
        if (!IsInitialized ||
            runtimeState.CurrentState != CatStateType.Walking)
        {
            return false;
        }

        CatAnimationController animationController =
            GetComponentInChildren<CatAnimationController>();
        CatMovementController movementController =
            GetComponent<CatMovementController>();
        if (animationController == null ||
            movementController == null ||
            animationController.CurrentActionTag != "Walk")
        {
            return false;
        }

        movementController.PauseMovement();
        animationController.PlayScare(HandleScareCompleted);
        return true;
    }

    private void Awake()
    {
        Initialize();
    }

    private void Start()
    {
        // 延迟到 Start 广播，方便其他组件先在 OnEnable 中订阅。
        Initialized?.Invoke(this);
    }

    private void Initialize()
    {
        if (definition == null)
        {
            Debug.LogError("CatController 缺少 CatDefinition，已停止该小猫实例。", this);
            enabled = false;
            return;
        }

        if (string.IsNullOrWhiteSpace(instanceId))
        {
            instanceId = Guid.NewGuid().ToString("N");
        }
        else
        {
            instanceId = instanceId.Trim();
        }

        runtimeState = new CatRuntimeState(instanceId);

        // 1. 获取并初始化状态机
        stateMachine = GetComponent<CatStateMachine>();

        // 2. 注册所有行为状态
        stateMachine.RegisterState(new CatIdleState(this));
        stateMachine.RegisterState(new CatWalkState(this));
        stateMachine.RegisterState(new CatEscapeCountdownState(this));
        stateMachine.RegisterState(new CatFleeState(this));
        if (logInitialization)
        {
            Debug.Log($"小猫实例初始化完成：{definition.DisplayName}，实例 ID：{instanceId}", this);
        }

        // 3. 默认启动发呆状态
        stateMachine.ChangeState<CatIdleState>();
    }

    private void HandleScareCompleted()
    {
        if (IsInitialized &&
            runtimeState.CurrentState == CatStateType.Walking)
        {
            TryChangeState(CatStateType.Fleeing);
        }
    }

    

    /// <summary>
    /// 由状态机或行为组件统一请求状态切换，并向动画等模块广播结果。
    /// </summary>
    public bool TryChangeState(CatStateType nextState)
    {
        if (!IsInitialized)
        {
            return false;
        }

        CatStateType previousState = runtimeState.CurrentState;
        if (!runtimeState.ChangeState(nextState))
        {
            return false;
        }
        // --- 新增：根据数据枚举，驱动物理状态机切换逻辑类 ---
        switch (nextState)
        {
            case CatStateType.Idle:
                stateMachine.ChangeState<CatIdleState>();
                break;
            case CatStateType.Walking:
                stateMachine.ChangeState<CatWalkState>();
                break;
            case CatStateType.EscapeCountdown:
                stateMachine.ChangeState<CatEscapeCountdownState>();
                break;
            case CatStateType.Fleeing:
                stateMachine.ChangeState<CatFleeState>();
                break;
            case CatStateType.Removed:
                // 进入 Removed 状态后，可以直接销毁物体或放入对象池
                runtimeState.MarkRemoved();
                Destroy(gameObject);
                break;
        }
        StateChanged?.Invoke(previousState, nextState);
        return true;
    }

    private void OnValidate()
    {
        if (instanceId != null)
        {
            instanceId = instanceId.Trim();
        }
    }
}
