using System.Collections.Generic;
using UnityEngine;

namespace TimePlatformer
{
    public class BulletPool : MonoBehaviour
    {
        [SerializeField] private Bullet _bulletPrefab;
        [SerializeField] private int _initialPoolSize = 20;

        private Queue<Bullet> _pool = new Queue<Bullet>();

        private void Awake()
        {
            // Initialize pool
            for (int i = 0; i < _initialPoolSize; i++)
            {
                CreateNewBullet();
            }
        }

        private Bullet CreateNewBullet()
        {
            Bullet b = Instantiate(_bulletPrefab, transform);
            b.gameObject.SetActive(false);
            _pool.Enqueue(b);
            return b;
        }

        public Bullet GetBullet()
        {
            if (_pool.Count == 0)
            {
                CreateNewBullet();
            }

            Bullet b = _pool.Dequeue();
            b.gameObject.SetActive(true);
            return b;
        }

        public void ReturnBullet(Bullet b)
        {
            b.gameObject.SetActive(false);
            _pool.Enqueue(b);
        }
    }
}
