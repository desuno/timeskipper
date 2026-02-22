using UnityEngine;

public class TrackingEnemy : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float moveDuration = 2f;
    [SerializeField] private float stopDuration = 1f;

    private enum State
    {
        Moving,
        Stopping,
        Aiming
    }

    private State currentState = State.Moving;
    private float stateTimer = 0f;
    private Vector2 moveDirection;
    private Transform playerTransform;

    private void OnEnable()
    {
        // Find player
        SnakeHead player = FindObjectOfType<SnakeHead>();
        if (player != null)
        {
            playerTransform = player.transform;
        }

        // Initialize with random direction
        float randomAngle = Random.Range(0f, 360f);
        moveDirection = new Vector2(
            Mathf.Cos(randomAngle * Mathf.Deg2Rad),
            Mathf.Sin(randomAngle * Mathf.Deg2Rad)
        ).normalized;

        currentState = State.Moving;
        stateTimer = 0f;

        // Set initial rotation
        UpdateRotation();
    }

    private void Update()
    {
        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case State.Moving:
                // Move in current direction
                transform.position += (Vector3)moveDirection * moveSpeed * Time.deltaTime;

                if (stateTimer >= moveDuration)
                {
                    // Switch to stopping
                    currentState = State.Stopping;
                    stateTimer = 0f;
                }
                break;

            case State.Stopping:
                // Stay still
                if (stateTimer >= stopDuration)
                {
                    // Switch to aiming
                    currentState = State.Aiming;
                    stateTimer = 0f;
                    AimAtPlayer();
                }
                break;

            case State.Aiming:
                // Immediately switch back to moving after aiming
                currentState = State.Moving;
                stateTimer = 0f;
                break;
        }
    }

    private void AimAtPlayer()
    {
        if (playerTransform != null)
        {
            // Calculate direction to player
            Vector2 toPlayer = (playerTransform.position - transform.position).normalized;
            moveDirection = toPlayer;
            
            // Update rotation to face new direction
            UpdateRotation();
        }
    }

    private void UpdateRotation()
    {
        // Rotate to face movement direction
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }
}
