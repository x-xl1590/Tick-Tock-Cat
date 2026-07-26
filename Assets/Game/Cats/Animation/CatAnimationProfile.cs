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
        [SerializeField] private string clearState = "clear";
        [SerializeField] private string relaxState = "relax";
        [SerializeField] private string stretchState = "stretch";
        [SerializeField] private string scareState = "scare";
        [SerializeField] private string jumpTraversalState = "jump";

        [Header("随机动作")]
        [SerializeField, Range(0f, 1f)] private float groomChancePerIdle = 0.25f;
        [SerializeField, Range(0f, 1f)] private float clearChancePerIdle = 0.2f;
        [SerializeField, Range(0f, 1f)] private float relaxChancePerIdle = 0.2f;
        [SerializeField, Min(1)] private int maxConsecutiveIdleActions = 3;
        [SerializeField, Range(0f, 1f)] private float stretchChancePerTrip = 0.2f;
        [SerializeField, Min(0f)] private float minStretchDelay = 0.5f;
        [SerializeField, Min(0f)] private float maxStretchDelay = 1.5f;

        public string EntranceState => entranceState;
        public string IdleState => idleState;
        public string StandUpState => standUpState;
        public string WalkState => walkState;
        public string WalkToIdleState => walkToIdleState;
        public string GroomState => groomState;
        public string ClearState => clearState;
        public string RelaxState => relaxState;
        public string StretchState => stretchState;
        public string ScareState => scareState;
        public string JumpTraversalState => jumpTraversalState;
        public float GroomChancePerIdle => groomChancePerIdle;
        public float ClearChancePerIdle => clearChancePerIdle;
        public float RelaxChancePerIdle => relaxChancePerIdle;
        public int MaxConsecutiveIdleActions => maxConsecutiveIdleActions;
        public float StretchChancePerTrip => stretchChancePerTrip;

        public float GetRandomStretchDelay()
        {
            return Random.Range(minStretchDelay, maxStretchDelay);
        }

        private void OnValidate()
        {
            groomChancePerIdle = Mathf.Clamp01(groomChancePerIdle);
            clearChancePerIdle = Mathf.Clamp01(clearChancePerIdle);
            relaxChancePerIdle = Mathf.Clamp01(relaxChancePerIdle);
            maxConsecutiveIdleActions =
                Mathf.Max(1, maxConsecutiveIdleActions);
            stretchChancePerTrip = Mathf.Clamp01(stretchChancePerTrip);
            minStretchDelay = Mathf.Max(0f, minStretchDelay);
            maxStretchDelay = Mathf.Max(minStretchDelay, maxStretchDelay);
        }
    }
}
