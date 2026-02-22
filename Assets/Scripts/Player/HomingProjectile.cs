using UnityEngine;

public class HomingProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 8f;
    [SerializeField] private float rotateSpeed = 200f;
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private int damage = 1;
    
    private Transform target;
    private float activeTime;

    public void SetStats(int dmg)
    {
        damage = dmg;
    }

    private void Start()
    {
        FindTarget();
    }

    private void FindTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float closestDist = Mathf.Infinity;
        GameObject closest = null;

        foreach (var enemy in enemies)
        {
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = enemy;
            }
        }
        
        // Also check Boss tag if needed ? Usually boss is Enemy too or separate?
        // SnakeHead checks "Enemy" or "Boss".
        GameObject[] bosses = GameObject.FindGameObjectsWithTag("Boss");
        foreach (var boss in bosses)
        {
            float dist = Vector3.Distance(transform.position, boss.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = boss;
            }
        }

        if (closest != null)
        {
            target = closest.transform;
        }
    }

    private void Update()
    {
        activeTime += Time.deltaTime;
        if (activeTime >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (target != null)
        {
            Vector2 direction = (Vector2)target.position - (Vector2)transform.position;
            direction.Normalize();
            float rotateAmount = Vector3.Cross(direction, transform.up).z;
            
            // transform.up is current forward. 
            // We want to rotate transform.up towards direction.
            // Using RotateTowards or simple angular velocity.
            
            // Simple approach:
            float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            Quaternion q = Quaternion.AngleAxis(targetAngle, Vector3.forward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, q, rotateSpeed * Time.deltaTime);
        }
        
        transform.position += transform.up * speed * Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") || other.CompareTag("SnakeBody") || other.CompareTag("Food"))
            return;

        if (other.TryGetComponent<Enemy>(out Enemy enemy))
        {
            enemy.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
