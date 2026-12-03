using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tunisia.World.City
{
    /// Multi-material mesh accumulator. All helpers emit Unity front faces (clockwise winding)
    /// with flat normals and UVs measured in meters, so tiling textures keep a constant
    /// real-world scale across the whole city.
    public sealed class MeshBuffer
    {
        public readonly List<Vector3> V = new List<Vector3>(4096);
        public readonly List<Vector3> N = new List<Vector3>(4096);
        public readonly List<Vector2> UV = new List<Vector2>(4096);
        readonly Dictionary<M, List<int>> tris = new Dictionary<M, List<int>>();

        public int VertexCount => V.Count;
        public bool IsEmpty => V.Count == 0;

        List<int> T(M m)
        {
            if (!tris.TryGetValue(m, out var l)) { l = new List<int>(1024); tris[m] = l; }
            return l;
        }

        public int AddVertex(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(p); N.Add(n); UV.Add(uv);
            return V.Count - 1;
        }

        public void AddTriangle(M m, int a, int b, int c)
        {
            var l = T(m); l.Add(a); l.Add(b); l.Add(c);
        }

        /// Quad given as seen from its front: bottom-left, top-left, top-right, bottom-right.
        public void Quad(M m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br,
                         Vector2 uvBL, Vector2 uvTR)
        {
            Vector3 n = Vector3.Cross(tl - bl, tr - bl);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(tr - bl, br - bl);
            n.Normalize();
            int s = V.Count;
            AddVertex(bl, n, uvBL);
            AddVertex(tl, n, new Vector2(uvBL.x, uvTR.y));
            AddVertex(tr, n, uvTR);
            AddVertex(br, n, new Vector2(uvTR.x, uvBL.y));
            var l = T(m);
            l.Add(s); l.Add(s + 1); l.Add(s + 2);
            l.Add(s); l.Add(s + 2); l.Add(s + 3);
        }

        /// Quad with UVs derived from its own size (meters).
        public void Quad(M m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
        {
            float w = Vector3.Distance(bl, br), h = Vector3.Distance(bl, tl);
            Quad(m, bl, tl, tr, br, Vector2.zero, new Vector2(w, h));
        }

        /// Rectangle centred at c with outward normal n and in-plane up vector v.
        public void Face(M m, Vector3 c, Vector3 n, Vector3 v, float halfU, float halfV,
                         Vector2 uvOffset = default)
        {
            Vector3 u = Vector3.Cross(n, v);
            Vector3 bl = c - u * halfU - v * halfV;
            Vector3 tl = c - u * halfU + v * halfV;
            Vector3 tr = c + u * halfU + v * halfV;
            Vector3 br = c + u * halfU - v * halfV;
            Quad(m, bl, tl, tr, br, uvOffset, uvOffset + new Vector2(halfU * 2f, halfV * 2f));
        }

        /// Oriented box. right/up/fwd must be orthonormal; half = half extents along them.
        public void Box(M m, Vector3 c, Vector3 right, Vector3 up, Vector3 fwd, Vector3 half,
                        bool bottom = false, bool back = true)
        {
            Face(m, c + fwd * half.z, fwd, up, half.x, half.y);
            if (back) Face(m, c - fwd * half.z, -fwd, up, half.x, half.y);
            Face(m, c + right * half.x, right, up, half.z, half.y);
            Face(m, c - right * half.x, -right, up, half.z, half.y);
            Face(m, c + up * half.y, up, fwd, half.x, half.z);
            if (bottom) Face(m, c - up * half.y, -up, fwd, half.x, half.z);
        }

        public void AxisBox(M m, Vector3 c, Vector3 half, bool bottom = false)
        {
            Box(m, c, Vector3.right, Vector3.up, Vector3.forward, half, bottom);
        }

        /// Box spanning between two points on the ground plane direction (a wall slab / beam).
        public void BeamBetween(M m, Vector3 a, Vector3 b, float width, float height, bool bottom = true)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Vector3 fwd = d / len;
            Vector3 up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            up = Vector3.Cross(fwd, right).normalized;
            Box(m, (a + b) * 0.5f, right, up, fwd, new Vector3(width * 0.5f, height * 0.5f, len * 0.5f), bottom);
        }

        /// Cylinder / cone frustum along an arbitrary axis.
        public void Cylinder(M m, Vector3 baseCenter, Vector3 axis, float r0, float r1, float height,
                             int segments, bool capTop = true, bool capBottom = false, bool smooth = true)
        {
            axis.Normalize();
            Vector3 t1 = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 t2 = Vector3.Cross(axis, t1);
            Vector3 top = baseCenter + axis * height;
            float circ = 2f * Mathf.PI * Mathf.Max(r0, r1);
            float slope = (r0 - r1) / Mathf.Max(height, 1e-4f);
            int s = V.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                // Note the sign: t2 then t1 keeps the winding clockwise from outside.
                Vector3 dir = t2 * Mathf.Cos(a) + t1 * Mathf.Sin(a);
                Vector3 n = (dir + axis * slope).normalized;
                AddVertex(baseCenter + dir * r0, n, new Vector2(i / (float)segments * circ, 0f));
                AddVertex(top + dir * r1, n, new Vector2(i / (float)segments * circ, height));
            }
            var l = T(m);
            for (int i = 0; i < segments; i++)
            {
                int a = s + i * 2, b = a + 2;
                l.Add(a); l.Add(a + 1); l.Add(b + 1);
                l.Add(a); l.Add(b + 1); l.Add(b);
            }
            if (!smooth) { }
            if (capTop && r1 > 1e-3f) Disk(m, top, axis, r1, segments);
            if (capBottom && r0 > 1e-3f) Disk(m, baseCenter, -axis, r0, segments);
        }

        public void Disk(M m, Vector3 c, Vector3 normal, float r, int segments, float uvScale = 1f)
        {
            normal.Normalize();
            Vector3 t1 = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 t2 = Vector3.Cross(normal, t1);
            int center = AddVertex(c, normal, new Vector2(0.5f, 0.5f) * uvScale);
            int s = V.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                AddVertex(c + (t1 * ca + t2 * sa) * r, normal,
                    new Vector2(0.5f + ca * 0.5f, 0.5f + sa * 0.5f) * uvScale);
            }
            var l = T(m);
            for (int i = 0; i < segments; i++) { l.Add(center); l.Add(s + i); l.Add(s + i + 1); }
        }

        /// Horizontal polygon cap (CCW footprint) facing up (or down).
        public void Cap(M m, IList<Vector2> poly, float y, bool facingUp = true, float uvScale = 1f)
        {
            var tri = CityMath.Triangulate(poly);
            int s = V.Count;
            Vector3 n = facingUp ? Vector3.up : Vector3.down;
            for (int i = 0; i < poly.Count; i++)
                AddVertex(new Vector3(poly[i].x, y, poly[i].y), n, poly[i] * uvScale);
            var l = T(m);
            for (int i = 0; i < tri.Count; i += 3)
            {
                if (facingUp) { l.Add(s + tri[i]); l.Add(s + tri[i + 1]); l.Add(s + tri[i + 2]); }
                else { l.Add(s + tri[i]); l.Add(s + tri[i + 2]); l.Add(s + tri[i + 1]); }
            }
        }

        /// Flat-shaded blob (icosphere with noise displacement) used for tree canopies.
        public void Blob(M m, Vector3 c, Vector3 radii, int seed, float roughness = 0.22f, int subdiv = 1)
        {
            var verts = new List<Vector3>();
            var faces = new List<int>();
            Icosphere(verts, faces, subdiv);
            var rng = new CityRng(seed);
            float ox = rng.Range(0f, 100f), oz = rng.Range(0f, 100f);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i];
                float noise = Mathf.PerlinNoise(d.x * 1.7f + ox, d.z * 1.7f + d.y * 1.3f + oz);
                float k = 1f + (noise - 0.5f) * 2f * roughness;
                Vector3 p = new Vector3(d.x * radii.x, d.y * radii.y, d.z * radii.z) * k;
                if (p.y < -radii.y * 0.55f) p.y = -radii.y * 0.55f + (p.y + radii.y * 0.55f) * 0.25f; // flattened underside
                verts[i] = c + p;
            }
            // Smooth shading: shared vertices with area-weighted normals (soft, leafy canopies).
            var l = T(m);
            var nrm = new Vector3[verts.Count];
            for (int i = 0; i < faces.Count; i += 3)
            {
                int ia = faces[i], ib = faces[i + 1], ic = faces[i + 2];
                Vector3 a = verts[ia], b = verts[ib], cc = verts[ic];
                Vector3 n = Vector3.Cross(b - a, cc - a);
                if (Vector3.Dot(n, (a + b + cc) / 3f - c) < 0f) { faces[i + 1] = ic; faces[i + 2] = ib; n = -n; }
                nrm[ia] += n; nrm[ib] += n; nrm[ic] += n;
            }
            int s0 = V.Count;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 p = verts[i];
                Vector3 n = (nrm[i].normalized + (p - c).normalized * 0.6f).normalized;   // bias outward like foliage normals
                AddVertex(p, n, new Vector2(p.x + p.y * 0.7f, p.z + p.y * 0.3f));
            }
            for (int i = 0; i < faces.Count; i++) l.Add(s0 + faces[i]);
        }

        static void Icosphere(List<Vector3> v, List<int> f, int subdiv)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] b =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            foreach (var p in b) v.Add(p.normalized);
            int[] idx =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            // Winding is normalised per face in Blob(), so the table order does not matter here.
            f.AddRange(idx);
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>();
                var nf = new List<int>(f.Count * 4);
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], bb = f[i + 1], c = f[i + 2];
                    int ab = Mid(v, cache, a, bb), bc = Mid(v, cache, bb, c), ca = Mid(v, cache, c, a);
                    nf.AddRange(new[] { a, ab, ca, bb, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f.Clear(); f.AddRange(nf);
            }
        }

        static int Mid(List<Vector3> v, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int i)) return i;
            v.Add(((v[a] + v[b]) * 0.5f).normalized);
            cache[key] = v.Count - 1;
            return v.Count - 1;
        }

        public void Append(MeshBuffer other)
        {
            int off = V.Count;
            V.AddRange(other.V); N.AddRange(other.N); UV.AddRange(other.UV);
            foreach (var kv in other.tris)
            {
                var l = T(kv.Key);
                foreach (int i in kv.Value) l.Add(i + off);
            }
        }

        /// Builds the Unity mesh and returns the material id used by each submesh.
        public Mesh ToMesh(string name, out M[] submeshMaterials, bool compact = true)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, UV);
            var keys = new List<M>();
            foreach (var kv in tris) if (kv.Value.Count > 0) keys.Add(kv.Key);
            keys.Sort();
            mesh.subMeshCount = keys.Count;
            for (int i = 0; i < keys.Count; i++) mesh.SetTriangles(tris[keys[i]], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            submeshMaterials = keys.ToArray();
            if (compact) Compact(mesh, keys);
            return mesh;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PackedVertex
        {
            public Vector3 P;
            public sbyte Nx, Ny, Nz, Nw;
            public sbyte Tx, Ty, Tz, Tw;
            public Vector2 UV;
        }

        static sbyte S8(float f) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(f * 127f), -127, 127);

        /// Re-packs the vertex stream as float3 position, snorm8x4 normal and tangent, float2 uv
        /// (28 bytes instead of 48), which keeps a whole city's worth of meshes compact.
        void Compact(Mesh mesh, List<M> keys)
        {
            int n = V.Count;
            var tan = new List<Vector4>(n);
            mesh.GetTangents(tan);
            var data = new PackedVertex[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 nn = N[i]; Vector4 t = i < tan.Count ? tan[i] : new Vector4(1f, 0f, 0f, 1f);
                data[i] = new PackedVertex
                {
                    P = V[i], UV = UV[i],
                    Nx = S8(nn.x), Ny = S8(nn.y), Nz = S8(nn.z), Nw = 0,
                    Tx = S8(t.x), Ty = S8(t.y), Tz = S8(t.z), Tw = (sbyte)(t.w < 0f ? -127 : 127)
                };
            }
            var bounds = mesh.bounds;
            mesh.SetVertexBufferParams(n,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(data, 0, 0, n);
            mesh.subMeshCount = keys.Count;
            for (int i = 0; i < keys.Count; i++) mesh.SetTriangles(tris[keys[i]], i, false);
            mesh.bounds = bounds;
        }

        /// Single-submesh mesh with every triangle (used for colliders).
        public Mesh ToCollisionMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            var all = new List<int>();
            foreach (var kv in tris) all.AddRange(kv.Value);
            mesh.SetTriangles(all, 0, true);
            return mesh;
        }
    }
}
