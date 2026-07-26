using System;
using System.IO;
using UnityEngine;

namespace Game.Photography
{
    /// <summary>
    /// 首版照片评分。每项规则保持独立，方便后续替换或增加评分模块。
    /// </summary>
    public static class PhotoScoringService
    {
        public static PhotoRecord CreateRecord(string photoPath, PhotoContext context)
        {
            PhotoRecord record = new PhotoRecord
            {
                photoFileName = Path.GetFileName(photoPath),
                captureTimeIso = context.CaptureTime.ToString("O")
            };

            foreach (PhotographedCat photographedCat in context.CatsInFrame)
            {
                PhotoCatRecord catRecord = CreateCatRecord(photographedCat);
                record.cats.Add(catRecord);
                record.totalScore += catRecord.score;
            }

            // 多只猫同框时给予额外奖励。
            record.totalScore += Mathf.Max(0, record.cats.Count - 1) * 50;
            record.rating = CalculateRating(record.totalScore, record.cats.Count);
            return record;
        }

        private static PhotoCatRecord CreateCatRecord(PhotographedCat photographedCat)
        {
            CatDefinition definition = photographedCat.Cat.Definition;
            bool scoresZero =
                photographedCat.ActionTag == "Scare";
            float subjectArea = Mathf.Max(
                0f,
                photographedCat.ViewportRect.width * photographedCat.ViewportRect.height);

            int completenessScore =
                Mathf.RoundToInt(Mathf.Clamp01(photographedCat.VisibilityPercentage) * 50f);
            int sizeScore =
                Mathf.RoundToInt(Mathf.Clamp01(subjectArea / 0.15f) * 40f);
            int compositionScore = CalculateCompositionScore(
                photographedCat.ViewportRect.center);
            int actionBonus = CalculateActionBonus(photographedCat.ActionTag);

            int scoreBeforeRarity =
                definition.BasePhotoScore +
                completenessScore +
                sizeScore +
                compositionScore;
            int normalScore =
                Mathf.RoundToInt(scoreBeforeRarity * definition.RarityMultiplier) +
                actionBonus;
            int catScore = scoresZero
                ? 0
                : Mathf.RoundToInt(
                    normalScore *
                    Mathf.Clamp01(photographedCat.ScoreMultiplier));

            return new PhotoCatRecord
            {
                catId = definition.CatId,
                catName = definition.DisplayName,
                state = photographedCat.CurrentState.ToString(),
                action = photographedCat.ActionTag,
                score = Mathf.Max(0, catScore),
                visibility = photographedCat.VisibilityPercentage,
                subjectArea = subjectArea,
                fullyInFrame = photographedCat.IsFullyInFrame,
                isBlurred = photographedCat.IsBlurred,
                scoreMultiplier = photographedCat.ScoreMultiplier
            };
        }

        private static int CalculateCompositionScore(Vector2 subjectCenter)
        {
            float distanceFromCenter = Vector2.Distance(
                subjectCenter,
                new Vector2(0.5f, 0.5f));
            float normalizedDistance = Mathf.Clamp01(distanceFromCenter / 0.7071f);
            return Mathf.RoundToInt((1f - normalizedDistance) * 40f);
        }

        private static int CalculateActionBonus(string action)
        {
            switch (action)
            {
                case "Groom":
                    return 50;
                case "Stretch":
                    return 60;
                case "Jump":
                case "Entrance":
                    return 40;
                case "Walk":
                    return 10;
                default:
                    return 0;
            }
        }

        private static string CalculateRating(int totalScore, int catCount)
        {
            if (catCount == 0)
            {
                return "-";
            }

            if (totalScore >= 500) return "S";
            if (totalScore >= 350) return "A";
            if (totalScore >= 220) return "B";
            if (totalScore >= 100) return "C";
            return "D";
        }
    }
}
