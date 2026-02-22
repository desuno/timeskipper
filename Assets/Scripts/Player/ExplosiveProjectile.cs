using UnityEngine;

public class ExplosiveProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float explosionRadius = 2f;

    private float activeTime;

    public void SetStats(int dmg, float radius)
    {
        damage = dmg;
        explosionRadius = radius;
    }

    private void Update()
    {
        transform.position += transform.up * speed * Time.deltaTime;
        activeTime += Time.deltaTime;
        if (activeTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.CompareTag("SnakeBody") || other.CompareTag("Food"))
            return;

        if (other.TryGetComponent<Enemy>(out Enemy enemy))
        {
            Explode();
            Destroy(gameObject);
        }
    }

    private void Explode()
    {
        // Debug visual for explosion (using Gizmos or just Logs usually, but let's try to hurt enemies)
        // Debug.Log($"Explosion at {transform.position}");

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Enemy") || hit.CompareTag("Boss"))
            {
                if (hit.TryGetComponent<Enemy>(out Enemy hitEnemy))
                {
                    hitEnemy.TakeDamage(damage); // AoE Damage
                }
            }
        }

        // Ideally spawn an explosion visual effect prefab here
        // GameObject boom = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
    }
}
