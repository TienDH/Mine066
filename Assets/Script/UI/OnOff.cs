using UnityEngine;
using UnityEngine.EventSystems;

public class OnOff : MonoBehaviour
{
    private bool is_On = false;

    [Header("Tuỳ chọn")]
    public bool closeOnClickOutside = true; // Đóng panel khi click ra ngoài

    // Gọi để bật/tắt UI (ví dụ gắn vào Button.onClick)
    public void Toggle_UI()
    {
        if (!is_On)
        {
            gameObject.SetActive(true);
            is_On = true;
        }
        else
        {
            gameObject.SetActive(false);
            is_On = false;
        }
    }

    void Update()
    {
        if (!closeOnClickOutside) return;
        if (!is_On) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (!IsPointerOverUIElementUnderPanel(gameObject))
            {
                // Click bên ngoài panel -> đóng
                gameObject.SetActive(false);
                is_On = false;
            }
        }
    }

    // Kiểm tra con trỏ hiện tại có nằm trên UI element thuộc panel này không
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
            if (result.gameObject.transform.IsChildOf(panelObj.transform) || result.gameObject == panelObj)
                return true;
        }

        return false;
    }
}
