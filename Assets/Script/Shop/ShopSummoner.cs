using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class ShopSummoner : MonoBehaviour
{
    [Header("Refs")]
    public Transform player;
    public GameObject shopPanel;                 // panel Shop hiện có (giữ nguyên logic)
    public ShopSummonConfig config;
    public UnityEngine.Tilemaps.Tilemap tilemapForDepth;
    public TextMeshProUGUI costText;             // text giá trên nút (cập nhật liên tục)
    public SummonSpirit spiritPrefab;            // ⬅️ KÉO prefab GhostSpirit vào đây
    
    [Header("Tuỳ chọn")]
    public bool closeOnClickOutside = true; // Đóng panel khi click ra ngoài

    [Header("Depth Setup")]
    public float groundY;
    public float tileSize = 1f;

    [Header("Spirit Spawn")]
    public Vector2 landOffsetFromPlayer = new(0.7f, 1.1f); // đáp bên trên/chéo phải người chơi

    int maxDepthTiles;
    int _lastShownCost = int.MinValue;
    int _lastDepthTiles = int.MinValue;

    SummonSpirit _activeSpirit;

    void Start()
    {
        if (!player) player = FindFirstObjectByType<TerrariaMiningController>()?.player;
        if (player) groundY = player.position.y;
        if (tilemapForDepth) tileSize = Mathf.Abs(tilemapForDepth.cellSize.y) > 0 ? Mathf.Abs(tilemapForDepth.cellSize.y) : 1f;

        ForceRefreshUI();
        if (shopPanel) shopPanel.SetActive(false);
    }

    void Update()
    {
        TrackMaxDepth();
        RefreshCostUI();

        // Nếu bật tuỳ chọn, đóng shop khi click ngoài panel
        if (closeOnClickOutside && shopPanel && shopPanel.activeSelf)
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (!IsPointerOverUIElementUnderPanel(shopPanel))
                {
                    CloseShopPanel();
                }
            }
        }
    }

    // BUTTON CLICK
    public void CallSpiritOrToggle()
    {
        if (!shopPanel) return;

        bool opening = !shopPanel.activeSelf;

        if (opening)
        {
            int cost = GetCurrentCost();
            if (!(PlayerWallet.Instance && PlayerWallet.Instance.Gold >= cost))
            {
                // Không đủ tiền → đổi màu text, rung nút tùy thích
                if (costText) costText.color = Color.red;
                return;
            }

            PlayerWallet.Instance.AddGold(-cost);

            // Gọi tinh linh → khi “hạ cánh” mới mở panel
            Vector3 landPos = player ? player.position + (Vector3)landOffsetFromPlayer : transform.position;
            SpawnSpiritThenOpen(landPos);
        }
        else
        {
            CloseShopPanel();
        }
    }

    // Đóng panel shop và xử lý tinh linh
    public void CloseShopPanel()
    {
        if (shopPanel) shopPanel.SetActive(false);
        if (_activeSpirit) _activeSpirit.Despawn();
    }

    void SpawnSpiritThenOpen(Vector3 landPos)
    {
        if (!spiritPrefab) { shopPanel.SetActive(true); return; } // fallback nếu quên gán prefab

        if (_activeSpirit) Destroy(_activeSpirit.gameObject);
        _activeSpirit = Instantiate(spiritPrefab, landPos, Quaternion.identity);
        _activeSpirit.Play(landPos, () =>
        {
            if (shopPanel) shopPanel.SetActive(true);
        });
    }

    // Kiểm tra liệu con trỏ hiện tại có đang nằm trên UI element thuộc panel không
    bool IsPointerOverUIElementUnderPanel(GameObject panelObj)
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventDataCurrentPosition = new PointerEventData(EventSystem.current);
        eventDataCurrentPosition.position = Input.mousePosition;

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventDataCurrentPosition, results);

        foreach (var result in results)
        {
            if (result.gameObject == null) continue;
            // Nếu object kết quả là panel hoặc con của panel thì coi là click bên trong
            if (result.gameObject.transform.IsChildOf(panelObj.transform) || result.gameObject == panelObj)
                return true;
        }

        return false;
    }

    // -------- Cost / Depth ----------
    public int GetCurrentCost()
    {
        if (!config) return 0;

        int depthTiles = GetDepthTiles();
        if (config.useMaxDepth) depthTiles = Mathf.Max(depthTiles, maxDepthTiles);

        int steps = Mathf.FloorToInt(depthTiles / Mathf.Max(1, config.stepTiles));
        long raw = (long)config.baseCost + (long)config.costPerStep * steps;

        int cost = (int)Mathf.Max(config.minCost, Mathf.Min(raw, config.maxCost > 0 ? config.maxCost : int.MaxValue));
        return Mathf.Max(0, cost);
    }

    int GetDepthTiles()
    {
        if (!player) return 0;
        float depth = (groundY - player.position.y); // xuống sâu → y giảm
        int tiles = Mathf.FloorToInt(depth / Mathf.Max(0.0001f, tileSize));
        return Mathf.Max(0, tiles);
    }

    void TrackMaxDepth()
    {
        if (!config || !config.useMaxDepth) return;
        int cur = GetDepthTiles();
        if (cur > maxDepthTiles) maxDepthTiles = cur;
    }

    // -------- UI ----------
    public void RefreshCostUI()
    {
        int curDepth = GetDepthTiles();
        int cost = GetCurrentCost();

        if (cost != _lastShownCost || curDepth != _lastDepthTiles)
        {
            if (costText)
            {
                costText.text = cost.ToString("#,0");
                // Nháy đỏ nếu không đủ vàng
                if (PlayerWallet.Instance)
                    costText.color = (PlayerWallet.Instance.Gold >= cost) ? Color.white : new Color(1f, 0.4f, 0.4f);
            }
            _lastShownCost = cost;
            _lastDepthTiles = curDepth;
        }
    }

    public void ForceRefreshUI()
    {
        _lastShownCost = int.MinValue;
        _lastDepthTiles = int.MinValue;
        RefreshCostUI();
    }
}
