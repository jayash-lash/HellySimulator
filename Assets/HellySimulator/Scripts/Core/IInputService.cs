using System;

namespace HellySimulator.Scripts.Core
{
    public interface IInputService
    {
        FlightInput Current { get; }
        event Action EngineTogglePressed;         
        event Action StabilizationTogglePressed;  
        event Action RestartPressed;               
    }
}