using System.Collections.Generic;
using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class PushableBall : TimeObject
    {
        [System.Serializable]
        public struct BallFrame
        {
            public float Time;
            public Vector2 Position;
            public float Rotation;
            public Vector2 Velocity;
            public float AngularVelocity;
        }

        private Rigidbody2D _rb;
        private List<BallFrame> _history = new List<BallFrame>();
        private float _lastRecordTime = -1f;

        // Pause State
        private Vector2 _savedVelocity;
        private float _savedAngularVelocity;
        private RigidbodyType2D _savedBodyType;
        private bool _isPaused = false;

        protected override void Start()
        {
            base.Start();
            _rb = GetComponent<Rigidbody2D>();
            _savedBodyType = _rb.bodyType;

            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged += HandlePause;
                TimeManager.Instance.OnResetRecording += HandleReset;
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged -= HandlePause;
                TimeManager.Instance.OnResetRecording -= HandleReset;
            }
        }

        private void HandlePause(bool isPaused)
        {
            _isPaused = isPaused;
            if (_isPaused)
            {
                // Save current physics state
                _savedVelocity = _rb.linearVelocity;
                _savedAngularVelocity = _rb.angularVelocity;
                _savedBodyType = _rb.bodyType;

                // Freeze physics
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
            else
            {
                // Resume physics
                _rb.bodyType = _savedBodyType;
                
                // If we jumped in time, we might want to apply the VELOCITY from that time frame?
                // Or just resume with zero? 
                // For "Rewind", usually we want to resume with the velocity of that moment.
                // But simple implementation: Resume with SAVED velocity (pre-pause).
                // Better implementation for Rewind: Restore velocity from history frame too.
                
                // For now, simple resume:
                _rb.linearVelocity = _savedVelocity;
                _rb.angularVelocity = _savedAngularVelocity;
            }
        }

        private void HandleReset()
        {
            _history.Clear();
            _lastRecordTime = -1f;
            
            // Reset to initial spawn
            transform.position = _startPosition;
            transform.rotation = Quaternion.identity;
            
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                // Ensure we are Dynamic
                _rb.bodyType = RigidbodyType2D.Dynamic;
            }
            
            // Soft Reset
            ForceReset(); 
        }

        protected override void Update()
        {
            if (TimeManager.Instance == null) return;
            if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

            float targetTime = TimeManager.Instance.GameTime;

            // Soft Death check (if we fall out of world using Kill() logic from base)
            if (_isDead)
            {
                 if (targetTime < _deathTime)
                 {
                     ForceReset();
                 }
                 else
                 {
                     return;
                 }
            }

            if (TimeManager.Instance.IsPaused)
            {
                RestoreState(targetTime);
            }
            else
            {
                RecordState(targetTime);
            }
        }

        private void RecordState(float time)
        {
            // Overwrite future if branched
            if (time < _lastRecordTime)
            {
                int removeIndex = _history.FindIndex(f => f.Time > time);
                if (removeIndex != -1)
                {
                    _history.RemoveRange(removeIndex, _history.Count - removeIndex);
                }
            }

            _history.Add(new BallFrame
            {
                Time = time,
                Position = _rb.position,
                Rotation = _rb.rotation,
                Velocity = _rb.linearVelocity,
                AngularVelocity = _rb.angularVelocity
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
                // Before start
                if (_history.Count > 0)
                {
                    ApplyFrame(_history[0]);
                }
                return;
            }

            // Extrapolate Future
            if (index == _history.Count - 1)
            {
                // Linear Extrapolation
                BallFrame last = _history[index];
                float dt = time - last.Time;
                
                // Position = P + V*t
                Vector2 newPos = last.Position + last.Velocity * dt;
                float newRot = last.Rotation + last.AngularVelocity * dt;
                
                // We do NOT modify RB during Kinematic Pause usually, just Transform
                transform.position = newPos;
                transform.rotation = Quaternion.Euler(0, 0, newRot);
                
                // Also update saved velocity so when we Resume, we keep this momentum?
                _savedVelocity = last.Velocity;
                _savedAngularVelocity = last.AngularVelocity;
                return;
            }

            // Interpolate
            BallFrame before = _history[index];
            BallFrame after = _history[index + 1];

            float t = (time - before.Time) / (after.Time - before.Time);
            
            transform.position = Vector2.Lerp(before.Position, after.Position, t);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(before.Rotation, after.Rotation, t));
            
            // Allow resuming with interpolated velocity
            _savedVelocity = Vector2.Lerp(before.Velocity, after.Velocity, t);
            _savedAngularVelocity = Mathf.Lerp(before.AngularVelocity, after.AngularVelocity, t);
        }

        private void ApplyFrame(BallFrame frame)
        {
            transform.position = frame.Position;
            transform.rotation = Quaternion.Euler(0, 0, frame.Rotation);
        }
    }
}
