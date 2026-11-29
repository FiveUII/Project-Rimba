using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectRimba.Systems
{
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private float lookAheadDistance = 1.6f;
        [SerializeField] private float lookAheadSmooth = 0.28f;
        [SerializeField] private float zoomSmoothTime = 0.25f;
        [SerializeField] private bool useBounds;
        [SerializeField] private float minX = 15f;
        [SerializeField] private float maxX = 148f;
        [SerializeField] private float minY = 2f;
        [SerializeField] private float maxY = 18f;

        private Camera _cam;
        private PixelPerfectCamera _ppc;
        private float _baseOrthoSize = 8.4375f;
        private float _currentOrthoSize = 8.4375f;
        private float _targetOrthoSize = 8.4375f;
        private float _zoomVelocity;

        private float _lookAheadX;
        private float _lookAheadVel;
        private bool _hasTutorialFocus;
        private Vector2 _focusPoint;
        private float _focusBlend;
        private bool _hasSpotlight;
        private Vector2 _spotlightPoint;
        private float _spotlightOrtho = 6.0f;
        private float _spotlightBlend = 0.85f;

        private Vector3 _velocity;
        private float _shakeTimer;
        private float _shakeIntensity;
        private readonly List<(Transform tr, Vector3 baseScale)> _bgPlates = new List<(Transform, Vector3)>();

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _ppc = GetComponent<PixelPerfectCamera>();
            if (_cam != null)
            {
                _baseOrthoSize = _cam.orthographicSize;
                _currentOrthoSize = _baseOrthoSize;
                _targetOrthoSize = _baseOrthoSize;
            }
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform c = transform.GetChild(i);
                if (c.GetComponent<SpriteRenderer>() != null)
                {
                    _bgPlates.Add((c, c.localScale));
                }
            }
        }

        public void SetTarget(Transform newTarget) => target = newTarget;

        public void SetBounds(float newMinX, float newMaxX, float newMinY, float newMaxY)
        {
            useBounds = true;
            minX = newMinX;
            maxX = newMaxX;
            minY = newMinY;
            maxY = newMaxY;
        }

        public void SetTutorialFocus(Vector2 worldPoint, float targetOrthoSize, float blend = 0.45f)
        {
            _hasTutorialFocus = true;
            _focusPoint = worldPoint;
            _targetOrthoSize = Mathf.Clamp(targetOrthoSize, 5.2f, 11.5f);
            _focusBlend = Mathf.Clamp01(blend);
        }

        public void ClearTutorialFocus()
        {
            _hasTutorialFocus = false;
            if (!_hasSpotlight) _targetOrthoSize = _baseOrthoSize;
        }

        public void SetSpotlightFocus(Vector2 worldPoint, float targetOrthoSize, float blend = 0.85f)
        {
            _hasSpotlight = true;
            _spotlightPoint = worldPoint;
            _spotlightOrtho = Mathf.Clamp(targetOrthoSize, 5.2f, 11.5f);
            _spotlightBlend = Mathf.Clamp01(blend);
        }

        public void ClearSpotlightFocus()
        {
            _hasSpotlight = false;
            if (!_hasTutorialFocus) _targetOrthoSize = _baseOrthoSize;
        }

        public void Shake(float intensity = 0.18f, float duration = 0.12f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            float desiredLookX = Mathf.Sign(target.localScale.x) * lookAheadDistance;
            _lookAheadX = Mathf.SmoothDamp(_lookAheadX, desiredLookX, ref _lookAheadVel, lookAheadSmooth, Mathf.Infinity, dt);

            Vector3 desired = target.position + offset + new Vector3(_lookAheadX, 0f, 0f);
            if (_hasSpotlight)
            {
                Vector2 blended = Vector2.Lerp(desired, _spotlightPoint, _spotlightBlend);
                desired.x = blended.x;
                desired.y = blended.y;
            }
            else if (_hasTutorialFocus)
            {
                Vector2 blended = Vector2.Lerp(desired, _focusPoint, _focusBlend);
                desired.x = blended.x;
                desired.y = blended.y;
            }
            if (useBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minX, maxX);
                desired.y = Mathf.Clamp(desired.y, minY, maxY);
            }
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime, Mathf.Infinity, dt);

            float goalSize = _hasSpotlight ? _spotlightOrtho : (_hasTutorialFocus ? _targetOrthoSize : _baseOrthoSize);
            _currentOrthoSize = Mathf.SmoothDamp(_currentOrthoSize, goalSize, ref _zoomVelocity, zoomSmoothTime, Mathf.Infinity, dt);

            if (_cam != null)
            {
                bool zooming = Mathf.Abs(_currentOrthoSize - _baseOrthoSize) > 0.04f;
                if (_ppc != null && _ppc.enabled == zooming) _ppc.enabled = !zooming;
                _cam.orthographicSize = zooming ? _currentOrthoSize : _baseOrthoSize;

                float bgRatio = Mathf.Max(1f, _currentOrthoSize / _baseOrthoSize);
                for (int i = 0; i < _bgPlates.Count; i++)
                {
                    _bgPlates[i].tr.localScale = _bgPlates[i].baseScale * bgRatio;
                }
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector2 jitter = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += jitter.x;
                smoothed.y += jitter.y;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = smoothed;
        }
    }
}
