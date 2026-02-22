using UnityEngine;
using System.Collections.Generic;

public class ProjectilePool : MonoBehaviour
{
    [Header("Pool Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private int initialPoolSize = 50;
    [SerializeField] private int maxPoolSize = 200;

    private Queue<GameObject> pool = new Queue<GameObject>();
    private HashSet<GameObject> activeProjectiles = new HashSet<GameObject>();

    public static ProjectilePool Instance { get; private set; }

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

        InitializePool();
    }

    private void InitializePool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateNewProjectile();
        }
    }

    private GameObject CreateNewProjectile()
    {
        GameObject proj = Instantiate(projectilePrefab, transform);
        proj.SetActive(false);
        pool.Enqueue(proj);
        return proj;
    }

    public GameObject GetProjectile(Vector3 position, Quaternion rotation)
    {
        GameObject proj;

        if (pool.Count > 0)
        {
            proj = pool.Dequeue();
        }
        else
        {
            // Pool exhausted, create new if under max size
            if (activeProjectiles.Count < maxPoolSize)
            {
                proj = CreateNewProjectile();
                pool.Dequeue(); // Remove it from pool since we just added it
            }
            else
            {
                // Max size reached, reuse oldest active projectile
                Debug.LogWarning("Projectile pool max size reached, reusing oldest projectile");
                return null;
            }
        }

        proj.transform.position = position;
        proj.transform.rotation = rotation;
        proj.SetActive(true);
        activeProjectiles.Add(proj);

        return proj;
    }

    public void ReturnProjectile(GameObject proj)
    {
        if (proj == null) return;

        proj.SetActive(false);
        activeProjectiles.Remove(proj);
        
        if (!pool.Contains(proj))
        {
            pool.Enqueue(proj);
        }
    }

    public int GetActiveCount()
    {
        return activeProjectiles.Count;
    }

    public int GetPooledCount()
    {
        return pool.Count;
    }
}
