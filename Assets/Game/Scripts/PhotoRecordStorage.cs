using System;
using System.IO;
using UnityEngine;

namespace Game.Photography
{
    /// <summary>
    /// 管理照片 JSON 记录。JSON 与 PNG 使用相同文件名，仅扩展名不同。
    /// </summary>
    public static class PhotoRecordStorage
    {
        public static void Save(string photoPath, PhotoRecord record)
        {
            string recordPath = GetRecordPath(photoPath);
            File.WriteAllText(recordPath, JsonUtility.ToJson(record, true));
        }

        public static bool TryLoad(string photoPath, out PhotoRecord record)
        {
            record = null;
            string recordPath = GetRecordPath(photoPath);
            if (!File.Exists(recordPath))
            {
                return false;
            }

            try
            {
                record = JsonUtility.FromJson<PhotoRecord>(
                    File.ReadAllText(recordPath));
                return record != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"读取照片记录失败：{recordPath}\n{exception.Message}");
                return false;
            }
        }

        public static PhotoRecord CreateLegacyFallback(string photoPath)
        {
            DateTime captureTime = File.Exists(photoPath)
                ? File.GetCreationTime(photoPath)
                : DateTime.MinValue;

            return new PhotoRecord
            {
                photoFileName = Path.GetFileName(photoPath),
                captureTimeIso = captureTime.ToString("O"),
                totalScore = 0,
                rating = "-"
            };
        }

        public static string GetRecordPath(string photoPath)
        {
            return Path.ChangeExtension(photoPath, ".json");
        }
    }
}
