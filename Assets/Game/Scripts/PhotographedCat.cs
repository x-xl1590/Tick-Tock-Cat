using System;
using System.Collections.Generic;
using Game.Cats;
using UnityEngine;

namespace Game.Photography
{
    /// <summary>
    /// 记录单只被拍到的猫咪的具体信息
    /// </summary>
    public class PhotographedCat
    {
        public CatController Cat;
        public CatStateType CurrentState;  // 拍下瞬间的状态（如在发呆还是奔跑）
        public Rect ViewportRect;          // 猫咪在照片中的相对位置和大小 (0~1)
        public float VisibilityPercentage; // 猫咪在画面内的完整度 (0~1)
        public bool IsFullyInFrame;        // 是否完全在画面内（未被相框切断）
    }

    /// <summary>
    /// 记录单次快门产生的所有场景数据
    /// </summary>
    public class PhotoContext
    {
        public DateTime CaptureTime;
        public List<PhotographedCat> CatsInFrame = new List<PhotographedCat>();
    }
}