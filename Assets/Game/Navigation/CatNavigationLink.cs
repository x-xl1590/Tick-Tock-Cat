using System;
using UnityEngine;

[Serializable]
public sealed class CatNavigationLink
{
    [SerializeField] private CatNavigationNode targetNode;
    [SerializeField] private CatTraversalType traversalType = CatTraversalType.Walk;
    [SerializeField, Min(0.01f)] private float speedMultiplier = 1f;
    [SerializeField, Min(0f)] private float jumpArcHeight = 0.75f;

    public CatNavigationNode TargetNode => targetNode;
    public CatTraversalType TraversalType => traversalType;
    public float SpeedMultiplier => speedMultiplier;
    public float JumpArcHeight => jumpArcHeight;
    public bool IsValid => targetNode != null;
}
