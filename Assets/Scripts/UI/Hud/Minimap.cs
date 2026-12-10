using System.Collections.Generic;
using Tunisia.Player;
using Tunisia.World.City;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tunisia.UI
{
    /// The HUD's round-cornered minimap: the streets around the player, turned with the camera,
    /// the GPS route and its stop (pinned to the rim when off the map), and the uncle's taxi.
    public sealed class Minimap : VisualElement
    {
        public const float Size = 230f;
        public float range = 140f;   // metres from the centre to the edge

        ThirdPersonPlayer player;
        LaneGraph boundsFor;
        Rect[] laneBounds;
        float nextPaint;
        Vector3 centre;
        float yaw;

        static readonly Color Bg = new Color(0.03f, 0.07f, 0.14f, 0.82f);
        static readonly Color Road = new Color(0.62f, 0.68f, 0.78f, 0.55f);
        static readonly Color Rim = new Color(1f, 1f, 1f, 0.18f);
        static readonly Color Me = new Color(0.2f, 0.9f, 1f, 1f);

        public Minimap()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.width = Size; style.height = Size;
            style.backgroundColor = Bg;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 22;
            style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = 2;
            style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = Rim;
            style.overflow = Overflow.Hidden;
            generateVisualContent += Draw;
        }

        /// Called every frame by the HUD; repaints about 20 times a second.
        public void Tick()
        {
            if (Time.unscaledTime < nextPaint) return;
            nextPaint = Time.unscaledTime + 0.05f;
            if (player == null) player = Object.FindAnyObjectByType<ThirdPersonPlayer>();
            if (player == null) return;
            var mover = player.currentVehicle != null ? player.currentVehicle.transform : player.transform;
            centre = mover.position;
            var cam = Camera.main;
            yaw = cam != null ? cam.transform.eulerAngles.y : mover.eulerAngles.y;
            // Zoom out when driving fast.
            range = Mathf.Lerp(range, player.currentVehicle != null ? 190f : 120f, 0.1f);
            MarkDirtyRepaint();
        }

        Vector2 ToMap(Vector3 w)
        {
            float s = Size * 0.5f / range;
            float dx = w.x - centre.x, dz = w.z - centre.z;
            float r = -yaw * Mathf.Deg2Rad;
            float x = dx * Mathf.Cos(r) - dz * Mathf.Sin(r);
            float z = dx * Mathf.Sin(r) + dz * Mathf.Cos(r);
            return new Vector2(Size * 0.5f + x * s, Size * 0.5f - z * s);
        }

        void Draw(MeshGenerationContext ctx)
        {
            var g = Gps.Graph;
            if (g == null || player == null) return;
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            // Streets: lanes whose bounds touch the visible square (with room for rotation).
            if (boundsFor != g) CacheBounds(g);
            float reach = range * 1.45f;
            var view = new Rect(centre.x - reach, centre.z - reach, reach * 2f, reach * 2f);
            p.strokeColor = Road;
            p.lineWidth = 5f;
            p.BeginPath();
            for (int l = 0; l < g.lanes.Count; l++)
            {
                if (!laneBounds[l].Overlaps(view)) continue;
                var pts = g.lanes[l].points;
                p.MoveTo(ToMap(pts[0]));
                for (int i = 1; i < pts.Length; i++) p.LineTo(ToMap(pts[i]));
            }
            p.Stroke();

            // The GPS route.
            if (Gps.Active && Gps.Route.Count > 1)
            {
                p.strokeColor = Gps.Color;
                p.lineWidth = 6f;
                p.BeginPath();
                p.MoveTo(ToMap(Gps.Route[0]));
                for (int i = 1; i < Gps.Route.Count; i++) p.LineTo(ToMap(Gps.Route[i]));
                p.Stroke();
            }
            if (Gps.Active) Pin(p, ToMap(Gps.Target), Gps.Color);
            if (Gps.HasMarker) Pin(p, ToMap(Gps.Marker), new Color(1f, 0.82f, 0.2f));
            if (Gps.HasHint) Pin(p, ToMap(Gps.Hint), new Color(0.4f, 0.75f, 1f));

            // The player: an arrow for the mover's heading relative to the camera.
            var mover = player.currentVehicle != null ? player.currentVehicle.transform : player.transform;
            float a = (mover.eulerAngles.y - yaw) * Mathf.Deg2Rad;
            Vector2 c = new Vector2(Size * 0.5f, Size * 0.5f);
            Vector2 f = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)), rgt = new Vector2(-f.y, f.x);
            p.fillColor = Me;
            p.BeginPath();
            p.MoveTo(c + f * 11f);
            p.LineTo(c - f * 7f + rgt * 7f);
            p.LineTo(c - f * 3f);
            p.LineTo(c - f * 7f - rgt * 7f);
            p.ClosePath();
            p.Fill();
        }

        /// A round pin, held on the rim with a pointer when the target is off the map.
        static void Pin(Painter2D p, Vector2 at, Color color)
        {
            Vector2 c = new Vector2(Size * 0.5f, Size * 0.5f);
            Vector2 d = at - c;
            float max = Size * 0.5f - 14f;
            bool off = Mathf.Abs(d.x) > max || Mathf.Abs(d.y) > max;
            if (off) at = c + d * (max / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)));
            p.fillColor = new Color(0.02f, 0.04f, 0.08f, 0.95f);
            p.BeginPath(); p.Arc(at, 9.5f, 0f, 360f); p.Fill();
            p.fillColor = color;
            p.BeginPath(); p.Arc(at, 7f, 0f, 360f); p.Fill();
            if (off)
            {
                Vector2 n = d.normalized, t = new Vector2(-n.y, n.x);
                p.BeginPath();
                p.MoveTo(at + n * 15f);
                p.LineTo(at + n * 8f + t * 5f);
                p.LineTo(at + n * 8f - t * 5f);
                p.ClosePath();
                p.Fill();
            }
        }

        void CacheBounds(LaneGraph g)
        {
            boundsFor = g;
            laneBounds = new Rect[g.lanes.Count];
            for (int l = 0; l < g.lanes.Count; l++)
            {
                var pts = g.lanes[l].points;
                float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
                foreach (var q in pts) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.z); z1 = Mathf.Max(z1, q.z); }
                laneBounds[l] = Rect.MinMaxRect(x0, z0, x1, z1);
            }
        }
    }
}
