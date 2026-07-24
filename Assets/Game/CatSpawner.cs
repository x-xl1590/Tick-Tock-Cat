using System.Collections.Generic;
using UnityEngine;
using Game.Cats;


namespace Game.Core
{
    [DisallowMultipleComponent]
    public class CatSpawner : MonoBehaviour
    {
        [Header("小猫预制体库")]
        [SerializeField, Tooltip("把你做好的小猫预制体拖进来，生成时会随机挑选")]
        private List<GameObject> catPrefabs = new List<GameObject>();

        [Header("生成规则配置")]
        [SerializeField, Tooltip("场景里最多同时存在几只猫")]
        private int maxCatsInScene = 5;

        [SerializeField, Tooltip("最短生成间隔（秒）")]
        private float minSpawnInterval = 3f;

        [SerializeField, Tooltip("最长生成间隔（秒）")]
        private float maxSpawnInterval = 8f;

        [Header("出生点配置")]
        [SerializeField, Tooltip("把场景里作为出生点的节点拖进来")]
        private List<CatNavigationNode> spawnNodes = new List<CatNavigationNode>();

        // 内部维护的当前存活小猫列表
        private readonly List<CatController> activeCats = new List<CatController>();

        // 倒计时器
        private float spawnTimer;

        private void Start()
        {
            ResetSpawnTimer();
        }

        private void Update()
        {
            // 1. 清理列表：把已经逃跑离场、被 Destroy 掉的猫咪引用删掉，腾出名额
            activeCats.RemoveAll(cat => cat == null || cat.RuntimeState.IsRemoved);

            // 2. 名额检查：如果场景里的猫已经满了，就不倒计时了
            if (activeCats.Count >= maxCatsInScene)
            {
                return;
            }

            // 3. 生成倒计时
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnCat();
                ResetSpawnTimer();
            }
        }

        private void SpawnCat()
        {
            // 防呆检查
            if (catPrefabs.Count == 0)
            {
                Debug.LogWarning("[CatSpawner] 预制体列表为空，无法生成小猫！");
                return;
            }
            if (spawnNodes.Count == 0)
            {
                Debug.LogWarning("[CatSpawner] 出生点列表为空，无法生成小猫！");
                return;
            }

            // 随机挑选预制体和出生节点
            GameObject selectedPrefab = catPrefabs[Random.Range(0, catPrefabs.Count)];
            CatNavigationNode spawnNode = spawnNodes[Random.Range(0, spawnNodes.Count)];

            // 实例化小猫
            GameObject newCatObj = Instantiate(selectedPrefab, spawnNode.transform.position, Quaternion.identity);

            // 获取小猫身上的组件
            CatController catController = newCatObj.GetComponent<CatController>();
            CatMovementController movementController = newCatObj.GetComponent<CatMovementController>();

            // 动态覆盖它的出生节点（依赖我们之前重构时在 MovementController 里写的 SetStartingNode 方法）
            if (movementController != null)
            {
                movementController.SetStartingNode(spawnNode);
            }

            // 加入管理列表
            activeCats.Add(catController);

            Debug.Log($"[CatSpawner] 生成了一只新猫咪：{catController.Definition.DisplayName}，当前场景总数：{activeCats.Count}");
        }

        private void ResetSpawnTimer()
        {
            // 每次生成后，重新随机下一次生成的等待时间
            spawnTimer = Random.Range(minSpawnInterval, maxSpawnInterval);
        }
    }
}