using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemUI : MonoBehaviour
{
    [Header("UI")]
    public Image icon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI amountText;
    public TextMeshProUGUI priceText;
    public Button sellButton;

    private ItemStack stack;
    private ShopPanel owner;

    public void Bind(ItemStack s, ShopPanel panel)
    {
        stack = s;
        owner = panel;

        if (sellButton)
        {
            sellButton.onClick.RemoveAllListeners();
            sellButton.onClick.AddListener(SellOne);
        }
        Refresh();
    }

    public void Clear()
    {
        stack = null;
        if (icon) { icon.enabled = false; icon.sprite = null; }
        if (nameText) nameText.text = "";
        if (amountText) amountText.text = "";
        if (priceText) priceText.text = "";
        if (sellButton) sellButton.interactable = false;
    }

    void Refresh()
    {
        if (stack == null || stack.IsEmpty || stack.item == null) { Clear(); return; }

        if (icon) { icon.enabled = true; icon.sprite = stack.item.icon; }
        if (nameText) nameText.text = stack.item.displayName;
        if (amountText) amountText.text = $"{stack.amount}";
        if (priceText) priceText.text = $"{stack.item.sellPrice}";
        if (sellButton) sellButton.interactable = stack.item.sellPrice > 0;
    }

    void SellOne()
    {
        if (stack == null || stack.IsEmpty || stack.item == null) return;

        // Nhận vàng
        PlayerWallet.Instance?.AddGold(stack.item.sellPrice);

        // Trừ số lượng
        stack.amount -= 1;
        if (stack.amount <= 0) stack.Clear();

        // Báo Inventory thay đổi để mọi UI khác (InventoryUI) cập nhật
        var pi = PlayerInventory.Instance ?? FindFirstObjectByType<PlayerInventory>();
        if (pi && pi.Inventory != null)
            pi.Inventory.NotifyChanged();

        // Cập nhật Shop (lọc/nén lại danh sách)
        owner?.SoftRefreshAll();
    }
}
