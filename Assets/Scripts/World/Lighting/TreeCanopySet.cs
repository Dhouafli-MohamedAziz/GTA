using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Tree canopies written by the city build (Assets/Generated/City/TunisCity_Canopies.asset).
    public sealed class TreeCanopySet : ScriptableObject
    {
        [Tooltip("x, z = canopy centre; y = height of its underside; w = horizontal radius (m).")]
        public List<Vector4> canopies = new List<Vector4>();
    }
}
