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

    private CatController catController;
    private CatNavigationNode currentNode;
    private CatNavigationNode targetNode;
    private bool isMoving;

    public CatNavigationNode CurrentNode => currentNode;

    /// <summary>
    /// 当抵达目标节点时触发，供 WalkState 监听
    /// </summary>
    public event Action<CatNavigationNode> DestinationReached;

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
            Debug.LogError("CatMovementController 缺少起始导航节点。", this);
            enabled = false;
            return;
        }

        SetStartingNode(startingNode);
    }
    public void SetStartingNode(CatNavigationNode node)
    {
        if (node == null) return;

        currentNode = node;
        Vector3 startPosition = node.transform.position;
        startPosition.z = transform.position.z; // 保持 Z 轴深度不变
        transform.position = startPosition;
    }
    /// <summary>
    /// 供外部状态（如 WalkState）调用，开始前往目标节点
    /// </summary>
    public void MoveToNode(CatNavigationNode node)
    {
        if (node == null) return;

        targetNode = node;
        isMoving = true;
    }

    /// <summary>
    /// 供外部状态（如受到惊吓或状态打断）强制停止移动
    /// </summary>
    public void StopMovement()
    {
        isMoving = false;
        targetNode = null;
    }

    private void Update()
    {
        if (!isMoving || targetNode == null)
        {
            return;
        }

        Vector3 currentPosition = transform.position;
        Vector3 destination = targetNode.transform.position;
        destination.z = currentPosition.z;

        // 面向逻辑
        Vector3 movement = destination - currentPosition;
        if (faceMovementDirection && !Mathf.Approximately(movement.x, 0f))
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(movement.x);
            transform.localScale = scale;
        }

        // 移动逻辑
        transform.position = Vector3.MoveTowards(
            currentPosition,
            destination,
            catController.Definition.MoveSpeed * Time.deltaTime);

        // 到达判定
        if (Vector3.Distance(transform.position, destination) <= arrivalDistance)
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
    }
}