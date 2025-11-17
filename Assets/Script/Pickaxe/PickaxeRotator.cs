using UnityEngine;

public class PickaxeRotator : MonoBehaviour
{
    public SimpleJoystickMinimal joystick;
    public Transform handPoint;
    public float radius = 0.2f;
    public float deadZone = 0.15f;

    public Vector2 CurrentAimDir { get; private set; } = Vector2.zero;
    public int HandFacing { get; private set; } = 1; // 1 = phải, -1 = trái

    void LateUpdate()
    {
        if (!handPoint || !joystick) return;

        Vector2 raw = new Vector2(joystick.Horizontal, joystick.Vertical);
        if (raw.magnitude > deadZone)
        {
            CurrentAimDir = raw.normalized;

            // 👉 lật handPoint theo hướng X
            if (Mathf.Abs(raw.x) > 0.01f)
            {
                HandFacing = raw.x > 0 ? 1 : -1;
                Vector3 s = handPoint.localScale;
                s.x = Mathf.Abs(s.x) * HandFacing;
                handPoint.localScale = s;
            }
        }
        else
        {
            CurrentAimDir = Vector2.zero;
        }
    }
}
