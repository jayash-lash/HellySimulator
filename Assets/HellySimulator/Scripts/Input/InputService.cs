using System;
using HellySimulator.Scripts.Core;
using UnityEngine.InputSystem;
using Zenject;

namespace HellySimulator.Scripts.Input
{
    public sealed class InputService : IInputService, IInitializable, ITickable, IDisposable
    {
        public FlightInput Current { get; private set; }

        public event Action EngineTogglePressed;
        public event Action StabilizationTogglePressed;
        public event Action RestartPressed;

        private readonly InputActionAsset _asset;

        private InputAction _cyclic;
        private InputAction _collective;
        private InputAction _yaw;
        private InputAction _engineToggle;
        private InputAction _stabilizationToggle;
        private InputAction _restart;

        public InputService(InputActionAsset asset) => _asset = asset;

        public void Initialize()
        {
            var map = _asset.FindActionMap("Flight", throwIfNotFound: true);

            _cyclic = map.FindAction("Cyclic", true);
            _collective = map.FindAction("Collective", true);
            _yaw = map.FindAction("Yaw", true);
            _engineToggle = map.FindAction("EngineToggle", true);

            // Optional bindings — add "StabilizationToggle" and "Restart" buttons to the Flight map.
            _stabilizationToggle = map.FindAction("StabilizationToggle", throwIfNotFound: false);
            _restart = map.FindAction("Restart", throwIfNotFound: false);

            _engineToggle.performed += OnEngineToggle;
            if (_stabilizationToggle != null) _stabilizationToggle.performed += OnStabilizationToggle;
            if (_restart != null) _restart.performed += OnRestart;

            map.Enable();
        }

        public void Tick()
        {
            var cyclic = _cyclic.ReadValue<UnityEngine.Vector2>();

            Current = new FlightInput(
                collective: _collective.ReadValue<float>(),
                pitch: cyclic.y,
                roll: cyclic.x,
                yaw: _yaw.ReadValue<float>());
        }

        private void OnEngineToggle(InputAction.CallbackContext _) => EngineTogglePressed?.Invoke();
        private void OnStabilizationToggle(InputAction.CallbackContext _) => StabilizationTogglePressed?.Invoke();
        private void OnRestart(InputAction.CallbackContext _) => RestartPressed?.Invoke();

        public void Dispose()
        {
            if (_engineToggle != null) _engineToggle.performed -= OnEngineToggle;
            if (_stabilizationToggle != null) _stabilizationToggle.performed -= OnStabilizationToggle;
            if (_restart != null) _restart.performed -= OnRestart;
            _asset.FindActionMap("Flight")?.Disable();
        }
    }
}