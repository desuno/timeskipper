using UnityEngine;
using System.Collections;
using DG.Tweening; // Using DOTween if convenient, but Coroutine is fine

namespace TimePlatformer
{
    public class RoomResetManager : MonoBehaviour
    {
        public static RoomResetManager Instance { get; private set; }

        [Header("Settings")]
        public float RewindSpeedMult = 5.0f; // 5x speed backwards

        private bool _isResetting = false;
        private PlayerController _player;
        private PlayerTimeRecorder _recorder;

        private void Awake()
        {
            Instance = this;
        }

        public void TriggerReset()
        {
            if (_isResetting) return;
            StartCoroutine(ResetSequence());
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TriggerReset();
            }
        }

        private IEnumerator ResetSequence()
        {
            _isResetting = true;
            Debug.Log("Starting Room Reset (Rewind)...");

            _player = FindFirstObjectByType<PlayerController>();
            if (_player != null)
            {
                _player.SetControl(false);
                // Make player kinematic/invincible during rewind
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb) rb.bodyType = RigidbodyType2D.Kinematic;
                
                _recorder = _player.GetComponent<PlayerTimeRecorder>();
            }

            // Enter Time Manipulation Mode to freeze physics but we control Time manually
            // Actually, we don't want "Pause" mode because that halts GameTime updates in Manager?
            // Wait, our ForceTime sets BaseTime.
            // But Update() in Manager does `_baseTime += dt` if !Paused.
            // We should Set IsPaused = true to stop auto-advance, then manually decrement BaseTime.
            
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.IsPaused = true; 
            }

            // Rewind Loop
            float t = TimeManager.Instance.GameTime;
            while (t > 0f)
            {
                // Decrement time
                float unscaledDt = Time.unscaledDeltaTime;
                t -= unscaledDt * RewindSpeedMult;
                if (t < 0f) t = 0f;

                // 1. Force Global Time (Rewinds Lifts, Resurrects Bullets)
                TimeManager.Instance.ForceTime(t);

                // 2. Force Player Position (Visual Rewind)
                if (_recorder != null)
                {
                    _recorder.RestoreState(t);
                }

                yield return null;
            }

            // Final State (T=0)
            TimeManager.Instance.ForceTime(0f);
            if (_recorder != null) _recorder.RestoreState(0f);

            // Restore Player
            if (_player != null)
            {
                _player.SetControl(true);
                // Reset velocity?
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb)
                {
                     rb.bodyType = RigidbodyType2D.Dynamic;
                     rb.linearVelocity = Vector2.zero;
                }
                // Optional: Heal player?
            }

            // Resume Time
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.IsPaused = false;
            }

            _isResetting = false;
            Debug.Log("Room Reset Complete.");
        }
    }
}
