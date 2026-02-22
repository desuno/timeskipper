using UnityEngine;

public class ReflectiveProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private int damage = 1;
    [SerializeField] private int bounces = 1;

    private float activeTime;

    public void SetStats(int dmg, int bounceCount)
    {
        damage = dmg;
        bounces = bounceCount;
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
            enemy.TakeDamage(damage);
            
            if (bounces > 0)
            {
                bounces--;
                Reflect();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    private void Reflect()
    {
        // Simple reflection: bounce off randomly or back?
        // Task says "Reflects when it hits an enemy". 
        // A simple generic deflection is: rotate 90-180 degrees or pick a random new direction.
        // Let's pick a random angle in the forward hemisphere to simulate a "glance" or bounce.
        float randomAngle = Random.Range(90f, 270f); // Turn back somewhat
        transform.Rotate(0, 0, randomAngle);
    }
}
