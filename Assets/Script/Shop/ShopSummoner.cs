using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ShopSummoner : MonoBehaviour
{
    [Header("Refs")]
    public Transform player;
    public GameObject shopPanel;                 // panel Shop chính
    public ShopSummonConfig config;
    public UnityEngine.Tilemaps.Tilemap tilemapForDepth;
    public TextMeshProUGUI costText;
    public SummonSpirit spiritPrefab;

    [Header("Tuỳ chọn - overlay thay cho close button")]
    public GameObject overlay; // overlay full-screen (click vào overlay -> đóng shop)
    public bool autoHookOverlay = true; // tự gắn listener nếu overlay có Button
    public bool showOverlayOnlyWhenOpen = true; // ẩn overlay khi shop đóng

    [Header("Depth Setup")]
    public float groundY;
    public float tileSize = 1f;

    [Header("Spirit Spawn")]
    public Vector2 landOffsetFromPlayer = new(0.7f, 1.1f);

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

        // Auto-hook overlay Button
        if (autoHookOverlay && overlay != null)
        {
            Button b = overlay.GetComponent<Button>();
            if (b != null)
            {
                // đảm bảo không xóa listener khác; chỉ add CloseShopPanel
                b.onClick.RemoveListener(CloseShopPanel);
                b.onClick.AddListener(CloseShopPanel);
            }
        }

        if (showOverlayOnlyWhenOpen && overlay != null)
        {
            overlay.SetActive(false);
        }
    }

    void Update()
    {
        TrackMaxDepth();
        RefreshCostUI();
    }

    // BUTTON CLICK: nút "mở shop" nên gắn vào hàm này (CallSpiritOrToggle)
    public void CallSpiritOrToggle()
    {
        if (!shopPanel) return;

        bool opening = !shopPanel.activeSelf;

        if (opening)
        {
            int cost = GetCurrentCost();

            // nếu ko đủ tiền -> báo và KHÔNG open
            if (!(PlayerWallet.Instance && PlayerWallet.Instance.Gold >= cost))
            {
                if (costText) costText.color = Color.red;
                return;
            }

            // trừ tiền
            PlayerWallet.Instance.AddGold(-cost);

            // Gọi tinh linh → khi “hạ cánh” mới mở panel
            Vector3 landPos = player ? player.position + (Vector3)landOffsetFromPlayer : transform.position;
            SpawnSpiritThenOpen(landPos);

            if (showOverlayOnlyWhenOpen && overlay != null)
                overlay.SetActive(true);
        }
        else
        {
            // toggle: nếu panel đang mở và bấm lại -> đóng (không trừ tiền, không spawn)
            CloseShopPanel();
        }
    }

    // Đóng panel shop và xử lý tinh linh
    public void CloseShopPanel()
    {
        if (shopPanel) shopPanel.SetActive(false);
        if (_activeSpirit) _activeSpirit.Despawn();
        if (showOverlayOnlyWhenOpen && overlay != null)
            overlay.SetActive(false);
    }

    void SpawnSpiritThenOpen(Vector3 landPos)
    {
        if (!spiritPrefab) { shopPanel.SetActive(true); return; } // fallback

        if (_activeSpirit) Destroy(_activeSpirit.gameObject);
        _activeSpirit = Instantiate(spiritPrefab, landPos, Quaternion.identity);
        _activeSpirit.Play(landPos, () =>
        {
            if (shopPanel) shopPanel.SetActive(true);
            if (showOverlayOnlyWhenOpen && overlay != null)
                overlay.SetActive(true);
        });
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
        float depth = (groundY - player.position.y);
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
