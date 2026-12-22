using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Waves a flag drawn on an Image: the picture is cut in thin upright strips that ripple up and down, still at the pole
    /// (its left edge) and more and more towards the free end, with a little to-and-fro along its length.
    [RequireComponent(typeof(Graphic))]
    public class BSFlagWave : BaseMeshEffect
    {
        public float amplitude = 0.07f;   // of the flag's height, at its free end
        public float waves = 1.25f;       // ripples along its length
        public float speed = 4.2f;        // radians a second
        const int Strips = 24;

        static readonly List<UIVertex> Quad = new List<UIVertex>();
        Graphic _g;

        void Update()
        {
            if (_g == null) _g = GetComponent<Graphic>();
            if (_g != null && _g.isActiveAndEnabled) _g.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount != 4) return;
            Quad.Clear();
            for (int i = 0; i < 4; i++) { var v = new UIVertex(); vh.PopulateUIVertex(ref v, i); Quad.Add(v); }
            // A simple Image's quad: bottom left, top left, top right, bottom right.
            UIVertex bl = Quad[0], tl = Quad[1], tr = Quad[2], br = Quad[3];
            float w = tr.position.x - tl.position.x, h = tl.position.y - bl.position.y;
            float t = Time.unscaledTime * speed;
            vh.Clear();
            for (int s = 0; s <= Strips; s++)
            {
                float u = s / (float)Strips;
                float reach = u * u * 0.6f + u * 0.4f;
                float lift = Mathf.Sin(u * waves * Mathf.PI * 2f - t) * amplitude * h * reach;
                float pull = (Mathf.Cos(u * waves * Mathf.PI * 2f - t) - 1f) * 0.012f * w * reach;
                var bot = Lerp(bl, br, u);
                var top = Lerp(tl, tr, u);
                bot.position += new Vector3(pull, lift, 0f);
                top.position += new Vector3(pull, lift, 0f);
                vh.AddVert(bot);
                vh.AddVert(top);
                if (s > 0)
                {
                    int k = s * 2;
                    vh.AddTriangle(k - 2, k - 1, k + 1);
                    vh.AddTriangle(k + 1, k, k - 2);
                }
            }
        }

        static UIVertex Lerp(UIVertex a, UIVertex b, float k)
        {
            var v = a;
            v.position = Vector3.Lerp(a.position, b.position, k);
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, k);
            v.color = Color32.Lerp(a.color, b.color, k);
            return v;
        }
    }
}
