using UnityEngine;

namespace TimePlatformer
{
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Tooltip("Slider value affecting time offset")]
        public float TimeOffset = 0f;

        [Header("Debug Info")]
        [SerializeField] private float _baseTime = 0f;
        public float BaseTime => _baseTime;
        public Room CurrentRoom { get; set; }
        [SerializeField] private bool _isPaused = false;

        // Event to signal that time manipulation is finished/committed
        public event System.Action OnTimeCommitted;
        
        // Track when the last time manipulation occurred (Realtime)
        public float LastInputTime { get; set; }

        // Event to signal pause state change (true = paused, false = resumed)
        public event System.Action<bool> OnPauseChanged;

        public bool IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused != value)
                {
                    _isPaused = value;
                    OnPauseChanged?.Invoke(_isPaused);
                }
            }
        }

        // Event to signal that history/recordings should be cleared (e.g. Room Change)
        public event System.Action OnResetRecording;

        // The game time that time-sensitive objects should use
        public float GameTime => _baseTime + TimeOffset;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Update()
        {
            if (!_isPaused)
            {
                _baseTime += Time.deltaTime;
            }
        }

        /// <summary>
        /// Commits the current offset to the base time and resets offset/pause.
        /// Effectively "travels" to the new time and resumes.
        /// </summary>
        public void CommitTime()
        {
            _baseTime += TimeOffset;
            TimeOffset = 0f;
            IsPaused = false;
            OnTimeCommitted?.Invoke();
        }

        public void ResetRecordings()
        {
            _baseTime = 0f;
            OnResetRecording?.Invoke();
        }

        // For Rewind/Reset Sequence
        public void ForceTime(float time)
        {
            _baseTime = Mathf.Max(0f, time);
            TimeOffset = 0f;
            // We don't necessarily trigger OnTimeCommitted because this is a continuous process
        }
    }
}
