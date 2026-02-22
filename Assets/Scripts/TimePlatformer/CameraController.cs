using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace TimePlatformer
{
    public class CameraController : MonoBehaviour
    {
        [Header("Target")]
        public PlayerController Player;

        [Header("Settings")]
        public float Smoothing = 5f;

        public float TransitionDuration = 1.0f; // Seconds
        public Ease TransitionEase = Ease.InOutQuart;

        [Header("Current State")]
        public Room CurrentRoom;
        
        public bool IsTransitioning => _isTransitioning;

        private Vector3 _targetPos;
        private bool _isTransitioning;
        private Camera _cam; // If we need camera properties (size etc)

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void Start()
        {
            if (Player == null)
            {
                Player = FindFirstObjectByType<PlayerController>();
            }

            // Ideally set CurrentRoom from start or find one player is in
            if (CurrentRoom != null)
            {
                // Snap to start
                Vector3 startPos = GetClampedPosition(Player.transform.position, CurrentRoom);
                transform.position = new Vector3(startPos.x, startPos.y, transform.position.z);
                
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.CurrentRoom = CurrentRoom;
                }
            }
        }

        private void LateUpdate()
        {
            if (_isTransitioning || Player == null || CurrentRoom == null) return;

            // 1. Get desired position (Player position)
            Vector3 desiredPos = Player.transform.position;

            // 2. Clamp to Room Bounds
            // Camera Z stays same
            Vector3 clampedPos = GetClampedPosition(desiredPos, CurrentRoom);
            clampedPos.z = transform.position.z;

            // 3. Smooth Move
            transform.position = Vector3.Lerp(transform.position, clampedPos, Smoothing * Time.deltaTime);
        }

        private Vector3 GetClampedPosition(Vector3 targetPos, Room room)
        {
            Bounds camBounds = GetCameraBounds();
            Bounds roomBounds = room.GetBounds();

            // Calculate min/max x,y for camera center
            // Room Min + Cam Extent <= Center <= Room Max - Cam Extent

            float minX = roomBounds.min.x + camBounds.extents.x;
            float maxX = roomBounds.max.x - camBounds.extents.x;
            float minY = roomBounds.min.y + camBounds.extents.y;
            float maxY = roomBounds.max.y - camBounds.extents.y;

            // If room is smaller than camera, center it
            float clampX, clampY;

            if (minX > maxX) clampX = roomBounds.center.x;
            else clampX = Mathf.Clamp(targetPos.x, minX, maxX);

            if (minY > maxY) clampY = roomBounds.center.y;
            else clampY = Mathf.Clamp(targetPos.y, minY, maxY);

            return new Vector3(clampX, clampY, targetPos.z);
        }

        private Bounds GetCameraBounds()
        {
            float height = 2f * _cam.orthographicSize;
            float width = height * _cam.aspect;
            return new Bounds(Vector3.zero, new Vector3(width, height, 0));
        }

        public void TransitionToRoom(Room nextRoom, Transform targetPoint = null)
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            // 1. Disable Player
            if (Player != null) Player.SetControl(false);

            // 2. Setup Targets
            Vector3 startCamPos = transform.position;
            Vector3 focusPos = (targetPoint != null) ? targetPoint.position : Player.transform.position;
            Vector3 targetCamPos = GetClampedPosition(focusPos, nextRoom);
            targetCamPos.z = transform.position.z;

            // 3. Create Tween Sequence
            Sequence seq = DOTween.Sequence();

            // Camera Move
            seq.Join(transform.DOMove(targetCamPos, TransitionDuration).SetEase(TransitionEase));

            // Player Move (if target set)
            if (targetPoint != null)
            {
                seq.Join(Player.transform.DOMove(targetPoint.position, TransitionDuration).SetEase(TransitionEase));
            }

            // 4. On Complete
            seq.OnComplete(() => {
                CurrentRoom = nextRoom;
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.CurrentRoom = nextRoom;
                    TimeManager.Instance.ResetRecordings();
                }

                if (Player != null) Player.SetControl(true);
                
                _isTransitioning = false;
            });
        }
    }
}
