using UnityEngine;

namespace BoomSmash
{
    /// Tables never move or turn. Re-sending a kinematic target every step, even an unchanged one,
    /// keeps everything resting on the table awake and makes stacks creep apart.
    public class BSTable : MonoBehaviour
    {
        public BSLevelTableData Data;
        Rigidbody _rb;

        public void Initialize(BSLevelTableData data, PhysicsMaterial physMat)
        {
            Data = data;
            transform.localPosition = data.pos.ToVector3();
            transform.localRotation = data.rot.ToQuaternion();

            float width = Mathf.Max(1.5f, data.dim.x);
            float depth = Mathf.Max(1.5f, data.dim.y);

            foreach (Transform child in transform)
            {
                if (child.name == "TableTop")
                {
                    child.localPosition = new Vector3(0f, -0.22f, 0f);
                    child.localScale = new Vector3(width * 0.5f, 1f, depth * 0.5f);
                }
            }

            // Disable immediately and destroy old decorative colliders, then add one exact flat top collider at y = 0.
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Destroy(c);
            }

            var topCol = gameObject.AddComponent<BoxCollider>();
            topCol.size = new Vector3(width + 0.12f, 0.44f, depth + 0.12f);
            topCol.center = new Vector3(0f, -0.22f, 0f);
            if (physMat != null) topCol.sharedMaterial = physMat;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}
