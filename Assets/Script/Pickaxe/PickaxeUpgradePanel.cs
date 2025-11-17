// PickaxeUpgradePanel.cs
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PickaxeUpgradePanel : MonoBehaviour
{
    [Header("UI")]
    public Image icon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI powerText;
    public TextMeshProUGUI duraText;

    [Header("Repair")]
    public Button repairFullBtn;
    public TextMeshProUGUI repairFullCostText;

    [Header("Upgrade")]
    public Button upgradeBtn;
    public TextMeshProUGUI upgradeCostText;

    // cache to avoid repeated RemoveAllListeners unnecessarily
    bool listenersBound = false;

    void OnEnable()
    {
        BindStatic();
        TrySubscribeWallet();
        var svc = PickaxeService.Instance;
        if (svc != null)
        {
            svc.OnDurabilityChanged += OnDurabilityChanged;
            svc.OnPickaxeChanged += OnPickaxeChanged;
        }
    }

    void OnDisable()
    {
        UnsubscribeWallet();
        var svc = PickaxeService.Instance;
        if (svc != null)
        {
            svc.OnDurabilityChanged -= OnDurabilityChanged;
            svc.OnPickaxeChanged -= OnPickaxeChanged;
        }
    }

    void BindStatic()
    {
        // Bind display static data and button callbacks (only once)
        var svc = PickaxeService.Instance;
        if (!svc || !svc.CurrentDef) return;

        var def = svc.CurrentDef;

        if (icon) icon.sprite = def.icon;
        if (nameText) nameText.text = def.displayName;
        if (powerText) powerText.text = $"Power: {def.basePower:0.##}x";
        if (duraText) duraText.text = $"Durability: {svc.CurDurability}/{svc.MaxDurability}";

        // Repair full
        int missing = svc.MaxDurability - svc.CurDurability;
        int fullCost = def.repairFullCost;
        if (repairFullCostText) repairFullCostText.text = $"{fullCost}";

        if (!listenersBound)
        {
            if (repairFullBtn)
            {
                repairFullBtn.onClick.RemoveAllListeners();
                repairFullBtn.onClick.AddListener(() => {
                    if (PickaxeService.Instance != null && PickaxeService.Instance.RepairFull())
                    {
                        // optional: WorldSaveSystem.Instance?.SaveNow();
                    }
                    // do not rebind static listeners here; just refresh states
                    RefreshAffordability();
                });
            }

            if (upgradeBtn)
            {
                upgradeBtn.onClick.RemoveAllListeners();
                upgradeBtn.onClick.AddListener(() => {
                    if (PickaxeService.Instance != null && PickaxeService.Instance.TryUpgrade())
                    {
                        // optional: WorldSaveSystem.Instance?.SaveNow();
                    }
                    // refresh after upgrade
                    RefreshAll(); // pickaxe changed -> update UI
                });
            }

            listenersBound = true;
        }

        // Set cost text for upgrade (depends on current def)
        var next = svc.GetNextTierDef();
        if (next)
        {
            if (upgradeCostText) upgradeCostText.text = $"{def.upgradeCost}";
        }
        else
        {
            if (upgradeCostText) upgradeCostText.text = "-";
        }

        // Finally refresh interactables based on current wallet
        RefreshAffordability();
    }

    // Refresh everything when pickaxe changed (icon/name/power/costs/dura)
    void RefreshAll()
    {
        // Rebind static content (it's safe: BindStatic checks svc and def)
        BindStatic();
    }

    // Only update button interactability and dynamic texts (cheap)
    void RefreshAffordability()
    {
        var svc = PickaxeService.Instance;
        if (svc == null || svc.CurrentDef == null) return;

        var def = svc.CurrentDef;

        int missing = svc.MaxDurability - svc.CurDurability;
        int fullCost = def.repairFullCost;

        bool canAffordFull = CanAfford(fullCost);
        if (repairFullBtn)
        {
            repairFullBtn.interactable = missing > 0 && canAffordFull;
        }

        var next = svc.GetNextTierDef();
        if (upgradeBtn)
        {
            if (next)
            {
                upgradeBtn.interactable = CanAfford(def.upgradeCost);
            }
            else
            {
                upgradeBtn.interactable = false;
            }
        }
    }

    bool CanAfford(int cost) =>
        PlayerWallet.Instance != null && PlayerWallet.Instance.Gold >= cost;

    void OnDurabilityChanged(int cur, int max)
    {
        if (duraText) duraText.text = $"Durability: {cur}/{max}";
        RefreshAffordability();
    }

    void OnPickaxeChanged(PickaxeDefinition _)
    {
        // pickaxe changed -> re-bind static content (costs, icon, etc.)
        RefreshAll();
    }

    // Wallet subscription helpers
    void TrySubscribeWallet()
    {
        if (PlayerWallet.Instance != null)
        {
            PlayerWallet.Instance.OnGoldChanged -= HandleGoldChanged; // safe unsubscribe to avoid double
            PlayerWallet.Instance.OnGoldChanged += HandleGoldChanged;
        }
        else
        {
            // Wallet may be created later; try again next frame
            StartCoroutine(Co_WaitForWallet());
        }
    }

    void UnsubscribeWallet()
    {
        if (PlayerWallet.Instance != null)
            PlayerWallet.Instance.OnGoldChanged -= HandleGoldChanged;
        StopCoroutineSafely(Co_WaitForWallet());
    }

    IEnumerator Co_WaitForWallet()
    {
        // wait up to a few frames for wallet to appear
        int tries = 0;
        while (PlayerWallet.Instance == null && tries < 10)
        {
            tries++;
            yield return null;
        }
        if (PlayerWallet.Instance != null)
            PlayerWallet.Instance.OnGoldChanged += HandleGoldChanged;

        yield break;
    }

    void StopCoroutineSafely(IEnumerator coro)
    {
        // Since we start Co_WaitForWallet without storing the handle, call StopAllCoroutines is too broad.
        // But here we only started a short-lived coroutine; it's okay to call StopCoroutine with method name.
        StopCoroutine(nameof(Co_WaitForWallet));
    }

    void HandleGoldChanged(int oldAmount, int newAmount)
    {
        // respond lightly — only refresh affordabilities
        RefreshAffordability();
    }
}
