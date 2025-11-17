using UnityEngine;

public class PickaxeMinerSwing : MonoBehaviour
{
    public SimpleJoystickMinimal stick;
    public PickaxeRotator rotator;

    [Range(5f, 45f)] public float swingAngle = 25f;
    [SerializeField] float swingSpeed = 6f;

    float _timer;

    void Update()
    {
        if (!stick || !rotator) return;

        // Nếu cúp hỏng thì dừng vung
        var svc = PickaxeService.Instance;
        if (svc != null && svc.IsBroken)
        {
            _timer = 0f;
            transform.localRotation = Quaternion.identity;
            return;
        }

        if (stick.Direction.magnitude > 0.2f)
        {
            _timer += Time.deltaTime * swingSpeed;
            float wave = Mathf.Sin(_timer);
            int facing = rotator.HandFacing;
            transform.localRotation = Quaternion.Euler(0, 0, wave * swingAngle * facing);
        }
        else
        {
            _timer = 0f;
            transform.localRotation = Quaternion.identity;
        }
    }
}
