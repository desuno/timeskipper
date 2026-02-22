using System.Collections.Generic;
using UnityEngine;

public class DetachedAttack : MonoBehaviour
{
    [SerializeField] private float baseSpeed = 8f;
    [SerializeField] private float speedMultiplierPerPart = 0.5f;
    [SerializeField] private int maxDurability = 2;
    [SerializeField] private float radiusPerPart = 0.1f; // Radius increase per body part
    [SerializeField] private float retargetInterval = 0.5f; // How often to check for new targets
    [SerializeField] private float launchDelay = 0.3f; // Delay between each part launch (Search mode)
    
    private List<SnakeBody> parts = new List<SnakeBody>();
    private Dictionary<SnakeBody, Transform> partTargets = new Dictionary<SnakeBody, Transform>(); // Individual targets for Search mode
    private Dictionary<SnakeBody, float> partLaunchTimes = new Dictionary<SnakeBody, float>(); // Launch time for each part
    private Dictionary<SnakeBody, int> partDurability = new Dictionary<SnakeBody, int>(); // Durability for each part
    private float speed;
    private int damage;
    private AttackType type;
    private float baseExplosionRadius;
    private float retargetTimer;
    private float elapsedTime;

    public void Initialize(List<SnakeBody> detachedParts, AttackType attackType, float explosionRadius = 1.5f)
    {
        parts = detachedParts;
        type = attackType;
        baseExplosionRadius = explosionRadius;
        
        // Calculate stats based on length
        speed = baseSpeed + (parts.Count * speedMultiplierPerPart);
        damage = parts.Count; // Simple 1 damage per part count

        // Visual feedback
        foreach (var part in parts)
        {
            part.StopFollowing(); // Stop following previous part
            part.SetAttackMode(true);
            part.SetAttackController(this);
            part.GetComponent<SpriteRenderer>().color = Color.red; // Attack color
            
            // Initialize durability for each part
            partDurability[part] = maxDurability;
            
            // Initialize individual targets for Search mode
            if (type == AttackType.Search)
            {
                partTargets[part] = FindNearestEnemyForPart(part.transform);
            }
            else if (type == AttackType.Normal)
            {
                Transform nearest = FindNearestEnemyForPart(part.transform);
                if (nearest != null)
                {
                    Vector3 direction = (nearest.position - part.transform.position).normalized;
                    part.transform.up = direction;
                }
            }
            
            // Set staggered launch time for each part (both Normal and Search)
            int index = parts.IndexOf(part);
            partLaunchTimes[part] = index * launchDelay;
        }

        if (type == AttackType.Explosion)
        {
            Explode();
        }
        // Normal and Search attacks don't have a lifetime limit
        // They persist until all parts are destroyed by hitting enemies
    }

    public void OnHit(SnakeBody hitPart)
    {
        // Explosion type destroys itself immediately anyway, so this mainly affects Normal/Search
        if (type == AttackType.Explosion) return;

        if (partDurability.ContainsKey(hitPart))
        {
            partDurability[hitPart]--;
            
            if (partDurability[hitPart] <= 0)
            {
                // Destroy only this specific part
                parts.Remove(hitPart);
                partDurability.Remove(hitPart);
                partTargets.Remove(hitPart);
                partLaunchTimes.Remove(hitPart);
                
                if (hitPart != null)
                {
                    Destroy(hitPart.gameObject);
                }
            }
        }
    }

    private void Update()
    {
        // Check if all parts are destroyed, if so destroy parent
        bool anyPartsAlive = false;
        foreach (var part in parts)
        {
            if (part != null)
            {
                anyPartsAlive = true;
                break;
            }
        }
        
        if (!anyPartsAlive)
        {
            Destroy(gameObject);
            return;
        }

        if (type == AttackType.Normal)
        {
            elapsedTime += Time.deltaTime;

            // Move each part forward individually
            foreach (var part in parts)
            {
                if (part == null) continue;

                // Check if this part should be launched yet
                float launchTime = partLaunchTimes.ContainsKey(part) ? partLaunchTimes[part] : 0f;
                if (elapsedTime < launchTime)
                {
                    // Part hasn't launched yet, skip movement
                    continue;
                }

                // Move forward in the direction the part is facing
                part.transform.position += part.transform.up * speed * Time.deltaTime;
            }
        }
        else if (type == AttackType.Search)
        {
            elapsedTime += Time.deltaTime;

            // Update retarget timer
            retargetTimer += Time.deltaTime;
            if (retargetTimer >= retargetInterval)
            {
                retargetTimer = 0f;
                UpdateTargets();
            }

            // Move each part toward its individual target
            foreach (var part in parts)
            {
                if (part == null) continue;

                // Check if this part should be launched yet
                float launchTime = partLaunchTimes.ContainsKey(part) ? partLaunchTimes[part] : 0f;
                if (elapsedTime < launchTime)
                {
                    // Part hasn't launched yet, skip movement
                    continue;
                }

                Transform target = partTargets.ContainsKey(part) ? partTargets[part] : null;
                
                // Check if target is still valid (not destroyed or inactive)
                if (target != null && (target.gameObject == null || !target.gameObject.activeInHierarchy))
                {
                    // Target was destroyed, find a new one immediately
                    target = FindNearestEnemyForPart(part.transform);
                    partTargets[part] = target;
                }
                
                if (target != null)
                {
                    Vector3 direction = (target.position - part.transform.position).normalized;
                    float rotateSpeed = 360f; // High turn speed for homing
                    float step = rotateSpeed * Time.deltaTime;
                    
                    Vector3 newDir = Vector3.RotateTowards(part.transform.up, direction, step * Mathf.Deg2Rad, 0.0f);
                    part.transform.up = newDir;
                }
                
                // Move forward
                part.transform.position += part.transform.up * speed * Time.deltaTime;
            }
        }
        // Explosion doesn't move, it just explodes and dies (handled in Explode)
    }

    private void UpdateTargets()
    {
        // Re-check targets for parts that have lost their target
        foreach (var part in parts)
        {
            if (part == null) continue;

            Transform currentTarget = partTargets.ContainsKey(part) ? partTargets[part] : null;
            
            // If target is null, destroyed, or inactive, find a new one
            if (currentTarget == null || currentTarget.gameObject == null || !currentTarget.gameObject.activeInHierarchy)
            {
                partTargets[part] = FindNearestEnemyForPart(part.transform);
            }
        }
    }

    private Transform FindNearestEnemyForPart(Transform partTransform)
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        Transform nearest = null;
        float minDist = Mathf.Infinity;
        Vector3 currentPos = partTransform.position;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;
            float dist = Vector3.Distance(enemy.transform.position, currentPos);
            if (dist < minDist)
            {
                nearest = enemy.transform;
                minDist = dist;
            }
        }
        return nearest;
    }

    private void Explode()
    {
        float explosionRadius = baseExplosionRadius + (parts.Count * radiusPerPart);
        int explosionDamage = damage * 2; // Higher damage for explosion

        // Visual feedback (Debug)
        // In a real game, spawn an explosion prefab
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.transform.position = transform.position;
        visual.transform.localScale = Vector3.one * explosionRadius * 2;
        visual.GetComponent<Renderer>().material.color = new Color(1, 0, 0, 0.5f);
        Destroy(visual, 0.5f);

        Debug.Log($"Explosion! Radius: {explosionRadius}, Damage: {explosionDamage}");

        // Detect enemies
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Enemy"))
            {
                if (hit.TryGetComponent<Enemy>(out Enemy enemy))
                {
                    enemy.TakeDamage(explosionDamage);
                }
            }
        }

        // Destroy self and parts after a short delay to show effect
        Destroy(gameObject, 0.1f);
    }

    private void OnDestroy()
    {
        // Only cleanup if we still have parts (parent being destroyed by timeout)
        // If parts list is empty or null, individual parts were already destroyed
        if (parts != null && parts.Count > 0)
        {
            // Cleanup other parts
            foreach (var part in parts)
            {
                if (part != null && part.gameObject != gameObject)
                {
                    Destroy(part.gameObject);
                }
            }
        }
    }


}
