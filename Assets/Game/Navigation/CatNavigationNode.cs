using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CatNavigationNode : MonoBehaviour
{
    [SerializeField] private string nodeId;
    [SerializeField] private CatNodeType nodeType = CatNodeType.Ground;
    [SerializeField] private List<CatNavigationLink> links = new List<CatNavigationLink>();

    public string NodeId => nodeId;
    public CatNodeType NodeType => nodeType;
    public IReadOnlyList<CatNavigationLink> Links => links;

    /// <summary>
    /// 从有效连接中随机选取一条。
    /// </summary>
    /// <param name="allowExit">是否允许选中类型为 Exit 的节点（平时闲逛为 false，逃跑时无需调用此方法）</param>
    public CatNavigationLink GetRandomLink(bool allowExit = false)
    {
        int validCount = 0;

        // 第一遍遍历：计算有多少个符合条件的合法节点
        for (int index = 0; index < links.Count; index++)
        {
            CatNavigationLink link = links[index];
            if (link != null && link.IsValid)
            {
                // 如果不允许去出口，且目标节点是出口，则跳过
                if (!allowExit && link.TargetNode.NodeType == CatNodeType.Exit)
                {
                    continue;
                }
                validCount++;
            }
        }

        if (validCount == 0)
        {
            return null;
        }

        // 第二遍遍历：根据随机数找到对应的节点
        int selectedIndex = Random.Range(0, validCount);
        for (int index = 0; index < links.Count; index++)
        {
            CatNavigationLink link = links[index];
            if (link == null || !link.IsValid) continue;

            if (!allowExit && link.TargetNode.NodeType == CatNodeType.Exit) continue;

            if (selectedIndex == 0)
            {
                return link;
            }

            selectedIndex--;
        }

        return null;
    }

    private void OnValidate()
    {
        nodeId = string.IsNullOrWhiteSpace(nodeId) ? gameObject.name : nodeId.Trim();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = nodeType == CatNodeType.Exit ? Color.red : Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.2f);

        Gizmos.color = Color.yellow;
        for (int index = 0; index < links.Count; index++)
        {
            CatNavigationLink link = links[index];
            if (link != null && link.TargetNode != null)
            {
                // 用 DrawLine 画出单向箭头，稍微偏置一点起点，方便看出方向
                Vector3 start = transform.position;
                Vector3 end = link.TargetNode.transform.position;
                Vector3 direction = (end - start).normalized;
                Gizmos.DrawLine(start + direction * 0.2f, end);
            }
        }
    }
}