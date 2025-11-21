using UnityEngine;
using UnityEngine.UI;

public class OnOff : MonoBehaviour
{
    bool is_On = false;

    [Header("UI")]
    // Panel chính là object chứa script này ( thường là same GameObject )
    // Overlay full-screen (click vào overlay -> đóng panel)
    public GameObject overlay;
    public bool autoHookOverlay = true; // tự hook Button trên overlay nếu có

    // Nếu bạn vẫn muốn một nút close nhỏ bên trong panel, bạn có thể gán nó vào đây (optional)
    public Button internalCloseButton;

    void Awake()
    {
        // Nếu auto hook overlay: tìm Button component trên overlay và hook ClosePanel
        if (autoHookOverlay && overlay != null)
        {
            Button b = overlay.GetComponent<Button>();
            if (b != null)
            {
                // chỉ add listener ClosePanel (không RemoveAllListeners để tránh xóa listener khác)
                b.onClick.AddListener(ClosePanel);
            }
        }

        if (internalCloseButton != null)
        {
            internalCloseButton.onClick.RemoveListener(ClosePanel);
            internalCloseButton.onClick.AddListener(ClosePanel);
        }

        // Khi bắt đầu, đảm bảo panel (this.gameObject) là đóng (tuỳ bạn)
        // Không tắt `this.gameObject` ở Awake nếu bạn muốn quản lý bên ngoài.
        if (overlay != null)
            overlay.SetActive(false);
    }

    // Gọi để bật/tắt UI (ví dụ gắn vào Button.onClick)
    public void Toggle_UI()
    {
        if (!is_On)
            OpenPanel();
        else
            ClosePanel();
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
        is_On = true;
        if (overlay != null) overlay.SetActive(true);
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
        is_On = false;
        if (overlay != null) overlay.SetActive(false);
    }
}
