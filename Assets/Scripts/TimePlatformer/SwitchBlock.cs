using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(Collider2D))]
    public class SwitchBlock : MonoBehaviour
    {
        [Header("Settings")]
        public SwitchColor MyColor;
        [Tooltip("If TRUE, Block is Active when Switch is OFF. If FALSE, Block is Active when Switch is ON.")]
        public bool InvertBehavior = false;

        [Header("Visuals")]
        public float ActiveAlpha = 1.0f;
        public float InactiveAlpha = 0.2f;

        private Collider2D _col;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (SwitchManager.Instance != null)
            {
                UpdateBlock(SwitchManager.Instance.GetState(MyColor));
                SwitchManager.Instance.OnSwitchStateChanged += HandleStateChange;
            }
            else
            {
                // Default if no manager
                UpdateBlock(false);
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
                UpdateBlock(state);
            }
        }

        private void UpdateBlock(bool switchState)
        {
            // Determine if we should be "Active" (Solid/Visible)
            // Default: Switch ON = Active.
            // Inverted: Switch OFF = Active.
            
            bool isActive = InvertBehavior ? !switchState : switchState;

            // Physics
            if (_col != null)
            {
                _col.enabled = isActive;
                // Or use isTrigger if we want to detect passage? 
                // User said "appear/disappear", so no collision is best.
            }

            // Visuals
            if (_sr != null)
            {
                Color c = _sr.color;
                
                // Set Color based on type? Or just alpha?
                // If the user sets the sprite color to Red manually, we just mod alpha.
                c.a = isActive ? ActiveAlpha : InactiveAlpha;
                _sr.color = c;
            }
        }
    }
}
