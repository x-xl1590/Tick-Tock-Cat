using System;
using System.Collections.Generic;

namespace Game.Photography
{
    /// <summary>
    /// 统一结算窗口和相册的显示文本，避免两个界面出现不同翻译。
    /// </summary>
    public static class PhotoRecordFormatter
    {
        public static string FormatCaptureTime(PhotoRecord record)
        {
            return TryGetCaptureTime(record, out DateTime captureTime)
                ? captureTime.ToString("yyyy-MM-dd HH:mm:ss")
                : "时间无记录";
        }

        public static string FormatCatNames(PhotoRecord record)
        {
            if (record == null || record.cats == null || record.cats.Count == 0)
            {
                return "未拍到小猫";
            }

            List<string> names = new List<string>();
            foreach (PhotoCatRecord cat in record.cats)
            {
                names.Add(string.IsNullOrWhiteSpace(cat.catName)
                    ? "未命名小猫"
                    : cat.catName);
            }

            return string.Join("、", names);
        }

        public static string FormatStates(PhotoRecord record)
        {
            if (record == null || record.cats == null || record.cats.Count == 0)
            {
                return "-";
            }

            List<string> states = new List<string>();
            foreach (PhotoCatRecord cat in record.cats)
            {
                states.Add(TranslateState(cat.state));
            }

            return string.Join("、", states);
        }

        public static string FormatActions(PhotoRecord record)
        {
            if (record == null || record.cats == null || record.cats.Count == 0)
            {
                return "-";
            }

            List<string> actions = new List<string>();
            foreach (PhotoCatRecord cat in record.cats)
            {
                actions.Add(TranslateAction(cat.action));
            }

            return string.Join("、", actions);
        }

        public static bool TryGetCaptureTime(
            PhotoRecord record,
            out DateTime captureTime)
        {
            captureTime = default;
            return record != null &&
                   DateTime.TryParse(
                       record.captureTimeIso,
                       null,
                       System.Globalization.DateTimeStyles.RoundtripKind,
                       out captureTime);
        }

        private static string TranslateState(string state)
        {
            switch (state)
            {
                case "Idle": return "待机";
                case "Walking": return "行走";
                case "Observing": return "观察";
                case "SpecialAction": return "特殊动作";
                case "EscapeCountdown": return "准备离开";
                case "Fleeing": return "逃跑";
                case "Removed": return "已离场";
                default: return string.IsNullOrWhiteSpace(state) ? "-" : state;
            }
        }

        private static string TranslateAction(string action)
        {
            switch (action)
            {
                case "Idle": return "待机";
                case "Walk": return "行走";
                case "Groom": return "舔毛";
                case "Clear": return "清理";
                case "Relax": return "放松";
                case "Stretch": return "伸懒腰";
                case "Scare": return "受惊逃跑";
                case "Jump": return "跳跃";
                case "Entrance": return "跳跃出场";
                case "StandUp": return "起身";
                case "WalkToIdle": return "坐下";
                case "PerfectMoment": return "完美瞬间";
                case "Blurred": return "模糊状态";
                default: return string.IsNullOrWhiteSpace(action) ? "-" : action;
            }
        }
    }
}
