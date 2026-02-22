using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TimePlatformer
{
    public class TimeSliderUI : MonoBehaviour, IPointerDownHandler
    {
        public Slider TimeSlider;
        [Tooltip("Scale for how much the slider value affects time.")]
        public float TimeMultiplier = 1.0f;
        
        [Range(0.1f, 10f)]
        public float ScrollSpeed = 3.0f; // Speed of slider movement
        
        [Tooltip("How many seconds into the future can we preview?")]
        public float FuturePreviewTime = 10.0f;

        [Tooltip("Key to confirm time manipulation")]
        public KeyCode ConfirmKey = KeyCode.Return;

        private bool _isDragging = false;
        private bool _isKeyManipulating = false;

        private void Start()
        {
            if (TimeSlider != null)
            {
                // Disable keyboard navigation to prevent WASD conflict
                var nav = TimeSlider.navigation;
                nav.mode = Navigation.Mode.None;
                TimeSlider.navigation = nav;

                TimeSlider.onValueChanged.AddListener(OnSliderChanged);
                // Initialize
                OnSliderChanged(TimeSlider.value);
            }
            
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeCommitted += HandleTimeCommitted;
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeCommitted -= HandleTimeCommitted;
            }
        }

        private void Update()
        {
            if (TimeManager.Instance == null) return;

            // Update Slider Ranges to match Room Time (Absolute) + Future
            if (TimeSlider != null)
            {
                TimeSlider.minValue = 0f;
                TimeSlider.maxValue = TimeManager.Instance.BaseTime + FuturePreviewTime;

                // Sync UI with Model if not manipulating
                if (!_isDragging && !_isKeyManipulating)
                {
                    float currentAbsoluteTime = TimeManager.Instance.GameTime;
                    // Prevent circular callback by checking approx value
                    if (!Mathf.Approximately(TimeSlider.value, currentAbsoluteTime))
                    {
                        TimeSlider.SetValueWithoutNotify(currentAbsoluteTime);
                    }
                }
            }

            // KEYBOARD INPUT (Q/E)
            float inputScroll = 0f;
            if (Input.GetKey(KeyCode.Q)) inputScroll = -1f;
            if (Input.GetKey(KeyCode.E)) inputScroll = 1f;

            if (inputScroll != 0f)
            {
                _isKeyManipulating = true;
                TimeManager.Instance.IsPaused = true;
                TimeManager.Instance.LastInputTime = Time.unscaledTime;
                
                // Move slider value (Absolute Time)
                if (TimeSlider != null)
                {
                    TimeSlider.value += inputScroll * ScrollSpeed * Time.unscaledDeltaTime;
                }
            }
            else if (_isKeyManipulating && !Input.GetKey(KeyCode.Q) && !Input.GetKey(KeyCode.E))
            {
                _isKeyManipulating = false;
            }

            // If dragging or offset is active, check for confirm
            if (TimeManager.Instance.IsPaused)
            {
                if (Input.GetKeyDown(ConfirmKey))
                {
                    ConfirmManipulation();
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.IsPaused = true;
                _isDragging = true;
            }
        }

        private void OnSliderChanged(float value)
        {
            if (TimeManager.Instance != null && (_isDragging || _isKeyManipulating))
            {
                // Value is Absolute Time. Offset = Absolute - Base
                // e.g. Base=10, Value=8 => Offset = -2 (Rewind)
                TimeManager.Instance.TimeOffset = value - TimeManager.Instance.BaseTime;
                TimeManager.Instance.LastInputTime = Time.unscaledTime;
            }
        }

        private void HandleTimeCommitted()
        {
            _isDragging = false;
            _isKeyManipulating = false;
            if (TimeSlider != null)
            {
                TimeSlider.SetValueWithoutNotify(0f);
            }
        }

        private void ConfirmManipulation()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.CommitTime();
                
                // Reset slider UI without triggering logic if possible, 
                // but our logic handles "IsPaused" so simply setting value is safe-ish 
                // as long as we clear flag or handle the callback.
                
                // Block OnValueChanged from setting Offset back to 0 temporarily?
                // Actually CommitTime sets Offset to 0. 
                // We just need the Slider UI to visually return to 0.
                
                _isDragging = false; // Stop editing
                TimeSlider.SetValueWithoutNotify(0f);
            }
        }
    }
}
