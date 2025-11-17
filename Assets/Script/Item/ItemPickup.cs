using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ItemPickup : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    public ItemDefinition item;
    public int amount = 1;

    Rigidbody2D rb;
    Collider2D col;

    bool picking;               // đang xử lý nhặt
    bool allowPickup;           // cho phép nhặt (trễ 1 nhịp tránh trigger sớm)
    int lastPickFrame = -1;     // chống spam trong cùng frame

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (col) col.isTrigger = true;
    }

    public void Init(ItemDefinition def, int amt)
    {
        item = def;
        amount = Mathf.Max(1, amt);

        if (spriteRenderer && def) spriteRenderer.sprite = def.icon;

        if (rb)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            Vector2 dir = new Vector2(Random.Range(-0.5f, 0.5f), 1f).normalized;
            rb.AddForce(dir * Random.Range(2f, 3.5f), ForceMode2D.Impulse);
        }

        if (col)
        {
            col.enabled = true;     // quan trọng khi dùng pool
            col.isTrigger = true;
        }

        picking = false;
        allowPickup = false;
        lastPickFrame = -1;

        // Cho qua 1 FixedUpdate để tránh case spawn-đè-lên-player không có Enter
        StopAllCoroutines();
        StartCoroutine(EnablePickupNextFixed());
    }

    System.Collections.IEnumerator EnablePickupNextFixed()
    {
        yield return new WaitForFixedUpdate();
        allowPickup = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryPickup(other); // xử lý ngay khi có Enter
    }

    void OnTriggerStay2D(Collider2D other)
    {
        // nếu đang overlap mà không có Enter (case enable collider trong overlap) thì Stay sẽ xử lý
        TryPickup(other);
    }

    void TryPickup(Collider2D other)
    {
        if (!allowPickup) return;                   // chưa cho nhặt (vừa spawn)
        if (picking) return;                        // đang xử lý nhặt
        if (Time.frameCount == lastPickFrame) return; // chống gọi 2 lần cùng frame
        if (!other || !other.CompareTag("Player")) return;
        if (!item || amount <= 0) return;

        var pi  = PlayerInventory.Instance ?? other.GetComponentInParent<PlayerInventory>();
        var inv = pi ? pi.Inventory : null;
        if (inv == null) return;

        lastPickFrame = Time.frameCount;
        picking = true;
        if (col) col.enabled = false; // tránh Enter/Stay lặp khi đang add

        int leftover = inv.Add(item, amount);

        if (leftover <= 0)
        {
            // nhặt hết → despawn/pool
            if (LootSystem.I && LootSystem.I.SupportsPooling) LootSystem.I.Despawn(this);
            else Destroy(gameObject);
        }
        else
        {
            // nhặt một phần (túi đầy) → bật lại collider để nhặt tiếp
            amount = leftover;
            picking = false;
            if (col) col.enabled = true;
        }
    }
}
