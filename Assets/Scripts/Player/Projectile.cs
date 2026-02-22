using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 3f;
    private int durability = 1;
    private float activeTime;

    public void SetDurability(int value)
    {
        durability = value;
    }

    private void OnEnable()
    {
        // Reset state when pooled object is reused
        activeTime = 0f;
        durability = 1; // Reset to default, will be overridden by SetDurability if needed
    }

    private void Update()
    {
        transform.position += transform.up * speed * Time.deltaTime;
        
        // Check lifetime
        activeTime += Time.deltaTime;
        if (activeTime >= lifetime)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Ignore Player and Food
        if (other.CompareTag("Player") || 
            other.CompareTag("SnakeBody") || 
            other.CompareTag("Food"))
        {
            return;
        }

        if (other.TryGetComponent<Enemy>(out Enemy enemy))
        {
            enemy.TakeDamage(1); // Default damage 1
            
            durability--;
            if (durability <= 0)
            {
                ReturnToPool();
            }
        }
    }

    private void ReturnToPool()
    {
        if (ProjectilePool.Instance != null)
        {
            ProjectilePool.Instance.ReturnProjectile(gameObject);
        }
        else
        {
            Destroy(gameObject); // Fallback if pool doesn't exist
        }
    }
}
