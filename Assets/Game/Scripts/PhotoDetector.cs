using System.Collections.Generic;
using Game.Cats;
using Game.Cats.Animation;
using UnityEngine;

namespace Game.Photography
{
    public static class PhotoDetector
    {
        // 维护当前场景中所有可被拍摄的主体
        private static readonly HashSet<PhotoSubject> activeSubjects = new HashSet<PhotoSubject>();

        public static void RegisterSubject(PhotoSubject subject) => activeSubjects.Add(subject);
        public static void UnregisterSubject(PhotoSubject subject) => activeSubjects.Remove(subject);

        /// <summary>
        /// 分析当前相机的视野，返回照片内容上下文
        /// </summary>
        public static PhotoContext AnalyzeScene(Camera photoCamera)
        {
            PhotoContext context = new PhotoContext { CaptureTime = System.DateTime.Now };

            // 相机的标准视口范围始终是 (0,0) 到 (1,1)
            Rect cameraViewport = new Rect(0f, 0f, 1f, 1f);

            foreach (var subject in activeSubjects)
            {
                if (!subject.gameObject.activeInHierarchy || subject.Cat == null) continue;

                Bounds bounds = subject.BoundsCollider.bounds;

                // 1. 将猫咪在世界坐标中的包围盒，转换成相机的视口坐标 (0~1)
                Vector3 minViewport = photoCamera.WorldToViewportPoint(bounds.min);
                Vector3 maxViewport = photoCamera.WorldToViewportPoint(bounds.max);

                Rect catViewportRect = new Rect(
                    minViewport.x,
                    minViewport.y,
                    maxViewport.x - minViewport.x,
                    maxViewport.y - minViewport.y
                );

                // 2. 计算猫咪的视口矩形与相机相框的重叠面积
                float intersectionArea = CalculateIntersectionArea(catViewportRect, cameraViewport);
                float catTotalArea = catViewportRect.width * catViewportRect.height;

                // 防止除以 0 的异常
                float visibility = catTotalArea > 0f ? intersectionArea / catTotalArea : 0f;

                // 3. 判定入镜条件 (例如：至少有 15% 的身体在画面内才算拍到)
                if (visibility > 0.15f)
                {
                    CatAnimationController animationController =
                        subject.Cat.GetComponentInChildren<CatAnimationController>();
                    RareCatPhotoWindow rareCatPhotoWindow =
                        subject.Cat.GetComponentInChildren<RareCatPhotoWindow>();
                    string animationActionTag =
                        animationController != null
                            ? animationController.CurrentActionTag
                            : subject.Cat.RuntimeState.CurrentState.ToString();
                    bool isScared = animationActionTag == "Scare";
                    string actionTag = isScared
                        ? "Scare"
                        : rareCatPhotoWindow != null
                            ? rareCatPhotoWindow.CaptureActionTag
                            : animationActionTag;

                    PhotographedCat photoCat = new PhotographedCat
                    {
                        Cat = subject.Cat,
                        CurrentState = isScared
                            ? CatStateType.Fleeing
                            : subject.Cat.RuntimeState.CurrentState,
                        ActionTag = actionTag,
                        ViewportRect = catViewportRect,
                        VisibilityPercentage = visibility,
                        IsFullyInFrame = visibility >= 0.99f,
                        IsBlurred = rareCatPhotoWindow != null &&
                                    rareCatPhotoWindow.IsBlurred,
                        ScoreMultiplier = isScared
                            ? 0f
                            : rareCatPhotoWindow != null
                                ? rareCatPhotoWindow.CaptureScoreMultiplier
                                : 1f
                    };

                    context.CatsInFrame.Add(photoCat);
                }
            }

            return context;
        }

        /// <summary>
        /// 计算两个矩形的交集面积
        /// </summary>
        private static float CalculateIntersectionArea(Rect a, Rect b)
        {
            float xOverlap = Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
            float yOverlap = Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
            return xOverlap * yOverlap;
        }
    }
}
