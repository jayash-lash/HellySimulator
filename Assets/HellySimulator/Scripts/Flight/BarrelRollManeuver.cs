using HellySimulator.Scripts.Core;
using UnityEngine;

namespace HellySimulator.Scripts.Flight
{
    /// <summary>
    /// Manual barrel-roll state machine. A light A/D deflection is normal flight (this class stays
    /// idle). A full deflection held for commitTime starts the roll, which continues for exactly as
    /// long as the stick is held; releasing below the exit threshold stops it and SAS levels out.
    /// No auto-completion — the pilot decides how far to roll and when to stop.
    /// </summary>
    public sealed class BarrelRollManeuver
    {
        private readonly HelicopterConfig _config;

        private bool _rolling;
        private float _commitTimer;
        private int _dir;

        public bool Active => _rolling;
        public int Direction => _dir;

        public BarrelRollManeuver(HelicopterConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Called once per FixedTick.
        /// rollInput is the raw roll axis [-1..1].
        /// </summary>
        public void Tick(float rollInput, float dt)
        {
            if (_rolling)
                UpdateRolling(rollInput);
            else
                UpdateIdle(rollInput, dt);
        }

        private void UpdateIdle(float rollInput, float dt)
        {
            float magnitude = Mathf.Abs(rollInput);

            if (magnitude < _config.BarrelRollDeflection)
            {
                _commitTimer = 0f;
                return;
            }

            _commitTimer += dt;

            if (_commitTimer < _config.BarrelRollCommitTime)
                return;

            StartRoll(rollInput);
        }

        private void UpdateRolling(float rollInput)
        {
            float magnitude = Mathf.Abs(rollInput);

            if (magnitude < _config.BarrelRollExit)
            {
                StopRoll();
                return;
            }

            _dir = rollInput >= 0f ? 1 : -1;
        }

        private void StartRoll(float rollInput)
        {
            _dir = rollInput >= 0f ? 1 : -1;
            _rolling = true;
        }

        private void StopRoll()
        {
            _rolling = false;
            _commitTimer = 0f;
        }

        public void Reset()
        {
            _rolling = false;
            _commitTimer = 0f;
            _dir = 0;
        }
    }
}