using UnityEngine;

public static class AimUtils
{
    public static Vector2 SnapTo8(Vector2 v)
    {
        if (v == Vector2.zero) return v;
        float ang = Mathf.Atan2(v.y, v.x);
        float step = Mathf.PI / 4f; // 45°
        ang = Mathf.Round(ang / step) * step;
        return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
    }
}
