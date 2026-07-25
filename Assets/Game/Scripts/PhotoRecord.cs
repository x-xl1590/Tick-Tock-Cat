using System;
using System.Collections.Generic;

namespace Game.Photography
{
    /// <summary>
    /// 可持久化的单只小猫拍摄结果，不保存任何场景对象引用。
    /// </summary>
    [Serializable]
    public sealed class PhotoCatRecord
    {
        public string catId;
        public string catName;
        public string state;
        public string action;
        public int score;
        public float visibility;
        public float subjectArea;
        public bool fullyInFrame;
        public bool isBlurred;
        public float scoreMultiplier = 1f;
    }

    /// <summary>
    /// 与 PNG 一起保存的照片记录，供结算窗口和相册共同读取。
    /// </summary>
    [Serializable]
    public sealed class PhotoRecord
    {
        public string photoFileName;
        public string captureTimeIso;
        public int totalScore;
        public string rating;
        public List<PhotoCatRecord> cats = new List<PhotoCatRecord>();
    }
}
