using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Lamp-head positions written by the city build (Assets/Generated/City/TunisCity_StreetLights.asset).
    public sealed class StreetLightSet : ScriptableObject
    {
        [Tooltip("xyz = light position, w = range in metres.")]
        public List<Vector4> lights = new List<Vector4>();
    }
}
