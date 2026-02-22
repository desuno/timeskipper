using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace TimePlatformer
{
    public class TimeEffectManager : MonoBehaviour
    {
        [Header("Shader Settings")]
        public float ExpandDuration = 0.5f;
        public float ContractDuration = 0.3f;
        public float MaxRadius = 1.5f; // UV space, usually > 1.0 covers screen if center is 0.5

        [Header("Highlight Settings")]
        public Color HighlightColor = Color.white; // Make them bright/white

        private Material _effectMaterial;
        private Coroutine _tweenCoroutine;
        private Transform _playerTransform;
        private Camera _mainCamera;

        // Store original colors of objects
        private Dictionary<SpriteRenderer, Color> _originalColors = new Dictionary<SpriteRenderer, Color>();

        private void Start()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged += HandlePause;
            }

            var pixelCam = FindFirstObjectByType<PixelCameraSetup>();
            if (pixelCam != null)
            {
                _effectMaterial = pixelCam.EffectMaterial;
            }
            
            _mainCamera = Camera.main;

            // Find player for center tracking
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) _playerTransform = player.transform;
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnPauseChanged -= HandlePause;
            }
            
            // Clean up overrides if destroyed while paused
            RestoreColors();
        }

        private void Update()
        {
            if (_effectMaterial != null && _playerTransform != null && _mainCamera != null)
            {
                // Update Center Position (UV Space)
                Vector3 viewportPos = _mainCamera.WorldToViewportPoint(_playerTransform.position);
                _effectMaterial.SetVector("_Center", viewportPos);
            }
        }

        private void HandlePause(bool isPaused)
        {
            if (_tweenCoroutine != null) StopCoroutine(_tweenCoroutine);
            
            if (isPaused)
            {
                _tweenCoroutine = StartCoroutine(AnimateRadius(0f, MaxRadius, ExpandDuration));
                ApplyHighlight();
            }
            else
            {
                // Get current radius to contract from there
                float currentR = _effectMaterial != null ? _effectMaterial.GetFloat("_Radius") : MaxRadius;
                _tweenCoroutine = StartCoroutine(AnimateRadius(currentR, 0f, ContractDuration));
                RestoreColors();
            }
        }

        private IEnumerator AnimateRadius(float start, float end, float duration)
        {
            if (_effectMaterial == null) yield break;

            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime; // Use unscaled because game is paused!
                float t = Mathf.Clamp01(time / duration);
                
                // Ease Out Quad
                t = t * (2 - t); 
                
                float val = Mathf.Lerp(start, end, t);
                _effectMaterial.SetFloat("_Radius", val);
                yield return null;
            }
            _effectMaterial.SetFloat("_Radius", end);
        }

        private void ApplyHighlight()
        {
            _originalColors.Clear();
            
            // Find all TimeObjects
            var objects = FindObjectsByType<TimeObject>(FindObjectsSortMode.None);
            foreach (var obj in objects)
            {
                var sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    _originalColors[sr] = sr.color;
                    sr.color = HighlightColor;
                }
            }

            // Also FallingLift?
            var lifts = FindObjectsByType<FallingLift>(FindObjectsSortMode.None);
            foreach (var lift in lifts)
            {
                var sr = lift.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                     if (!_originalColors.ContainsKey(sr))
                     {
                        _originalColors[sr] = sr.color;
                        sr.color = HighlightColor;
                     }
                }
            }
        }

        private void RestoreColors()
        {
            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.color = kvp.Value;
                }
            }
            _originalColors.Clear();
        }
    }
}
