using DG.Tweening;
using HellySimulator.Scripts.Core;
using HellySimulator.Scripts.Flight;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace HellySimulator.Scripts.UI
{
    public sealed class FlightHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text _altitudeText;
        [SerializeField] private TMP_Text _hSpeedText;
        [SerializeField] private TMP_Text _vSpeedText;
        [SerializeField] private TMP_Text _rpmText;
        [SerializeField] private TMP_Text _engineStateText;
        [SerializeField] private CanvasGroup _engineWarning;
        [SerializeField] private TMP_Text _stabilizationText;

        [Header("Collective")] [SerializeField]
        private TMP_Text _collectiveText;

        [SerializeField] private Image _collectiveFill;

        private IHelicopter _helicopter;
        private EngineModel _engine;
        private FlightController _controller;
        private HelicopterConfig _config;

        private float _alt, _hSpd, _vSpd, _rpm, _coll;
        private Tween _warningTween;

        [Inject]
        private void Construct(IHelicopter helicopter, EngineModel engine,
            FlightController controller, HelicopterConfig config)
        {
            _helicopter = helicopter;
            _engine = engine;
            _controller = controller;
            _config = config;
        }

        private void Start()
        {
            _engine.StateChanged += OnEngineStateChanged;
            OnEngineStateChanged(_engine.IsRunning);
        }

        private void OnDestroy()
        {
            _engine.StateChanged -= OnEngineStateChanged;
            _warningTween?.Kill();
        }

        private void Update()
        {
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            Vector3 v = _helicopter.Velocity;

            _alt = Mathf.Lerp(_alt, _helicopter.AltitudeAGL, k);
            _hSpd = Mathf.Lerp(_hSpd, new Vector2(v.x, v.z).magnitude, k);
            _vSpd = Mathf.Lerp(_vSpd, v.y, k);
            _coll = Mathf.Lerp(_coll, _controller.Collective01, k);
            
            float effRpm = _engine.Rpm * Aerodynamics.RotorSpinFactor(
                _controller.Collective01, _config.RotorSpinCollectiveInfluence);
            _rpm = Mathf.Lerp(_rpm, effRpm, k);

            if (_altitudeText) _altitudeText.text = $"ALT  {_alt,6:0.0} m";
            if (_hSpeedText) _hSpeedText.text = $"SPD  {_hSpd,6:0.0} m/s";
            if (_vSpeedText) _vSpeedText.text = $"V/S  {_vSpd,6:+0.0;-0.0} m/s";
            if (_rpmText) _rpmText.text = $"RPM  {_rpm,6:0}";
            if (_engineStateText) _engineStateText.text = _engine.IsRunning ? "ENGINE ON" : "ENGINE OFF";

            if (_collectiveText) _collectiveText.text = $"COLL  {_coll * 100f,3:0}%";
            if (_collectiveFill) _collectiveFill.fillAmount = _coll;

            if (_stabilizationText)
                _stabilizationText.text = _controller.LevelAssistEnabled ? "STAB  ON" : "STAB  OFF";
        }

        private void OnEngineStateChanged(bool running)
        {
            if (_engineStateText)
                _engineStateText.transform.DOPunchScale(Vector3.one * 0.15f, 0.3f);

            if (_engineWarning == null) return;

            _warningTween?.Kill();
            _warningTween = running
                ? _engineWarning.DOFade(0f, 0.4f)
                : _engineWarning.DOFade(1f, 0.6f).SetLoops(-1, LoopType.Yoyo);
        }
    }
}