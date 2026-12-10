using System.Collections.Generic;
using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Jobs
{
    /// The taxi's GPS: plans the legal route along the lane graph to the next stop, paints it on
    /// the road as moving chevrons and publishes it (Gps) for the minimap and the big map. Re-plans
    /// twice a second, so a wrong turn is forgiven straight away.
    public sealed class GpsRouteLine : MonoBehaviour
    {
        public LaneGraph graph;
        public float height = 0.22f, width = 1.7f, replanSeconds = 0.5f, scrollSpeed = 1.6f, offRouteMetres = 15f;

        Transform follower;
        int targetLane = -1;
        float targetAlong;
        LineRenderer line;
        Material mat;
        float replanTimer;
        bool direct;   // no legal route found: a straight pointer, re-planned every tick
        readonly List<Vector3> path = new List<Vector3>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        public bool Active => targetLane >= 0;
        public float RemainingMetres { get; private set; }

        /// Starts guiding follower to a point on a lane (the lane graph's index and distance along it).
        public void Show(Transform follower, int lane, float along, Color color, string label)
        {
            this.follower = follower;
            targetLane = lane; targetAlong = along;
            Gps.Graph = graph;
            Gps.Active = true;
            Gps.Color = color;
            Gps.Label = label;
            Gps.Target = graph != null && lane >= 0 ? graph.Sample(lane, along, out _) : Vector3.zero;
            EnsureLine();
            color.a = 0.9f;
            mat.SetColor(BaseColor, color);
            line.enabled = true;
            replanTimer = 0f;
            path.Clear();   // plan afresh for the new stop
        }

        public void Hide()
        {
            targetLane = -1;
            if (line != null) line.enabled = false;
            Gps.Clear();
        }

        void OnDisable() => Hide();

        void Update()
        {
            if (!Active || follower == null || graph == null) return;
            if ((replanTimer -= Time.deltaTime) <= 0f)
            {
                replanTimer = replanSeconds;
                // Still on the planned route: just eat the part behind. Off it: plan again.
                if (!Trim()) { Replan(); if (direct) replanTimer = 2f; }   // a failed search is the slow kind
                Publish();
            }
            if (mat != null) mat.SetTextureOffset(BaseMap, new Vector2(-Time.time * scrollSpeed, 0f));
        }

        /// Drops the route behind the follower; false when the follower has left the route.
        bool Trim()
        {
            if (path.Count < 2 || direct) return false;
            Vector3 p = follower.position;
            int bestSeg = -1; float bestD = offRouteMetres * offRouteMetres; Vector3 bestPt = default;
            // Only look at the first stretch: the follower is near the start of what is left.
            float scanned = 0f;
            for (int i = 0; i + 1 < path.Count && scanned < 120f; i++)
            {
                Vector3 a = path[i], b = path[i + 1], ab = b - a; ab.y = 0f;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * ab.x + (p.z - a.z) * ab.z) / len2) : 0f;
                Vector3 q = a + ab * t;
                float dx = q.x - p.x, dz = q.z - p.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; bestSeg = i; bestPt = new Vector3(q.x, a.y, q.z); }
                scanned += Mathf.Sqrt(len2);
            }
            if (bestSeg < 0) return false;
            path.RemoveRange(0, bestSeg + 1);
            path.Insert(0, bestPt);
            return true;
        }

        void Publish()
        {
            float len = LaneRoute.Length(path);
            RemainingMetres = len;
            Gps.RemainingMetres = len;
            Gps.Route.Clear();
            Gps.Route.AddRange(path);
            line.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++)
            {
                var q = path[i];
                line.SetPosition(i, new Vector3(q.x, q.y + height, q.z));
            }
        }

        void Replan()
        {
            Vector3 p = follower.position;
            int from = LaneRoute.NearestLane(graph, p, follower.forward, out float along, 60f);
            float len = from >= 0 ? LaneRoute.Find(graph, from, along, targetLane, targetAlong, path) : -1f;
            if (len < 0f)
            {
                // Off the network or no legal way: point straight at the stop.
                path.Clear(); path.Add(p); path.Add(Gps.Target);
                direct = true;
            }
            else direct = false;   // starts on the lane beside the car: joining it from the car made a hook
        }

        void EnsureLine()
        {
            if (line != null) return;
            var go = new GameObject("GpsRoute");
            go.transform.SetParent(transform, false);
            // Lie flat: the line faces the transform's Z axis, so point Z up.
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line = go.AddComponent<LineRenderer>();
            line.alignment = LineAlignment.TransformZ;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCornerVertices = 3;
            line.numCapVertices = 2;
            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(1f / 2.2f, 1f);   // one chevron every 2.2 m
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "GpsRoute" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetTexture(BaseMap, Chevrons());
            line.sharedMaterial = mat;
        }

        /// A white chevron pointing along +U on a soft translucent strip.
        static Texture2D Chevrons()
        {
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "GpsChevrons", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;           // 0 centre, 1 edge
                    float u = (x + 0.5f) / w;
                    // Chevron: a V whose tip points to +u.
                    float d = Mathf.Abs(u - (0.62f - v * 0.38f));
                    float chevron = Mathf.Clamp01(1f - (d - 0.09f) / 0.03f) * (v < 0.82f ? 1f : 0f);
                    float strip = v < 0.9f ? 0.32f : 0f;
                    float a = Mathf.Max(strip, chevron);
                    byte c = (byte)(Mathf.Lerp(0.75f, 1f, chevron) * 255f);
                    px[y * w + x] = new Color32(c, c, c, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        void OnDestroy()
        {
            if (mat != null) { Destroy(mat.GetTexture(BaseMap)); Destroy(mat); }
        }
    }
}
