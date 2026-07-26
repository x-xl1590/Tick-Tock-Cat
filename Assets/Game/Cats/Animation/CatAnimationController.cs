using System;
using System.Collections;
using System.Collections.Generic;
using Game.UI;
using UnityEngine;

namespace Game.Cats.Animation
{
    public enum CatIdleSpecialAction
    {
        Groom,
        Clear,
        Relax
    }

    [DisallowMultipleComponent]
    public sealed class CatAnimationController : MonoBehaviour
    {
        [Header("组件")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private CatAnimationProfile profile;

        [Header("出生")]
        [SerializeField] private bool playEntranceOnStart = true;
        [SerializeField, Tooltip("跳跃入场期间，Visual 使用的 Order in Layer")]
        private int entranceHiddenSortingOrder = 5;
        [SerializeField, Min(0f), Tooltip("第一个入场事件触发后，小猫高于生成节点的世界高度")]
        private float entranceHeight = 1.5f;
        [SerializeField, Min(0.01f), Tooltip("从生成节点快速上升到最高点所需时间")]
        private float entranceRiseDuration = 0.08f;
        [SerializeField, Min(0.01f), Tooltip("从最高点快速落回生成节点所需时间")]
        private float entranceFallDuration = 0.1f;

        private readonly HashSet<string> missingStates = new HashSet<string>();
        private CatMovementController movement;
        private CatCountdownView countdownView;
        private Action completionCallback;
        private bool isWaitingForAnimationEvent;
        private bool isUninterruptible;
        private bool isEntrancePoseActive;
        private int entranceNormalSortingOrder;
        private Vector3 entranceAnchorPosition;
        private Transform entranceRoot;
        private Coroutine entranceMovementCoroutine;
        private bool entranceAnimationCompleted;
        private bool entranceLandingStarted;
        private float catnipBoostUntil;
        private float catnipChanceMultiplier = 1f;

        public bool IsBlockingLocomotion => isWaitingForAnimationEvent;
        public bool IsUninterruptible => isWaitingForAnimationEvent && isUninterruptible;
        public string CurrentActionTag { get; private set; } = "Idle";
        public event Action AnimationCompleted;
        public event Action<string> ActionChanged;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            movement = GetComponentInParent<CatMovementController>();
            CatController cat = GetComponentInParent<CatController>();
            if (cat != null)
            {
                countdownView =
                    cat.GetComponentInChildren<CatCountdownView>(true);
            }
        }

        private void OnEnable()
        {
            if (movement != null)
            {
                movement.FacingDirectionChanged += HandleFacingDirectionChanged;
            }
        }

        private void Start()
        {
            if (playEntranceOnStart)
            {
                PlayEntrance(PlayIdle);
            }
            else
            {
                PlayIdle();
            }
        }

        private void OnDisable()
        {
            if (movement != null)
            {
                movement.FacingDirectionChanged -= HandleFacingDirectionChanged;
            }

            RestoreEntrancePose();
            ClearPendingCompletion();
        }

        public bool TryChooseIdleSpecialAction(
            out CatIdleSpecialAction selectedAction)
        {
            selectedAction = default;
            if (profile == null)
            {
                return false;
            }

            float multiplier = GetActiveCatnipMultiplier();
            List<CatIdleSpecialAction> candidates =
                new List<CatIdleSpecialAction>(3);

            TryAddIdleAction(
                candidates,
                CatIdleSpecialAction.Groom,
                profile.GroomChancePerIdle,
                multiplier);
            TryAddIdleAction(
                candidates,
                CatIdleSpecialAction.Clear,
                profile.ClearChancePerIdle,
                multiplier);
            TryAddIdleAction(
                candidates,
                CatIdleSpecialAction.Relax,
                profile.RelaxChancePerIdle,
                multiplier);

            if (candidates.Count == 0)
            {
                return false;
            }

            selectedAction =
                candidates[UnityEngine.Random.Range(0, candidates.Count)];
            return true;
        }

        public bool ShouldPlayStretch()
        {
            return profile != null &&
                   UnityEngine.Random.value <
                   Mathf.Clamp01(
                       profile.StretchChancePerTrip *
                       GetActiveCatnipMultiplier());
        }

        /// <summary>
        /// 使用猫薄荷糖后，临时提高随机特殊动作的触发概率。
        /// 重复使用会延长持续时间，并保留更高的倍率。
        /// </summary>
        public bool ApplyCatnipBoost(
            float duration,
            float chanceMultiplier)
        {
            CatController cat = GetComponentInParent<CatController>();
            if (cat == null ||
                !cat.IsInitialized ||
                profile == null)
            {
                return false;
            }

            CatStateType currentState = cat.RuntimeState.CurrentState;
            if (currentState == CatStateType.EscapeCountdown ||
                currentState == CatStateType.Fleeing ||
                currentState == CatStateType.Removed)
            {
                return false;
            }

            float safeDuration = Mathf.Max(0f, duration);
            float safeMultiplier = Mathf.Max(1f, chanceMultiplier);
            if (Time.time >= catnipBoostUntil)
            {
                catnipBoostUntil = Time.time + safeDuration;
                catnipChanceMultiplier = safeMultiplier;
            }
            else
            {
                catnipBoostUntil += safeDuration;
                catnipChanceMultiplier = Mathf.Max(
                    catnipChanceMultiplier,
                    safeMultiplier);
            }

            return true;
        }

        public float GetRandomStretchDelay()
        {
            return profile == null ? 0f : profile.GetRandomStretchDelay();
        }

        public int MaxConsecutiveIdleActions =>
            profile == null ? 1 : profile.MaxConsecutiveIdleActions;

        public void PlayEntrance(Action onCompleted)
        {
            PrepareEntrancePose();
            PlayOneShot(GetStateName(profile == null ? null : profile.EntranceState, "jump"),
                "Entrance", true, () =>
                {
                    // 即使 Animation Event 漏配，也会在完成事件时安全落回生成节点。
                    RestoreEntrancePose();
                    onCompleted?.Invoke();
                });
        }

        public void PlayIdle()
        {
            PlayLoop(GetStateName(profile == null ? null : profile.IdleState, "idle"), "Idle");
        }

        public void PlayStandUp(Action onCompleted)
        {
            PlayOneShot(GetStateName(profile == null ? null : profile.StandUpState, "stand_up"),
                "StandUp", false, onCompleted);
        }

        public void PlayWalk()
        {
            PlayLoop(GetStateName(profile == null ? null : profile.WalkState, "walk"), "Walk");
        }

        public void PlayWalkToIdle(Action onCompleted)
        {
            PlayOneShot(GetStateName(profile == null ? null : profile.WalkToIdleState, "walk_to_idle"),
                "WalkToIdle", false, onCompleted);
        }

        public void PlayGroom(Action onCompleted)
        {
            PlayOneShot(GetStateName(profile == null ? null : profile.GroomState, "groom"),
                "Groom", true, onCompleted);
        }

        public void PlayClear(Action onCompleted)
        {
            PlayOneShot(
                GetStateName(
                    profile == null ? null : profile.ClearState,
                    "clear"),
                "Clear",
                true,
                onCompleted);
        }

        public void PlayRelax(Action onCompleted)
        {
            PlayOneShot(
                GetStateName(
                    profile == null ? null : profile.RelaxState,
                    "relax"),
                "Relax",
                true,
                onCompleted);
        }

        public void PlayStretch(Action onCompleted)
        {
            PlayOneShot(GetStateName(profile == null ? null : profile.StretchState, "stretch"),
                "Stretch", true, onCompleted);
        }

        public void PlayScare(Action onCompleted)
        {
            PlayOneShot(
                GetStateName(
                    profile == null ? null : profile.ScareState,
                    "scare"),
                "Scare",
                true,
                onCompleted);
        }

        public void PlayJumpTraversal(Action onCompleted)
        {
            PlayOneShot(GetStateName(profile == null ? null : profile.JumpTraversalState, "jump"),
                "Jump", true, onCompleted);
        }

        /// <summary>
        /// 添加到所有非循环动画最后一帧的 Animation Event。
        /// </summary>
        public void AnimationEvent_Complete()
        {
            if (!isWaitingForAnimationEvent)
            {
                return;
            }

            if (CurrentActionTag == "Entrance" && isEntrancePoseActive)
            {
                entranceAnimationCompleted = true;

                // 第二个事件漏配或触发过晚时，仍以快速移动完成落地。
                if (!entranceLandingStarted)
                {
                    BeginEntranceLanding();
                }

                return;
            }

            CompletePendingAnimation();
        }

        private void CompletePendingAnimation()
        {
            Action callback = completionCallback;
            ClearPendingCompletion();
            callback?.Invoke();
            AnimationCompleted?.Invoke();
        }

        /// <summary>
        /// 跳跃入场动画的第一个事件：让整只猫快速移动到生成节点上方。
        /// 到达最高点时才恢复原 Order in Layer，使前后景切换位置准确。
        /// </summary>
        public void AnimationEvent_EntranceRise()
        {
            if (!isEntrancePoseActive || entranceRoot == null)
            {
                return;
            }

            Vector3 raisedPosition = entranceAnchorPosition;
            raisedPosition.y += entranceHeight;
            StartEntranceMovement(
                raisedPosition,
                entranceRiseDuration,
                false,
                true);
        }

        /// <summary>
        /// 跳跃入场动画的第二个事件：开始快速落回生成节点。
        /// </summary>
        public void AnimationEvent_EntranceLand()
        {
            if (isEntrancePoseActive)
            {
                BeginEntranceLanding();
            }
        }

        /// <summary>
        /// 状态被警惕或逃跑打断时，仅清理可打断的过渡动画。
        /// </summary>
        public void CancelInterruptibleAnimation()
        {
            if (isWaitingForAnimationEvent && !isUninterruptible)
            {
                ClearPendingCompletion();
            }
        }

        private void PlayLoop(string stateName, string actionTag)
        {
            ClearPendingCompletion();
            SetActionTag(actionTag);
            TryPlayState(stateName);
        }

        private void PlayOneShot(
            string stateName,
            string actionTag,
            bool uninterruptible,
            Action onCompleted)
        {
            ClearPendingCompletion();
            SetActionTag(actionTag);

            if (!TryPlayState(stateName))
            {
                onCompleted?.Invoke();
                return;
            }

            completionCallback = onCompleted;
            isWaitingForAnimationEvent = true;
            isUninterruptible = uninterruptible;
        }

        private void SetActionTag(string actionTag)
        {
            if (CurrentActionTag == actionTag)
            {
                return;
            }

            CurrentActionTag = actionTag;
            ActionChanged?.Invoke(actionTag);
        }

        private void PrepareEntrancePose()
        {
            RestoreEntrancePose();
            entranceRoot = movement != null ? movement.transform : transform.root;
            entranceAnchorPosition = movement != null &&
                                     movement.CurrentNode != null
                ? movement.CurrentNode.transform.position
                : entranceRoot.position;
            entranceAnchorPosition.z = entranceRoot.position.z;

            if (visualRenderer != null)
            {
                entranceNormalSortingOrder = visualRenderer.sortingOrder;
                visualRenderer.sortingOrder = entranceHiddenSortingOrder;

                if (countdownView != null)
                {
                    countdownView.ApplyEntranceHiddenSorting(
                        visualRenderer.sortingLayerID,
                        entranceHiddenSortingOrder);
                }
            }

            isEntrancePoseActive = true;
            entranceAnimationCompleted = false;
            entranceLandingStarted = false;
        }

        private void RestoreEntrancePose()
        {
            if (!isEntrancePoseActive)
            {
                return;
            }

            if (entranceMovementCoroutine != null)
            {
                StopCoroutine(entranceMovementCoroutine);
                entranceMovementCoroutine = null;
            }

            if (entranceRoot != null)
            {
                entranceRoot.position = entranceAnchorPosition;
            }

            RestoreEntranceSorting();

            isEntrancePoseActive = false;
            entranceAnimationCompleted = false;
            entranceLandingStarted = false;
        }

        private void BeginEntranceLanding()
        {
            if (!isEntrancePoseActive || entranceRoot == null)
            {
                return;
            }

            entranceLandingStarted = true;
            StartEntranceMovement(
                entranceAnchorPosition,
                entranceFallDuration,
                true,
                false);
        }

        private void StartEntranceMovement(
            Vector3 targetPosition,
            float duration,
            bool completesLanding,
            bool revealsAtDestination)
        {
            if (entranceMovementCoroutine != null)
            {
                StopCoroutine(entranceMovementCoroutine);
            }

            entranceMovementCoroutine = StartCoroutine(
                MoveEntranceRoot(
                    targetPosition,
                    Mathf.Max(0.01f, duration),
                    completesLanding,
                    revealsAtDestination));
        }

        private IEnumerator MoveEntranceRoot(
            Vector3 targetPosition,
            float duration,
            bool completesLanding,
            bool revealsAtDestination)
        {
            Vector3 startPosition = entranceRoot.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float easedTime = Mathf.SmoothStep(0f, 1f, normalizedTime);
                entranceRoot.position = Vector3.Lerp(
                    startPosition,
                    targetPosition,
                    easedTime);
                yield return null;
            }

            entranceRoot.position = targetPosition;
            entranceMovementCoroutine = null;

            if (revealsAtDestination)
            {
                RestoreEntranceSorting();
            }

            if (completesLanding)
            {
                FinishEntranceLanding();
            }
        }

        private void FinishEntranceLanding()
        {
            RestoreEntranceSorting();

            isEntrancePoseActive = false;
            entranceLandingStarted = false;

            if (entranceAnimationCompleted)
            {
                entranceAnimationCompleted = false;
                CompletePendingAnimation();
            }
        }

        private void RestoreEntranceSorting()
        {
            if (visualRenderer != null)
            {
                visualRenderer.sortingOrder = entranceNormalSortingOrder;
            }

            if (countdownView != null)
            {
                countdownView.RestoreEntranceSorting();
            }
        }

        private bool TryPlayState(string stateName)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                WarnOnce(stateName, "缺少 Animator 或 Runtime Animator Controller");
                return false;
            }

            int shortNameHash = Animator.StringToHash(stateName);
            int fullPathHash = Animator.StringToHash($"Base Layer.{stateName}");
            if (!animator.HasState(0, shortNameHash) && !animator.HasState(0, fullPathHash))
            {
                WarnOnce(stateName, $"Animator 中不存在状态“{stateName}”");
                return false;
            }

            animator.Play(fullPathHash, 0, 0f);
            return true;
        }

        private void HandleFacingDirectionChanged(float direction)
        {
            if (visualRenderer != null && !Mathf.Approximately(direction, 0f))
            {
                // 美术默认朝右，因此只有朝左时启用镜像。
                visualRenderer.flipX = direction < 0f;
            }
        }

        private void ClearPendingCompletion()
        {
            completionCallback = null;
            isWaitingForAnimationEvent = false;
            isUninterruptible = false;
        }

        private void WarnOnce(string stateName, string reason)
        {
            string key = $"{stateName}:{reason}";
            if (missingStates.Add(key))
            {
                Debug.LogWarning(
                    $"[{gameObject.name}] 无法播放动画状态“{stateName}”：{reason}。将跳过该动画以避免状态机卡住。",
                    this);
            }
        }

        private static string GetStateName(string configuredName, string fallbackName)
        {
            return string.IsNullOrWhiteSpace(configuredName)
                ? fallbackName
                : configuredName.Trim();
        }

        private float GetActiveCatnipMultiplier()
        {
            return Time.time < catnipBoostUntil
                ? catnipChanceMultiplier
                : 1f;
        }

        private static void TryAddIdleAction(
            List<CatIdleSpecialAction> candidates,
            CatIdleSpecialAction action,
            float chance,
            float multiplier)
        {
            if (UnityEngine.Random.value <
                Mathf.Clamp01(chance * multiplier))
            {
                candidates.Add(action);
            }
        }

        private void OnValidate()
        {
            entranceHeight = Mathf.Max(0f, entranceHeight);
            entranceRiseDuration = Mathf.Max(0.01f, entranceRiseDuration);
            entranceFallDuration = Mathf.Max(0.01f, entranceFallDuration);
        }
    }
}
