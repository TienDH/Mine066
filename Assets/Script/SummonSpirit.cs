using UnityEngine;
using System;
using System.Collections;

public class SummonSpirit : MonoBehaviour
{
    [Header("Motion")]
    public float spawnOffsetY = 6f;           // xuất hiện cao hơn điểm đáp
    public float descendTime = 0.8f;         // thời gian bay xuống
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Hover")]
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 3f;

    Vector3 _hoverBase;
    bool _hovering;

    public void Play(Vector3 landPos, Action onArrived)
    {
        StopAllCoroutines();
        StartCoroutine(Co_Play(landPos, onArrived));
    }

    IEnumerator Co_Play(Vector3 landPos, Action onArrived)
    {
        Vector3 start = landPos + Vector3.up * spawnOffsetY;
        transform.position = start;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.001f, descendTime);
            float k = curve.Evaluate(Mathf.Clamp01(t));
            transform.position = Vector3.LerpUnclamped(start, landPos, k);
            yield return null;
        }

        _hoverBase = landPos;
        _hovering = true;
        onArrived?.Invoke();
    }

    void Update()
    {
        if (_hovering)
        {
            float y = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _hoverBase + new Vector3(0, y, 0);
        }
    }

    public void Despawn(float upTime = 0.5f)
    {
        if (!gameObject.activeInHierarchy) return;
        StopAllCoroutines();
        StartCoroutine(Co_Despawn(upTime));
    }

    IEnumerator Co_Despawn(float upTime)
    {
        _hovering = false;
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.up * (spawnOffsetY * 0.6f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.001f, upTime);
            transform.position = Vector3.Lerp(start, end, t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
