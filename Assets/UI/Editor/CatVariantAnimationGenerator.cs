using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TickTockCat.UI.Editor
{
    /// <summary>
    /// 根据整理后的序列帧批量生成猫咪动画和 Animator Override Controller。
    /// Senior 使用现有手动配置，因此不会被本工具修改。
    /// </summary>
    public static class CatVariantAnimationGenerator
    {
        private const string SourceRoot =
            "Assets/Game/Art/CatAnimations";
        private const string OutputRoot =
            "Assets/Game/Animations/CatVariants";
        private const string BaseControllerPath =
            "Assets/Animation/Visual.controller";
        private const string JumpTemplatePath =
            "Assets/Animation/jump.anim";
        private const string PendingRequestPath =
            "Temp/GenerateCatVariantAnimations.request";
        private const float FrameRate = 12f;

        private static readonly string[] VariantNames =
        {
            "Blue",
            "Cow",
            "Siamese",
            "White"
        };

        private static readonly string[] RequiredStateNames =
        {
            "idle",
            "jump",
            "stand_up",
            "walk",
            "set_down",
            "groom",
            "stretch",
            "clear",
            "relax",
            "scare"
        };

        [InitializeOnLoadMethod]
        private static void RegisterPendingGeneration()
        {
            if (File.Exists(
                    Path.GetFullPath(PendingRequestPath)))
            {
                EditorApplication.update -=
                    TryRunPendingGeneration;
                EditorApplication.update +=
                    TryRunPendingGeneration;
            }
        }

        [MenuItem("Tick Tock Cat/Art/Generate Cat Variant Animations")]
        public static void GenerateAll()
        {
            try
            {
                AnimatorController baseController =
                    AssetDatabase.LoadAssetAtPath<AnimatorController>(
                        BaseControllerPath);
                AnimationClip jumpTemplate =
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(
                        JumpTemplatePath);

                ValidateBaseAssets(baseController, jumpTemplate);
                EnsureFolder(OutputRoot);

                foreach (string variantName in VariantNames)
                {
                    GenerateVariant(
                        variantName,
                        baseController,
                        jumpTemplate);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(
                    "猫咪配色动画生成完成：Blue、Cow、Siamese、White。");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        private static void TryRunPendingGeneration()
        {
            if (EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorApplication.update -= TryRunPendingGeneration;
            string absoluteRequestPath =
                Path.GetFullPath(PendingRequestPath);

            try
            {
                GenerateAll();
                File.Delete(absoluteRequestPath);
                Debug.Log("已完成待处理的猫咪配色动画生成请求。");
            }
            catch
            {
                // 保留请求文件，修复错误并重新编译后可以再次执行。
                throw;
            }
        }

        private static void GenerateVariant(
            string variantName,
            AnimatorController baseController,
            AnimationClip jumpTemplate)
        {
            List<Sprite> groom = LoadSprites(
                variantName,
                "Groom",
                7);
            List<Sprite> idleToMove = LoadSprites(
                variantName,
                "IdleToMove",
                11);
            List<Sprite> jumpFence = LoadSprites(
                variantName,
                "JumpFence",
                34);
            List<Sprite> scareSource = LoadSprites(
                variantName,
                "Scare",
                22);
            List<Sprite> stretch = LoadSprites(
                variantName,
                "Stretch",
                21);

            // 第 013 和 026 帧为空白，去除后与橘猫模板同为 32 帧。
            List<Sprite> jump = jumpFence
                .Where((sprite, index) => index != 12 && index != 25)
                .ToList();

            Dictionary<string, IReadOnlyList<Sprite>> framesByState =
                new Dictionary<string, IReadOnlyList<Sprite>>
                {
                    ["idle"] = new[] { groom[0] },
                    ["jump"] = jump,
                    ["stand_up"] = idleToMove.Take(3).ToList(),
                    ["walk"] = idleToMove.Skip(3).ToList(),
                    ["set_down"] = new[]
                    {
                        idleToMove[2],
                        idleToMove[1],
                        idleToMove[0]
                    },
                    ["groom"] = groom,
                    ["stretch"] = stretch,
                    ["clear"] = RepeatFrames(
                        scareSource.Take(4),
                        3),
                    ["relax"] = RepeatFrames(
                        scareSource.Skip(4).Take(4),
                        3),
                    ["scare"] = scareSource.Skip(8).ToList()
                };

            string variantOutputPath =
                $"{OutputRoot}/{variantName}";
            EnsureFolder(variantOutputPath);

            Dictionary<string, AnimationClip> clipsByState =
                new Dictionary<string, AnimationClip>();

            foreach (string stateName in RequiredStateNames)
            {
                bool loop = stateName == "idle" ||
                            stateName == "walk";
                AnimationEvent[] events = BuildEvents(
                    stateName,
                    framesByState[stateName].Count,
                    jumpTemplate);
                string clipPath =
                    $"{variantOutputPath}/{variantName}_{stateName}.anim";

                clipsByState[stateName] = CreateOrUpdateClip(
                    clipPath,
                    framesByState[stateName],
                    loop,
                    events);
            }

            CreateOrUpdateOverrideController(
                variantOutputPath,
                variantName,
                baseController,
                clipsByState);
        }

        private static void ValidateBaseAssets(
            AnimatorController baseController,
            AnimationClip jumpTemplate)
        {
            if (baseController == null)
            {
                throw new InvalidOperationException(
                    $"找不到基础 Animator Controller：{BaseControllerPath}");
            }

            if (jumpTemplate == null)
            {
                throw new InvalidOperationException(
                    $"找不到跳跃动画模板：{JumpTemplatePath}");
            }

            HashSet<string> stateNames = new HashSet<string>(
                baseController.layers
                    .SelectMany(layer =>
                        layer.stateMachine.states)
                    .Select(childState =>
                        childState.state.name));

            string[] missingStates = RequiredStateNames
                .Where(stateName =>
                    !stateNames.Contains(stateName))
                .ToArray();
            if (missingStates.Length > 0)
            {
                throw new InvalidOperationException(
                    "基础 Animator Controller 缺少状态：" +
                    string.Join("、", missingStates));
            }

            AnimationEvent[] jumpEvents =
                AnimationUtility.GetAnimationEvents(jumpTemplate);
            string[] requiredJumpEvents =
            {
                "AnimationEvent_EntranceRise",
                "AnimationEvent_EntranceLand",
                "AnimationEvent_Complete"
            };

            string[] missingJumpEvents = requiredJumpEvents
                .Where(functionName =>
                    jumpEvents.All(animationEvent =>
                        animationEvent.functionName != functionName))
                .ToArray();
            if (missingJumpEvents.Length > 0)
            {
                throw new InvalidOperationException(
                    "橘猫跳跃模板缺少事件：" +
                    string.Join("、", missingJumpEvents));
            }
        }

        private static List<Sprite> LoadSprites(
            string variantName,
            string actionName,
            int expectedCount)
        {
            string folderPath =
                $"{SourceRoot}/{variantName}/{actionName}";
            string absoluteFolderPath = Path.GetFullPath(folderPath);
            if (!Directory.Exists(absoluteFolderPath))
            {
                throw new DirectoryNotFoundException(
                    $"找不到序列帧目录：{folderPath}");
            }

            string[] spritePaths = Directory
                .GetFiles(absoluteFolderPath, "*.png")
                .Select(path =>
                    path.Replace('\\', '/'))
                .Select(path =>
                    path.Substring(
                        path.IndexOf("Assets/", StringComparison.Ordinal)))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            if (spritePaths.Length != expectedCount)
            {
                throw new InvalidOperationException(
                    $"{variantName}/{actionName} 应有 {expectedCount} 帧，" +
                    $"实际找到 {spritePaths.Length} 帧。");
            }

            List<Sprite> sprites = spritePaths
                .Select(path =>
                    AssetDatabase.LoadAssetAtPath<Sprite>(path))
                .ToList();
            if (sprites.Any(sprite => sprite == null))
            {
                throw new InvalidOperationException(
                    $"{variantName}/{actionName} 中存在未正确导入为 Sprite 的图片。");
            }

            return sprites;
        }

        private static List<Sprite> RepeatFrames(
            IEnumerable<Sprite> source,
            int repeatCount)
        {
            List<Sprite> sourceFrames = source.ToList();
            List<Sprite> result =
                new List<Sprite>(sourceFrames.Count * repeatCount);

            for (int repeatIndex = 0;
                 repeatIndex < repeatCount;
                 repeatIndex++)
            {
                result.AddRange(sourceFrames);
            }

            return result;
        }

        private static AnimationEvent[] BuildEvents(
            string stateName,
            int frameCount,
            AnimationClip jumpTemplate)
        {
            if (stateName == "jump")
            {
                // 过滤空白帧后帧数与模板一致，可以精确复用事件时间。
                return AnimationUtility
                    .GetAnimationEvents(jumpTemplate)
                    .Select(CloneAnimationEvent)
                    .ToArray();
            }

            if (stateName == "idle" ||
                stateName == "walk")
            {
                return Array.Empty<AnimationEvent>();
            }

            return new[]
            {
                new AnimationEvent
                {
                    time = Mathf.Max(0f, (frameCount - 1) / FrameRate),
                    functionName = "AnimationEvent_Complete"
                }
            };
        }

        private static AnimationEvent CloneAnimationEvent(
            AnimationEvent source)
        {
            return new AnimationEvent
            {
                time = source.time,
                functionName = source.functionName,
                stringParameter = source.stringParameter,
                floatParameter = source.floatParameter,
                intParameter = source.intParameter,
                objectReferenceParameter =
                    source.objectReferenceParameter,
                messageOptions = source.messageOptions
            };
        }

        private static AnimationClip CreateOrUpdateClip(
            string clipPath,
            IReadOnlyList<Sprite> frames,
            bool loop,
            AnimationEvent[] events)
        {
            AnimationClip clip =
                AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.name = Path.GetFileNameWithoutExtension(clipPath);
            clip.frameRate = FrameRate;

            EditorCurveBinding spriteBinding =
                new EditorCurveBinding
                {
                    path = string.Empty,
                    type = typeof(SpriteRenderer),
                    propertyName = "m_Sprite"
                };
            ObjectReferenceKeyframe[] keyframes =
                new ObjectReferenceKeyframe[frames.Count];

            for (int frameIndex = 0;
                 frameIndex < frames.Count;
                 frameIndex++)
            {
                keyframes[frameIndex] =
                    new ObjectReferenceKeyframe
                    {
                        time = frameIndex / FrameRate,
                        value = frames[frameIndex]
                    };
            }

            AnimationUtility.SetObjectReferenceCurve(
                clip,
                spriteBinding,
                keyframes);

            AnimationClipSettings settings =
                AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(
                clip,
                settings);
            AnimationUtility.SetAnimationEvents(clip, events);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void CreateOrUpdateOverrideController(
            string variantOutputPath,
            string variantName,
            AnimatorController baseController,
            IReadOnlyDictionary<string, AnimationClip> clipsByState)
        {
            string overridePath =
                $"{variantOutputPath}/{variantName}.overrideController";
            AnimatorOverrideController overrideController =
                AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(
                    overridePath);

            if (overrideController == null)
            {
                overrideController =
                    new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(
                    overrideController,
                    overridePath);
            }
            else
            {
                overrideController.runtimeAnimatorController =
                    baseController;
            }

            List<KeyValuePair<AnimationClip, AnimationClip>> overrides =
                new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);

            for (int index = 0; index < overrides.Count; index++)
            {
                AnimationClip baseClip = overrides[index].Key;
                if (baseClip != null &&
                    clipsByState.TryGetValue(
                        baseClip.name,
                        out AnimationClip replacement))
                {
                    overrides[index] =
                        new KeyValuePair<AnimationClip, AnimationClip>(
                            baseClip,
                            replacement);
                }
            }

            string[] missingOverrides = RequiredStateNames
                .Where(stateName =>
                    overrides.All(pair =>
                        pair.Key == null ||
                        pair.Key.name != stateName ||
                        pair.Value == null))
                .ToArray();
            if (missingOverrides.Length > 0)
            {
                throw new InvalidOperationException(
                    $"{variantName} 无法覆盖基础动画：" +
                    string.Join("、", missingOverrides));
            }

            overrideController.ApplyOverrides(overrides);
            EditorUtility.SetDirty(overrideController);
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string currentPath = parts[0];

            for (int index = 1; index < parts.Length; index++)
            {
                string nextPath =
                    $"{currentPath}/{parts[index]}";
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(
                        currentPath,
                        parts[index]);
                }

                currentPath = nextPath;
            }
        }
    }
}
