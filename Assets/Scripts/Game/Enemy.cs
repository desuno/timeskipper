using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    private Transform targetTransform;
    private Vector3 moveDirection;
    private bool isFixedDirection = false;
    private string poolName; // For returning to correct pool

    private void OnEnable()
    {
        // Reset state when pooled object is reused
        isFixedDirection = false;
        moveDirection = Vector3.zero;
        
        // Default to player if no target set
        if (targetTransform == null && !isFixedDirection)
        {
            SnakeHead player = FindObjectOfType<SnakeHead>();
            if (player != null)
            {
                targetTransform = player.transform;
            }
        }
    }

    public void SetPoolName(string name)
    {
        poolName = name;
    }

    public void SetTargetPosition(Vector3 targetPos)
    {
        // Calculate direction towards target once
        moveDirection = (targetPos - transform.position).normalized;
        isFixedDirection = true;
        targetTransform = null;
        
        // Rotate to face target immediately
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void SetStraightMovement(Vector2 direction)
    {
        isFixedDirection = true;
        moveDirection = direction.normalized;
        
        // Rotate to face movement direction
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void Update()
    {
        if (isFixedDirection)
        {
            // Move straight in the calculated direction
            transform.position += moveDirection * speed * Time.deltaTime;
        }
        else if (targetTransform != null)
        {
            // Track target (Player)
            Vector3 direction = (targetTransform.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;
            
            // Rotate to face target
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    [SerializeField] private int maxHP = 1;
    [SerializeField] private int expAmount = 10; 
    private int currentHP;
    private Transform hpBar;

    public void Initialize(int hp, int exp, float scale)
    {
        maxHP = hp;
        currentHP = hp;
        expAmount = exp;
        transform.localScale = Vector3.one * scale;

        if (maxHP > 1)
        {
            CreateHPBar();
        }
    }

    private void Awake()
    {
        currentHP = maxHP;
    }

    private void CreateHPBar()
    {
        GameObject barObj = new GameObject("HPBar");
        barObj.transform.SetParent(transform);
        barObj.transform.localPosition = new Vector3(0, 0.8f, 0); // Above head
        barObj.transform.localScale = new Vector3(1, 0.15f, 1);

        SpriteRenderer sr = barObj.AddComponent<SpriteRenderer>();
        // Create a simple white texture
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.green);
        texture.Apply();
        sr.sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        sr.sortingOrder = 10; // Ensure visible on top

        hpBar = barObj.transform;
    }

    public void TakeDamage(int amount)
    {
        currentHP -= amount;
        
        if (hpBar != null)
        {
            float pct = (float)currentHP / maxHP;
            if (pct < 0) pct = 0;
            hpBar.localScale = new Vector3(pct, 0.15f, 1);
        }

        if (currentHP <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        // Give EXP
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.AddExp(expAmount);
        }

        // Check if this is the boss
        if (gameObject.CompareTag("Boss") && GameManager.Instance != null)
        {
            GameManager.Instance.OnBossDefeated();
        }

        // Return to pool instead of destroying
        if (EnemyPool.Instance != null && !string.IsNullOrEmpty(poolName))
        {
            EnemyPool.Instance.ReturnEnemy(gameObject, poolName);
        }
        else
        {
            Destroy(gameObject); // Fallback if pool doesn't exist
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Collision damage is now handled by the attacker (Projectile, SnakeBody)
        // calling TakeDamage on this Enemy.
        // So we don't need to check for Projectile here anymore to avoid double logic.
    }
}
