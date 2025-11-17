using UnityEngine;

public static class DevLog
{
    // Bật/tắt toàn cục
    public static bool on = true;

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void L(object ctx, string tag, string msg)
    {
        if (!on) return;
        string name = ctx is Object o ? o.name : ctx?.ToString();
        Debug.Log($"[{tag}] f{Time.frameCount} <{name}> {msg}", ctx as Object);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void W(object ctx, string tag, string msg)
    {
        if (!on) return;
        string name = ctx is Object o ? o.name : ctx?.ToString();
        Debug.LogWarning($"[{tag}] f{Time.frameCount} <{name}> {msg}", ctx as Object);
    }
}
