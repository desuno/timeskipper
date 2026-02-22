using UnityEngine;

namespace TimePlatformer
{
    public class IntervalShooter : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _interval = 1.0f;
        [SerializeField] private float _speed = 5.0f;
        [SerializeField] private float _angle = 0f; // Degrees, 0 = Right, 90 = Up
        
        [Header("Components")]
        [SerializeField] private BulletPool _pool;

        private int _lastFireIndex = -1;
        private bool _initialized = false;

        private void Start()
        {
            if (TimeManager.Instance != null)
            {
                // Initialize index based on current time to avoid burst firing on spawn
                _lastFireIndex = Mathf.FloorToInt(TimeManager.Instance.GameTime / _interval);
                _initialized = true;
                Debug.Log($"[IntervalShooter] Initialized. GameTime: {TimeManager.Instance.GameTime}, Interval: {_interval}, LastIndex: {_lastFireIndex}");
            }
            else
            {
                Debug.LogError("[IntervalShooter] TimeManager instance not found in Start!");
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                if (TimeManager.Instance != null)
                {
                    _lastFireIndex = Mathf.FloorToInt(TimeManager.Instance.GameTime / _interval);
                    _initialized = true;
                    Debug.Log($"[IntervalShooter] Late Initialized. GameTime: {TimeManager.Instance.GameTime}");
                }
                return;
            }

            if (TimeManager.Instance == null) return;
            if (_pool == null)
            {
                Debug.LogError("[IntervalShooter] BulletPool is null! Did you assign it in inspector?");
                return;
            }

            float gameTime = TimeManager.Instance.GameTime;
            int currentFireIndex = Mathf.FloorToInt(gameTime / _interval);

            // Handle Rewind / Reset: If time went BACKWARDS past the last index,
            // we lower our index so we can fire again when we move forward.
            // Note: The bullet that was fired at _lastFireIndex should have despawned itself 
            // once GameTime < SpawnTime.
            if (currentFireIndex < _lastFireIndex)
            {
                // Debug.Log($"[IntervalShooter] Time rewind detected. Index { _lastFireIndex} -> {currentFireIndex}");
                _lastFireIndex = currentFireIndex;
            }

            // Fire for every interval passed
            // This loop handles frame skips or time jumps (CommitTime)
            while (_lastFireIndex < currentFireIndex)
            {
                _lastFireIndex++;
                Fire(_lastFireIndex * _interval);
            }
        }

        private void Fire(float spawnTime)
        {
            Bullet b = _pool.GetBullet();
            if (b != null)
            {
                // Calculate direction
                float rad = _angle * Mathf.Deg2Rad;
                Vector3 velocity = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0) * _speed;
                
                b.Initialize(transform.position, velocity, spawnTime, _pool);
                //Debug.Log($"[IntervalShooter] Fired bullet at time {spawnTime}. Pos: {transform.position}, Vel: {velocity}");
            }
            else
            {
                Debug.LogError("[IntervalShooter] Failed to get bullet from pool!");
            }
        }
    }
}
