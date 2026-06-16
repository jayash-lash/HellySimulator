using UnityEngine;

namespace HellySimulator.Scripts.Core
{
    [CreateAssetMenu(fileName = "HelicopterConfig", menuName = "Helicopter/Config")]
    public class HelicopterConfig : ScriptableObject
    {
        [Header("Body")]
        [Tooltip("Mass, kg")]
        public float Mass = 1500f;
        [Tooltip("CoM offset from the body origin. Must be BELOW the hub — this gives pendulum stability.")]
        public Vector3 CenterOfMassOffset = new(0f, -0.5f, 0f);
        [Tooltip("Baseline Rigidbody angular damping (background, to stop ringing)")]
        public float AngularDamping = 0.4f;

        [Header("Main rotor — thrust")]
        [Tooltip("Max rotor thrust, N. Hover ~ m*g / maxLift at full RPM (collective ~ 0.6 at m=1500).")]
        public float MaxLiftForce = 25000f;
        [Tooltip("Rotor efficiency vs normalized RPM (0..1)")]
        public AnimationCurve RpmEfficiencyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Efficiency gain from translational lift (ETL). 0 = off.")]
        public float TranslationalLiftGain = 0.25f;
        [Tooltip("Horizontal speed (m/s) at which ETL reaches its plateau")]
        public float TranslationalLiftSpeed = 12f;

        [Header("Main rotor — geometry & disk")]
        [Tooltip("Hub position relative to the body origin (local). ABOVE the CoM.")]
        public Vector3 RotorHubOffset = new(0f, 2.0f, 0f);
        [Tooltip("Max disk tilt from cyclic, deg. The disk tilts relative to the body; the body follows.")]
        public float MaxDiskTilt = 9f;
        [Tooltip("Disk flap/tilt time constant, s. Higher = softer, 'heavier' helicopter.")]
        public float DiskResponse = 0.12f;
        [Tooltip("Pitch authority from W/S as a fraction of full cyclic. Lower = nose tilts less.")]
        [Range(0f, 1f)] public float PitchAuthority = 0.6f;
        [Tooltip("Roll authority from A/D as a fraction of full cyclic. Lower = banks less.")]
        [Range(0f, 1f)] public float RollAuthority = 0.6f;

        [Header("Tail rotor (yaw + anti-torque)")]
        [Tooltip("Main-rotor reaction torque per N of thrust (Nm/N). Countered by the tail rotor.")]
        public float MainRotorTorqueFactor = 0.06f;
        [Tooltip("Max yaw rate from pedals, deg/s. The main Q/E sharpness knob — lower this to soften.")]
        public float MaxYawRate = 45f;
        [Tooltip("Stiffness reaching the target yaw rate (Nm per rad/s error). Lower = softer turn onset.")]
        public float YawControlGain = 4000f;
        [Tooltip("Hold heading and auto-counter the rotor reaction when pedals are released")]
        public bool YawHeadingHold = true;
        [Tooltip("Heading-hold stiffness (Nm per degree of error)")]
        public float YawHoldKp = 140f;
        [Tooltip("Yaw damping while holding heading (Nm per rad/s)")]
        public float YawHoldKd = 2600f;

        [Header("Drag")]
        [Tooltip("Anisotropic linear drag in local axes (X — sideways, Y — vertical, Z — forward)")]
        public Vector3 LinearDrag = new(900f, 1200f, 300f);

        [Header("Stability (SAS)")]
        [Tooltip("Pitch rate damping (Nm per rad/s)")]
        public float RateDampingPitch = 4200f;
        [Tooltip("Roll rate damping (Nm per rad/s)")]
        public float RateDampingRoll = 4200f;
        [Tooltip("Levelling strength: 0 — attitude holds, 1 — strong return to horizon. Only with no cyclic input. Can be toggled off in flight.")]
        [Range(0f, 1f)] public float LevelAssist = 0.4f;
        [Tooltip("Levelling coefficient: fraction of disk tilt per degree of pitch/roll error")]
        public float LevelAssistKp = 0.05f;
        [Tooltip("Whether level assist is enabled at startup. Pilot can toggle it in flight.")]
        public bool LevelAssistEnabledOnStart = true;

        [Header("Aerobatics — barrel roll")]
        [Tooltip("The roll continues while deflection stays above this. Below it, stop and level. Keep below deflection (hysteresis).")]
        [Range(0f, 1f)] public float BarrelRollExit = 0.5f;
        [Tooltip("The roll commits when deflection is at least this (fraction of full). Below it, normal roll.")]
        [Range(0.8f, 1f)] public float BarrelRollDeflection = 0.97f;
        [Tooltip("Seconds to hold full deflection before the roll begins.")]
        public float BarrelRollCommitTime = 0.15f;
        [Tooltip("Roll rate during a barrel roll, deg/s. Main sharpness knob for the roll.")]
        public float BarrelRollRate = 300f;
        [Tooltip("Stiffness reaching the target roll rate (Nm per rad/s error).")]
        public float BarrelRollControlGain = 6000f;
        [Tooltip("Collective during a barrel roll [0..1] — keeps energy so the roll completes without sag.")]
        [Range(0f, 1f)] public float BarrelRollCollective = 0.9f;

        [Header("Collective — lever")]
        [Tooltip("Collective lever travel speed, fraction/s. Lower = smoother, more precise hover.")]
        public float CollectiveLeverRate = 0.4f;
        [Tooltip("Lever start position at launch (0 = down)")]
        [Range(0f, 1f)] public float CollectiveStart = 0f;
        [Tooltip("Altitude-hold / vertical-velocity damping gain used by auto-hover")]
        public float AltitudeHoldGain = 0.12f;

        [Header("Auto-hover (idle lift-off)")]
        [Tooltip("With the engine running and collective released, the rotor lifts the helicopter to the idle hover height as RPM builds, then holds altitude. Off = pure manual lever.")]
        public bool IdleAutoHover = true;
        [Tooltip("Target height (m AGL) the helicopter rises to on its own once the rotor is up to speed.")]
        public float IdleHoverHeight = 3f;
        [Tooltip("Climb authority toward the idle hover height (collective fraction per metre of error).")]
        public float IdleHoverClimbGain = 0.08f;

        [Header("Engine")]
        public float MaxRpm = 400f;
        [Tooltip("Spool-up rate, RPM/s")]
        public float SpoolUpRate = 80f;
        [Tooltip("Spool-down rate, RPM/s")]
        public float SpoolDownRate = 50f;

        [Header("Input")]
        [Tooltip("Cyclic smoothing rate (1/s). Higher = more responsive.")]
        public float InputResponse = 8f;
        [Tooltip("Yaw pedal smoothing rate (1/s). Lower than inputResponse = softer Q/E turns.")]
        public float PedalResponse = 3.5f;

        [Header("Rotor visuals (cosmetic)")]
        [Tooltip("How much the collective scales the rotor spin and the displayed RPM. 0 = RPM only. " +
                 "0.35 = down to 65% of nominal at zero collective, full collective = max RPM. " +
                 "Shared by the rotor visuals and the HUD so the number matches the spin.")]
        [Range(0f, 1f)] public float RotorSpinCollectiveInfluence = 0.35f;
    }
}