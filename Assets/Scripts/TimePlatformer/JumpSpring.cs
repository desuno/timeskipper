using UnityEngine;

namespace TimePlatformer
{
    public class JumpSpring : MonoBehaviour
    {
        [Header("Settings")]
        public Vector2 Force = new Vector2(0f, 15f);
        [Tooltip("Cooldown to prevent double bounces")]
        public float Cooldown = 0.5f;

        private float _lastBounceTime = -1f;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                // Ignore if Time is Paused (Time Manipulation generally disables physics triggers anyway, but Force Extrapolation moves transform)
                if (TimeManager.Instance != null && TimeManager.Instance.IsPaused) return;

                if (Time.time < _lastBounceTime + Cooldown) return;

                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.ApplyMomentum(Force);
                    _lastBounceTime = Time.time;
                    
                    // Optional: Play Animation / Sound
                    // GetComponent<Animator>()?.SetTrigger("Bounce");
                }
            }
        }
    }
}
