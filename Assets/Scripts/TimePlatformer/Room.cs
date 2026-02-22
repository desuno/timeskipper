using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class Room : MonoBehaviour
    {
        // Use this collider to define the exact bounds the camera should stay within
        private BoxCollider2D _confiner;

        // Cache the collider
        public BoxCollider2D Confiner
        {
            get
            {
                if (_confiner == null) _confiner = GetComponent<BoxCollider2D>();
                return _confiner;
            }
        }

        private void OnValidate()
        {
            // Ensure collider is a trigger so it doesn't push the player out physically
            if (GetComponent<BoxCollider2D>() != null)
            {
                GetComponent<BoxCollider2D>().isTrigger = true;
            }
        }

        private void OnDrawGizmos()
        {
            // Visualize the room bounds clearly in the editor
            Gizmos.color = Color.yellow;
            var col = Confiner;
            if (col != null)
            {
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }
        }

        // Helper to get bounds
        public Bounds GetBounds()
        {
            return Confiner.bounds;
        }
    }
}
