using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [Header("配置")]
    public GameObject[] itemPrefabs; // 把那5个预制体拖进来
    public int totalCount = 20;      // 总共生成多少个

    [Header("生成范围 (池子内部)")]
    // 假设池子是 50x50, 高30。我们稍微往里缩一点，别生成在墙里
    public Vector3 spawnAreaMin = new Vector3(-20f, 2f, -20f);
    public Vector3 spawnAreaMax = new Vector3(20f, 28f, 20f);

    void Start()
    {
        SpawnItems();
    }

    void SpawnItems()
    {
        if (itemPrefabs.Length == 0) return;

        for (int i = 0; i < totalCount; i++)
        {
            // 核心逻辑：均匀分配
            // i % 5 的结果会是 0, 1, 2, 3, 4, 0, 1... 这样循环
            // 确保每种道具生成的数量完全一致
            int prefabIndex = i % itemPrefabs.Length;
            GameObject prefabToSpawn = itemPrefabs[prefabIndex];

            // 随机位置
            Vector3 randomPos = new Vector3(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                Random.Range(spawnAreaMin.y, spawnAreaMax.y),
                Random.Range(spawnAreaMin.z, spawnAreaMax.z)
            );

            // 生成！
            Instantiate(prefabToSpawn, randomPos, Quaternion.identity, transform);
        }
    }
    
    // 画个框框方便你在编辑器里看范围 (可选)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = (spawnAreaMin + spawnAreaMax) / 2f;
        Vector3 size = spawnAreaMax - spawnAreaMin;
        Gizmos.DrawWireCube(center, size);
    }
}