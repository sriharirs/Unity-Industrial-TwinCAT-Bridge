using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>Three-colour signal tower: green = Run, yellow = Stop, blinking red = Fault.</summary>
    public class StatusLight : MonoBehaviour
    {
        public Renderer red, yellow, green;

        PlcState state = PlcState.Stop;
        Material mr, my, mg;

        void Awake()
        {
            mr = red.material; my = yellow.material; mg = green.material;
        }

        public void SetState(PlcState s) { state = s; }

        void Update()
        {
            bool blink = Mathf.Repeat(Time.time, 0.8f) < 0.4f;
            Apply(mr, Color.red, state == PlcState.Fault && blink);
            Apply(my, new Color(1f, 0.8f, 0f), state == PlcState.Stop);
            Apply(mg, Color.green, state == PlcState.Run);
        }

        static void Apply(Material m, Color c, bool on)
        {
            m.color = on ? c : new Color(c.r * 0.15f, c.g * 0.15f, c.b * 0.15f, 1f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", on ? c * 2f : Color.black);
        }
    }
}
