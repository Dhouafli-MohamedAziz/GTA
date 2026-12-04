using Tunisia.Core;
using UnityEngine;

namespace Tunisia.World.Lighting
{
    /// Hands the city's tree canopies to CanopyCeiling when the scene starts.
    public sealed class TreeCanopies : MonoBehaviour
    {
        public TreeCanopySet canopySet;

        void Awake()
        {
            CanopyCeiling.Clear();
            if (canopySet == null) return;
            foreach (var c in canopySet.canopies) CanopyCeiling.Add(new Vector3(c.x, 0f, c.z), c.y, c.w);
        }
    }
}
