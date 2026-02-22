using UnityEngine;

public class StationaryProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private int damage = 1;
    private float activeTime;

    public void SetStats(float life, int dmg)
    {
        lifetime = life;
        damage = dmg;
    }

    private void OnEnable()
    {
        activeTime = 0f;
    }

    private void Update()
    {
        activeTime += Time.deltaTime;
        if (activeTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.CompareTag("SnakeBody") || other.CompareTag("Food"))
        {
            return;
        }

        if (other.TryGetComponent<Enemy>(out Enemy enemy))
        {
            enemy.TakeDamage(damage);
            // Optionally destroy on contact or persist?
            // "Mine" usually destroys itself on contact unless it's an AOE field.
            // Let's assume single target detonation for now, or AOE?
            // "Position attack" implies a mine.
            Destroy(gameObject);
        }
    }
}
