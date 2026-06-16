using UnityEngine;

namespace HellySimulator.Scripts.Core
{
    public interface IHelicopter
    {
        Vector3 Velocity { get; }
        Vector3 LocalVelocity { get; }
        Vector3 LocalAngularVelocity { get; }
        float AltitudeAGL { get; }
        bool IsGrounded { get; }
        Transform Transform { get; }
    }
}
