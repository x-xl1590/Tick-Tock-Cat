using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CatController))]
public sealed class CatMovementController : MonoBehaviour
{
    [Header("导航")]
    [SerializeField] private CatNavigationNode startingNode;
    [SerializeField, Min(0.001f)] private float arrivalDistance = 0.05f;
    [SerializeField] private bool faceMovementDirection = true;
    [SerializeField, Min(0f)] private float defaultJumpArcHeight = 0.75f;

    private CatController catController;
    private CatNavigationNode currentNode;
    private CatNavigationNode targetNode;
    private bool isMoving;
    private bool isPaused;
    private CatTraversalType traversalType;
    private Vector3 traversalStartPosition;
    private float traversalProgress;
    private float traversalDuration;
    private float traversalSpeed;
    private float jumpArcHeight;

    public CatNavigationNode CurrentNode => currentNode;
    public CatNavigationNode TargetNode => targetNode;
    public bool HasStartingNode => currentNode != null;
    public bool IsMoving => isMoving;
    public bool IsPaused => isPaused;

    /// <summary>
    /// 当抵达目标节点时触发，供 WalkState 监听
    /// </summary>
    public event Action<CatNavigationNode> DestinationReached;
    public event Action<float> FacingDirectionChanged;

    private void Awake()
    {
        catController = GetComponent<CatController>();
    }

    private void OnEnable()
    {
        catController.Initialized += HandleCatInitialized;
        if (catController.IsInitialized)
        {
            HandleCatInitialized(catController);
        }
    }

    private void OnDisable()
    {
        catController.Initialized -= HandleCatInitialized;
    }

    private void HandleCatInitialized(CatController initializedController)
    {
        // 如果 currentNode 已经有值了，说明生成器（CatSpawner）已经调用过 SetStartingNode 了，直接跳过
        if (currentNode != null)
        {
            return;
        }

        // 如果是手动放在场景里的猫，则检查 Inspector 里的 startingNode
        if (startingNode == null)
        {
            return;
        }

        SetStartingNode(startingNode);
    }
    public void SetStartingNode(CatNavigationNode node)
    {
        if (node == null)
        {
            Debug.LogWarning("无法设置小猫出生点：传入的导航节点为空。", this);
            return;
        }

        currentNode = node;
        targetNode = null;
        isMoving = false;
        isPaused = false;
        Vector3 startPosition = node.transform.position;
        startPosition.z = transform.position.z; // 保持 Z 轴深度不变
        transform.position = startPosition;

        // 兼容曾被旧初始化逻辑停用的场景实例。
        if (!enabled)
        {
            enabled = true;
        }
    }
    /// <summary>
    /// 供外部状态（如 WalkState）调用，开始前往目标节点
    /// </summary>
    public void MoveToNode(CatNavigationNode node)
    {
        BeginTraversal(node, CatTraversalType.Walk, 1f, defaultJumpArcHeight);
    }

    /// <summary>
    /// 按连接配置开始移动。Walk 和 Climb 使用线性移动，Jump 使用抛物线轨迹。
    /// </summary>
    public void MoveAlongLink(CatNavigationLink link)
    {
        if (link == null || !link.IsValid)
        {
            return;
        }

        BeginTraversal(
            link.TargetNode,
            link.TraversalType,
            link.SpeedMultiplier,
            link.JumpArcHeight);
    }

    private void BeginTraversal(
        CatNavigationNode node,
        CatTraversalType newTraversalType,
        float speedMultiplier,
        float configuredJumpArcHeight)
    {
        if (node == null)
        {
            return;
        }

        targetNode = node;
        traversalType = newTraversalType;
        traversalStartPosition = transform.position;
        traversalProgress = 0f;
        jumpArcHeight = configuredJumpArcHeight > 0f
            ? configuredJumpArcHeight
            : defaultJumpArcHeight;

        float distance = Vector2.Distance(traversalStartPosition, node.transform.position);
        float speed = Mathf.Max(
            0.001f,
            catController.Definition.MoveSpeed * Mathf.Max(0.01f, speedMultiplier));
        traversalSpeed = speed;
        traversalDuration = Mathf.Max(0.01f, distance / speed);

        isPaused = false;
        isMoving = true;
        UpdateFacingDirection();
    }

    /// <summary>
    /// 供外部状态（如受到惊吓或状态打断）强制停止移动
    /// </summary>
    public void StopMovement()
    {
        isMoving = false;
        isPaused = false;
        targetNode = null;
    }

    /// <summary>
    /// 暂停但保留当前目标和移动进度，用于行走中播放伸懒腰。
    /// </summary>
    public void PauseMovement()
    {
        if (isMoving)
        {
            isPaused = true;
        }
    }

    /// <summary>
    /// 从暂停点继续前往原目标。
    /// </summary>
    public void ResumeMovement()
    {
        if (isMoving && targetNode != null)
        {
            isPaused = false;
        }
    }

    private void Update()
    {
        if (!isMoving || isPaused || targetNode == null)
        {
            return;
        }

        Vector3 currentPosition = transform.position;
        Vector3 destination = targetNode.transform.position;
        destination.z = currentPosition.z;

        if (traversalType == CatTraversalType.Jump)
        {
            traversalProgress = Mathf.Clamp01(
                traversalProgress + Time.deltaTime / traversalDuration);

            Vector3 basePosition = Vector3.Lerp(
                traversalStartPosition,
                destination,
                traversalProgress);
            basePosition.y += 4f * jumpArcHeight * traversalProgress * (1f - traversalProgress);
            transform.position = basePosition;
        }
        else
        {
            transform.position = Vector3.MoveTowards(
                currentPosition,
                destination,
                traversalSpeed * Time.deltaTime);
        }

        // 到达判定
        bool reachedDestination = traversalType == CatTraversalType.Jump
            ? traversalProgress >= 1f
            : Vector3.Distance(transform.position, destination) <= arrivalDistance;

        if (reachedDestination)
        {
            transform.position = destination;
            currentNode = targetNode;

            StopMovement();
            DestinationReached?.Invoke(currentNode);
        }
    }

    private void OnValidate()
    {
        arrivalDistance = Mathf.Max(0.001f, arrivalDistance);
        defaultJumpArcHeight = Mathf.Max(0f, defaultJumpArcHeight);
    }

    private void UpdateFacingDirection()
    {
        if (!faceMovementDirection || targetNode == null)
        {
            return;
        }

        float horizontalDifference = targetNode.transform.position.x - transform.position.x;
        if (!Mathf.Approximately(horizontalDifference, 0f))
        {
            FacingDirectionChanged?.Invoke(Mathf.Sign(horizontalDifference));
        }
    }
}
