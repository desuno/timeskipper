using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    [SerializeField] private GameObject foodPrefab;
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private float spawnMargin = 0f; // Extra margin outside screen (or negative to keep inside)

    private float timer;
    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            SpawnFood();
            timer = 0f;
        }
    }

    private void SpawnFood()
    {
        if (foodPrefab == null || mainCamera == null) return;

        float camHeight = 2f * mainCamera.orthographicSize;
        float camWidth = camHeight * mainCamera.aspect;

        float halfHeight = camHeight / 2f;
        float halfWidth = camWidth / 2f;
        Vector3 camPos = mainCamera.transform.position;

        // Spawn randomly within the camera view (plus margin)
        float x = Random.Range(-halfWidth - spawnMargin, halfWidth + spawnMargin);
        float y = Random.Range(-halfHeight - spawnMargin, halfHeight + spawnMargin);

        Vector2 spawnPos = new Vector2(camPos.x + x, camPos.y + y);

        Instantiate(foodPrefab, spawnPos, Quaternion.identity);
    }

    public void IncreaseSpawnRate()
    {
        spawnInterval = Mathf.Max(0.5f, spawnInterval * 0.9f);
        Debug.Log($"Food Spawn Rate Up: {spawnInterval}");
    }
    
    // Helper to visualize spawn area in editor
    private void OnDrawGizmosSelected()
    {
        // Visualizing camera bounds is tricky without camera reference in editor time
    }
}
