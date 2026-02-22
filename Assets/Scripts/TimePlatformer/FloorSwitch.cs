using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class FloorSwitch : MonoBehaviour
    {
        [Header("Settings")]
        public SwitchColor MyColor;
        [Tooltip("If true, stepping off toggles it back? Or just toggle on step? Usually Toggle on Step.")]
        public bool ToggleOnEnter = true;

        [Header("Visuals (Optional)")]
        public Sprite SwitchUp;
        public Sprite SwitchDown;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Start()
        {
            // Update initial visual
            UpdateVisual(false); // Default assuming false on start, or query manager?
            if (SwitchManager.Instance != null)
            {
                UpdateVisual(SwitchManager.Instance.GetState(MyColor));
                SwitchManager.Instance.OnSwitchStateChanged += HandleStateChange;
            }
        }

        private void OnDestroy()
        {
            if (SwitchManager.Instance != null)
            {
                SwitchManager.Instance.OnSwitchStateChanged -= HandleStateChange;
            }
        }

        private void HandleStateChange(SwitchColor color, bool state)
        {
            if (color == MyColor)
            {
                UpdateVisual(state);
            }
        }

        private void UpdateVisual(bool state)
        {
            // state = true -> ON (Pressed / Down)
            if (_sr == null) return;
            
            if (state && SwitchDown != null) _sr.sprite = SwitchDown;
            else if (!state && SwitchUp != null) _sr.sprite = SwitchUp;
            
            // Fallback color change if no sprites
            if (SwitchDown == null || SwitchUp == null)
            {
                Color c = Color.white;
                switch (MyColor)
                {
                    case SwitchColor.Red: c = Color.red; break;
                    case SwitchColor.Blue: c = Color.blue; break;
                    case SwitchColor.Green: c = Color.green; break;
                    case SwitchColor.Yellow: c = Color.yellow; break;
                }
                
                // Dim if pressed? Or Bright if pressed?
                // Let's say Pressed = Darker/Pressed down.
                _sr.color = state ? c * 0.5f : c; 
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Check Transition
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraController>() : null; // Performance note: cache this if frequent?
            // Or FindFirstObjectByType cache. But checking main cam is usually fine for these events.
            if (cam != null && cam.IsTransitioning) return;

            if (ToggleOnEnter && (other.CompareTag("Player") || other.GetComponent<PushableBall>() != null))
            {
                // Toggle!
                if (SwitchManager.Instance != null)
                {
                    SwitchManager.Instance.ToggleState(MyColor);
                    // SFX here
                }
            }
        }
    }
}
