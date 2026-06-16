using DG.Tweening;
using HellySimulator.Scripts.Core;
using HellySimulator.Scripts.Flight;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.View
{
    /// <summary>
    /// Rotor visuals. Base spin speed follows engine RPM (DOTween smooths spool-up/down). On top
    /// of that, the collective (Space/Ctrl) scales the spin via the shared
    /// <see cref="Aerodynamics.RotorSpinFactor"/>, so the HUD RPM always matches what is seen.
    /// Only cosmetic — touches no physics.
    /// </summary>
    public sealed class RotorView : MonoBehaviour
    {
        [Header("Spin")]
        [SerializeField] private Transform _mainRotor;
        [SerializeField] private Transform _tailRotor;
        [SerializeField] private float _mainMaxDegPerSec = 2200f;
        [SerializeField] private float _tailMaxDegPerSec = 3500f;
        [SerializeField] private float _speedTweenDuration = 0.6f;
        [SerializeField] private float _collectiveSpinSharpness = 6f;
        
        [SerializeField, Range(0f, 1f)]
        private float _diskTiltScale = 1f;
        [SerializeField] private float _diskFollowSharpness = 10f;

        private EngineModel _engine;
        private HelicopterPhysics _physics;
        private FlightController _controller;
        private HelicopterConfig _config;
        private float _visualSpeed01; // RPM base, smoothed by DOTween
        private float _collectiveFactor = 1f;
        private Tween _speedTween;
        private float _lastTargetRpm = -1f;
        private Vector3 _hubTilt;

        [Inject]
        private void Construct(EngineModel engine, HelicopterPhysics physics,
            FlightController controller, HelicopterConfig config)
        {
            _engine = engine;
            _physics = physics;
            _controller = controller;
            _config = config;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            UpdateRotorSpeed();
            UpdateCollectiveFactor(dt);

            RotateRotors(dt);
        }

        private void UpdateRotorSpeed()
        {
            float rpmTarget = _engine.NormalizedRpm;

            if (Mathf.Abs(rpmTarget - _lastTargetRpm) <= 0.01f)
                return;

            _lastTargetRpm = rpmTarget;

            _speedTween?.Kill();

            _speedTween = DOTween.To(() => _visualSpeed01, value => _visualSpeed01 = value, rpmTarget,_speedTweenDuration);
        }

        private void UpdateCollectiveFactor(float dt)
        {
            float targetFactor = Aerodynamics.RotorSpinFactor(_controller.Collective01, _config.RotorSpinCollectiveInfluence);

            float k = 1f - Mathf.Exp(-_collectiveSpinSharpness * dt);

            _collectiveFactor = Mathf.Lerp(_collectiveFactor, targetFactor, k);
        }

        private void RotateRotors(float dt)
        {
            float spin01 = _visualSpeed01 * _collectiveFactor;

            RotateMainRotor(spin01, dt);
            RotateTailRotor(spin01, dt);
        }

        private void RotateMainRotor(float spin01, float dt)
        {
            if (_mainRotor == null)
                return;

            _mainRotor.Rotate(Vector3.up,spin01 * _mainMaxDegPerSec * dt, Space.Self);
        }

        private void RotateTailRotor(float spin01, float dt)
        {
            if (_tailRotor == null)
                return;

            _tailRotor.Rotate(Vector3.right,spin01 * _tailMaxDegPerSec * dt, Space.Self);
        }

        private void OnDestroy() => _speedTween?.Kill();
    }
}