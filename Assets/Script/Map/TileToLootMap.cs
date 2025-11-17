using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Blocks/Tile → BlockType Map", fileName = "TileBlockMap")]
public class TileToBlockMap : ScriptableObject
{
    [System.Serializable] public class Pair { public TileBase tile; public BlockType block; }
    public List<Pair> pairs = new List<Pair>();
    Dictionary<TileBase, BlockType> cache;

    public BlockType Get(TileBase tile)
    {
        if (!tile) return null;
        cache ??= Build();
        return cache.TryGetValue(tile, out var b) ? b : null;
    }

    Dictionary<TileBase, BlockType> Build()
    {
        var d = new Dictionary<TileBase, BlockType>();
        foreach (var p in pairs) if (p.tile && p.block) d[p.tile] = p.block;
        return d;
    }
}
