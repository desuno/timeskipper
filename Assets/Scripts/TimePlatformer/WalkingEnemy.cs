using System.Collections.Generic;
using UnityEngine;

namespace TimePlatformer
{
    public class WalkingEnemy : TimeObject
    {
        [Header("Patrol Settings")]
        public float MoveSpeed = 2.0f;
        public float Gravity = 9.8f;
        public LayerMask GroundLayer;
        public float RayDistance = 0.6f;
        public float GroundCheckDist = 0.1f;    // Distance below feet
        
        // Bounds for raycasting
        public Vector2 ColliderSize = new Vector2(1f, 1f); 

        [System.Serializable]
        public struct EnemyFrame
        {
            public float Time;
            public Vector3 Position;
            public Vector3 Scale;
            public Vector3 Velocity;
            public bool IsDead; 
        }

        private List<EnemyFrame> _history = new List<EnemyFrame>();
        private float _lastRecordTime = -1f;
        
        // Local movement state
        private Vector3 _currentVelocity;
        private bool _isGrounded;
        private int _faceDirection = 1; // 1 (Right) or -1 (Left)

        protected override void Start()
        {
            base.Start(); // Subscribe to Reset
            _currentVelocity = new Vector3(MoveSpeed, 0, 0);
            
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnResetRecording += HandleEnemyReset;
            }
            // Start facing right?
             if (transform.localScale.x < 0) _faceDirection = -1;
             else _faceDirection = 1;
             _currentVelocity.x = _faceDirection * MoveSpeed;
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnResetRecording -= HandleEnemyReset;
            }
        }

        private void HandleEnemyReset()
        {
            _history.Clear();
            _lastRecordTime = -1f;
            // Reset position handled by TimeObject's ForceReset logic?
            // TimeObject ForceReset only resets Dead flags. 
            // It does NOT reset position.
            // Wait, Bullet resets position. 
            // TimeObject stores _startPosition.
            transform.position = _startPosition; 
            _currentVelocity = new Vector3(MoveSpeed, 0, 0); 
             // Default to right or original facing?
             // Let's assume start facing is Right (1).
             _faceDirection = 1;
             Vector3 s = transform.localScale;
             s.x = Mathf.Abs(s.x);
             transform.localScale = s;
        }

        protected override void Update()
        {
             if (TimeManager.Instance == null) return;
             // Optimization: Use base _myRoom provided we made it protected
             if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

             float targetTime = TimeManager.Instance.GameTime;

             // --- Resurrection Check (From Base) ---
             if (_isDead)
             {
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
             
             // --- Time Manipulation Check ---
             if (TimeManager.Instance.IsPaused)
             {
                 // Playback History
                 RestoreState(targetTime);
             }
             else
             {
                 // Normal Gameplay
                 MoveLogic();
                 RecordState(targetTime);
             }
        }

        private void MoveLogic()
        {
            // Simple Physics (No Rigidbody)
            
            // 1. Check Ground
            Vector2 origin = transform.position;
            // Raycast down from center? Or feet?
            // Assume pivot is Center. Check box cast or 2 rays.
            // Simple: Raycast from bottom center.
            Vector2 bottom = origin - new Vector2(0, ColliderSize.y / 2f);
            
            RaycastHit2D groundHit = Physics2D.Raycast(bottom, Vector2.down, GroundCheckDist, GroundLayer);
            _isGrounded = groundHit.collider != null;

            if (_isGrounded)
            {
                _currentVelocity.y = 0;
                // Snap to ground? (Optional, skip for simple arcade feel)
            }
            else
            {
                _currentVelocity.y -= Gravity * Time.deltaTime;
            }

            // 2. Check Wall (Directional)
            Vector2 frontOrigin = origin; // Center
            Vector2 dir = _faceDirection > 0 ? Vector2.right : Vector2.left;
            
            // Raycast forward
            RaycastHit2D wallHit = Physics2D.Raycast(frontOrigin, dir, RayDistance, GroundLayer);
            
            if (wallHit.collider != null)
            {
                // Turn Around
                Flip();
            }

            // 3. Apply Movement
            transform.position += _currentVelocity * Time.deltaTime;

            // 4. Update Visuals
            Vector3 s = transform.localScale;
            s.x = _faceDirection * Mathf.Abs(s.x);
            transform.localScale = s;
        }

        private void Flip()
        {
            _faceDirection *= -1;
            _currentVelocity.x = _faceDirection * MoveSpeed;
        }

        private void RecordState(float time)
        {
            // Overwrite future if we branched (rare in this current architecture but good practice)
            if (time < _lastRecordTime)
            {
                 int removeIndex = _history.FindIndex(f => f.Time > time);
                 if (removeIndex != -1)
                 {
                     _history.RemoveRange(removeIndex, _history.Count - removeIndex);
                 }
            }
            
            _history.Add(new EnemyFrame 
            { 
                Time = time, 
                Position = transform.position,
                Scale = transform.localScale,
                Velocity = _currentVelocity
            });
            _lastRecordTime = time;
        }

        private void RestoreState(float time)
        {
            if (_history.Count == 0) return;

            // Search backwards
            int index = -1;
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].Time <= time)
                {
                    index = i;
                    break;
                }
            }

            if (index == -1)
            {
                // Before start of history
                transform.position = _history[0].Position;
                transform.localScale = _history[0].Scale;
                return;
            }

            // Check if we are checking FUTURE beyond history
            if (index == _history.Count - 1)
            {
                // We have no future frame to interpolate to.
                // EXTRAPOLATE using this frame's velocity.
                EnemyFrame lastFrame = _history[index];
                float dt = time - lastFrame.Time;
                
                // If dt is very large, this linear projection will go through walls.
                // But per user request "advance at current moving speed".
                transform.position = lastFrame.Position + lastFrame.Velocity * dt;
                
                // Keep Scale/Face Direction same as last frame
                transform.localScale = lastFrame.Scale;
                return;
            }

            // Interpolate - Logic same as before
            EnemyFrame before = _history[index];
            EnemyFrame after = _history[index + 1];

            float t = 0f;
            if (after.Time > before.Time)
            {
                t = (time - before.Time) / (after.Time - before.Time);
            }

            transform.position = Vector3.Lerp(before.Position, after.Position, t);
            transform.localScale = t < 0.5f ? before.Scale : after.Scale;
        }

        // Override Trigger Interaction
        protected override void OnTriggerEnter2D(Collider2D other)
        {
            // Ignore if Paused (Time Manipulation)
            if (TimeManager.Instance != null && TimeManager.Instance.IsPaused) return;
            if (_isDead) return;

            // Player Interaction
            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.OnHit();
                    // Do NOT kill the enemy purely on contact? 
                    // "Normal time -> damage player". 
                    // Enemy usually stays alive unless jumped on (Mario style)?
                    // User requirements: "Normal time -> damage player". 
                    // Nothing about enemy dying.
                    // So we remove Kill() call.
                }
            }
            
            // Ground Interaction
            // Base TimeObject Kills on Ground.
            // Patrol Enemy WALKS on Ground.
            // So we explicitly DO NOTHING for Ground layer trigger here.
            // (Physics checks handled in MoveLogic via Raycasts).
        }
        
        // Debug Gizmos
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            // Ground
            Vector2 origin = transform.position;
            Vector2 bottom = origin - new Vector2(0, ColliderSize.y / 2f);
            Gizmos.DrawLine(bottom, bottom + Vector2.down * GroundCheckDist);
            
            // Wall
            Vector2 dir = _faceDirection > 0 ? Vector2.right : Vector2.left;
            Gizmos.DrawLine(origin, origin + (Vector2)dir * RayDistance);
        }
    }
}
