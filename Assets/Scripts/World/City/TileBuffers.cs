using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.World.City
{
    /// Spatially chunked mesh buffers: props and markings are merged per tile so a whole
    /// neighbourhood renders in a handful of draw calls and culls as a unit.
    public sealed class TileBuffers
    {
        public readonly float TileSize;
        public readonly Dictionary<Vector2Int, MeshBuffer> Tiles = new Dictionary<Vector2Int, MeshBuffer>();

        public TileBuffers(float tileSize) { TileSize = tileSize; }

        public Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / TileSize), Mathf.FloorToInt(p.y / TileSize));

        public MeshBuffer At(Vector2 p) => Get(Key(p));
        public MeshBuffer At(Vector3 p) => Get(Key(new Vector2(p.x, p.z)));

        public MeshBuffer Get(Vector2Int k)
        {
            if (!Tiles.TryGetValue(k, out var b)) { b = new MeshBuffer(); Tiles[k] = b; }
            return b;
        }
    }
}
