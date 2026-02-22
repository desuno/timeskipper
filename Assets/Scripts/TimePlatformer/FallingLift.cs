using System.Collections.Generic;
using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class FallingLift : MonoBehaviour
    {
        [Header("Settings")]
        public float FallSpeed = 2.0f;
        [Tooltip("Minimum time interval between recordings in seconds.")]
        public float RecordInterval = 0.1f;
        
        [Tooltip("Maximum distance the lift can fall from its start position.")]
        public float MaxFallDistance = 5.0f;

        // State
        private bool _isPlayerOn = false;
        private Vector3 _startPosition;
        
        // Time Recording
        [System.Serializable]
        public struct TimeFrame
        {
            public float Time;
            public Vector3 Position;
        }

        private List<TimeFrame> _history = new List<TimeFrame>();
        private float _maxRecordedTime = -1f;
        private float _lastRecordTime = -1f;
        private Room _myRoom;

        private void Start()
        {
            _myRoom = GetComponentInParent<Room>();

            var rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;
            
            _startPosition = transform.position;

            // Ensure we start fresh
            _history.Clear();
            _maxRecordedTime = -1f;

            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnResetRecording += HandleReset;
                RecordFrame(TimeManager.Instance.GameTime);
            }
            else
            {
                Debug.LogWarning("TimeManager not found in Start. FallingLift may not record initially.");
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnResetRecording -= HandleReset;
            }
        }

        private void HandleReset()
        {
            // Only respond if in current room? 
            // Actually, ResetRecording happens on Room Transition.
            // If we are in the OLD room, we probably WANT to reset?
            // User requirement: "Other room objects should not move/receive effects".
            // If we reset them, they might lose history, which is fine if we re-enter.
            // But let's keep it safe: Responding to global reset is likely OK.
            
            _maxRecordedTime = -1f;
            _lastRecordTime = -1f;
            _isPlayerOn = false;
            // Assuming Reset implies new room or context, update start position? 
            // OR keep original if we just cleared history. 
            // Let's safe-guard: if we are "Resetting" we probably want the current layout position.
            _startPosition = transform.position;
            
            if (TimeManager.Instance != null)
            {
                RecordFrame(TimeManager.Instance.GameTime);
            }
        }

        private void Update()
        {
            if (TimeManager.Instance == null) return;
            
            // Room Check
            if (_myRoom != null && TimeManager.Instance.CurrentRoom != _myRoom) return;

            float gameTime = TimeManager.Instance.GameTime;

            // Ensure we have at least one frame if we missed Start
            if (_history.Count == 0)
            {
                RecordFrame(gameTime);
            }

            // Check if we are in the "Past" relative to our recording
            // We use a small epsilon to avoid jitter at the cutting edge
            if (gameTime < _maxRecordedTime - 0.01f)
            {
                // REPLAY MODE
                RestoreState(gameTime);
            }
            else
            {
                // RECORD/SIMULATE MODE
                
                // 1. Simulate Move
                // Note: Only move if we are "live" (or generating new future).
                // If we jumped far into the future, we might ideally simulate the gap, 
                // but for now we just resume falling from current pos.
                if (_isPlayerOn)
                {
                    // Calculate potential next position
                    float moveAmount = FallSpeed * Time.deltaTime;
                    // Check limit
                    if (transform.position.y - moveAmount >= _startPosition.y - MaxFallDistance)
                    {
                         transform.Translate(Vector3.down * moveAmount);
                    }
                    else
                    {
                        // Clamp to exact limit if we are close (optional, but good for precision)
                         Vector3 pos = transform.position;
                         pos.y = _startPosition.y - MaxFallDistance;
                         transform.position = pos;
                    }
                }

                // 2. Record
                // Only record if enough time has passed since last record, or if this is the very first frame
                if (_history.Count == 0 || Mathf.Abs(gameTime - _lastRecordTime) >= RecordInterval)
                {
                    RecordFrame(gameTime);
                }
            }
        }

        private void RecordFrame(float time)
        {
            // Clean forward history if we are overwriting (branching timeline)
            if (time < _maxRecordedTime)
            {
                // Remove everything after 'time' to overwrite future
                int removeIndex = _history.FindIndex(f => f.Time > time);
                if (removeIndex != -1)
                {
                    _history.RemoveRange(removeIndex, _history.Count - removeIndex);
                }
            }

            // Avoid recording duplicate times (can happen with low framerate vs high updates)
            if (_history.Count > 0 && Mathf.Approximately(_history[_history.Count - 1].Time, time))
            {
                // Update the existing frame instead of adding new one
                var frame = _history[_history.Count - 1];
                frame.Position = transform.position;
                _history[_history.Count - 1] = frame;
            }
            else
            {
                _history.Add(new TimeFrame { Time = time, Position = transform.position });
            }

            _maxRecordedTime = time;
            _lastRecordTime = time;
        }

        private void RestoreState(float time)
        {
            if (_history.Count == 0) return;

            // Optimisation: Binary Search or heuristic
            // Since we often replay linearly, checking adjacent indices might be faster, 
            // but binary search is robust.
            
            int index = GetFrameIndexBefore(time);

            if (index == -1)
            {
                // Time is before the first recording
                transform.position = _history[0].Position;
                return;
            }

            if (index == _history.Count - 1)
            {
                // Time is after the last recording (should be covered by Update logic, but safe fallback)
                transform.position = _history[index].Position;
                return;
            }

            // Interpolate between index and index+1
            TimeFrame before = _history[index];
            TimeFrame after = _history[index + 1];

            // Prevent division by zero
            float t = 0f;
            if (after.Time > before.Time)
            {
                t = (time - before.Time) / (after.Time - before.Time);
            }
            
            transform.position = Vector3.Lerp(before.Position, after.Position, t);
        }

        // Returns the index of the last frame where Frame.Time <= time
        private int GetFrameIndexBefore(float time)
        {
            int low = 0;
            int high = _history.Count - 1;
            int result = -1;

            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (_history[mid].Time <= time)
                {
                    result = mid; // Found a candidate, try to find a later one
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }
            return result;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // Simple check for Player
            if (collision.collider.CompareTag("Player"))
            {
                // Optional: refined check for "Player on top"
                // For now, accept any touch to trigger fall (classic fragile platform)
                _isPlayerOn = true;
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                _isPlayerOn = false;
            }
        }
    }
}
