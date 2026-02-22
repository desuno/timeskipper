using UnityEngine;

public class BossEnemy : MonoBehaviour
{
    [Header("Boss Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float moveRange = 3f; // How far to move left/right
    [SerializeField] private float verticalPosition = 3f; // Y position to maintain

    private Vector3 startPosition;
    private float moveDirection = 1f;
    private Transform playerTransform;

    private void OnEnable()
    {
        // Find player
        SnakeHead player = FindObjectOfType<SnakeHead>();
        if (player != null)
        {
            playerTransform = player.transform;
        }

        // Set initial position at top of screen
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            float camHeight = 2f * mainCamera.orthographicSize;
            Vector3 camPos = mainCamera.transform.position;
            
            startPosition = new Vector3(camPos.x, camPos.y + verticalPosition, 0f);
            transform.position = startPosition;
        }
    }

    private void Update()
    {
        // Move left and right
        transform.position += Vector3.right * moveDirection * moveSpeed * Time.deltaTime;

        // Check if reached movement bounds
        float distanceFromStart = transform.position.x - startPosition.x;
        if (Mathf.Abs(distanceFromStart) >= moveRange)
        {
            moveDirection *= -1f; // Reverse direction
        }

        // Always face player
        if (playerTransform != null)
        {
            Vector2 direction = (playerTransform.position - transform.position).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
