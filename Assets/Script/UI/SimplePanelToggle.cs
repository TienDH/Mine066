using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SimplePanelToggle : MonoBehaviour
{
    [Header("Panel cần mở/tắt")]
    public GameObject panel;

    [Header("Tuỳ chọn")]
    public bool hideOnStart = true;   // Ẩn panel khi bắt đầu
    public bool autoHookButton = true; // Tự gắn vào Button.onClick nếu có
    public bool closeOnClickOutside = true; // Đóng panel khi click ra ngoài

    void Awake()
    {
        if (panel && hideOnStart) panel.SetActive(false);

        if (autoHookButton)
        {
            var btn = GetComponent<Button>();
            if (btn) btn.onClick.AddListener(TogglePanel);
        }
    }

    void Update()
    {
        if (closeOnClickOutside && panel && panel.activeSelf)
        {
            // Kiểm tra nếu người dùng click chuột
            if (Input.GetMouseButtonDown(0))
            {
                // Kiểm tra xem click có trúng UI element nào không
                if (!IsPointerOverUIElement())
                {
                    ClosePanel();
                }
            }
        }
    }

    private bool IsPointerOverUIElement()
    {
        // Kiểm tra xem con trỏ có đang trỏ vào UI element nào không
        if (EventSystem.current == null) return false;

        PointerEventData eventDataCurrentPosition = new PointerEventData(EventSystem.current);
        eventDataCurrentPosition.position = Input.mousePosition;

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventDataCurrentPosition, results);

        foreach (RaycastResult result in results)
        {
            // Kiểm tra xem điểm click có thuộc panel của chúng ta không
            if (result.gameObject.transform.IsChildOf(panel.transform) || result.gameObject == panel)
            {
                return true;
            }
        }

        return false;
    }

    // Gọi trong Button.onClick hoặc gọi bằng code
    public void OpenPanel()
    {
        if (panel) panel.SetActive(true);
    }

    public void ClosePanel()
    {
        if (panel) panel.SetActive(false);
    }

    public void TogglePanel()
    {
        if (panel) panel.SetActive(!panel.activeSelf);
    }
}
