namespace IndustrialTwin
{
    public enum PlcState { Stop = 0, Run = 1, Fault = 2 }

    public enum PlcCommand { Start, Stop, Reset, InjectFault }

    /// <summary>
    /// Abstraction between the Unity digital twin and whatever drives it.
    /// SimulatedPlc (desktop fallback) and the TwinCAT ADS client (Day 3-4)
    /// both implement this, so the scene never cares about the source.
    /// </summary>
    public interface IPlcConnection
    {
        bool IsConnected { get; }
        PlcState State { get; }
        /// <summary>Belt speed as a 0..1 fraction of maximum.</summary>
        float SpeedNormalized { get; }
        int PartCount { get; }

        void Connect();
        void Disconnect();
        /// <summary>Digital input from the proximity sensor in the scene.</summary>
        void SetSensorInput(bool triggered);
        void SendCommand(PlcCommand command);
        /// <summary>Advance the connection (simulation step or poll).</summary>
        void Tick(float deltaTime);
    }
}
