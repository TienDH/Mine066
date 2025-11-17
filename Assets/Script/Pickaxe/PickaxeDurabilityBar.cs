using UnityEngine;
using UnityEngine.UI;

public class PickaxeDurabilityBar : MonoBehaviour
{
    public Image icon; // optional
    public Image fill; // Image type = Filled

    void OnEnable()
    {
        var svc = PickaxeService.Instance;
        if (!svc) return;
        svc.OnDurabilityChanged += OnDurability;
        svc.OnPickaxeChanged += OnPickaxe;
        OnPickaxe(svc.CurrentDef);
        OnDurability(svc.CurDurability, svc.MaxDurability);
    }

    void OnDisable()
    {
        var svc = PickaxeService.Instance;
        if (!svc) return;
        svc.OnDurabilityChanged -= OnDurability;
        svc.OnPickaxeChanged -= OnPickaxe;
    }

    void OnPickaxe(PickaxeDefinition def)
    {
        if (icon) icon.sprite = def ? def.icon : null;
    }

    void OnDurability(int cur, int max)
    {
        if (fill) fill.fillAmount = (max > 0) ? (cur / (float)max) : 0f;
    }
}
