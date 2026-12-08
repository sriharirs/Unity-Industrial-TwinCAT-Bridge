using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>
    /// Pure C# stand-in for the TwinCAT PLC: Stop / Run / Fault state machine
    /// with ramped speed and a part counter. Lets anyone run the repo with
    /// no PLC hardware and no headset (Desktop Mode).
    /// </summary>
    public class SimulatedPlc : IPlcConnection
    {
        const float RampPerSecond = 1.5f;     // normalized speed change per second
        const float FaultBrakeFactor = 3f;    // faults stop the belt faster

        bool sensor, lastSensor;

        public bool IsConnected { get; private set; }
        public PlcState State { get; private set; } = PlcState.Stop;
        public float SpeedNormalized { get; private set; }
        public int PartCount { get; private set; }

        public void Connect() { IsConnected = true; }
        public void Disconnect() { IsConnected = false; }
        public void SetSensorInput(bool triggered) { sensor = triggered; }

        public void SendCommand(PlcCommand command)
        {
            switch (command)
            {
                case PlcCommand.Start:
                    if (State == PlcState.Stop) State = PlcState.Run;
                    break;
                case PlcCommand.Stop:
                    if (State == PlcState.Run) State = PlcState.Stop;
                    break;
                case PlcCommand.InjectFault:
                    State = PlcState.Fault;
                    break;
                case PlcCommand.Reset:
                    if (State == PlcState.Fault) State = PlcState.Stop;
                    break;
            }
        }

        public void Tick(float deltaTime)
        {
            if (!IsConnected) return;

            float target = State == PlcState.Run ? 1f : 0f;
            float rate = RampPerSecond * (State == PlcState.Fault ? FaultBrakeFactor : 1f);
            SpeedNormalized = Mathf.MoveTowards(SpeedNormalized, target, rate * deltaTime);

            if (sensor && !lastSensor) PartCount++;   // rising edge = one part passed
            lastSensor = sensor;
        }
    }
}
