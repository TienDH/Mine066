using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TorchButtonUI : MonoBehaviour
{
    public Button button;
    public Image highlight;
    public TextMeshProUGUI countText;
    TorchInventory inv;

    void Start()
    {
        inv = TorchInventory.Instance;
        if (inv == null) { Debug.LogError("TorchInventory missing!"); return; }

        inv.OnChanged += Refresh;
        button.onClick.AddListener(OnClick);
        Refresh();
    }

    void OnClick()
    {
        bool next = !inv.isPlacingMode;
        inv.SetPlacingMode(next);
    }

    void Refresh()
    {
        if (inv == null) return;
        countText.text = $"x{inv.count}";
        highlight.enabled = inv.isPlacingMode;
        button.interactable = inv.count > 0;
    }
}
