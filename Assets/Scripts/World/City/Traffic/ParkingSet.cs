using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Kerbside parking written by the city build (Assets/Generated/City/TunisCity_Parking.asset):
    /// x/z position, yaw in degrees, and w = 0 car, 1 mobylette on the pavement, 2 double-parked.
    public sealed class ParkingSet : ScriptableObject
    {
        public List<Vector4> spots = new List<Vector4>();
    }
}
