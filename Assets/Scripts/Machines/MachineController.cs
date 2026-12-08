using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>
    /// Glue between the PLC (simulated now, TwinCAT ADS later) and the scene.
    /// Keys: S = Start, X = Stop, F = inject Fault, R = Reset.
    /// </summary>
    public class MachineController : MonoBehaviour
    {
        public ConveyorBelt belt;
        public StatusLight statusLight;
        public ProximitySensor sensor;
        public float maxBeltSpeed = 0.8f;   // m/s at 100 %

        IPlcConnection plc;

        void Awake()
        {
            // Day 3-4: swap for the TwinCAT ADS implementation behind the same interface.
            plc = new SimulatedPlc();
            plc.Connect();
        }

        void OnDestroy() { plc?.Disconnect(); }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.S)) plc.SendCommand(PlcCommand.Start);
            if (Input.GetKeyDown(KeyCode.X)) plc.SendCommand(PlcCommand.Stop);
            if (Input.GetKeyDown(KeyCode.F)) plc.SendCommand(PlcCommand.InjectFault);
            if (Input.GetKeyDown(KeyCode.R)) plc.SendCommand(PlcCommand.Reset);

            plc.SetSensorInput(sensor != null && sensor.Triggered);
            plc.Tick(Time.deltaTime);

            belt.Speed = plc.SpeedNormalized * maxBeltSpeed;
            statusLight.SetState(plc.State);
        }

        void OnGUI()
        {
            if (plc == null) return;
            GUI.Box(new Rect(10, 10, 230, 190), "PLC (Simulated)");
            GUI.Label(new Rect(20, 35, 210, 20), "State:  " + plc.State);
            GUI.Label(new Rect(20, 55, 210, 20), "Speed:  " + (plc.SpeedNormalized * 100f).ToString("F0") + " %");
            GUI.Label(new Rect(20, 75, 210, 20), "Parts:  " + plc.PartCount);
            GUI.Label(new Rect(20, 95, 210, 20), "Sensor: " + (sensor != null && sensor.Triggered ? "ON" : "off"));
            if (GUI.Button(new Rect(20, 120, 100, 28), "Start (S)")) plc.SendCommand(PlcCommand.Start);
            if (GUI.Button(new Rect(130, 120, 100, 28), "Stop (X)")) plc.SendCommand(PlcCommand.Stop);
            if (GUI.Button(new Rect(20, 155, 100, 28), "Fault (F)")) plc.SendCommand(PlcCommand.InjectFault);
            if (GUI.Button(new Rect(130, 155, 100, 28), "Reset (R)")) plc.SendCommand(PlcCommand.Reset);
        }
    }
}
