using UnityEngine;
using UnityEngine.EventSystems;

public class SimpleJoystickMinimal : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform background;   // vòng tròn lớn (pivot = 0.5,0.5)
    public RectTransform handle;       // nút nhỏ
    public float radius = 60f;         // bán kính kéo (pixel)
    [Range(0f, 1f)] public float deadZone = 0.1f;

    public Vector2 Direction { get; private set; }
    public float Horizontal => Direction.x;
    public float Vertical => Direction.y;

    Canvas _canvas;
    Camera _cam;

    void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        _cam = (_canvas && _canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? _canvas.worldCamera : null;
        if (!background || !handle) Debug.LogWarning("Assign background & handle.");
        handle.anchoredPosition = Vector2.zero;
        Direction = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData e) => OnDrag(e);

    public void OnDrag(PointerEventData e)
    {
        if (!background || !handle) return;

        // tọa độ local trong rect nền (0,0 là tâm khi pivot=0.5,0.5)
        RectTransformUtility.ScreenPointToLocalPointInRectangle(background, e.position, _cam, out var local);
        var clamped = Vector2.ClampMagnitude(local, radius);
        handle.anchoredPosition = clamped;

        var v = clamped / Mathf.Max(1f, radius); // [-1..1]
        Direction = (v.magnitude < deadZone) ? Vector2.zero : v;
    }

    public void OnPointerUp(PointerEventData e)
    {
        handle.anchoredPosition = Vector2.zero;
        Direction = Vector2.zero;
    }
}
