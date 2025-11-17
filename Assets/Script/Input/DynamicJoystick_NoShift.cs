using UnityEngine;
using UnityEngine.EventSystems;

public class DynamicJoystick_NoShift : Joystick
{
    [Header("Popup options")]
    [Tooltip("Bật ở vị trí chạm (true) hay ở vị trí mặc định của joystick (false).")]
    public bool spawnAtTouch = true;

    private Vector2 initialBGPos;

    protected override void Start()
    {
        base.Start();
        initialBGPos = background.anchoredPosition; // lưu vị trí mặc định
        background.gameObject.SetActive(false);     // ẩn khi chưa chạm
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        // Bật joystick: hoặc ngay tại vị trí chạm, hoặc ở vị trí mặc định
        background.anchoredPosition = spawnAtTouch
            ? ScreenPointToAnchoredPosition(eventData.position)
            : initialBGPos;

        background.gameObject.SetActive(true);
        base.OnPointerDown(eventData);
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        background.gameObject.SetActive(false); // ẩn khi thả tay
        base.OnPointerUp(eventData);
    }

    // KHÔNG đẩy background theo handle nữa
    protected override void HandleInput(float magnitude, Vector2 normalised, Vector2 radius, Camera cam)
    {
        // Chỉ để Joystick gốc xử lý input & handle, không cập nhật background
        base.HandleInput(magnitude, normalised, radius, cam);
    }
}
