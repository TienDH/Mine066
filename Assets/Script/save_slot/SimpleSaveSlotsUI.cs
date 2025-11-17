using UnityEngine;
using UnityEngine.UI;

public class SimpleSaveSlotsUI : MonoBehaviour
{
    [Header("Plus Buttons (size = 3)")]
    public Button[] plusButtons;      // Plus[0]=slot1, [1]=slot2, [2]=slot3

    [Header("Slot Panels (size = 3)")]
    public SaveSlotItem[] slotPanels; // panel có nút xanh/đỏ + title "Save X"

    void Start()
    {
        // Gắn callback cho 3 nút +
        for (int i = 0; i < 3; i++)
        {
            int slot = i + 1;
            int idx = i;
            plusButtons[idx].onClick.RemoveAllListeners();
            plusButtons[idx].onClick.AddListener(() => OnPlus(slot));
        }

        RefreshAll();
    }

    public void RefreshAll()
    {
        for (int i = 0; i < 3; i++)
        {
            int slot = i + 1;
            bool exists = SaveManager.SlotExists(slot);
            // Nếu có file → hiện panel, ẩn dấu +
            slotPanels[i].gameObject.SetActive(exists);
            plusButtons[i].gameObject.SetActive(!exists);

            slotPanels[i].Setup(slot, this); // truyền về parent để gọi RefreshAll sau delete
        }
    }

    void OnPlus(int slot)
    {
        int i = slot - 1;
        // Chỉ hiện panel (chưa tạo file). Nút xanh trong panel sẽ xử lý New/Play.
        slotPanels[i].gameObject.SetActive(true);
        plusButtons[i].gameObject.SetActive(false);
        slotPanels[i].Setup(slot, this);
    }

    // Được SaveSlotItem gọi sau khi Delete xong
    public void OnDeleted(int slot)
    {
        int i = slot - 1;
        slotPanels[i].gameObject.SetActive(false);
        plusButtons[i].gameObject.SetActive(true);
    }
}
