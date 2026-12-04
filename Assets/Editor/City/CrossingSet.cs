using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.EditorTools.City
{
    /// Zebra crossings from the last city build (x/z centre, road heading in degrees, half road
    /// width), kept so the pedestrian NavMesh can be re-baked on its own.
    public sealed class CrossingSet : ScriptableObject
    {
        public List<Vector4> crossings = new List<Vector4>();
    }
}
