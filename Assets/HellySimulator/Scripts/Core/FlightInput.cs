using UnityEngine;

namespace HellySimulator.Scripts.Core
{
    public readonly struct FlightInput
    {
        public readonly float Collective;
        public readonly float Pitch;
        public readonly float Roll;
        public readonly float Yaw;

        public FlightInput(float collective, float pitch, float roll, float yaw)
        {
            Collective = Mathf.Clamp(collective, -1f, 1f);
            Pitch = Mathf.Clamp(pitch, -1f, 1f);
            Roll = Mathf.Clamp(roll, -1f, 1f);
            Yaw = Mathf.Clamp(yaw, -1f, 1f);
        }
        
        public bool HasCollective => Mathf.Abs(Collective) > Deadzone;

        public const float Deadzone = 0.05f;

        public static FlightInput Lerp(in FlightInput a, in FlightInput b, float t) => new(Mathf.Lerp(a.Collective, b.Collective, t), Mathf.Lerp(a.Pitch, b.Pitch, t), Mathf.Lerp(a.Roll, b.Roll, t), Mathf.Lerp(a.Yaw, b.Yaw, t));
    }
}