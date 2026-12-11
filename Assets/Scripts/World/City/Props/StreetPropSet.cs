using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// The CC0 street props (Poly Haven models, see Assets/ThirdParty/LICENSES.md).
    public enum StreetPropKind : byte
    {
        Chair, Table, Bin, PlanterBox, ClayPot, Succulent, CrateRed, CrateWhite, WoodCrate
    }

    [Serializable]
    public struct StreetPropSpot
    {
        public Vector3 position;
        public float yaw;
        public StreetPropKind kind;

        public StreetPropSpot(Vector3 position, float yaw, StreetPropKind kind)
        {
            this.position = position; this.yaw = yaw; this.kind = kind;
        }
    }

    /// Where every street prop stands, written by the city build
    /// (Assets/Generated/City/TunisCity_StreetProps.asset) and shown near the player by StreetProps.
    public sealed class StreetPropSet : ScriptableObject
    {
        public List<StreetPropSpot> spots = new List<StreetPropSpot>();
    }
}
