using System;
using HellySimulator.Scripts.Core;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.Flight
{
    public sealed class FlightController : IInitializable, IFixedTickable, IDisposable
    {
        private readonly IInputService _input;
        private readonly EngineModel _engine;
        private readonly FlightStabilizer _stabilizer;
        private readonly HelicopterPhysics _physics;
        private readonly BarrelRollManeuver _roll;
        private readonly HelicopterConfig _config;

        private FlightInput _smoothed;
        private float _pedal;
        private float _collectiveLever;
        private float _appliedCollective;
        private float _targetHeading;
        private bool _levelAssist;

        public float Collective01 => _appliedCollective;
        public bool LevelAssistEnabled => _levelAssist;


        public FlightController(IInputService input, EngineModel engine, FlightStabilizer stabilizer, HelicopterPhysics physics, BarrelRollManeuver roll, HelicopterConfig config)
        {
            _input = input;
            _engine = engine;
            _stabilizer = stabilizer;
            _physics = physics;
            _roll = roll;
            _config = config;
        }


        public void Initialize()
        {
            _input.EngineTogglePressed += OnEngineToggle;
            _input.StabilizationTogglePressed += OnStabilizationToggle;

            _collectiveLever = _config.CollectiveStart;
            _appliedCollective = _collectiveLever;

            _targetHeading = _physics.Transform.eulerAngles.y;
            _levelAssist = _config.LevelAssistEnabledOnStart;
        }


        public void Dispose()
        {
            _input.EngineTogglePressed -= OnEngineToggle;
            _input.StabilizationTogglePressed -= OnStabilizationToggle;
        }


        private void OnEngineToggle() => _engine.Toggle();

        private void OnStabilizationToggle()
        {
            _levelAssist = !_levelAssist;
        }


        public void FixedTick()
        {
            float dt = Time.fixedDeltaTime;

            FlightInput raw = _input.Current;

            UpdateInput(raw, dt);

            float efficiency = _engine.LiftEfficiency;

            UpdateBarrelRoll(raw, efficiency, dt);

            UpdateCollective(raw, efficiency, dt);

            RotorCommand command = BuildCommand(raw);

            ApplyPhysics(command, efficiency, dt);
        }


        private void UpdateInput(in FlightInput raw, float dt)
        {
            float response = Aerodynamics.SmoothingFactor(_config.InputResponse, dt);

            _smoothed = FlightInput.Lerp(_smoothed, raw, response);
            _pedal = Mathf.Lerp(_pedal, raw.Yaw, Aerodynamics.SmoothingFactor(_config.PedalResponse, dt));
        }


        private void UpdateBarrelRoll(in FlightInput raw, float efficiency, float dt)
        {
            if (!_physics.IsGrounded && efficiency > 0.2f)
            {
                _roll.Tick(raw.Roll, dt);
            }
            else
            {
                _roll.Reset();
            }
        }


        private void ApplyPhysics(in RotorCommand command, float efficiency, float dt)
        {
            if (efficiency > 0.001f)
            {
                _physics.ApplyRotor(command, efficiency, dt);
            }

            _physics.ApplyFuselageDrag();
        }


        private void UpdateCollective(in FlightInput raw, float efficiency, float dt)
        {
            if (efficiency <= 0.001f)
            {
                ManualCollective(raw, dt);
                return;
            }
            
            float hover = Aerodynamics.HoverCollective(_physics.Mass, Physics.gravity.magnitude, _config.MaxLiftForce, efficiency);
            float climb = Mathf.Max(0f, _config.IdleHoverHeight - _physics.AltitudeAGL) * _config.IdleHoverClimbGain;
            float hold = hover + climb + _stabilizer.GetAltitudeHoldCollective(_physics.Velocity.y);
            
            if (raw.HasCollective)
            {
                _collectiveLever = Mathf.Clamp01(_collectiveLever + raw.Collective * _config.CollectiveLeverRate * dt);
            }
            else if (_config.IdleAutoHover)
            {
                _collectiveLever = Mathf.MoveTowards(_collectiveLever, Mathf.Clamp01(hold), _config.CollectiveLeverRate * dt);
            }
            
            _appliedCollective = _collectiveLever;
        }


        private void ManualCollective(in FlightInput raw,float dt)
        {
            _collectiveLever =Mathf.Clamp01(_collectiveLever + raw.Collective * _config.CollectiveLeverRate * dt);
            _appliedCollective = _collectiveLever;
        }


        private RotorCommand BuildCommand(in FlightInput raw)
        {
            Transform t = _physics.Transform;

            Vector2 assist = _levelAssist ? _stabilizer.GetLevelAssist(t, _smoothed) : Vector2.zero;

            float pitch = _smoothed.Pitch *_config.PitchAuthority + assist.x;
            float roll = _smoothed.Roll * _config.RollAuthority + assist.y;
            
            float rollRate = 0f;
            bool aerobatic = false;
            float collective = _appliedCollective;


            if (_roll.Active)
            {
                aerobatic = true;

                rollRate = _roll.Direction;
                roll = 0f;
                collective = Mathf.Max(_appliedCollective,_config.BarrelRollCollective);
            }


            bool holdHeading;


            if (Mathf.Abs(raw.Yaw) > FlightInput.Deadzone)
            {
                _targetHeading = t.eulerAngles.y;

                holdHeading = false;
            }
            else
            {
                holdHeading = _config.YawHeadingHold;
            }


            return new RotorCommand(collective, pitch, roll, _pedal, rollRate, aerobatic, _targetHeading, holdHeading);
        }


        public void ResetState()
        {
            _smoothed = default;
            _pedal = 0f;
            _collectiveLever = _config.CollectiveStart;
            _appliedCollective =_collectiveLever;
            _targetHeading = _physics.Transform.eulerAngles.y;
            _levelAssist = _config.LevelAssistEnabledOnStart;

            _roll.Reset();
        }
    }
}