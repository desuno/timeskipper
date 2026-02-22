using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SnakeBody : MonoBehaviour
{
    private Transform target;
    private float gap;

    public void Initialize(Transform targetTransform, float gapValue)
    {
        target = targetTransform;
        gap = gapValue;
    }

    private void Update()
    {
        if (target == null) return;

        // Distance check
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > gap)
        {
            // Move towards target to maintain gap
            // Simple approach: Lerp or MoveTowards. 
            // To keep it smooth and snake-like, we move towards the point that is 'gap' distance behind the target?
            // Or just move towards target position directly but stop at gap?
            
            // "Follow the leader" approach:
            // Move towards target.position
            Vector3 direction = (target.position - transform.position).normalized;
            
            // We want to be at (target.position - direction * gap)
            // But simply moving towards target is easier.
            
            // Let's try direct movement towards target, but only if far enough.
            // To make it look like a chain, we usually want to move *exactly* where the head was.
            // But for a simple prototype, moving towards target is robust.
            
            float moveStep = distance - gap;
            // We move 'moveStep' amount towards target.
            // However, we need to consider the head's speed. 
            // If we just snap, it looks jittery. We should move at a speed relative to distance.
            
            // Better approach for smooth snake: 
            // Look at target.
            // Move forward at a speed calculated to close the gap?
            // Or just use Vector3.MoveTowards with a high speed?
            
            transform.position = Vector3.MoveTowards(transform.position, target.position, moveStep);
            
            // Rotation: Look at target
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    public void StopFollowing()
    {
        target = null;
    }

    private bool isAttackMode = false;
    private DetachedAttack attackController;

    public void SetAttackMode(bool value)
    {
        isAttackMode = value;
        // Optional: Change layer to avoid player collision?
    }

    public void SetAttackController(DetachedAttack controller)
    {
        attackController = controller;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isAttackMode)
        {
            // In attack mode, body parts act as damage dealers
            if (other.CompareTag("Enemy"))
            {
                if (other.TryGetComponent<Enemy>(out Enemy enemy))
                {
                    // Damage depends on logic. 
                    // If we want the whole snake to be one big attack, maybe this part deals damage?
                    // Or maybe it pierces?
                    // User said: "Longer = High Power".
                    // If each part hits, it deals damage multiple times.
                    // Let's deal 1 damage per part hit for now.
                    enemy.TakeDamage(1);
                    
                    if (attackController != null)
                    {
                        attackController.OnHit(this); // Pass this part to the controller
                    }
                }
            }
            return;
        }

        if (other.CompareTag("Enemy"))
        {
            // Notify head to detach this and subsequent parts
            SnakeHead head = FindObjectOfType<SnakeHead>();
            if (head != null)
            {
                head.Detach(this);
            }
            
            // Apply damage to enemy instead of destroying directly
            // This ensures proper death logic (EXP, Pooling) is executed
            if (other.TryGetComponent<Enemy>(out Enemy enemy))
            {
                enemy.TakeDamage(9999); // Instantly kill
            }
            else
            {
                Destroy(other.gameObject); // Fallback for non-Enemy tagged objects (shouldn't happen with tag check)
            }
        }
    }
}
