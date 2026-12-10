using UnityEngine;

namespace IndustrialTwin
{
    public enum HealthStatus { Normal, Warning, Critical }

    /// <summary>
    /// Simulated condition monitoring for the drive motor: temperature and vibration
    /// react to load and to a gradually developing bearing-wear fault. A simple trend
    /// estimate predicts the time to the critical threshold, so a maintenance warning
    /// appears BEFORE the machine trips. Thresholds are illustrative.
    /// Later, speed/state (and optionally the signals themselves) can come from the PLC.
    /// </summary>
    public class MotorHealth : MonoBehaviour
    {
        [Header("Thresholds")]
        public float vibrationWarning = 4.5f;    // mm/s RMS
        public float vibrationCritical = 7.1f;   // mm/s RMS
        public float tempWarning = 70f;          // deg C
        public float tempCritical = 85f;         // deg C

        [Header("Model")]
        public float ambient = 25f;
        public float baselineVibration = 1.0f;   // healthy motor at full speed
        public float wearVibrationGain = 8f;     // extra mm/s at full speed per unit wear
        public float heatRise = 40f;             // deg C above ambient at full load
        public float wearHeatRise = 25f;         // extra deg C at full load per unit wear
        public float heatTau = 8f;               // seconds
        public float coolTau = 12f;              // seconds
        public float wearRatePerSecond = 0.05f;  // while degradation mode is on

        [Header("Protection")]
        public bool autoTrip = true;
        public float tripDelay = 1.0f;           // seconds in Critical before the trip

        [Header("Visual")]
        public Renderer housing;

        public float Temperature { get; private set; }
        public float Vibration { get; private set; }
        public float Wear { get; private set; }
        public bool Degrading { get; private set; }
        public HealthStatus Status { get; private set; }
        /// <summary>Predicted seconds until the critical vibration level; negative = no estimate.</summary>
        public float SecondsToCritical { get; private set; } = -1f;
        public string TripReason { get; private set; } = "";

        Material housingMat;
        Color baseColor;
        float steadyTimer, slope, criticalTimer;

        void Awake()
        {
            Temperature = ambient;
            if (housing != null)
            {
                housingMat = housing.material;
                baseColor = housingMat.color;
            }
        }

        public void ToggleDegradation() { Degrading = !Degrading; }

        public void Service()
        {
            Degrading = false;
            Wear = 0f;
            criticalTimer = 0f;
            slope = 0f;
            SecondsToCritical = -1f;
        }

        /// <summary>Advance the model. Returns true when a protective trip should be sent to the PLC.</summary>
        public bool Step(float speed, PlcState state, float dt)
        {
            if (dt <= 0f) return false;

            if (Degrading && speed > 0.05f)
                Wear = Mathf.Clamp01(Wear + wearRatePerSecond * dt);

            float noise = (Mathf.PerlinNoise(Time.time * 3f, 0.3f) - 0.5f) * 0.1f;
            float rawVib = (baselineVibration + wearVibrationGain * Wear + noise) * speed;
            float prevVib = Vibration;
            Vibration = Mathf.Lerp(Vibration, rawVib, 1f - Mathf.Exp(-dt / 0.5f));

            float tempTarget = ambient + (heatRise + wearHeatRise * Wear) * speed;
            float tau = tempTarget > Temperature ? heatTau : coolTau;
            Temperature = Mathf.Lerp(Temperature, tempTarget, 1f - Mathf.Exp(-dt / tau));

            // Health classification
            if (Vibration >= vibrationCritical || Temperature >= tempCritical) Status = HealthStatus.Critical;
            else if (Vibration >= vibrationWarning || Temperature >= tempWarning) Status = HealthStatus.Warning;
            else Status = HealthStatus.Normal;

            // Trend estimate, only meaningful at steady load
            if (speed > 0.9f) steadyTimer += dt; else { steadyTimer = 0f; slope = 0f; }
            if (steadyTimer > 3f)
            {
                float inst = (Vibration - prevVib) / dt;
                slope = Mathf.Lerp(slope, inst, 1f - Mathf.Exp(-dt / 2f));
            }
            SecondsToCritical = -1f;
            if (steadyTimer > 3f && slope > 0.08f && Status != HealthStatus.Critical)
                SecondsToCritical = Mathf.Min(99f, (vibrationCritical - Vibration) / slope);

            UpdateVisual();

            // Protective trip
            if (Status == HealthStatus.Critical && state == PlcState.Run) criticalTimer += dt;
            else criticalTimer = 0f;

            if (autoTrip && criticalTimer >= tripDelay)
            {
                criticalTimer = 0f;
                TripReason = Vibration >= vibrationCritical
                    ? "Predictive trip: vibration " + Vibration.ToString("F1") + " mm/s above critical"
                    : "Predictive trip: temperature " + Temperature.ToString("F0") + " C above critical";
                return true;
            }
            return false;
        }

        void UpdateVisual()
        {
            if (housingMat == null) return;
            float tv = (Vibration - 1f) / Mathf.Max(0.01f, vibrationCritical - 1f);
            float tt = (Temperature - 65f) / Mathf.Max(0.01f, tempCritical - 65f);
            float t = Mathf.Clamp01(Mathf.Max(tv, tt));
            var amber = new Color(1f, 0.7f, 0.1f);
            var red = new Color(0.9f, 0.1f, 0.1f);
            housingMat.color = t < 0.5f
                ? Color.Lerp(baseColor, amber, t * 2f)
                : Color.Lerp(amber, red, (t - 0.5f) * 2f);
        }
    }
}
