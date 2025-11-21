using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

public class LootSystem : MonoBehaviour
{
    public static LootSystem I;

    [Header("Refs")]
    public TileToBlockMap tileBlockMap;   // Tra tile -> BlockType (có danh sách drops)
    public ItemPickup pickupPrefab;       // Prefab item rơi (ItemPickup + Rigidbody2D + Trigger)
    public Transform dropParent;          // (tuỳ chọn) Parent để gọn Hierarchy

    [Header("Spawn Tuning")]
    [Tooltip("Bán kính tán xạ vị trí spawn quanh tâm ô.")]
    public float scatterRadius = 0.15f;

    [Tooltip("Biên lực nảy ban đầu (Impulse).")]
    public Vector2 impulseRange = new Vector2(2f, 3.5f);

    [Tooltip("Thiên vị hướng lên. 0.0 = có thể hoàn toàn ngang, 0.75 = thiên nhiều lên trên.")]
    [Range(0f, 1f)] public float upwardBias = 0.75f;

    [Tooltip("Tự huỷ pickup sau X giây (<=0 = không huỷ). Nếu dùng pooling, mục này sẽ trả về pool thay vì Destroy.")]
    public float despawnAfterSeconds = -1f;

    [Header("Pooling")]
    [Tooltip("Bật pooling để tránh Instantiate/Destroy gây khựng.")]
    public bool enablePooling = true;

    [Tooltip("Số lượng prewarm cho pool (tạo sẵn ngay khi chạy).")]
    [Min(0)] public int prewarmCount = 16;

    [Tooltip("Giới hạn kích thước pool (0 = không giới hạn).")]
    [Min(0)] public int maxPoolSize = 256;

    // ——— Internal ———
    readonly Stack<ItemPickup> pool = new Stack<ItemPickup>(256);
    int totalCreated = 0;
    WaitForSeconds cachedDespawnWait;

    public bool SupportsPooling => enablePooling;

    void Awake()
    {
        I = this;
        if (despawnAfterSeconds > 0f) cachedDespawnWait = new WaitForSeconds(despawnAfterSeconds);

        if (enablePooling && pickupPrefab)
        {
            Prewarm(prewarmCount);
        }
    }

    // ===================== PUBLIC API =====================

    /// Gọi khi phá 1 ô tile: đọc bảng drop của Block và spawn các ItemPickup theo tỉ lệ.
    public void SpawnLoot(TileBase tile, Vector3 worldPos)
    {
        if (!pickupPrefab) return;

        var block = tileBlockMap ? tileBlockMap.Get(tile) : null;
        if (!block || block.drops == null) return;

        foreach (var d in block.drops)
        {
            if (!d.item) continue;
            if (Random.value > d.chance) continue;

            int amt = Random.Range(d.min, d.max + 1);
            SpawnItem(d.item, amt, worldPos);               // tương thích cũ
        }
    }

    /// Overload: nếu đã có BlockType sẵn (không qua Tile).
    public void SpawnLoot(BlockType block, Vector3 worldPos)
    {
        if (!pickupPrefab || block == null || block.drops == null) return;

        foreach (var d in block.drops)
        {
            if (!d.item) continue;
            if (Random.value > d.chance) continue;

            int amt = Random.Range(d.min, d.max + 1);
            SpawnItem(d.item, amt, worldPos);               // tương thích cũ
        }
    }

    /// Spawn trực tiếp 1 loại item với số lượng amount tại vị trí centerPos.
    /// Tự tách theo maxStack của item (99, v.v.) thành nhiều pickup nếu cần.
    /// Spawn trực tiếp 1 loại item với số lượng amount tại vị trí centerPos.
    /// SỬA ĐỔI: Spawn từng cục riêng lẻ thay vì gộp lại.
    public void SpawnItem(ItemDefinition item, int amount, Vector3 centerPos)
    {
        if (!pickupPrefab || !item || amount <= 0) return;

        // Xóa bỏ logic check maxStack để tránh việc gộp item
        // int max = Mathf.Max(1, item.maxStack); // <--- Dòng cũ gây ra vấn đề gộp

        // Vòng lặp sẽ chạy cho đến khi hết số lượng amount
        while (amount > 0)
        {
            // FIX: Luôn đặt batch = 1 để mỗi GameObject bắn ra chỉ đại diện cho 1 item
            int batch = 1; 
            
            amount -= batch;

            // --- Phần spawn giữ nguyên ---
            Vector3 pos = centerPos + (Vector3)(Random.insideUnitCircle * scatterRadius);
            var p = enablePooling ? GetFromPool() : Instantiate(pickupPrefab, pos, Quaternion.identity, dropParent);

            // đặt vị trí/trạng thái
            p.transform.SetPositionAndRotation(pos, Quaternion.identity);
            if (dropParent && p.transform.parent != dropParent) p.transform.SetParent(dropParent, false);

            p.gameObject.SetActive(true);
            
            // Khởi tạo pickup với số lượng là 1 (batch)
            p.Init(item, batch);

            var rb = p.GetComponent<Rigidbody2D>();
            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                // Random hướng nảy để các cục item bay túa ra các hướng khác nhau
                Vector2 dir = new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(upwardBias, 1f)).normalized;
                rb.AddForce(dir * Random.Range(impulseRange.x, impulseRange.y), ForceMode2D.Impulse);
            }

            if (despawnAfterSeconds > 0f)
            {
                if (enablePooling) StartCoroutine(DespawnAfterDelay(p));
                else Destroy(p.gameObject, despawnAfterSeconds);
            }
        }
    }

    /// Bản dùng pooling trực tiếp (để code bên ngoài gọi, nếu muốn): giống SpawnLoot nhưng ưu tiên pool.
    public void SpawnLootPooled(TileBase tile, Vector3 worldPos)
    {
        if (!enablePooling) { SpawnLoot(tile, worldPos); return; }
        SpawnLoot(tile, worldPos); // SpawnItem bên trong đã dùng pool khi enablePooling = true
    }

    /// Khi player nhặt item, hãy gọi hàm này thay vì Destroy để trả về pool (nếu enablePooling).
    public void Despawn(ItemPickup pickup)
    {
        if (!pickup) return;

        if (enablePooling)
        {
            // reset nhanh trạng thái cơ bản để tái sử dụng sạch
            var rb = pickup.GetComponent<Rigidbody2D>();
            if (rb)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            pickup.gameObject.SetActive(false);

            // Giới hạn pool
            if (maxPoolSize > 0 && pool.Count >= maxPoolSize)
            {
                Destroy(pickup.gameObject);
                return;
            }
            pool.Push(pickup);
        }
        else
        {
            Destroy(pickup.gameObject);
        }
    }

    // ===================== INTERNAL POOLING =====================

    void Prewarm(int count)
    {
        if (count <= 0 || !pickupPrefab) return;
        for (int i = 0; i < count; i++)
        {
            var p = Instantiate(pickupPrefab, Vector3.one * 99999f, Quaternion.identity, dropParent);
            p.gameObject.SetActive(false);
            pool.Push(p);
            totalCreated++;
        }
    }

    ItemPickup GetFromPool()
    {
        if (!enablePooling || !pickupPrefab)
            return Instantiate(pickupPrefab, Vector3.zero, Quaternion.identity, dropParent);

        if (pool.Count > 0)
            return pool.Pop();

        // hết pool -> tạo mới (tôn trọng maxPoolSize ≈ tổng active + free)
        if (maxPoolSize > 0 && totalCreated >= maxPoolSize)
        {
            // quá giới hạn -> lấy tạm Instantiate (fallback) để không block gameplay
            return Instantiate(pickupPrefab, Vector3.zero, Quaternion.identity, dropParent);
        }

        totalCreated++;
        var p = Instantiate(pickupPrefab, Vector3.zero, Quaternion.identity, dropParent);
        p.gameObject.SetActive(false);
        return p;
    }

    IEnumerator DespawnAfterDelay(ItemPickup p)
    {
        yield return cachedDespawnWait ?? new WaitForSeconds(despawnAfterSeconds);
        Despawn(p);
    }
    
}
