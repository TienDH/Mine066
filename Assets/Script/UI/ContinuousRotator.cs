using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class ContinuousRotator : MonoBehaviour
{
    [Tooltip("Degrees per second. Positive -> counter-clockwise (Unity Z+).")]
    public float speed = 90f;

    void Update()
    {
        // Quay quanh trục Z: giá trị dương là quay ngược chiều kim đồng hồ trên UI.
        transform.Rotate(0f, 0f, speed * Time.deltaTime);
    }
}
