using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class ShopItemUI : MonoBehaviour
{
    [Header("UI")]
    public Image icon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI amountText;
    public TextMeshProUGUI priceText;
    public Button sellButton;

    [Header("Hold-to-Sell")]
    public float holdDuration = 0.3f;  // Hold time before auto-sell kicks in
    public float sellInterval = 0.1f;  // Interval between each auto-sell

    private ItemStack stack;
    private ShopPanel owner;
    
    private bool isSellButtonHeld = false;
    private float holdTime = 0f;
    private float lastSellTime = 0f;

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
        isSellButtonHeld = false;
        holdTime = 0f;
        lastSellTime = 0f;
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

    void Update()
    {
        // Check if sell button is being held
        if (sellButton != null && EventSystem.current != null)
        {
            PointerEventData pointerData = new PointerEventData(EventSystem.current);
            pointerData.position = Input.mousePosition;
            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);

            bool isPointerOverButton = false;
            foreach (var result in results)
            {
                if (result.gameObject == sellButton.gameObject || result.gameObject.transform.IsChildOf(sellButton.transform))
                {
                    isPointerOverButton = true;
                    break;
                }
            }

            // Update hold state
            if (isPointerOverButton && Input.GetMouseButton(0))
            {
                if (!isSellButtonHeld)
                {
                    isSellButtonHeld = true;
                    holdTime = 0f;
                    lastSellTime = 0f;
                }

                holdTime += Time.deltaTime;

                // After hold duration, sell continuously at intervals
                if (holdTime >= holdDuration)
                {
                    lastSellTime += Time.deltaTime;
                    if (lastSellTime >= sellInterval)
                    {
                        SellOne();
                        lastSellTime = 0f;
                    }
                }
            }
            else
            {
                if (isSellButtonHeld)
                {
                    isSellButtonHeld = false;
                    holdTime = 0f;
                    lastSellTime = 0f;
                }
            }
        }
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
