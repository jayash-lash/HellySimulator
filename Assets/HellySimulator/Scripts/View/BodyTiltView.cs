using HellySimulator.Scripts.Flight;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.View
{
    /// <summary>
    /// Cosmetic tilt of the mesh inside the physical body. Follows the ACTUAL disk tilt
    /// (already smoothed by blade flap), so the visual lean matches what the rotor is doing
    /// rather than the moment a key was pressed. Touches no physics — writes only the child
    /// visual's localRotation.
    /// </summary>
    public sealed class BodyTiltView : MonoBehaviour
    {
        [SerializeField] private Transform _visual;
        [Tooltip("Fraction of the real disk tilt shown as cosmetic mesh lean")]
        [SerializeField, Range(0f, 1f)] private float _cosmeticTiltScale = 0.6f;
        [Tooltip("How sharply the visual follows the disk (1/s). Higher = snappier.")]
        [SerializeField] private float _followSharpness = 8f;

        private HelicopterPhysics _physics;
        private Vector3 _current;

        [Inject]
        private void Construct(HelicopterPhysics physics) => _physics = physics;

        private void Update()
        {
            // Disk convention: +pitch = forward (nose down) -> +X; +roll = right -> -Z (local Euler).
            float pitch = _physics.DiskPitchDeg * _cosmeticTiltScale;
            float roll  = -_physics.DiskRollDeg * _cosmeticTiltScale;
            var target = new Vector3(pitch, 0f, roll);

            float k = 1f - Mathf.Exp(-_followSharpness * Time.deltaTime);
            _current = Vector3.Lerp(_current, target, k);

            if (_visual != null)
                _visual.localRotation = Quaternion.Euler(_current);
        }
    }
}
