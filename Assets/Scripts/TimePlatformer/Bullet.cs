using UnityEngine;

namespace TimePlatformer
{
    public class Bullet : TimeObject
    {
        private BulletPool _pool;

        public void Initialize(Vector3 startPos, Vector3 velocity, float spawnTime, BulletPool pool)
        {
            _startPosition = startPos;
            Velocity = velocity;
            _spawnTime = spawnTime;
            _pool = pool;
            
            // Transform update
            transform.position = startPos;
            
            // Restore state
            ForceReset();
        }

        protected override void Update()
        {
            base.Update();
            if (TimeManager.Instance == null) return;

            // Despawn if we are rewound before creation (prevents duplication when re-firing)
            if (TimeManager.Instance.GameTime < _spawnTime)
            {
                if (_pool != null)
                {
                    _pool.ReturnBullet(this);
                }
                else
                {
                    gameObject.SetActive(false); // Fallback
                }
                return;
            }

            // Standard Update implicitly called via TimeObject component or we can call base.Update() if we overrode it.
            // But TimeObject uses Update() which is private/protected?
            // TimeObject.Update is private. 
            // In Unity, private Updates are called by engine. Derived class defining Update does NOT override private base Update.
            // Both are called.
            // However, typically you want to control order. 
            // Since TimeObject.Update is private, it runs independently.
            // My check above runs independently.
            // If I disable gameObject here, TimeObject.Update stops running too. Perfect.
        }
    }
}
