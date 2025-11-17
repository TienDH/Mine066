using UnityEngine;

public class PickaxeAimAndBob : MonoBehaviour
{
    [Header("Input")]
    public SimpleJoystickMinimal stick; // joystick tự viết
    public Transform handPoint;         // điểm ở tay nhân vật

    [Header("Aim")]
    public float radius = 0.22f;        // quỹ đạo quanh tay (world units)
    public float smoothTime = 0.06f;    // mượt xoay
    public float idleAngle = 35f;       // góc nghỉ khi ko kéo
    public bool rotateSprite = true;

    [Header("Bob (đập lên/xuống)")]
    public bool enableBob = true;
    public float startThreshold = 0.2f; // bắt đầu bob khi kéo ra quá ngưỡng
    public float bobFrequency = 7f;     // chu kỳ/s
    public float bobAngle = 10f;        // dao động góc (độ)
    public float bobDistance = 0.05f;   // dao động bán kính (world units)
    public float bobFollowSpeed = 10f;  // tốc độ bám biên độ

    float _angle, _vel;
    float _bobAmp; // 0..1

    void LateUpdate()
    {
        if (!handPoint || !stick) return;

        // --- hướng mục tiêu từ joystick ---
        Vector2 dir = stick.Direction;         // [-1..1]
        float mag = dir.magnitude;
        float targetAngle = (mag > 0.001f)
            ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg
            : idleAngle;

        _angle = Mathf.SmoothDampAngle(_angle, targetAngle, ref _vel, smoothTime);

        // --- biên độ bob tỉ lệ theo lực kéo ---
        float targetAmp = (enableBob && mag > startThreshold)
            ? Mathf.InverseLerp(startThreshold, 1f, mag)
            : 0f;
        _bobAmp = Mathf.MoveTowards(_bobAmp, targetAmp, Time.deltaTime * bobFollowSpeed);

        // --- tính bob ---
        float s = Mathf.Sin(Time.time * Mathf.PI * 2f * bobFrequency); // -1..1
        float angleWithBob = _angle + s * bobAngle * _bobAmp;       // đập góc
        float radiusWithBob = radius + s * bobDistance * _bobAmp;       // đập bán kính

        // --- đặt vị trí & xoay ---
        Vector3 off = new Vector3(
            Mathf.Cos(angleWithBob * Mathf.Deg2Rad),
            Mathf.Sin(angleWithBob * Mathf.Deg2Rad), 0f) * radiusWithBob;

        transform.position = handPoint.position + off;
        if (rotateSprite) transform.rotation = Quaternion.Euler(0, 0, angleWithBob);

        // Lật sprite để cán không bị ngửa ngược (tùy sprite)
        var sr = GetComponent<SpriteRenderer>();
        if (sr) sr.flipY = (Mathf.Cos(angleWithBob * Mathf.Deg2Rad) < 0f);
    }
}
