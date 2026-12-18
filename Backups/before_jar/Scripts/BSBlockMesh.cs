using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// Royal Smash's slab: a box with rounded edges. Three materials: top and bottom, front and back, the two ends.
    public static class BSBlockMesh
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh Rounded(Vector3 size, float radius, int arc = 6)
        {
            string key = $"{size.x:F3}|{size.y:F3}|{size.z:F3}|{radius:F3}|{arc}";
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var half = size / 2f;
            float r = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.95f);
            var inner = half - Vector3.one * r;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var flat = new List<int>();
            var front = new List<int>();
            var ends = new List<int>();
            Face(verts, normals, uvs, front, half, inner, r, arc, Vector3.forward, Vector3.left, Vector3.up);
            Face(verts, normals, uvs, front, half, inner, r, arc, Vector3.back, Vector3.right, Vector3.up);
            Face(verts, normals, uvs, ends, half, inner, r, arc, Vector3.right, Vector3.forward, Vector3.up);
            Face(verts, normals, uvs, ends, half, inner, r, arc, Vector3.left, Vector3.back, Vector3.up);
            Face(verts, normals, uvs, flat, half, inner, r, arc, Vector3.up, Vector3.right, Vector3.forward);
            Face(verts, normals, uvs, flat, half, inner, r, arc, Vector3.down, Vector3.right, Vector3.back);

            var mesh = new Mesh { name = "Slab " + key, subMeshCount = 3 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(flat, 0);
            mesh.SetTriangles(front, 1);
            mesh.SetTriangles(ends, 2);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Cache[key] = mesh;
            return mesh;
        }

        static void Face(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
            Vector3 half, Vector3 inner, float r, int arc, Vector3 n, Vector3 u, Vector3 v)
        {
            float hu = Mathf.Abs(Vector3.Dot(half, u)), hv = Mathf.Abs(Vector3.Dot(half, v)), hn = Mathf.Abs(Vector3.Dot(half, n));
            var us = Lines(Mathf.Abs(Vector3.Dot(inner, u)), r, arc);
            var vs = Lines(Mathf.Abs(Vector3.Dot(inner, v)), r, arc);
            int start = verts.Count, w = us.Length;
            foreach (float y in vs)
                foreach (float x in us)
                {
                    var p = n * hn + u * x + v * y;
                    var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    var dir = (p - c).sqrMagnitude > 1e-8f ? (p - c).normalized : n;
                    verts.Add(c + dir * r);
                    normals.Add(dir);
                    uvs.Add(new Vector2((x + hu) / (2f * hu), (y + hv) / (2f * hv)));
                }
            for (int j = 0; j < vs.Length - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = start + j * w + i, b = a + 1, c = a + w, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
        }

        /// Grid lines crowd towards the two rounded edges.
        static float[] Lines(float inner, float r, int arc)
        {
            var c = new float[(arc + 1) * 2];
            for (int i = 0; i <= arc; i++)
            {
                float at = inner + r * Mathf.Cos(i / (float)arc * Mathf.PI * 0.5f);
                c[i] = -at;
                c[c.Length - 1 - i] = at;
            }
            return c;
        }
    }
}
