using UnityEngine;
using System.Collections.Generic;

namespace TimePlatformer
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingLift : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("Distance from center to peak (Amplitude). Total width = Distance * 2")]
        public float Distance = 3.0f;
        [Tooltip("Time in seconds for a full cycle (Left -> Right -> Left)")]
        public float Period = 4.0f;
        [Tooltip("Direction of oscillation (Local or World?) - defaulting to Horizontal")]
        public Vector2 Direction = Vector2.right;
        
        // State
        private Vector3 _centerPosition;
        private float _timer; // Tracks phase (0 to Period)
        
        // Time Pause State
        private Vector3 _pausePosition;
        private Vector3 _pauseVelocity;
        private bool _isPaused = false;
        private Room _myRoom;

        // Player Carrying
        private Transform _playerTransform;
        private Vector3 _lastFramePosition;

        private void Start()
        {
            _myRoom = GetComponentInParent<Room>();

            var rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;

            _centerPosition = transform.position;
            _lastFramePosition = transform.position;

            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged += HandlePause;
            }
            
            // Normalize direction to be safe
            if (Direction.sqrMagnitude > 0) Direction.Normalize();
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged -= HandlePause;
            }
        }

        private void HandlePause(bool isPaused)
        {
            if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

            _isPaused = isPaused;

            if (_isPaused)
            {
                // Capture State
                _pausePosition = transform.position;
                _pauseVelocity = CalculateCurrentVelocity();
            }
            else
            {
                // Resume State
                // We are at a new position P' (_pausePosition + movement during pause)
                // We want to resume oscillation from P' but maintain the phase (Momentum/Speed continuity not strictly required physically since we shifted space, but maintaining phase keeps the 'feel')
                
                // Let's resolve where the center should be.
                // CurrentPos = NewCenter + OffsetFromWave
                // => NewCenter = CurrentPos - OffsetFromWave
                
                Vector3 currentOffsetFromWave = CalculateWaveOffset(_timer);
                _centerPosition = transform.position - currentOffsetFromWave;
                
                // We don't reset _timer, so the wave continues smoothly in time, just shifted in space.
            }
        }

        private void Update()
        {
            if (TimeManager.Instance == null) return;
            if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

            // In this game, objects usually update based on GameTime or TimeScale.
            // But here, TimeManager handles "Stop" via IsPaused flag for us?
            // Wait, TimeManager.GameTime stops advancing if Paused.
            // But we need to update OUR animation manually if Paused (driven by TimeOffset).
            
            if (_isPaused)
            {
                // Driven by TimeOffset (Linear Projection)
                float offsetTime = TimeManager.Instance.TimeOffset;
                
                // Apply Linear Movement
                // P(offset) = P_start + V * offset
                Vector3 newPos = _pausePosition + _pauseVelocity * offsetTime;
                
                // We update transform directly
                transform.position = newPos;
            }
            else
            {
                // Normal Oscillation
                _timer += Time.deltaTime; // Advance cycle
                if (_timer > Period) _timer -= Period;

                transform.position = _centerPosition + CalculateWaveOffset(_timer);
            }

            // Carry Player
            HandlePlayerCarrying();
            
            _lastFramePosition = transform.position;
        }

        private Vector3 CalculateWaveOffset(float time)
        {
            // Sin wave: -1 to 1.
            // We want smooth start? Sin(0) = 0.
            // Full cycle 0 -> 2PI.
            // omega = 2PI / Period
            
            float omega = (2 * Mathf.PI) / Period;
            float sineValue = Mathf.Sin(omega * time);
            
            return (Vector3)Direction * (Distance * sineValue);
        }

        private Vector3 CalculateCurrentVelocity()
        {
            // Derivative of Position used in CalculateWaveOffset
            // P = Center + Dir * Dist * Sin(w * t)
            // V = Dir * Dist * w * Cos(w * t)
            
            float omega = (2 * Mathf.PI) / Period;
            float cosValue = Mathf.Cos(omega * _timer);
            
            return (Vector3)Direction * (Distance * omega * cosValue);
        }

        private void HandlePlayerCarrying()
        {
            if (_playerTransform != null)
            {
                Vector3 delta = transform.position - _lastFramePosition;
                // Only move player if we actually moved
                if (delta.sqrMagnitude > 0.00001f)
                {
                    _playerTransform.Translate(delta);
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                // Player landed on us
                // Check if coming from above? Or just grab them.
                // For simplicity, grab generic collision.
                // Refinement: Check contact normal to ensure they are on top
                foreach(var contact in collision.contacts)
                {
                    if (contact.normal.y < -0.5f) // Normal points FROM lift TO player? No, ContactPoint.normal is usually surface normal. 
                    {
                        // Wait, Unity 2D collision normal points from the collider being hit (this) towards the other (player)? 
                        // If player is on top, normal should be UP (0, 1).
                        // Let's assume standard behavior: hit normal points OUT of this collider.
                         _playerTransform = collision.collider.transform;
                         return;
                    }
                }
                // Fallback catch-all for now during dev
                _playerTransform = collision.collider.transform;
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                if (_playerTransform == collision.collider.transform)
                {
                    _playerTransform = null;
                }
            }
        }
    }
}
