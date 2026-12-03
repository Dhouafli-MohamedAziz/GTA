using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Every point of interest in the generated city. Written by the city build
    /// (Assets/Generated/City/TunisCity_Pois.asset); read at runtime through CityPoiRegistry.
    [CreateAssetMenu(menuName = "Tunisia/POI Database")]
    public sealed class PoiDatabase : ScriptableObject
    {
        public List<CityPoi> pois = new List<CityPoi>();

        public IEnumerable<CityPoi> OfType(PoiType type)
        {
            foreach (var p in pois) if (p.type == type) yield return p;
        }

        public CityPoi Find(string id)
        {
            foreach (var p in pois) if (p.id == id) return p;
            return null;
        }

        /// Nearest place of a type; when a day is given, only places open at that hour.
        public CityPoi Nearest(PoiType type, Vector3 from, DayOfWeek? day = null, float hour = 0f)
        {
            CityPoi best = null;
            float bestD = float.MaxValue;
            foreach (var p in pois)
            {
                if (p.type != type || (day.HasValue && !p.IsOpen(day.Value, hour))) continue;
                float d = (p.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }
    }
}
