using System;
using System.Threading;
using HellySimulator.Scripts.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HellySimulator.Scripts.Flight
{
    public sealed class EngineModel : IDisposable
    {
        public float Rpm { get; private set; }
        public bool IsRunning { get; private set; }
        public float NormalizedRpm => _config.MaxRpm > 0f ? Rpm / _config.MaxRpm : 0f;

        /// <summary>Fraction of lift and control authority available at the current RPM.</summary>
        public float LiftEfficiency => Mathf.Clamp01(_config.RpmEfficiencyCurve.Evaluate(NormalizedRpm));

        public event Action<bool> StateChanged;

        private readonly HelicopterConfig _config;
        private readonly CancellationTokenSource _lifetimeCts = new();
        private CancellationTokenSource _spoolCts;

        public EngineModel(HelicopterConfig config) => _config = config;

        public void Toggle()
        {
            if (IsRunning) StopEngineAsync().Forget();
            else StartEngineAsync().Forget();
        }

        public async UniTask StartEngineAsync()
        {
            var ct = RestartSpool();
            IsRunning = true;
            StateChanged?.Invoke(true);

            while (Rpm < _config.MaxRpm)
            {
                Rpm = Mathf.Min(Rpm + _config.SpoolUpRate * Time.deltaTime, _config.MaxRpm);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }

        public async UniTask StopEngineAsync()
        {
            var ct = RestartSpool();
            IsRunning = false;
            StateChanged?.Invoke(false);

            while (Rpm > 0f)
            {
                Rpm = Mathf.Max(Rpm - _config.SpoolDownRate * Time.deltaTime, 0f);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }

        /// <summary>Instantly stops the engine (cancels any spool procedure). Used by the restart flow.</summary>
        public void ResetToOff()
        {
            _spoolCts?.Cancel();
            _spoolCts?.Dispose();
            _spoolCts = null;
            Rpm = 0f;
            IsRunning = false;
            StateChanged?.Invoke(false);
        }

        /// <summary>Cancels the previous procedure and returns a token tied to the object lifetime.</summary>
        private CancellationToken RestartSpool()
        {
            _spoolCts?.Cancel();
            _spoolCts?.Dispose();
            _spoolCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
            return _spoolCts.Token;
        }

        public void Dispose()
        {
            _spoolCts?.Cancel();
            _spoolCts?.Dispose();
            _lifetimeCts.Cancel();
            _lifetimeCts.Dispose();
        }
    }
}
