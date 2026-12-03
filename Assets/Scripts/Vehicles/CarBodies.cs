using System;
using UnityEngine;

namespace Tunisia.Vehicles
{
    /// Placeholder low-poly car bodies (boxes) until real vehicle models arrive: the taxi jaune with
    /// its roof sign, the white louage with its red band, the bâchée pickup and ordinary cars.
    /// Used by traffic at runtime and by the editor for the player's taxi.
    public static class CarBodies
    {
        public static readonly Color TaxiYellow = new Color(0.98f, 0.78f, 0.05f);
        public static readonly Color LouageWhite = new Color(0.95f, 0.95f, 0.93f);
        public static readonly Color Glass = new Color(0.18f, 0.22f, 0.26f);
        public static readonly Color Tyre = new Color(0.08f, 0.08f, 0.08f);

        public static float LengthOf(TrafficKind kind) => kind == TrafficKind.Louage ? 5.2f : 4.3f;

        /// Builds the body parts under parent (no colliders). material maps a colour to a material.
        public static void Build(Transform parent, TrafficKind kind, Color body, Func<Color, Material> material)
        {
            bool van = kind == TrafficKind.Louage;
            float len = LengthOf(kind), h = van ? 1.25f : 0.75f;
            Part(parent, "Body", new Vector3(0, 0.35f + h * 0.5f, 0), new Vector3(1.75f, h, len), material(body));
            if (kind == TrafficKind.Pickup)
                Part(parent, "Cab", new Vector3(0, 1.35f, 0.6f), new Vector3(1.6f, 0.6f, 1.6f), material(body));
            else
                Part(parent, "Cabin", new Vector3(0, 0.35f + h + 0.3f, van ? 0.2f : -0.2f), new Vector3(1.55f, 0.6f, van ? len * 0.85f : 2.2f), material(Glass));
            if (kind == TrafficKind.Louage)   // the coloured band that tells louages apart
                Part(parent, "Band", new Vector3(0, 0.95f, 0), new Vector3(1.77f, 0.18f, len * 0.98f), material(new Color(0.75f, 0.1f, 0.1f)));
            if (kind == TrafficKind.TaxiJaune)  // roof sign
                Part(parent, "TaxiSign", new Vector3(0, 1.85f, -0.2f), new Vector3(0.6f, 0.18f, 0.25f), material(Color.white));
            foreach (var x in new[] { -0.8f, 0.8f })
                foreach (var z in new[] { -len * 0.32f, len * 0.32f })
                    Part(parent, "Wheel", new Vector3(x, 0.33f, z), new Vector3(0.22f, 0.66f, 0.66f), material(Tyre));
        }

        static void Part(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name;
            var col = p.GetComponent<Collider>();
            if (Application.isPlaying) UnityEngine.Object.Destroy(col); else UnityEngine.Object.DestroyImmediate(col);
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = size;
            p.GetComponent<Renderer>().sharedMaterial = m;
        }

        /// A plain URP Lit material for a body colour.
        public static Material NewMaterial(Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Car_" + ColorUtility.ToHtmlStringRGB(color) };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.7f);
            return m;
        }
    }
}
