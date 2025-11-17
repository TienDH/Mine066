using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class SpriteSwapOnPress : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Sprites")]
    public Sprite normalSprite;
    public Sprite pressedSprite;

    [Header("Target (auto if empty)")]
    public Image uiImage;                // UI Button/Image
    public SpriteRenderer spriteRenderer; // (tuỳ) nếu bạn dùng SpriteRenderer

    bool isPressed;

    void Reset()
    {
        // Auto-assign on add
        uiImage = GetComponent<Image>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (!normalSprite)
        {
            var s = GetCurrentSprite();
            if (s) normalSprite = s;
        }
    }

    void OnEnable() => SetSprite(normalSprite);
    void OnDisable() => SetSprite(normalSprite);

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        SetSprite(pressedSprite ? pressedSprite : normalSprite);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        SetSprite(normalSprite);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isPressed)
        {
            isPressed = false;
            SetSprite(normalSprite);
        }
    }

    Sprite GetCurrentSprite()
    {
        if (uiImage && uiImage.sprite) return uiImage.sprite;
        if (!uiImage) uiImage = GetComponent<Image>();
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
        return uiImage ? uiImage.sprite : (spriteRenderer ? spriteRenderer.sprite : null);
    }

    void SetSprite(Sprite s)
    {
        if (uiImage) uiImage.sprite = s;
        if (spriteRenderer) spriteRenderer.sprite = s;
    }
}
