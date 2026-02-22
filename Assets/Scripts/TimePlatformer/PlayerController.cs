using UnityEngine;

namespace TimePlatformer
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Stats")]
        public float MoveSpeed = 5f;
        public float JumpForce = 10f;
        public float TimeCommitDelay = 0.5f; 
        public Transform GroundCheck;

        public float GroundCheckRadius = 0.2f;
        public LayerMask GroundLayer;
        
        [Header("Forced Momentum")]
        public float ForcedDrag = 2.0f; // Drag applied to forced X momentum
        public float GravityScale = 1.0f; // Gravity applied to forced Y

        private Rigidbody2D _rb;
        private bool _isGrounded;
        private float _inputX;
        private bool _canMove = true;
        
        // Pause State
        private Vector2 _savedVelocity;
        private RigidbodyType2D _savedBodyType;
        private Vector2 _pausePosition; // Store position when paused to extrapolate from

        // Forced Momentum State
        private Vector2 _forcedMomentum;
        private bool _hasForcedMomentum;
        private float _launchGraceTimer; 
        private SpriteRenderer _sr;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged += HandlePause;
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged -= HandlePause;
            }
        }

        public void ApplyMomentum(Vector2 force)
        {
            _forcedMomentum = force;
            _hasForcedMomentum = true;
            _launchGraceTimer = 0.2f;
            
            // Apply immediately to physics
            _rb.linearVelocity = force;
        }

        private void HandlePause(bool isPaused)
        {
            if (isPaused)
            {
                // Freeze
                _savedVelocity = _rb.linearVelocity;
                _savedBodyType = _rb.bodyType;
                _pausePosition = transform.position; // Capture start of pause
                
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.linearVelocity = Vector2.zero;
            }
            else
            {
                // Resume
                _rb.bodyType = RigidbodyType2D.Dynamic; 
                _rb.linearVelocity = _savedVelocity;
                // If we committed a time jump, Position is already updated by Update/Commit logic
                // But if we just unpaused without changing time, we stay put.
                
                // If we WERE extrapolated, we need to respect that new position (which is already set in Transform).
                // But we should carry over the MOMENTUM?
                // Logic: If we advanced time T seconds, the momentum would have decayed.
                // Simulating T seconds of decay is complex. 
                // For now, let's keep the _forcedMomentum as it was when paused?
                // Or maybe clear it if we landed?
                // Let's rely on standard physics resumption: _savedVelocity is restored.
                // IF we want to "keep moving" after extrapolation, we might need to update _savedVelocity.
                // But simple is better: Resume with same velocity as pause start.
            }
        }

        private void Update()
        {
            if (!_canMove)
            {
                _inputX = 0;
                return;
            }
            
            // --- Time Manipulation Handling ---
            if (TimeManager.Instance != null && TimeManager.Instance.IsPaused)
            {
                // Visual Extrapolation based on Forced Momentum
                // Only if we have significant momentum
                if (_hasForcedMomentum && _forcedMomentum.sqrMagnitude > 0.1f)
                {
                    float offset = TimeManager.Instance.TimeOffset; 
                    // Future only? Or Past too?
                    // User said: "Advance time -> Move". 
                    // Usually we only predict future.
                    if (offset > 0)
                    {
                        // Linear Prediction: P = P0 + V * t
                        // Note: Real physics handles Gravity. Linear prediction does NOT.
                        // So if we jump up, linear prediction sends us into space.
                        // Ideally we project a Parabola? 
                        // Linear Prediction: P = P0 + V * t
                        // User Request: "Don't use gravity during Stop/Advancing".
                        // So we just use Linear Displacement.
                        Vector2 displacement = _forcedMomentum * offset;
                        
                        Vector3 targetPos = _pausePosition + displacement;

                        // Clamp to Room Bounds
                        if (TimeManager.Instance.CurrentRoom != null)
                        {
                            Bounds rBounds = TimeManager.Instance.CurrentRoom.GetBounds();
                            // Clamp X
                            targetPos.x = Mathf.Clamp(targetPos.x, rBounds.min.x + 0.5f, rBounds.max.x - 0.5f); // margin
                            // Clamp Y (Don't let them fly infinitely up, though falling down is handled by returning to PausePos if offset < 0)
                            // User specifically asked to stop at screen edge.
                            targetPos.y = Mathf.Clamp(targetPos.y, rBounds.min.y - 10f, rBounds.max.y - 0.5f);
                        }

                        transform.position = targetPos;
                    }
                    else
                    {
                        // Return to P0 if rewinding or 0
                         transform.position = _pausePosition;
                    }
                }

                // Handle Input for Commit (copied from previous)
                HandleInputDuringPause();
                return; // Skip normal update
            }

            // Normal Update
            _inputX = Input.GetAxisRaw("Horizontal");
            bool jumpInput = Input.GetButtonDown("Jump");

            if (_sr != null)
            {
               _sr.color = _hasForcedMomentum ? Color.blue : Color.white;
            }
            if (_launchGraceTimer > 0) _launchGraceTimer -= Time.deltaTime;
            


            // --- Fall Death Check ---
            // If we fall significantly below the current room, die.
            if (TimeManager.Instance != null && TimeManager.Instance.CurrentRoom != null)
            {
                Bounds roomBounds = TimeManager.Instance.CurrentRoom.GetBounds();
                // "Significantly" -> Let's say 5 units below the bottom.
                if (transform.position.y < roomBounds.min.y - 5.0f)
                {
                    OnHit();
                }
            }

            // Simple ground check
            if (GroundCheck != null)
            {
                _isGrounded = Physics2D.OverlapCircle(GroundCheck.position, GroundCheckRadius, GroundLayer);
                
                // Friction / Decay of Forced Momentum on Ground
                // If we are on ground, X momentum usually clears fast unless slippery.
                if (_isGrounded && _launchGraceTimer <= 0)
                {
                    // If we just landed?
                    // Let's decay it fast
                    _forcedMomentum.x = Mathf.Lerp(_forcedMomentum.x, 0, Time.deltaTime * 10f);
                    _forcedMomentum.y = 0; // Grounded
                    
                    if (_forcedMomentum.sqrMagnitude < 0.1f) _hasForcedMomentum = false;
                }
            }

            if (jumpInput && _isGrounded)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, JumpForce);
                // Jumping clears forced Y momentum usually?
                _forcedMomentum.y = JumpForce; 
                // Or should manual jump override forced?
                // Let's say manual jump ADDS to it? Or replaces.
                // Replaces is safer.
            }
        }
        
        private void HandleInputDuringPause()
        {
             float rawInput = Input.GetAxisRaw("Horizontal");
             bool jumpInput = Input.GetButtonDown("Jump");
             
             if (Mathf.Abs(rawInput) > 0.01f || jumpInput)
             {
                 if (Time.unscaledTime - TimeManager.Instance.LastInputTime > TimeCommitDelay)
                 {
                     TimeManager.Instance.CommitTime();
                 }
             }
        }

        private void FixedUpdate()
        {
            if (TimeManager.Instance != null && TimeManager.Instance.IsPaused) return;

            // Decay Mechanics for Forced Momentum
            // Gravity handled by Rigidbody for the actual object.
            // But we need to update _forcedMomentum variable to match reality so that if we pause NEXT frame, it is accurate.
            
            // X Decay (Drag)
            if (Mathf.Abs(_forcedMomentum.x) > 0.01f)
            {
                _forcedMomentum.x -= _forcedMomentum.x * ForcedDrag * Time.fixedDeltaTime;
            }
            
            // Y Decay (Gravity)
            if (!_isGrounded)
            {
                _forcedMomentum.y += Physics2D.gravity.y * _rb.gravityScale * GravityScale * Time.fixedDeltaTime;
            }
            
            // Apply Movement
            // Hybrid Approach:
            // Input drives X directly (Walk).
            // Forced drives X additively? OR Input overrides?
            // "Normal movement vector... vs Forced movement vector".
            // If forced, maybe input is disabled or added? 
            // Let's ADD them.
            
            float targetX = _inputX * MoveSpeed;
            
            // Combine:
            // Velocity X = InputWalk + ForcedMomentum.x
            // Velocity Y = RB.y (Gravity) ... wait, RB has gravity.
            // If we set velocity, we override Gravity's effect on RB.
            // We should use AddForce? Or SetVelocity carefully.
            
            // Standard Platformer: Set Velocity X, Preserve Velocity Y.
            // Here: Set Velocity X = TargetX + ForcedX.
            // Y: Let RB handle it? 
            // Problem: If we applied Impulse in ApplyMomentum, RB has that velocity.
            // So RB.velocity ALREADY contains the Forced Momentum.
            // So we don't need to ADD it again.
            // We just need to make sure we don't overwrite it with Input.
            
            // If _hasForcedMomentum, Input might be reduced or we strictly add?
            // If I am flung right, and hold Left, I should air control against it.
            
            // Correct approach:
            // We treat _forcedMomentum as a separate tracker simply for the PAUSE PREDICTION.
            // We keep it synced to RB velocity roughly.
            
            float currentY = _rb.linearVelocity.y;
            // Sync Y?
            _forcedMomentum.y = currentY; 
            
            // X: 
            // We want Input to affect RB.
            // We want Forced to affect RB.
            // RB = Input + Forced.
            
            // If we just set RB.x = Input + Forced.x, it works.
            _rb.linearVelocity = new Vector2(targetX + _forcedMomentum.x, currentY);
            
            // Does this double count?
            // ApplyMomentum sets RB.v = Force.
            // Next frame: FixedUpdate.
            // Forced.x decays.
            // RB.x = Input(0) + Forced.x(decayed). -> Correct.
            
            // If I press Right:
            // RB.x = MoveSpeed + Forced.x. -> I go faster. Correct.
        }

        private void OnDrawGizmos()
        {
            if (GroundCheck != null)
            {
                Gizmos.color = _isGrounded ? Color.green : Color.red;
                Gizmos.DrawWireSphere(GroundCheck.position, GroundCheckRadius);
            }
        }

        public void OnHit()
        {
            Debug.Log("Player Hit!");
            if (RoomResetManager.Instance != null)
            {
                RoomResetManager.Instance.TriggerReset();
            }
            else
            {
                GetComponent<SpriteRenderer>().color = Color.red;
            }
        }

        public void SetControl(bool enable)
        {
            _canMove = enable;
            if (!_canMove)
            {
                _rb.linearVelocity = Vector2.zero;
                _inputX = 0;
            }
        }
    }
}
