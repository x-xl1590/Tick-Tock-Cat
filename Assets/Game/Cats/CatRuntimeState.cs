using System;
using UnityEngine;

/// <summary>
/// 保存单只小猫在当前一局中的可变数据。
/// 该对象不会写回 CatDefinition，因此同品种的多个实例可以拥有独立状态。
/// </summary>
[Serializable]
public sealed class CatRuntimeState
{
    [SerializeField] private string instanceId;
    [SerializeField] private CatStateType currentState;
    [SerializeField] private float currentAlert;
    [SerializeField] private bool isRemoved;

    public string InstanceId => instanceId;
    public CatStateType CurrentState => currentState;
    public float CurrentAlert => currentAlert;
    public bool IsRemoved => isRemoved;

    public CatRuntimeState(string instanceId)
    {
        this.instanceId = instanceId;
        currentState = CatStateType.Idle;
        currentAlert = 0f;
        isRemoved = false;
    }

    /// <summary>
    /// 由后续状态机调用，统一修改当前状态。
    /// </summary>
    internal bool ChangeState(CatStateType nextState)
    {
        if (isRemoved || currentState == nextState)
        {
            return false;
        }

        currentState = nextState;
        return true;
    }

    /// <summary>
    /// 由后续警惕组件调用，并根据品种配置限制数值范围。
    /// </summary>
    internal bool SetAlert(float value, float maximum)
    {
        float clampedValue = Mathf.Clamp(value, 0f, Mathf.Max(1f, maximum));
        if (Mathf.Approximately(currentAlert, clampedValue))
        {
            return false;
        }

        currentAlert = clampedValue;
        return true;
    }

    /// <summary>
    /// 标记该实例已从本局移除。新一局会创建新的运行状态。
    /// </summary>
    internal void MarkRemoved()
    {
        isRemoved = true;
        currentState = CatStateType.Removed;
    }
}
