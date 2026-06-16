using System;
using HellySimulator.Scripts.Core;
using UnityEngine;
using Zenject;

namespace HellySimulator.Scripts.Flight
{
    public sealed class FlightRestartService : IInitializable, IDisposable
    {
        private readonly IInputService _input;
        private readonly HelicopterPhysics _physics;
        private readonly FlightController _controller;
        private readonly EngineModel _engine;

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;

        public FlightRestartService(
            IInputService input, HelicopterPhysics physics, FlightController controller, EngineModel engine)
        {
            _input = input;
            _physics = physics;
            _controller = controller;
            _engine = engine;
        }

        public void Initialize()
        {
            Transform t = _physics.Transform;
            _spawnPosition = t.position;
            _spawnRotation = t.rotation;
            _input.RestartPressed += Restart;
        }

        public void Dispose() => _input.RestartPressed -= Restart;
        
        public void Restart()
        {
            _engine.ResetToOff();
            _physics.ResetPose(_spawnPosition, _spawnRotation);
            _controller.ResetState();
        }
    }
}