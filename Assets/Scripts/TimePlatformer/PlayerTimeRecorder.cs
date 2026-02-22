using UnityEngine;
using System.Collections.Generic;

namespace TimePlatformer
{
    public class PlayerTimeRecorder : MonoBehaviour
    {
        [System.Serializable]
        public struct PlayerFrame
        {
            public float Time;
            public Vector3 Position;
            public Vector3 Scale; // For facing direction
            // Add animation state if needed
        }

        [Header("Settings")]
        public float RecordInterval = 0.1f;

        private List<PlayerFrame> _history = new List<PlayerFrame>();
        private float _lastRecordTime = -1f;
        private Room _myRoom; // To reset if room changes? Or RoomResetManager handles it.

        private void Start()
        {
            // Reset on start
             _history.Clear();
             if (TimeManager.Instance != null)
             {
                 TimeManager.Instance.OnResetRecording += HandleReset;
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
            _history.Clear();
            _lastRecordTime = -1f;
            // Record initial frame
            if (TimeManager.Instance != null)
            {
                RecordFrame(TimeManager.Instance.GameTime);
            }
        }

        private void Update()
        {
            if (TimeManager.Instance == null) return;

            // Only record if TIME IS MOVING FORWARD (Normal Gameplay)
            // AND we are not Paused (Time Manipulation generally pauses GameTime conceptually, 
            // though our TimeManager implementation just stops adding delta).
            // Actually, we want to record "Room Time History".
            
            float gameTime = TimeManager.Instance.GameTime;

            if (TimeManager.Instance.IsPaused) return; // Don't record while manipulating time? 
            // User said: "Player position is independent of manual time manipulation".
            // So we only record when the player is actually playing (Time flowing).

            if (_history.Count == 0 || gameTime >= _lastRecordTime + RecordInterval)
            {
                RecordFrame(gameTime);
            }
        }

        private void RecordFrame(float time)
        {
            // If we manipulated time backwards manually (but player stayed put), 
            // GameTime might be less than LastRecordTime?
            // "Player doesn't move with rewind".
            // If I rewind 5s, GameTime becomes T-5.
            // Player is at Pos(T).
            // If I resume, I start overwriting history from T-5?
            // Yes, that makes sense. The "New History" overwrites the "Old Future".
            
            if (time < _lastRecordTime)
            {
                 int removeIndex = _history.FindIndex(f => f.Time > time);
                 if (removeIndex != -1)
                 {
                     _history.RemoveRange(removeIndex, _history.Count - removeIndex);
                 }
            }
            
            _history.Add(new PlayerFrame 
            { 
                Time = time, 
                Position = transform.position,
                Scale = transform.localScale
            });
            _lastRecordTime = time;
        }

        public void RestoreState(float time)
        {
            if (_history.Count == 0) return;

            // Find frame
            int index = -1;
            // Simple linear search backwards is often fast for rewind
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].Time <= time)
                {
                    index = i;
                    break;
                }
            }

            if (index == -1) // Time < Start
            {
                transform.position = _history[0].Position;
                transform.localScale = _history[0].Scale;
                return;
            }

            if (index == _history.Count - 1)
            {
                transform.position = _history[index].Position;
                transform.localScale = _history[index].Scale;
                return;
            }

            // Interpolate
            PlayerFrame before = _history[index];
            PlayerFrame after = _history[index + 1];

            float t = 0f;
            if (after.Time > before.Time)
            {
                t = (time - before.Time) / (after.Time - before.Time);
            }

            transform.position = Vector3.Lerp(before.Position, after.Position, t);
            // Snap scale (don't lerp facing)
            transform.localScale = t < 0.5f ? before.Scale : after.Scale;
        }
    }
}
