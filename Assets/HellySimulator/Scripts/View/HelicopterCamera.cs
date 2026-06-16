using DG.Tweening;
using HellySimulator.Scripts.Flight;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.View
{
    [RequireComponent(typeof(Camera))]
    public sealed class HelicopterCamera : MonoBehaviour
    {
        [Header("Geometry")]
        [SerializeField] private Vector3 _offset = new(0f, 4f, -12f);
        [Tooltip("Look-ahead per horizontal speed, m per m/s.")]
        [SerializeField] private float _lookAheadPerSpeed = 0.25f;
        [SerializeField] private float _maxLookAhead = 8f;
        [Tooltip("Raise the look point above the body center.")]
        [SerializeField] private float _lookHeight = 1.5f;

        [Header("Smoothing")]
        [SerializeField] private float _positionSmoothTime = 0.15f;
        [SerializeField] private float _lookSmoothSpeed = 8f;
        [SerializeField] private float _yawFollowSpeed = 10f;

        [Header("Zoom-out on aggressive maneuvers")]
        [SerializeField] private float _zoomOutAtAngularSpeed = 4f;
        [SerializeField] private float _maxZoomOutFactor = 1.8f;
        [SerializeField] private float _extraFovAtPeak = 12f;
        [SerializeField] private float _zoomSmoothSpeed = 4f;

        [Header("Landing shake")]
        [SerializeField] private float _shakeVelocityThreshold = 2f;

        private HelicopterPhysics _target;
        private Camera _cam;
        private float _baseFov;
        private Vector3 _velocity;
        private Vector3 _lookVelocity;
        private Vector3 _smoothLookTarget;
        private float _followYaw;
        private float _zoom01;    

        [Inject]
        private void Construct(HelicopterPhysics target) => _target = target;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _baseFov = _cam.fieldOfView;
        }

        private void Start()
        {
            _target.Landed += OnLanded;
            _smoothLookTarget = _target.Transform.position;
            _followYaw = HeadingFrom(_target.Transform, _target.Transform.eulerAngles.y);
        }

        private void OnDestroy()
        {
            if (_target != null) _target.Landed -= OnLanded;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            Transform t = _target.Transform;
            float kZoom = 1f - Mathf.Exp(-_zoomSmoothSpeed * Time.deltaTime);

            float intensity = Mathf.Clamp01(
                _target.LocalAngularVelocity.magnitude / Mathf.Max(0.01f, _zoomOutAtAngularSpeed));
            _zoom01 = Mathf.Lerp(_zoom01, intensity, kZoom);

            float targetYaw = HeadingFrom(t, _followYaw);
            _followYaw = Mathf.LerpAngle(
                _followYaw, targetYaw, 1f - Mathf.Exp(-_yawFollowSpeed * Time.deltaTime));

            Quaternion yawOnly = Quaternion.Euler(0f, _followYaw, 0f);
            Vector3 offset = _offset * Mathf.Lerp(1f, _maxZoomOutFactor, _zoom01);
            Vector3 desiredPos = t.position + yawOnly * offset;
            transform.position = Vector3.SmoothDamp(
                transform.position, desiredPos, ref _velocity, _positionSmoothTime);

            Vector3 v = _target.Velocity; v.y = 0f;
            Vector3 lookAhead = Vector3.ClampMagnitude(v * _lookAheadPerSpeed, _maxLookAhead);
            Vector3 lookTarget = t.position + Vector3.up * _lookHeight + lookAhead;

            _smoothLookTarget = Vector3.SmoothDamp(
                _smoothLookTarget, lookTarget, ref _lookVelocity, 1f / _lookSmoothSpeed);

            Vector3 dir = _smoothLookTarget - transform.position;
            if (dir.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            if (_extraFovAtPeak > 0f)
                _cam.fieldOfView = _baseFov + _extraFovAtPeak * _zoom01;
        }

        /// <summary>Heading (deg) from the horizontal forward projection; falls back when near-vertical.</summary>
        private static float HeadingFrom(Transform t, float fallback)
        {
            Vector3 f = t.forward; f.y = 0f;
            return f.sqrMagnitude > 1e-4f
                ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg
                : fallback;
        }

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed < _shakeVelocityThreshold) return;
            float strength = Mathf.Clamp(impactSpeed * 0.08f, 0.1f, 0.6f);
            transform.DOShakePosition(0.4f, strength, vibrato: 14);
        }
    }
}
