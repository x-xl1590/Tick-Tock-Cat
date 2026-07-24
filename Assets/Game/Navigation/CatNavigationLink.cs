using System;
using UnityEngine;

[Serializable]
public sealed class CatNavigationLink
{
    [SerializeField] private CatNavigationNode targetNode;
    [SerializeField] private CatTraversalType traversalType = CatTraversalType.Walk;

    public CatNavigationNode TargetNode => targetNode;
    public CatTraversalType TraversalType => traversalType;
    public bool IsValid => targetNode != null;
}
