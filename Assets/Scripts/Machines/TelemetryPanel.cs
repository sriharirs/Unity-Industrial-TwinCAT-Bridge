using System.Collections.Generic;
using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>
    /// On-screen telemetry panel: PLC state, motor health badge, predicted time to
    /// critical, rolling graphs (speed, vibration, temperature) and control buttons.
    /// Pure IMGUI, so no extra packages are needed.
    /// </summary>
    public class TelemetryPanel : MonoBehaviour
    {
        public MachineController controller;
        public float sampleInterval = 0.1f;
        public int sampleCount = 150;   // 15 s window at 0.1 s

        readonly List<float> speedHist = new List<float>();
        readonly List<float> vibHist = new List<float>();
        readonly List<float> tempHist = new List<float>();
        float sampleTimer;
        GUIStyle header, body, small, badge;

        static readonly Color Cyan = new Color(0.3f, 0.8f, 1f);
        static readonly Color Orange = new Color(1f, 0.65f, 0.2f);
        static readonly Color Coral = new Color(1f, 0.4f, 0.35f);
        static readonly Color Amber = new Color(1f, 0.8f, 0.2f);
        static readonly Color Green = new Color(0.3f, 0.85f, 0.4f);
        static readonly Color Red = new Color(0.95f, 0.25f, 0.25f);

        void Update()
        {
            if (controller == null || controller.Plc == null) return;
            sampleTimer += Time.deltaTime;
            while (sampleTimer >= sampleInterval)
            {
                sampleTimer -= sampleInterval;
                var h = controller.motorHealth;
                Push(speedHist, controller.Plc.SpeedNormalized * 100f);
                Push(vibHist, h != null ? h.Vibration : 0f);
                Push(tempHist, h != null ? h.Temperature : 0f);
            }
        }

        void Push(List<float> list, float v)
        {
            list.Add(v);
            while (list.Count > sampleCount) list.RemoveAt(0);
        }

        void EnsureStyles()
        {
            if (header != null) return;
            header = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            body = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            small = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            badge = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            header.normal.textColor = body.normal.textColor = small.normal.textColor = badge.normal.textColor = Color.white;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Label(Rect r, string text, GUIStyle style, Color c)
        {
            var old = GUI.contentColor;
            GUI.contentColor = c;
            GUI.Label(r, text, style);
            GUI.contentColor = old;
        }

        void OnGUI()
        {
            if (controller == null || controller.Plc == null) return;
            EnsureStyles();

            var plc = controller.Plc;
            var h = controller.motorHealth;

            const float W = 330f, H = 356f, pad = 10f;
            float x = 10f, y = 10f, iw = W - 2f * pad;
            Fill(new Rect(x, y, W, H), new Color(0.05f, 0.07f, 0.10f, 0.82f));
            float cy = y + 6f;

            GUI.Label(new Rect(x + pad, cy, iw, 20f), "PLC (" + controller.ConnectionLabel + ")", header);
            cy += 24f;

            Color stateColor = plc.State == PlcState.Run ? Green : plc.State == PlcState.Fault ? Red : Amber;
            Label(new Rect(x + pad, cy, iw / 2f, 18f), "State:  " + plc.State.ToString().ToUpper(), body, stateColor);
            GUI.Label(new Rect(x + pad + iw / 2f, cy, iw / 2f, 18f), "Speed:  " + (plc.SpeedNormalized * 100f).ToString("F0") + " %", body);
            cy += 18f;
            GUI.Label(new Rect(x + pad, cy, iw / 2f, 18f), "Parts:  " + plc.PartCount, body);
            GUI.Label(new Rect(x + pad + iw / 2f, cy, iw / 2f, 18f), "Sensor: " + (controller.SensorTriggered ? "ON" : "off"), body);
            cy += 22f;

            // Motor health badge
            if (h != null)
            {
                Color bc; string bt;
                switch (h.Status)
                {
                    case HealthStatus.Warning:  bc = new Color(0.85f, 0.6f, 0.05f, 0.9f); bt = "MOTOR: MAINTENANCE DUE"; break;
                    case HealthStatus.Critical: bc = new Color(0.8f, 0.15f, 0.15f, 0.9f); bt = "MOTOR: CRITICAL"; break;
                    default:                    bc = new Color(0.15f, 0.55f, 0.25f, 0.9f); bt = "MOTOR: NORMAL"; break;
                }
                var br = new Rect(x + pad, cy, iw, 24f);
                Fill(br, bc);
                GUI.Label(br, bt, badge);
            }
            cy += 28f;

            // Prediction line
            string eta = "No degradation trend";
            Color etaColor = new Color(0.7f, 0.75f, 0.8f);
            if (h != null)
            {
                if (h.SecondsToCritical >= 0f) { eta = "Predicted critical in ~" + h.SecondsToCritical.ToString("F0") + " s"; etaColor = Orange; }
                else if (h.Degrading) { eta = "Degradation ON - analysing trend..."; etaColor = Orange; }
            }
            Label(new Rect(x + pad, cy, iw, 18f), eta, small, etaColor);
            cy += 18f;

            // Last event
            string ev = controller.LastEvent;
            Label(new Rect(x + pad, cy, iw, 18f), ev, small, Coral);
            cy += 22f;

            // Graphs
            float gh = 40f;
            DrawGraph(new Rect(x + pad, cy, iw, gh), "Speed %", speedHist, 0f, 100f, Cyan, -1f, -1f,
                      (plc.SpeedNormalized * 100f).ToString("F0"));
            cy += gh + 4f;
            DrawGraph(new Rect(x + pad, cy, iw, gh), "Vibration mm/s", vibHist, 0f, 10f, Orange,
                      h != null ? h.vibrationWarning : -1f, h != null ? h.vibrationCritical : -1f,
                      h != null ? h.Vibration.ToString("F1") : "-");
            cy += gh + 4f;
            DrawGraph(new Rect(x + pad, cy, iw, gh), "Motor temp C", tempHist, 20f, 100f, Coral,
                      h != null ? h.tempWarning : -1f, h != null ? h.tempCritical : -1f,
                      h != null ? h.Temperature.ToString("F0") : "-");
            cy += gh + 8f;

            // Buttons
            float bw = (iw - 3f * 4f) / 4f;
            if (GUI.Button(new Rect(x + pad, cy, bw, 26f), "Start (S)")) controller.Send(PlcCommand.Start);
            if (GUI.Button(new Rect(x + pad + (bw + 4f), cy, bw, 26f), "Stop (X)")) controller.Send(PlcCommand.Stop);
            if (GUI.Button(new Rect(x + pad + 2f * (bw + 4f), cy, bw, 26f), "Fault (F)")) controller.Send(PlcCommand.InjectFault);
            if (GUI.Button(new Rect(x + pad + 3f * (bw + 4f), cy, bw, 26f), "Reset (R)")) controller.Send(PlcCommand.Reset);
            cy += 30f;
            float hw = (iw - 4f) / 2f;
            string degLabel = (h != null && h.Degrading) ? "Degrade: ON (D)" : "Degrade: off (D)";
            if (GUI.Button(new Rect(x + pad, cy, hw, 26f), degLabel)) controller.ToggleDegradation();
            if (GUI.Button(new Rect(x + pad + hw + 4f, cy, hw, 26f), "Service motor (M)")) controller.ServiceMotor();
        }

        void DrawGraph(Rect r, string title, List<float> data, float min, float max, Color col,
                       float warn, float crit, string valueText)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.45f));
            float step = r.width / sampleCount;
            for (int i = 0; i < data.Count; i++)
            {
                float v = Mathf.Clamp01(Mathf.InverseLerp(min, max, data[i]));
                float bh = Mathf.Max(1f, v * r.height);
                float px = r.xMax - (data.Count - i) * step;
                Fill(new Rect(px, r.yMax - bh, step + 0.6f, bh), new Color(col.r, col.g, col.b, 0.30f));
                Fill(new Rect(px, r.yMax - bh, step + 0.6f, 2f), col);
            }
            if (warn > 0f) Fill(new Rect(r.x, r.yMax - Mathf.InverseLerp(min, max, warn) * r.height, r.width, 1f), new Color(1f, 0.8f, 0.2f, 0.8f));
            if (crit > 0f) Fill(new Rect(r.x, r.yMax - Mathf.InverseLerp(min, max, crit) * r.height, r.width, 1f), new Color(1f, 0.25f, 0.25f, 0.9f));
            GUI.Label(new Rect(r.x + 4f, r.y, r.width - 8f, 16f), title + "   " + valueText, small);
        }
    }
}
