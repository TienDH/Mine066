using UnityEngine;
using System.Collections.Generic;

/// Ghi thay đổi so với map gốc: ô ground bị đào, override tile, background override, vị trí đuốc.
public class WorldChangeLogger : MonoBehaviour
{
    public static WorldChangeLogger I { get; private set; }

    [Header("World Bounds (optional)")]
    public Vector2Int worldMin = new(-99999, -99999);
    public Vector2Int worldMax = new(99999, 99999);

    // Air (ground null)
    HashSet<Vector3Int> airCells = new();

    // Overrides: cell -> tileId
    Dictionary<Vector3Int, int> groundOverrides = new();
    // Background: cell -> tileId (id < 0 nghĩa là null/xoá)
    Dictionary<Vector3Int, int> backgroundOverrides = new();

    // Torches
    HashSet<Vector3Int> torchCells = new();

    void Awake()
    {
        if (I && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ResetAll()
    {
        airCells.Clear();
        groundOverrides.Clear();
        backgroundOverrides.Clear();
        torchCells.Clear();
    }

    bool InBounds(Vector3Int c)
        => c.x >= worldMin.x && c.x <= worldMax.x && c.y >= worldMin.y && c.y <= worldMax.y;

    // ====== API gọi từ gameplay ======
    public void MarkGroundAir(Vector3Int cell)
    {
        if (!InBounds(cell)) return;
        airCells.Add(cell);
        groundOverrides.Remove(cell); // air có nghĩa là không còn override
    }

    public void MarkGroundOverride(Vector3Int cell, int tileId)
    {
        if (!InBounds(cell)) return;
        groundOverrides[cell] = tileId;
        airCells.Remove(cell); // đã đặt tile trở lại, không còn là air
    }

    public void MarkBackgroundOverride(Vector3Int cell, int tileIdOrNegativeForNull)
    {
        if (!InBounds(cell)) return;
        backgroundOverrides[cell] = tileIdOrNegativeForNull; // <0: null
    }

    public void AddTorch(Vector3Int cell)
    {
        if (!InBounds(cell)) return;
        torchCells.Add(cell);
    }

    public void RemoveTorch(Vector3Int cell)
    {
        torchCells.Remove(cell);
    }

    // ====== Expose dữ liệu cho Save/Load ======
    public IEnumerable<Vector3Int> GetAir() => airCells;
    public IEnumerable<KeyValuePair<Vector3Int, int>> GetGroundOv() => groundOverrides;
    public IEnumerable<KeyValuePair<Vector3Int, int>> GetBackgroundOv() => backgroundOverrides;
    public IEnumerable<Vector3Int> GetTorches() => torchCells;

    public void SetWorldBounds(Vector2Int min, Vector2Int max)
    {
        worldMin = min; worldMax = max;
    }
    void OnEnable()
    {
        Debug.Log($"[Logger] ENABLED (cells={airCells.Count}, scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name})");
    }

    void OnDisable()
    {
        Debug.Log("[Logger] DISABLED");
    }

}
