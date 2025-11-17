using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.IO;

public class WorldSaveSystem : MonoBehaviour
{
    [Header("Refs")]
    public MapGenerator mapGenerator;
    public Tilemap groundTilemap;
    public Tilemap backgroundTilemap;
    public TileRegistry tileRegistry;
    public TorchPlacer torchPlacer;
    public PlayerWallet playerWallet;
    public TorchInventory torchInventory;
    public PlayerInventory playerInventory;

    [Header("Player (optional)")]
    public Transform playerTransform;

    [Header("Meta")]
    public int saveVersion = 4; // bump version vì thêm/đổi thứ tự field
    public string fallbackFileName = "world_01.json";

    [System.Serializable] public struct Int2 { public int x, y; public Int2(int x, int y) { this.x = x; this.y = y; } }
    [System.Serializable] public class CellTile { public int x, y, id; public CellTile(int x, int y, int id) { this.x = x; this.y = y; this.id = id; } }

    [System.Serializable] public class SaveMeta { public int seed; public int w; public int h; }
    // NEW: runtime flag – mặc định false khi New Game
    public bool hasSeenIntroThisWorld = false;

    [System.Serializable]
    public class SaveInvSlot
    {
        public int itemId;
        public int amt;
        public SaveInvSlot(int itemId, int amt) { this.itemId = itemId; this.amt = amt; }
    }

    [System.Serializable]
    public class SavePlayer
    {
        public int gold;
        public int torch;
        public bool hasPos;
        public float px, py;

        // inventory theo slot
        public List<SaveInvSlot> inventory = new();

        // v4: pickaxe
        public int pickaxeId;
        public int pickaxeDurability;
    }

    [System.Serializable] public class SaveGround { public List<Int2> air = new(); public List<CellTile> ov = new(); }
    [System.Serializable] public class SaveBackground { public List<CellTile> ov = new(); }

    [System.Serializable]
    public class WorldSaveData
    {
        public int v;
        public SaveMeta meta = new();
        public SavePlayer player = new();
        public SaveGround ground = new();
        public SaveBackground background = new();
        public List<Int2> torches = new();
        public bool hasSeenIntroThisWorld;
    }

    List<SaveInvSlot> _pendingInv;

    string PathFull
    {
        get
        {
            if (SaveManager.Instance != null && SaveManager.Instance.ActiveSlot > 0)
                return SaveManager.GetSlotPath(SaveManager.Instance.ActiveSlot);
            return Path.Combine(Application.persistentDataPath, fallbackFileName);
        }
    }

    // =================== SAVE ===================
    public void SaveNow()
    {
        if (!tileRegistry || !mapGenerator)
        {
            Debug.LogWarning("[Save] Missing refs (tileRegistry/mapGenerator)");
            return;
        }

        var cfg = mapGenerator.Current;
        if (!cfg)
        {
            Debug.LogWarning("[Save] MapGenerator.Current is null");
            return;
        }

        tileRegistry.Init();

        // --- Load old file if exists (to merge diffs) ---
        WorldSaveData oldData = null;
        string path = PathFull;
        if (File.Exists(path))
        {
            try
            {
                string oldJson = File.ReadAllText(path);
                oldData = JsonUtility.FromJson<WorldSaveData>(oldJson);
                Debug.Log("[Save] Found old file -> merging diffs");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Save] Couldn't read old file: " + e.Message);
            }
        }

        var data = new WorldSaveData();
        data.v = saveVersion;
        data.meta.seed = cfg.seed;
        data.meta.w = cfg.width;
        data.meta.h = cfg.height;

        // --- Player data ---
        if (playerWallet) data.player.gold = playerWallet.Gold;
        if (torchInventory) data.player.torch = torchInventory.count;

        if (playerTransform)
        {
            var p = playerTransform.position;
            data.player.px = p.x;
            data.player.py = p.y;
            data.player.hasPos = true;
        }

        // --- Inventory ---
        if (playerInventory && playerInventory.Inventory != null)
        {
            var inv = playerInventory.Inventory;
            for (int i = 0; i < inv.Slots.Count; i++)
            {
                var s = inv.Slots[i];
                if (s.IsEmpty || s.item == null) continue;
                data.player.inventory.Add(new SaveInvSlot(s.item.id, s.amount));
            }
            Debug.Log($"[Save] Inventory slots: {data.player.inventory.Count}");
        }

        // --- Prepare sets for merging ---
        HashSet<(int, int)> airSet = new();
        HashSet<(int, int)> torchSet = new();
        Dictionary<(int, int), int> groundOv = new();
        Dictionary<(int, int), int> bgOv = new();

        // Add old data if exists
        if (oldData != null)
        {
            foreach (var a in oldData.ground.air) airSet.Add((a.x, a.y));
            foreach (var t in oldData.torches) torchSet.Add((t.x, t.y));
            foreach (var ov in oldData.ground.ov) groundOv[(ov.x, ov.y)] = ov.id;
            foreach (var ov in oldData.background.ov) bgOv[(ov.x, ov.y)] = ov.id;
        }

        // Add current diffs from WorldChangeLogger
        if (WorldChangeLogger.I != null)
        {
            foreach (var c in WorldChangeLogger.I.GetAir()) airSet.Add((c.x, c.y));
            foreach (var c in WorldChangeLogger.I.GetTorches()) torchSet.Add((c.x, c.y));
            foreach (var kv in WorldChangeLogger.I.GetGroundOv()) groundOv[(kv.Key.x, kv.Key.y)] = kv.Value;
            foreach (var kv in WorldChangeLogger.I.GetBackgroundOv()) bgOv[(kv.Key.x, kv.Key.y)] = kv.Value;
        }

        // Copy back into save data
        foreach (var a in airSet) data.ground.air.Add(new Int2(a.Item1, a.Item2));
        foreach (var kv in groundOv) data.ground.ov.Add(new CellTile(kv.Key.Item1, kv.Key.Item2, kv.Value));
        foreach (var kv in bgOv) data.background.ov.Add(new CellTile(kv.Key.Item1, kv.Key.Item2, kv.Value));
        foreach (var t in torchSet) data.torches.Add(new Int2(t.Item1, t.Item2));

        // --- Pickaxe ---
        var axe = PickaxeService.Instance;
        if (axe && axe.CurrentDef)
        {
            data.player.pickaxeId = axe.CurrentDef.id;
            data.player.pickaxeDurability = axe.CurDurability;
        }
        else
        {
            data.player.pickaxeId = 0;
            data.player.pickaxeDurability = 0;
        }
        Debug.Log($"[Save] Pickaxe id={data.player.pickaxeId}, dur={data.player.pickaxeDurability}");
        data.hasSeenIntroThisWorld = hasSeenIntroThisWorld;  
        // --- Serialize & Write ---
        string json = JsonUtility.ToJson(data, true);
        try
        {
            File.WriteAllText(path, json);
            Debug.Log($"[Save] OK: {path}");
            Debug.Log($"[Save] Total merged diffs: air={airSet.Count}, groundOv={groundOv.Count}, bgOv={bgOv.Count}, torch={torchSet.Count}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Save] Write error: " + e);
        }

        // --- Optional: clear current logger diffs (for next delta-only save) ---
        if (WorldChangeLogger.I != null)
            WorldChangeLogger.I.ResetAll();

         // NEW

    }


    // =================== LOAD ===================
    public void LoadNow()
    {
        // TẮT PREFS cho cả phiên ngay khi chuẩn bị load world
        PickaxeService.ForceNoPlayerPrefsThisSession = true;
        Debug.Log("[LoadNow] path = " + PathFull);
        if (!File.Exists(PathFull)) { Debug.LogWarning("[LoadNow] File not found"); return; }

        if (!tileRegistry || !mapGenerator) { Debug.LogWarning("[Load] Missing refs (tileRegistry/mapGenerator)"); return; }
        tileRegistry.Init();

        WorldSaveData data = null;
        try
        {
            string json = File.ReadAllText(PathFull);
            data = JsonUtility.FromJson<WorldSaveData>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Load] Parse error: " + e);
            return;
        }
        if (data == null) { Debug.LogError("[Load] Data null"); return; }
        // NEW: đọc cờ
        hasSeenIntroThisWorld = data.hasSeenIntroThisWorld;   // cũ sẽ mặc định false

        // === World ===
        // Gán meta vào RUNTIME thay vì mutate asset
        mapGenerator.ApplyMetaToRuntime(data.meta.seed, data.meta.w, data.meta.h);
        mapGenerator.GenerateExplicit("LoadNow()");

        if (torchPlacer) torchPlacer.ClearAllTorchesRuntime();

        foreach (var a in data.ground.air)
            groundTilemap.SetTile(new Vector3Int(a.x, a.y, 0), null);
        foreach (var ov in data.ground.ov)
            groundTilemap.SetTile(new Vector3Int(ov.x, ov.y, 0), tileRegistry.GetTile(ov.id));
        foreach (var ov in data.background.ov)
        {
            var p = new Vector3Int(ov.x, ov.y, 0);
            backgroundTilemap.SetTile(p, ov.id < 0 ? null : tileRegistry.GetTile(ov.id));
        }
        if (torchPlacer)
            foreach (var t in data.torches)
                torchPlacer.SpawnTorchAtCell(new Vector3Int(t.x, t.y, 0), fromLoad: true);

        // === Player ===
        if (playerWallet) playerWallet.AddGold(data.player.gold - playerWallet.Gold);
        if (torchInventory) { torchInventory.count = data.player.torch; torchInventory.SetPlacingMode(false); }

        if (playerTransform && data.player.hasPos)
        {
            var rb = playerTransform.GetComponent<Rigidbody2D>();
            if (rb) { rb.simulated = false; rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; }
            playerTransform.position = new Vector3(data.player.px, data.player.py, playerTransform.position.z);
            Physics2D.SyncTransforms();
            if (rb) rb.simulated = true;
        }

        // Inventory restore
        if (data.player.inventory != null && data.player.inventory.Count > 0)
        {
            if (playerInventory && playerInventory.Inventory != null)
            {
                var inv = playerInventory.Inventory;
                for (int i = 0; i < inv.Slots.Count; i++) inv.Slots[i].Clear();

                foreach (var s in data.player.inventory)
                {
                    var def = ItemDatabase.I?.Get(s.itemId);
                    if (def != null) inv.Add(def, s.amt);
                    else Debug.LogWarning($"[Load] Unknown itemId={s.itemId}");
                }

                inv.NotifyChanged();
                Debug.Log($"[Load] Inventory restored now: {data.player.inventory.Count} slots");
            }
            else
            {
                TryRestoreInventoryNowOrLater(data.player.inventory);
            }
        }

        // === Pickaxe restore (cuối cùng) ===
        var axe = PickaxeService.Instance;
        if (axe && data.player.pickaxeId > 0 && axe.database)
        {
            var def = axe.database.GetById(data.player.pickaxeId);
            if (def)
            {
                axe.ApplyFromSave(def, data.player.pickaxeDurability);
                Debug.Log($"[Load] Pickaxe {def.displayName} dur={data.player.pickaxeDurability}");
            }
            else Debug.LogWarning($"[Load] Unknown pickaxeId={data.player.pickaxeId}");
        }
        else
        {
            Debug.Log("[Load] No pickaxe to restore (id<=0 or service/db missing).");
        }

        Debug.Log($"[Load] Applied save.");
    }

    void TryRestoreInventoryNowOrLater(List<SaveInvSlot> src)
    {
        if (src == null) return;

        if (playerInventory && playerInventory.Inventory != null)
        {
            ApplyInventoryList(playerInventory.Inventory, src);
            return;
        }

        _pendingInv = new List<SaveInvSlot>(src);

        var pi = playerInventory ? playerInventory : FindObjectOfType<PlayerInventory>();
        if (pi != null)
        {
            pi.OnInventoryReady -= HandlePIReady_RestoreInv;
            pi.OnInventoryReady += HandlePIReady_RestoreInv;
            Debug.Log("[Load] Inventory not ready, defer restore until OnInventoryReady.");
        }
    }

    void HandlePIReady_RestoreInv(Inventory inv)
    {
        if (_pendingInv == null || inv == null) return;
        ApplyInventoryList(inv, _pendingInv);
        _pendingInv = null;

        if (playerInventory) playerInventory.OnInventoryReady -= HandlePIReady_RestoreInv;
    }

    void ApplyInventoryList(Inventory inv, List<SaveInvSlot> list)
    {
        for (int i = 0; i < inv.Slots.Count; i++) inv.Slots[i].Clear();

        foreach (var s in list)
        {
            var def = ItemDatabase.I?.Get(s.itemId);
            if (def != null) inv.Add(def, s.amt);
            else Debug.LogWarning($"[Load] Unknown itemId={s.itemId}");
        }

        inv.NotifyChanged();
        Debug.Log($"[Load] Inventory restored: {list.Count} slots");
    }
}
