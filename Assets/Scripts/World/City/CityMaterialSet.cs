using UnityEngine;

namespace Tunisia.World.City
{
    /// Material for every city slot (indexed by <see cref="M"/>), shared by the editor build
    /// and the runtime streamer.
    [CreateAssetMenu(menuName = "Tunisia/City Material Set")]
    public sealed class CityMaterialSet : ScriptableObject
    {
        public Material[] materials = new Material[(int)M.Count];

        public Material Get(M m)
        {
            int i = (int)m;
            return materials != null && i < materials.Length ? materials[i] : null;
        }
    }
}
