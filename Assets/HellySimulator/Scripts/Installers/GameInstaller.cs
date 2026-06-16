using HellySimulator.Scripts.Core;
using HellySimulator.Scripts.Flight;
using HellySimulator.Scripts.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace HellySimulator.Scripts.Installers
{
    public sealed class GameInstaller : MonoInstaller
    {
        [SerializeField] private HelicopterConfig _config;
        [SerializeField] private InputActionAsset _inputActions;

        public override void InstallBindings()
        {
            Container.Bind<HelicopterConfig>().FromInstance(_config).AsSingle();
            Container.Bind<InputActionAsset>().FromInstance(_inputActions).AsSingle();

            Container.BindInterfacesTo<InputService>().AsSingle();
            Container.BindInterfacesAndSelfTo<EngineModel>().AsSingle();
            
            Container.Bind<FlightStabilizer>().AsSingle();
            
            Container.Bind<BarrelRollManeuver>().AsSingle();
            
            Container.BindInterfacesAndSelfTo<FlightController>().AsSingle();
            
            Container.BindInterfacesAndSelfTo<FlightRestartService>().AsSingle();
            
            Container.Bind(typeof(HelicopterPhysics), typeof(IHelicopter)).To<HelicopterPhysics>().FromComponentInHierarchy().AsSingle();
        }
    }
}
