using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomTransition : MonoBehaviour
    {
        public Room NextRoom;
        
        [Tooltip("The Transform where the player should spawn in the next room.")]
        public Transform TargetPoint;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player")) // Ensure Player has "Player" tag
            {
                var camCtrl = FindFirstObjectByType<CameraController>();
                if (camCtrl != null)
                {
                    // Basic safeguard: Don't transition if we are already in that room
                    if (camCtrl.CurrentRoom != NextRoom)
                    {
                        camCtrl.TransitionToRoom(NextRoom, TargetPoint);
                    }
                }
            }
        }
        
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                Gizmos.DrawWireCube(center: col.bounds.center, size: col.bounds.size);
            }

            // Draw arrow for connection logic visualization
            if (NextRoom != null)
            {
                Gizmos.DrawLine(transform.position, NextRoom.transform.position);
            }
        }
    }
}
