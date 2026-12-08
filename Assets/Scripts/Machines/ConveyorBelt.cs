using System.Collections.Generic;
using UnityEngine;

namespace IndustrialTwin
{
    /// <summary>
    /// Visual conveyor: scrolling stripes, spinning drums/rotor, and boxes that
    /// ride the belt. Everything is in the belt root's local space (+X = travel).
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        public float length = 6f;
        public float width = 1f;
        public float surfaceHeight = 0.8f;

        [Tooltip("Current belt speed in m/s (set by MachineController).")]
        public float Speed;

        public Transform[] stripes;
        public Transform[] rotatingParts;   // pivots; spin around local Y
        public Transform boxesRoot;
        public Material boxMaterial;
        public Vector3 boxSize = new Vector3(0.4f, 0.3f, 0.4f);
        public float spawnInterval = 2.5f;

        const float RollerRadius = 0.1f;

        readonly List<Transform> boxes = new List<Transform>();
        float spawnTimer;

        void Update()
        {
            float dt = Time.deltaTime;
            float move = Speed * dt;

            foreach (var s in stripes)
            {
                if (s == null) continue;
                var p = s.localPosition;
                p.x += move;
                if (p.x > length / 2f) p.x -= length;
                s.localPosition = p;
            }

            float deg = (Speed / RollerRadius) * Mathf.Rad2Deg * dt;
            foreach (var r in rotatingParts)
                if (r != null) r.Rotate(0f, -deg, 0f, Space.Self);

            if (Speed > 0.05f)
            {
                spawnTimer += dt;
                if (spawnTimer >= spawnInterval) { spawnTimer = 0f; SpawnBox(); }
            }

            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                var b = boxes[i];
                var p = b.localPosition;
                p.x += move;
                b.localPosition = p;
                if (p.x > length / 2f - 0.1f)
                {
                    boxes.RemoveAt(i);
                    Destroy(b.gameObject);
                }
            }
        }

        void SpawnBox()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Box";
            Destroy(go.GetComponent<Collider>());
            var parent = boxesRoot != null ? boxesRoot : transform;
            go.transform.SetParent(parent, false);
            go.transform.localScale = boxSize;
            go.transform.localPosition = new Vector3(-length / 2f + 0.3f, surfaceHeight + boxSize.y / 2f, 0f);
            if (boxMaterial != null) go.GetComponent<Renderer>().sharedMaterial = boxMaterial;
            boxes.Add(go.transform);
        }

        public bool AnyBoxNearLocalX(float localX, float radius)
        {
            foreach (var b in boxes)
                if (b != null && Mathf.Abs(b.localPosition.x - localX) <= radius) return true;
            return false;
        }
    }
}
