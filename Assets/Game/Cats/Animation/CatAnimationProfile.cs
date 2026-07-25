using UnityEngine;

namespace Game.Cats.Animation
{
    [CreateAssetMenu(
        fileName = "New Cat Animation Profile",
        menuName = "Tick Tock Cat/小猫动画配置")]
    public sealed class CatAnimationProfile : ScriptableObject
    {
        [Header("Animator 状态名")]
        [SerializeField] private string entranceState = "jump";
        [SerializeField] private string idleState = "idle";
        [SerializeField] private string standUpState = "stand_up";
        [SerializeField] private string walkState = "walk";
        [SerializeField] private string walkToIdleState = "walk_to_idle";
        [SerializeField] private string groomState = "groom";
        [SerializeField] private string stretchState = "stretch";
        [SerializeField] private string jumpTraversalState = "jump";

        [Header("随机动作")]
        [SerializeField, Range(0f, 1f)] private float groomChancePerIdle = 0.25f;
        [SerializeField, Range(0f, 1f)] private float stretchChancePerTrip = 0.2f;
        [SerializeField, Min(0f)] private float minStretchDelay = 0.5f;
        [SerializeField, Min(0f)] private float maxStretchDelay = 1.5f;

        public string EntranceState => entranceState;
        public string IdleState => idleState;
        public string StandUpState => standUpState;
        public string WalkState => walkState;
        public string WalkToIdleState => walkToIdleState;
        public string GroomState => groomState;
        public string StretchState => stretchState;
        public string JumpTraversalState => jumpTraversalState;
        public float GroomChancePerIdle => groomChancePerIdle;
        public float StretchChancePerTrip => stretchChancePerTrip;

        public float GetRandomStretchDelay()
        {
            return Random.Range(minStretchDelay, maxStretchDelay);
        }

        private void OnValidate()
        {
            groomChancePerIdle = Mathf.Clamp01(groomChancePerIdle);
            stretchChancePerTrip = Mathf.Clamp01(stretchChancePerTrip);
            minStretchDelay = Mathf.Max(0f, minStretchDelay);
            maxStretchDelay = Mathf.Max(minStretchDelay, maxStretchDelay);
        }
    }
}
