using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// Bends a title's letters along a gentle upward arch, as on the user's references: the middle letters rise, the outer ones
    /// drop and lean outward. <see cref="bend"/> is how far the middle rises, in parts of the letters' height.
    [DisallowMultipleComponent]
    public class BSArcText : BaseMeshEffect
    {
        public float bend = 0.3f;

        static readonly List<UIVertex> Verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Verts.Clear();
            vh.GetUIVertexStream(Verts);
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < Verts.Count; i++)
            {
                var p = Verts[i].position;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
            float half = (maxX - minX) * 0.5f, mid = (maxX + minX) * 0.5f;
            float sag = bend * (maxY - minY);
            if (half < 1f || sag < 0.5f) return;
            float r = half * half / (2f * sag);

            // Every letter is a quad of two triangles (six vertices): each is moved onto the arch and turned with it.
            for (int i = 0; i + 5 < Verts.Count; i += 6)
            {
                float qx = 0f, qy = 0f;
                for (int j = 0; j < 6; j++) { qx += Verts[i + j].position.x; qy += Verts[i + j].position.y; }
                qx /= 6f; qy /= 6f;
                float a = (qx - mid) / r;
                float nx = mid + r * Mathf.Sin(a), ny = qy + r * (Mathf.Cos(a) - 1f) + sag * 0.5f;
                float c = Mathf.Cos(-a), s = Mathf.Sin(-a);
                for (int j = 0; j < 6; j++)
                {
                    var v = Verts[i + j];
                    float dx = v.position.x - qx, dy = v.position.y - qy;
                    v.position = new Vector3(nx + dx * c - dy * s, ny + dx * s + dy * c, v.position.z);
                    Verts[i + j] = v;
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(Verts);
        }
    }
}
