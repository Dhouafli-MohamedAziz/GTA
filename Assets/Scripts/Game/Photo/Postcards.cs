using Tunisia.World.City;
using UnityEngine;

namespace Tunisia.Game.Photo
{
    /// The light a photo is taken in. Golden hour is the last hour and a half before sunset.
    public enum PhotoLight { Night, Morning, Day, Golden }

    /// A postcard: a landmark framed in the right light. Taking it in photo mode collects it.
    public readonly struct PostcardDef
    {
        public readonly string id;
        public readonly PoiType place;
        public readonly PhotoLight light;
        public readonly float maxDistance, aimHeight;

        public PostcardDef(string id, PoiType place, PhotoLight light, float maxDistance, float aimHeight)
        {
            this.id = id; this.place = place; this.light = light; this.maxDistance = maxDistance; this.aimHeight = aimHeight;
        }

        public string NameKey => "postcard." + id;
    }

    public static class Postcards
    {
        public const float MinDistance = 4f;

        public static readonly PostcardDef[] All =
        {
            new PostcardDef("clocktower_golden", PoiType.Landmark, PhotoLight.Golden, 120f, 10f),
            new PostcardDef("cathedral_night",   PoiType.Church,   PhotoLight.Night,  140f, 12f),
            new PostcardDef("babbhar_day",       PoiType.Gate,     PhotoLight.Day,    110f, 6f),
            new PostcardDef("theatre_golden",    PoiType.Theatre,  PhotoLight.Golden, 110f, 8f),
            new PostcardDef("market_morning",    PoiType.Market,   PhotoLight.Morning, 90f, 5f),
        };

        public static PhotoLight LightAt(float hour, float sunrise, float sunset)
        {
            if (hour >= sunset + 1f || hour < sunrise - 0.5f) return PhotoLight.Night;
            if (hour >= sunset - 1.5f && hour < sunset + 0.3f) return PhotoLight.Golden;
            if (hour >= sunrise && hour < 11f) return PhotoLight.Morning;
            if (hour >= sunrise - 0.5f && hour < sunrise) return PhotoLight.Golden;   // sunrise glow
            return hour < sunset ? PhotoLight.Day : PhotoLight.Golden;                  // dusk afterglow
        }

        /// Is the point in the middle of the frame, near enough to fill it but not under your nose?
        public static bool Frames(Vector3 camPos, Vector3 camForward, float verticalFov, Vector3 target, float maxDistance)
        {
            Vector3 to = target - camPos;
            float d = to.magnitude;
            if (d < MinDistance || d > maxDistance) return false;
            return Vector3.Angle(camForward, to) <= verticalFov * 0.35f;
        }

        /// The first postcard this photo matches, or -1. targets[i] is the ground position of
        /// All[i]'s landmark (or null when the city has none).
        public static int Match(Vector3?[] targets, Vector3 camPos, Vector3 camForward, float verticalFov, PhotoLight light)
        {
            for (int i = 0; i < All.Length && i < targets.Length; i++)
            {
                if (targets[i] == null || All[i].light != light) continue;
                if (Frames(camPos, camForward, verticalFov, targets[i].Value + Vector3.up * All[i].aimHeight, All[i].maxDistance)) return i;
            }
            return -1;
        }
    }
}
