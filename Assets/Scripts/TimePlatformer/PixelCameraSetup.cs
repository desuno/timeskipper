using UnityEngine;
using UnityEngine.UI;

namespace TimePlatformer
{
    [RequireComponent(typeof(Camera))]
    public class PixelCameraSetup : MonoBehaviour
    {
        [Header("Settings")]
        public int TargetWidth = 480;
        public int TargetHeight = 270;
        [Header("Effects")]
        public Shader TimeFreezeShader; // Assign in Inspector!
        public Shader MonochromeShader; // Assign in Inspector!

        // Expose the material for the Effect Manager
        public Material EffectMaterial { get; private set; }

        private RenderTexture _renderTexture;
        private Camera _cam;
        private Canvas _displayCanvas;
        private RawImage _displayImage;
        private Camera _screenCam;

        private void Awake()
        {
            Setup();
        }

        private void Setup()
        {
            _cam = GetComponent<Camera>();

            // FORCE Clear Flags to Solid Color to prevent trails
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black; 

            // 1. Create Render Texture
            if (_renderTexture != null) _renderTexture.Release();
            _renderTexture = new RenderTexture(TargetWidth, TargetHeight, 24);
            _renderTexture.filterMode = FilterMode.Point; // Key for pixel look
            _renderTexture.name = "LowResTexture";

            // 2. Assign to Camera
            _cam.targetTexture = _renderTexture;

            // 3. Create "Screen Camera" to satisfy Unity's display requirement
            var screenCamObj = new GameObject("FinalScreenCamera");
            _screenCam = screenCamObj.AddComponent<Camera>();
            _screenCam.clearFlags = CameraClearFlags.SolidColor;
            _screenCam.backgroundColor = Color.black;
            _screenCam.cullingMask = 0; // Render Nothing
            _screenCam.depth = -100; // Render first (behind UI)

            // 4. Create Canvas for display
            var canvasObj = new GameObject("PixelDisplayCanvas");
            _displayCanvas = canvasObj.AddComponent<Canvas>();
            _displayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _displayCanvas.sortingOrder = 999;
            
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            // 5. Create RawImage
            var fullScreenPanel = new GameObject("ScreenView");
            fullScreenPanel.transform.SetParent(canvasObj.transform, false);
            
            _displayImage = fullScreenPanel.AddComponent<RawImage>();
            _displayImage.texture = _renderTexture;
            _displayImage.rectTransform.anchorMin = Vector2.zero;
            _displayImage.rectTransform.anchorMax = Vector2.one;
            _displayImage.rectTransform.sizeDelta = Vector2.zero; // Stretch
            
            // 6. Effect Material
            EffectMaterial = CreateEffectMaterial();
            if (EffectMaterial != null)
            {
                _displayImage.material = EffectMaterial;
                // Set Aspect Ratio
                float aspect = (float)TargetWidth / TargetHeight;
                EffectMaterial.SetFloat("_Aspect", aspect);
            }
        }

        private Material CreateEffectMaterial()
        {
            // Use assigned shaders
            Shader target = TimeFreezeShader;
            if (target == null) target = MonochromeShader;
            
            // Fallback to Find (Only works in Editor usually)
            if (target == null) target = Shader.Find("Custom/TimeFreeze");
            if (target == null) target = Shader.Find("Custom/PixelMonochrome");

            if (target != null)
            {
                return new Material(target);
            }
            Debug.LogWarning("Pixel effects shaders not found! Assign them in Inspector.");
            return null;
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
            }
            // Cleanup screen camera if created dynamically
            if (_screenCam != null)
            {
                Destroy(_screenCam.gameObject);
            }
        }
    }
}
