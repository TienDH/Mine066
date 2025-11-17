using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SaveSlotItem : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI titleText; // hiện "Save X"
    public Button greenButton;        // Play/New (không có label)
    public Button redButton;          // Delete   (không có label)

    int slotIndex;                    // 1..3
    SimpleSaveSlotsUI owner;          // để gọi Refresh/OnDeleted

    public void Setup(int slot, SimpleSaveSlotsUI ownerUI)
    {
        slotIndex = slot;
        owner = ownerUI;

        if (titleText) titleText.text = $"Save {slotIndex}";

        bool exists = SaveManager.SlotExists(slotIndex);

        greenButton.onClick.RemoveAllListeners();
        redButton.onClick.RemoveAllListeners();

        if (exists)
        {
            // Xanh = Play (Load)
            greenButton.onClick.AddListener(() => SaveManager.Instance.LoadGameInSlot(slotIndex));
            // Đỏ = Delete
            redButton.onClick.AddListener(DeleteThis);
            redButton.interactable = true;
        }
        else
        {
            // Xanh = New (tạo save mới & vào Game)
            greenButton.onClick.AddListener(() => SaveManager.Instance.NewGameInSlot(slotIndex));
            // Chưa có file thì vẫn cho bấm Đỏ để ẩn panel nếu muốn (tuỳ thích)
            redButton.onClick.AddListener(HideWithoutFile);
            redButton.interactable = true; // hoặc false nếu muốn khóa
        }
    }

    void DeleteThis()
    {
        SaveManager.Instance.DeleteSlot(slotIndex);
        owner?.OnDeleted(slotIndex);
    }

    void HideWithoutFile()
    {
        // Không xóa gì, chỉ ẩn panel và show lại nút +
        owner?.OnDeleted(slotIndex);
    }
}
