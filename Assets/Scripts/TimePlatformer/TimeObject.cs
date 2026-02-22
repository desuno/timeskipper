using UnityEngine;

namespace TimePlatformer
{
    public class TimeObject : MonoBehaviour
    {
        [Header("Movement Settings")]
        public Vector3 Velocity;
        
        // Stored start position
        protected Vector3 _startPosition;
        protected float _spawnTime; // Restore this field
        protected Room _myRoom;
        
        // Soft Death State
        protected bool _isDead = false;
        protected float _deathTime = -1f;
        protected SpriteRenderer _sr;
        protected Collider2D _col;

        protected virtual void Start()
        {
            _myRoom = GetComponentInParent<Room>();
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<Collider2D>();

            _startPosition = transform.position;
            // Capture the current GameTime as spawning time
            if (TimeManager.Instance != null)
            {
                _spawnTime = TimeManager.Instance.GameTime;
                TimeManager.Instance.OnResetRecording += HandleReset;
            }
            else
            {
                _spawnTime = Time.time;
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnResetRecording -= HandleReset;
            }
        }
        

        public void ForceReset()
        {
            // Restore capabilities on Room Reset
             _isDead = false;
             if (_sr) _sr.enabled = true;
             if (_col) _col.enabled = true;
             _deathTime = -1f;
        }

        private void HandleReset()
        {
            ForceReset();
        }


        protected virtual void Update()
        {
            if (TimeManager.Instance == null) return;
            
            // Optimization: If assigned to a room, and that room is not active, do nothing
            // (Assuming objects in other rooms shouldn't move even in "Global Time")
            if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

            float targetTime = TimeManager.Instance.GameTime;

            // Resurrection Check (Visual Rewind)
            if (_isDead)
            {
                // If we rewound BEFORE the death time, come back to life!
                if (targetTime < _deathTime)
                {
                    _isDead = false;
                    if (_sr) _sr.enabled = true;
                    if (_col) _col.enabled = true;
                }
                else
                {
                    // Stay dead
                    return; 
                }
            }

            // Calculate current time in the "manipulated" timeline
            
            // Time elapsed since spawn in this timeline
            float elapsedTime = targetTime - _spawnTime;

            // Simple linear movement: P = P0 + V * t
            transform.position = _startPosition + Velocity * elapsedTime;
        }

        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            // IGNORE collisions if we are currently manipulating time (Paused)
            if (TimeManager.Instance != null && TimeManager.Instance.IsPaused)
            {
                return;
            }
            
            // Ignore collisions if dead (redundant if collider disabled, but safe)
            if (_isDead) return;

            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.OnHit();
                    Kill(); // Soft Kill
                }
            }
            // Also kill on walls? For now assuming basic lifetime or bounds. 
            // If you have walls, add check here.
            else if (other.gameObject.layer == LayerMask.NameToLayer("Ground")) 
            {
                Kill();
            }
        }
        
        public void Kill()
        {
            if (TimeManager.Instance != null)
            {
                _deathTime = TimeManager.Instance.GameTime;
            }
            _isDead = true;
            if (_sr) _sr.enabled = false;
            if (_col) _col.enabled = false;
            // Do NOT Destroy(gameObject);
            Debug.Log($"[TimeObject] {name} Killed at time {_deathTime}.");
        }
    }
}
