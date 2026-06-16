using System;
using HellySimulator.Scripts.Core;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.Flight
{
    /// <summary>
    /// Per-tick command to the rotors. Cyclic sets the disk tilt relative to the body
    /// (like a swash-plate); the fuselage follows because thrust is applied at the hub,
    /// above the centre of mass. Pedal is tail-rotor side thrust.
    /// </summary>
    public readonly struct RotorCommand
    {
        public readonly float Collective01;
        public readonly float DiskPitch;
        public readonly float DiskRoll;
        public readonly float Pedal;
        public readonly float RollRate;
        public readonly bool AerobaticRoll;
        public readonly float TargetHeadingDeg;
        public readonly bool HoldHeading;

        public RotorCommand(float collective01, float diskPitch, float diskRoll, float pedal, float rollRate, bool aerobaticRoll, float targetHeadingDeg, bool holdHeading)
        {
            Collective01 = Mathf.Clamp01(collective01);
            DiskPitch = Mathf.Clamp(diskPitch, -1f, 1f);
            DiskRoll = Mathf.Clamp(diskRoll, -1f, 1f);
            Pedal = Mathf.Clamp(pedal, -1f, 1f);
            RollRate = Mathf.Clamp(rollRate, -1f, 1f);
            AerobaticRoll = aerobaticRoll;
            TargetHeadingDeg = targetHeadingDeg;
            HoldHeading = holdHeading;
        }
    }

    /// <summary>
    /// The only physics MonoBehaviour. Owns the Rigidbody and applies rotor forces through
    /// AddForceAtPosition, so pitch/roll/yaw moments emerge from geometry (r × F) rather than
    /// being forced by artificial torque. Control logic lives in FlightController; this class
    /// only turns a <see cref="RotorCommand"/> into forces and exposes read-only state.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HelicopterPhysics : MonoBehaviour, IHelicopter
    {
        [SerializeField] private LayerMask _groundMask = ~0;

        // Sign of the heading-hold P term. Flip to -1 if heading hold diverges in play-testing.
        private const float YawHoldSign = 1f;

        // Roll sign in a barrel roll. A right disk tilt (+X) yields τz<0 at a hub above the CoM.
        private const float RollSign = -1f;

        public Vector3 Velocity => _rb.linearVelocity;
        public Vector3 LocalVelocity => transform.InverseTransformDirection(_rb.linearVelocity);
        public Vector3 LocalAngularVelocity => transform.InverseTransformDirection(_rb.angularVelocity);
        public bool IsGrounded => _groundContacts > 0;
        public Transform Transform => transform;
        public float Mass => _rb.mass;

        // Actual disk tilt (deg) — cosmetic/debug readout for the view layer.
        public float DiskPitchDeg => _diskPitch;
        public float DiskRollDeg => _diskRoll;

        public float AltitudeAGL => Physics.Raycast(transform.position, Vector3.down, out var hit, 1000f, _groundMask) ? hit.distance : transform.position.y;
        
        /// <summary>Ground contact. Argument is the vertical impact speed (m/s).</summary>
        public event Action<float> Landed;

        private Rigidbody _rb;
        private HelicopterConfig _config;
        private int _groundContacts;
        private float _diskPitch;
        private float _diskRoll;

        [Inject]
        private void Construct(HelicopterConfig config) => _config = config;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = _config.Mass;
            _rb.useGravity = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.centerOfMass = _config.CenterOfMassOffset;
            _rb.linearDamping = 0f;
            _rb.angularDamping = _config.AngularDamping;
        }

        /// <summary>
        /// Applies rotor thrust at the hub (tilted by the disk), the rotor reaction torque,
        /// SAS damping and the tail rotor — all as positional/relative forces.
        /// </summary>
        public void ApplyRotor(in RotorCommand cmd, float efficiency, float dt)
        {
            float thrust = CalculateThrust(cmd, efficiency);

            ApplyDiskTilt(cmd, dt);
            ApplyMainRotorThrust(thrust);
            ApplyStabilityAssist(cmd);
            ApplyYawControl(cmd, thrust);
        }

        private float CalculateThrust(in RotorCommand cmd, float efficiency)
        {
            float speedH = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).magnitude;
            float etl = Aerodynamics.TranslationalLift(speedH, _config.TranslationalLiftGain, _config.TranslationalLiftSpeed);

            return Aerodynamics.Thrust(cmd.Collective01, _config.MaxLiftForce, efficiency, etl);
        }

        private void ApplyDiskTilt(in RotorCommand cmd, float dt)
        {
            float k = Aerodynamics.SmoothingFactorTau(_config.DiskResponse, dt);

            _diskPitch = Mathf.Lerp(_diskPitch, cmd.DiskPitch * _config.MaxDiskTilt, k);
            _diskRoll = Mathf.Lerp(_diskRoll, cmd.DiskRoll * _config.MaxDiskTilt, k);
        }

        private void ApplyMainRotorThrust(float thrust)
        {
            Vector3 localDir = Aerodynamics.ThrustDirectionLocal(_diskPitch, _diskRoll);

            Vector3 thrustForce = transform.TransformDirection(localDir) * thrust;

            if (!IsFinite(thrustForce))
                return;

            Vector3 hub = transform.TransformPoint(_config.RotorHubOffset);

            _rb.AddForceAtPosition(thrustForce, hub, ForceMode.Force);
        }

        private void ApplyStabilityAssist(in RotorCommand cmd)
        {
            Vector3 w = LocalAngularVelocity;

            float pitchTorque = Aerodynamics.RateDamping(w.x, _config.RateDampingPitch);

            float rollTorque = cmd.AerobaticRoll ? Aerodynamics.RateController(RollSign * cmd.RollRate * _config.BarrelRollRate * Mathf.Deg2Rad, w.z, _config.BarrelRollControlGain) : Aerodynamics.RateDamping(w.z, _config.RateDampingRoll);

            _rb.AddRelativeTorque(pitchTorque, 0f, rollTorque, ForceMode.Force);
        }

        private void ApplyYawControl(in RotorCommand cmd, float thrust)
        {
            Vector3 w = LocalAngularVelocity;

            float reaction = Aerodynamics.MainRotorReaction(thrust, _config.MainRotorTorqueFactor);

            _rb.AddRelativeTorque(0f, reaction, 0f, ForceMode.Force);

            float yawTorque;

            if (cmd.HoldHeading)
            {
                float errDeg = Aerodynamics.HeadingError(transform.forward, cmd.TargetHeadingDeg);

                yawTorque = Aerodynamics.HeadingHoldTorque(errDeg, w.y, _config.YawHoldKp, _config.YawHoldKd, YawHoldSign) - reaction;
            }
            else
            {
                float targetRate = -cmd.Pedal * _config.MaxYawRate * Mathf.Deg2Rad;

                yawTorque = Aerodynamics.RateController(targetRate, w.y, _config.YawControlGain) - reaction;
            }

            _rb.AddRelativeTorque(0f, yawTorque, 0f, ForceMode.Force);
        }

        /// <summary>Anisotropic fuselage drag in local axes. Runs even with the engine off.</summary>
        public void ApplyFuselageDrag()
            => _rb.AddRelativeForce(Aerodynamics.AnisotropicDrag(LocalVelocity, _config.LinearDrag));
        
        public void ResetPose(Vector3 position, Quaternion rotation)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _diskPitch = 0f;
            _diskRoll = 0f;
            _groundContacts = 0;
            _rb.position = position;
            _rb.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        private static bool IsFinite(Vector3 v)
            => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                 float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        private void OnCollisionEnter(Collision collision)
        {
            if (((1 << collision.gameObject.layer) & _groundMask) == 0) return;
            if (_groundContacts == 0) Landed?.Invoke(Mathf.Abs(collision.relativeVelocity.y));
            _groundContacts++;
        }

        private void OnCollisionExit(Collision collision)
        {
            if (((1 << collision.gameObject.layer) & _groundMask) == 0) return;
            _groundContacts = Mathf.Max(0, _groundContacts - 1);
        }
    }
}
