using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>Simple distance-based proximity sensor (no physics needed).</summary>
    public class ProximitySensor : MonoBehaviour
    {
        public ConveyorBelt belt;
        public float beltLocalX = 2.4f;
        public float radius = 0.25f;
        public Renderer indicator;

        public bool Triggered { get; private set; }

        Material mat;

        void Awake()
        {
            if (indicator != null) mat = indicator.material;
        }

        void Update()
        {
            Triggered = belt != null && belt.AnyBoxNearLocalX(beltLocalX, radius);
            if (mat != null)
            {
                var c = Triggered ? new Color(1f, 0.25f, 0.2f) : new Color(0.2f, 0.9f, 0.3f);
                mat.color = c;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c * 1.5f);
            }
        }
    }
}
