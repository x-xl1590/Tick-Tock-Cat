using Game.Cats;
using UnityEngine;

namespace Game.Photography
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))] // 强制需要一个碰撞体来提供包围盒
    public class PhotoSubject : MonoBehaviour
    {
        public CatController Cat { get; private set; }
        public Collider2D BoundsCollider { get; private set; }

        private void Awake()
        {
            // 获取同物体（或父物体）上的组件
            Cat = GetComponentInParent<CatController>();
            BoundsCollider = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            // 将自己注册到全局的主体列表中，方便相机直接遍历，不需要每帧 FindObjectsOfType
            PhotoDetector.RegisterSubject(this);
        }

        private void OnDisable()
        {
            PhotoDetector.UnregisterSubject(this);
        }
    }
}