using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>
    /// Glue between the PLC (simulated now, TwinCAT ADS later) and the scene.
    /// Keys: S Start, X Stop, F inject Fault, R Reset, D toggle motor degradation, M service motor.
    /// </summary>
    public class MachineController : MonoBehaviour
    {
        public ConveyorBelt belt;
        public StatusLight statusLight;
        public ProximitySensor sensor;
        public MotorHealth motorHealth;
        public float maxBeltSpeed = 0.8f;   // m/s at 100 %

        IPlcConnection plc;
        string lastEvent = "";
        float lastEventTime = -100f;

        public IPlcConnection Plc { get { return plc; } }
        public bool SensorTriggered { get { return sensor != null && sensor.Triggered; } }
        public string ConnectionLabel { get { return plc is SimulatedPlc ? "Simulated" : "TwinCAT ADS"; } }
        public string LastEvent { get { return Time.time - lastEventTime < 8f ? lastEvent : ""; } }

        void Awake()
        {
            // Later: swap for the TwinCAT ADS implementation behind the same interface.
            plc = new SimulatedPlc();
            plc.Connect();
        }

        void OnDestroy() { if (plc != null) plc.Disconnect(); }

        public void Send(PlcCommand command) { plc.SendCommand(command); }

        public void ToggleDegradation()
        {
            if (motorHealth == null) return;
            motorHealth.ToggleDegradation();
            Log(motorHealth.Degrading ? "Bearing degradation started" : "Bearing degradation stopped");
        }

        public void ServiceMotor()
        {
            if (motorHealth == null) return;
            motorHealth.Service();
            Log("Motor serviced - wear reset");
        }

        void Log(string message)
        {
            lastEvent = message;
            lastEventTime = Time.time;
            Debug.Log(message);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.S)) Send(PlcCommand.Start);
            if (Input.GetKeyDown(KeyCode.X)) Send(PlcCommand.Stop);
            if (Input.GetKeyDown(KeyCode.F)) Send(PlcCommand.InjectFault);
            if (Input.GetKeyDown(KeyCode.R)) Send(PlcCommand.Reset);
            if (Input.GetKeyDown(KeyCode.D)) ToggleDegradation();
            if (Input.GetKeyDown(KeyCode.M)) ServiceMotor();

            plc.SetSensorInput(SensorTriggered);
            plc.Tick(Time.deltaTime);

            if (motorHealth != null && motorHealth.Step(plc.SpeedNormalized, plc.State, Time.deltaTime))
            {
                plc.SendCommand(PlcCommand.InjectFault);
                Log(motorHealth.TripReason);
            }

            belt.Speed = plc.SpeedNormalized * maxBeltSpeed;
            statusLight.SetState(plc.State);
        }
    }
}
