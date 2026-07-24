using System;
using UnityEngine;

namespace Game.Alert
{
    public enum StimulusType
    {
        CameraProximity,      // 镜头靠近
        CameraFastMovement,   // 镜头快速晃动
        Shutter,              // 快门声
        RepeatedShutter,      // 连续快门（惩罚）
        Flash,                // 闪光灯
        CalmingItem           // 安抚道具（降低警惕）
    }

    /// <summary>
    /// 描述一次具体的刺激事件
    /// </summary>
    public struct StimulusEvent
    {
        public StimulusType Type;
        public float BaseIntensity; // 基础强度
        public Vector3 Position;    // 刺激发生的世界坐标

        public StimulusEvent(StimulusType type, float baseIntensity, Vector3 position)
        {
            Type = type;
            BaseIntensity = baseIntensity;
            Position = position;
        }
    }
    /// <summary>
    /// 全局刺激广播中心。
    /// 将“刺激源（如相机、道具）”和“接收者（如小猫）”完全解耦。
    /// </summary>
    public static class GlobalStimulusBroadcaster
    {
        public static event Action<StimulusEvent> StimulusEmitted;

        public static void Emit(StimulusEvent stimulus)
        {
            StimulusEmitted?.Invoke(stimulus);
        }
    }
}