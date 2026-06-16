using HellySimulator.Scripts.Core;
using UnityEngine;

namespace HellySimulator.Scripts.Flight
{
    /// <summary>
    /// SAS layer on top of the swash-plate. Levelling to the horizon is done honestly via disk
    /// tilt (cyclic), not by magic torque; rate damping and yaw live in HelicopterPhysics where
    /// they are sign-stable.
    /// </summary>
    public sealed class FlightStabilizer
    {
        private readonly HelicopterConfig _config;

        public FlightStabilizer(HelicopterConfig config) => _config = config;
        
        public Vector2 GetLevelAssist(Transform t, in FlightInput input)
        {
            float gain = _config.LevelAssist * _config.LevelAssistKp;
            if (gain <= 0f) return Vector2.zero;

            float pitchCorr = 0f, rollCorr = 0f;
            if (Mathf.Abs(input.Pitch) <= FlightInput.Deadzone)
                pitchCorr = Aerodynamics.PitchAngle(t.forward) * gain;
            if (Mathf.Abs(input.Roll) <= FlightInput.Deadzone)
                rollCorr = Aerodynamics.RollAngle(t.right, t.up) * gain;

            return new Vector2(pitchCorr, rollCorr);
        }
        
        public float GetAltitudeHoldCollective(float verticalVelocity)
            => Aerodynamics.AltitudeHoldCollective(verticalVelocity, _config.AltitudeHoldGain);
    }
}
