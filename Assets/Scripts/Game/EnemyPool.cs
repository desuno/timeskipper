using UnityEngine;
using System.Collections.Generic;

public class EnemyPool : MonoBehaviour
{
    [System.Serializable]
    public class EnemyPoolConfig
    {
        public string poolName;
        public GameObject enemyPrefab;
        public int initialSize = 30;
        public int maxSize = 100;
    }

    [Header("Pool Configurations")]
    [SerializeField] private List<EnemyPoolConfig> poolConfigs = new List<EnemyPoolConfig>();

    private Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();
    private Dictionary<string, HashSet<GameObject>> activePools = new Dictionary<string, HashSet<GameObject>>();
    private Dictionary<string, EnemyPoolConfig> configMap = new Dictionary<string, EnemyPoolConfig>();

    public static EnemyPool Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializePools();
    }

    private void InitializePools()
    {
        foreach (var config in poolConfigs)
        {
            if (config.enemyPrefab == null)
            {
                Debug.LogWarning($"Enemy prefab is null for pool: {config.poolName}");
                continue;
            }

            pools[config.poolName] = new Queue<GameObject>();
            activePools[config.poolName] = new HashSet<GameObject>();
            configMap[config.poolName] = config;

            // Pre-instantiate enemies
            for (int i = 0; i < config.initialSize; i++)
            {
                CreateNewEnemy(config.poolName);
            }

            Debug.Log($"Initialized enemy pool '{config.poolName}' with {config.initialSize} enemies");
        }
    }

    private GameObject CreateNewEnemy(string poolName)
    {
        if (!configMap.ContainsKey(poolName)) return null;

        var config = configMap[poolName];
        GameObject enemy = Instantiate(config.enemyPrefab, transform);
        enemy.name = $"{poolName}_{pools[poolName].Count}";
        enemy.SetActive(false);
        pools[poolName].Enqueue(enemy);
        return enemy;
    }

    public GameObject GetEnemy(string poolName, Vector3 position)
    {
        if (!pools.ContainsKey(poolName))
        {
            Debug.LogWarning($"Pool '{poolName}' does not exist!");
            return null;
        }

        GameObject enemy = null;

        // Try to get a valid enemy from pool, skipping destroyed ones
        while (pools[poolName].Count > 0)
        {
            enemy = pools[poolName].Dequeue();
            
            // Check if enemy is still valid (not destroyed)
            if (enemy != null)
            {
                break; // Found a valid enemy
            }
            // If null, continue to next one
        }

        // If no valid enemy found in pool, create new one
        if (enemy == null)
        {
            var config = configMap[poolName];
            if (activePools[poolName].Count < config.maxSize)
            {
                enemy = CreateNewEnemy(poolName);
                pools[poolName].Dequeue(); // Remove it since we just added it
            }
            else
            {
                Debug.LogWarning($"Enemy pool '{poolName}' max size reached!");
                return null;
            }
        }

        // Final null check before using
        if (enemy == null)
        {
            Debug.LogError($"Failed to get enemy from pool '{poolName}'");
            return null;
        }

        enemy.SetActive(true);
        enemy.transform.position = position; // Set position AFTER SetActive to prevent OnEnable from overriding
        activePools[poolName].Add(enemy);

        return enemy;
    }

    public void ReturnEnemy(GameObject enemy, string poolName)
    {
        if (enemy == null) return;

        if (!pools.ContainsKey(poolName))
        {
            Debug.LogWarning($"Pool '{poolName}' does not exist!");
            Destroy(enemy);
            return;
        }

        enemy.SetActive(false);
        activePools[poolName].Remove(enemy);

        if (!pools[poolName].Contains(enemy))
        {
            pools[poolName].Enqueue(enemy);
        }
    }

    public int GetActiveCount(string poolName)
    {
        return activePools.ContainsKey(poolName) ? activePools[poolName].Count : 0;
    }

    public int GetPooledCount(string poolName)
    {
        return pools.ContainsKey(poolName) ? pools[poolName].Count : 0;
    }
}
