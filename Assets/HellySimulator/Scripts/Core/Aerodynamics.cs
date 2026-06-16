using UnityEngine;

namespace HellySimulator.Scripts.Core
{
    public static class Aerodynamics
    {
        /// <summary>Frame-rate independent lerp factor for an exponential filter with the given rate (1/s).</summary>
        public static float SmoothingFactor(float rate, float dt)
            => 1f - Mathf.Exp(-rate * dt);

        /// <summary>Same as <see cref="SmoothingFactor"/> but parameterised by time constant tau (s).</summary>
        public static float SmoothingFactorTau(float tau, float dt)
            => 1f - Mathf.Exp(-dt / Mathf.Max(0.001f, tau));

        /// <summary>Translational-lift (ETL) multiplier: extra rotor efficiency from forward airflow.</summary>
        public static float TranslationalLift(float horizontalSpeed, float gain, float kneeSpeed)
            => 1f + gain * Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.01f, kneeSpeed));

        /// <summary>Rotor thrust magnitude (N) from collective, rated lift, RPM efficiency and ETL.</summary>
        public static float Thrust(float collective01, float maxLift, float efficiency, float etl)
            => collective01 * maxLift * efficiency * etl;

        /// <summary>
        /// Local thrust axis = rotor mast tilted by the disk angles. Built from local axes
        /// (small-angle, Euler-order independent). +pitch = forward (+Z), +roll = right (+X).
        /// </summary>
        public static Vector3 ThrustDirectionLocal(float diskPitchDeg, float diskRollDeg)
        {
            float tp = diskPitchDeg * Mathf.Deg2Rad;
            float tr = diskRollDeg * Mathf.Deg2Rad;
            return (Vector3.up + Vector3.forward * Mathf.Tan(tp) + Vector3.right * Mathf.Tan(tr)).normalized;
        }

        /// <summary>Collective at which thrust equals weight (hover).</summary>
        public static float HoverCollective(float mass, float gravity, float maxLift, float efficiency)
            => (mass * gravity) / (maxLift * Mathf.Max(0.0001f, efficiency));

        /// <summary>
        /// Cosmetic rotor-speed multiplier from collective: scales spin (and the displayed RPM)
        /// between (1 - influence) at zero collective and 1 at full collective. Used by both the
        /// rotor visuals and the HUD so the number always matches the spin. Real rotor RPM is
        /// governed roughly constant; this is presentation only.
        /// </summary>
        public static float RotorSpinFactor(float collective01, float influence)
            => Mathf.Lerp(1f - influence, 1f, Mathf.Clamp01(collective01));

        /// <summary>Anisotropic fuselage drag in local axes (per-axis quadratic-ish coefficients).</summary>
        public static Vector3 AnisotropicDrag(Vector3 localVelocity, Vector3 dragPerAxis)
            => -Vector3.Scale(localVelocity, dragPerAxis);

        /// <summary>Rate damping torque: opposes an angular rate (SAS).</summary>
        public static float RateDamping(float angularRate, float gain)
            => -angularRate * gain;

        /// <summary>P-controller driving an angular rate toward a target (yaw pedal, barrel roll).</summary>
        public static float RateController(float targetRate, float currentRate, float gain)
            => (targetRate - currentRate) * gain;

        /// <summary>Reactive torque from the main rotor, proportional to thrust (countered by the tail rotor).</summary>
        public static float MainRotorReaction(float thrust, float torqueFactor)
            => thrust * torqueFactor;

        /// <summary>PD heading-hold torque. Error is clamped so a large heading delta can't saturate the controller.</summary>
        public static float HeadingHoldTorque(float errorDeg, float yawRate, float kp, float kd, float sign)
            => sign * Mathf.Clamp(errorDeg, -45f, 45f) * kp - yawRate * kd;

        /// <summary>Altitude-hold: collective correction that bleeds off vertical velocity (auto-hover).</summary>
        public static float AltitudeHoldCollective(float verticalVelocity, float gain)
            => -verticalVelocity * gain;

        // Attitude readouts (for SAS level assist)
        /// <summary>Pitch angle (deg) from the body forward axis. Nose-up &gt; 0.</summary>
        public static float PitchAngle(Vector3 forward)
            => Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>Roll angle (deg) over the full ±180° range. Right side down &lt; 0.</summary>
        public static float RollAngle(Vector3 right, Vector3 up)
            => Mathf.Atan2(right.y, up.y) * Mathf.Rad2Deg;

        /// <summary>Signed heading error (deg) from the current nose to a target heading, about world up.</summary>
        public static float HeadingError(Vector3 forward, float targetHeadingDeg)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) return 0f;
            Vector3 target = Quaternion.Euler(0f, targetHeadingDeg, 0f) * Vector3.forward;
            return Vector3.SignedAngle(forward.normalized, target, Vector3.up);
        }
    }
}