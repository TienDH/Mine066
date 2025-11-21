using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class TorchPlacer : MonoBehaviour
{
    [Header("Refs")]
    public Camera cam;
    public Tilemap groundTilemap;
    public Tilemap backgroundTilemap;
    public GameObject torchPrefab;
    public Transform torchRoot;

    Dictionary<Vector3Int, GameObject> placedTorches = new();

    void Update()
    {
        if (!TorchInventory.Instance || !TorchInventory.Instance.isPlacingMode)
            return;

        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
        {
            Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector3Int cell = groundTilemap.WorldToCell(world);
            TryPlaceTorch(cell);
        }
    }

    public bool TryPlaceTorch(Vector3Int cell)
    {
        // chỉ cắm khi ground trống và background có tile
        if (groundTilemap.GetTile(cell) != null) return false;
        if (!backgroundTilemap.HasTile(cell)) return false;
        if (placedTorches.ContainsKey(cell)) return false;

        // Nếu trừ đuốc thành công (nghĩa là còn đuốc để đặt)
        if (!TorchInventory.Instance.TryConsume(1)) return false;

        // ===> THÊM DÒNG NÀY: Tắt chế độ đặt ngay lập tức <===
        TorchInventory.Instance.SetPlacingMode(false);
        // ===================================================

        SpawnTorchAtCell(cell, fromLoad: false);
        
        // ghi log
        if (WorldChangeLogger.I != null) WorldChangeLogger.I.AddTorch(cell);
        return true;
    }

    public void SpawnTorchAtCell(Vector3Int cell, bool fromLoad)
    {
        if (placedTorches.ContainsKey(cell)) return;

        Vector3 pos = groundTilemap.GetCellCenterWorld(cell);
        pos.y -= 0.1f; // offset nhỏ cho đẹp
        var torch = Instantiate(torchPrefab, pos, Quaternion.identity, torchRoot);
        placedTorches[cell] = torch;

        // Khi load, không tiêu hao inventory
        if (!fromLoad && WorldChangeLogger.I != null) WorldChangeLogger.I.AddTorch(cell);
    }

    public void RemoveTorch(Vector3Int cell, bool refund = true)
    {
        if (placedTorches.TryGetValue(cell, out var torch))
        {
            Destroy(torch);
            placedTorches.Remove(cell);
            if (refund) TorchInventory.Instance.Add(1);
            if (WorldChangeLogger.I != null) WorldChangeLogger.I.RemoveTorch(cell);
        }
    }

    public void ClearAllTorchesRuntime()
    {
        foreach (var kv in placedTorches)
            if (kv.Value) Destroy(kv.Value);
        placedTorches.Clear();
    }
}