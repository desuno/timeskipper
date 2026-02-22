using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject fastEnemyPrefab; // New fast enemy for level 3+
    [SerializeField] private float baseSpawnInterval = 2f; // Base spawn interval at level 1
    [SerializeField] private float minSpawnInterval = 0.3f; // Minimum spawn interval
    [SerializeField] private float intervalDecreasePerLevel = 0.05f; // 5% decrease per level
    [SerializeField] private float spawnMargin = 1f; // Distance outside the screen
    [SerializeField] private float largeEnemyChance = 0.1f; // 10% chance
    
    [Header("Fast Enemy Settings")]
    [SerializeField] private int fastEnemyMinLevel = 3;
    [SerializeField] private float fastEnemyChance = 0.5f; // 50% chance when level >= 3
    [SerializeField] private float fastEnemySpeed = 4f;
    [SerializeField] private float angleVariation = 60f; // ±60 degrees from center

    [Header("Formation Enemy Settings")]
    [SerializeField] private GameObject formationEnemyPrefab;
    [SerializeField] private int formationMinLevel = 6;
    [SerializeField] private int formationCount = 20; // Number of enemies in formation
    [SerializeField] private float formationInterval = 30f; // Spawn every 30 seconds
    [SerializeField] private float formationSpacing = 0.5f; // Space between enemies

    [Header("Tracking Enemy Settings")]
    [SerializeField] private GameObject trackingEnemyPrefab;
    [SerializeField] private int trackingEnemyMinLevel = 10;
    [SerializeField] private float trackingEnemyChance = 0.3f; // 30% chance when level >= 10

    [Header("Boss Settings")]
    [SerializeField] private GameObject bossEnemyPrefab;
    [SerializeField] private int bossSpawnLevel = 20;

    private float timer;
    private float formationTimer;
    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        // Check for boss spawn at level 20
        int currentLevel = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : 1;
        
        if (currentLevel >= bossSpawnLevel && GameManager.Instance != null && !GameManager.Instance.IsBossSpawned())
        {
            SpawnBoss();
            return; // Stop normal enemy spawning after boss appears
        }

        // Don't spawn normal enemies if boss is active
        if (GameManager.Instance != null && GameManager.Instance.IsBossSpawned())
        {
            return;
        }

        timer += Time.deltaTime;
        
        // Calculate current spawn interval based on level
        float currentSpawnInterval = CalculateSpawnInterval(currentLevel);
        
        if (timer >= currentSpawnInterval)
        {
            SpawnEnemy();
            timer = 0f;
        }

        // Formation spawning
        formationTimer += Time.deltaTime;
        if (formationTimer >= formationInterval)
        {
            TrySpawnFormation();
            formationTimer = 0f;
        }
    }

    private float CalculateSpawnInterval(int level)
    {
        // Decrease interval by percentage per level
        // Formula: baseInterval * (1 - decreaseRate)^(level - 1)
        float interval = baseSpawnInterval * Mathf.Pow(1f - intervalDecreasePerLevel, level - 1);
        
        // Clamp to minimum
        return Mathf.Max(interval, minSpawnInterval);
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null || mainCamera == null) return;

        // Check current level
        int currentLevel = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : 1;
        bool canSpawnFast = currentLevel >= fastEnemyMinLevel && fastEnemyPrefab != null;
        bool canSpawnTracking = currentLevel >= trackingEnemyMinLevel && trackingEnemyPrefab != null;
        
        // Decide enemy type (priority: Tracking > Fast > Normal)
        GameObject prefabToSpawn;
        string enemyType;
        
        if (canSpawnTracking && Random.value < trackingEnemyChance)
        {
            prefabToSpawn = trackingEnemyPrefab;
            enemyType = "Tracking";
        }
        else if (canSpawnFast && Random.value < fastEnemyChance)
        {
            prefabToSpawn = fastEnemyPrefab;
            enemyType = "Fast";
        }
        else
        {
            prefabToSpawn = enemyPrefab;
            enemyType = "Normal";
        }

        float camHeight = 2f * mainCamera.orthographicSize;
        float camWidth = camHeight * mainCamera.aspect;

        float xPos = 0f;
        float yPos = 0f;

        // Randomly choose a side: 0=Top, 1=Bottom, 2=Left, 3=Right
        int side = Random.Range(0, 4);

        float halfHeight = camHeight / 2f;
        float halfWidth = camWidth / 2f;
        Vector3 camPos = mainCamera.transform.position;

        switch (side)
        {
            case 0: // Top
                xPos = Random.Range(-halfWidth, halfWidth);
                yPos = halfHeight + spawnMargin;
                break;
            case 1: // Bottom
                xPos = Random.Range(-halfWidth, halfWidth);
                yPos = -halfHeight - spawnMargin;
                break;
            case 2: // Left
                xPos = -halfWidth - spawnMargin;
                yPos = Random.Range(-halfHeight, halfHeight);
                break;
            case 3: // Right
                xPos = halfWidth + spawnMargin;
                yPos = Random.Range(-halfHeight, halfHeight);
                break;
        }

        Vector3 spawnPos = new Vector3(camPos.x + xPos, camPos.y + yPos, 0f);

        // Determine pool name based on enemy type
        string poolName = enemyType + "Enemy";
        
        GameObject enemyObj = EnemyPool.Instance != null 
            ? EnemyPool.Instance.GetEnemy(poolName, spawnPos)
            : Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);
            
        if (enemyObj == null) return;
        
        Enemy enemy = enemyObj.GetComponent<Enemy>();
        
        if (enemy != null)
        {
            enemy.SetPoolName(poolName);
            
            if (enemyType == "Fast")
            {
                // Fast Enemy: Straight movement toward center with angle variation
                Vector2 toCenter = (Vector2)(Vector3.zero - spawnPos);
                float baseAngle = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg;
                float randomOffset = Random.Range(-angleVariation, angleVariation);
                float finalAngle = baseAngle + randomOffset;
                
                Vector2 direction = new Vector2(
                    Mathf.Cos(finalAngle * Mathf.Deg2Rad),
                    Mathf.Sin(finalAngle * Mathf.Deg2Rad)
                );
                
                enemy.Initialize(3, 40, 1.0f); // HP: 3, EXP: 40
                enemy.SetStraightMovement(direction);
            }
            else if (enemyType == "Tracking")
            {
                // Tracking Enemy: Uses TrackingEnemy component for behavior
                enemy.Initialize(4, 60, 1.2f); // HP: 4, EXP: 60, Scale: 1.2
                // TrackingEnemy component handles movement automatically
            }
            else
            {
                // Normal Enemy: Random size
                if (Random.value < largeEnemyChance)
                {
                    enemy.Initialize(5, 100, 1.5f); // Large
                }
                else
                {
                    enemy.Initialize(1, 10, 1.0f); // Normal
                }
            }
        }
    }

    private void TrySpawnFormation()
    {
        if (formationEnemyPrefab == null || mainCamera == null) return;

        // Check current level
        int currentLevel = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : 1;
        if (currentLevel < formationMinLevel) return;

        float camHeight = 2f * mainCamera.orthographicSize;
        float camWidth = camHeight * mainCamera.aspect;
        Vector3 camPos = mainCamera.transform.position;

        // Spawn position: Top of screen
        float spawnY = camPos.y + (camHeight / 2f) + spawnMargin;

        // Calculate total width of formation
        float totalWidth = (formationCount - 1) * formationSpacing;
        float startX = camPos.x - (totalWidth / 2f);

        // Spawn enemies in a horizontal line
        for (int i = 0; i < formationCount; i++)
        {
            float xPos = startX + (i * formationSpacing);
            Vector3 spawnPos = new Vector3(xPos, spawnY, 0f);

            GameObject enemyObj = EnemyPool.Instance != null 
                ? EnemyPool.Instance.GetEnemy("FormationEnemy", spawnPos)
                : Instantiate(formationEnemyPrefab, spawnPos, Quaternion.identity);
                
            if (enemyObj == null) continue;
            
            Enemy enemy = enemyObj.GetComponent<Enemy>();

            if (enemy != null)
            {
                enemy.SetPoolName("FormationEnemy");
                // Move straight down (Y-)
                enemy.SetStraightMovement(Vector2.down);
                // HP/EXP are set in the prefab, so no Initialize() call needed
            }
        }

        Debug.Log($"Formation spawned: {formationCount} enemies at level {currentLevel}");
    }

    private void SpawnBoss()
    {
        if (bossEnemyPrefab == null || mainCamera == null) return;

        Debug.Log("BOSS SPAWNED!");

        // Spawn boss at top center of screen
        float camHeight = 2f * mainCamera.orthographicSize;
        Vector3 camPos = mainCamera.transform.position;
        Vector3 bossPos = new Vector3(camPos.x, camPos.y + (camHeight / 2f) - 1f, 0f);

        GameObject bossObj = Instantiate(bossEnemyPrefab, bossPos, Quaternion.identity);
        
        // Set boss tag
        bossObj.tag = "Boss";
        
        Enemy bossEnemy = bossObj.GetComponent<Enemy>();
        if (bossEnemy != null)
        {
            // Boss stats: High HP, High EXP, Large scale
            bossEnemy.Initialize(100, 1000, 2.5f); // HP: 100, EXP: 1000, Scale: 2.5
        }

        // Notify GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetBossSpawned(true);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Visualizing camera bounds is tricky without camera reference in editor time, 
        // but we can draw a generic box if needed.
    }
}
