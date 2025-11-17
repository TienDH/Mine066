using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

[System.Serializable]
public class TileEntry
{
    public int id;           // ví dụ: 1,2,3,...
    public TileBase tile;    // asset tile tương ứng
}

[CreateAssetMenu(menuName = "Mine2D/TileRegistry", fileName = "TileRegistry")]
public class TileRegistry : ScriptableObject
{
    public List<TileEntry> entries = new();

    Dictionary<int, TileBase> idToTile;
    Dictionary<TileBase, int> tileToId;

    void OnEnable() => Init();

    public void Init()
    {
        idToTile = new Dictionary<int, TileBase>();
        tileToId = new Dictionary<TileBase, int>();

        foreach (var e in entries)
        {
            if (e == null) continue;
            if (!idToTile.ContainsKey(e.id)) idToTile.Add(e.id, e.tile);
            if (e.tile && !tileToId.ContainsKey(e.tile)) tileToId.Add(e.tile, e.id);
        }
    }

    public int GetId(TileBase tile)
    {
        if (tile == null) return 0;
        return tileToId != null && tileToId.TryGetValue(tile, out var id) ? id : 0;
    }

    public TileBase GetTile(int id)
    {
        return (idToTile != null && idToTile.TryGetValue(id, out var t)) ? t : null;
    }
}
