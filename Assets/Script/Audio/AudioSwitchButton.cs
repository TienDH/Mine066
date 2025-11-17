using UnityEngine;
using UnityEngine.UI;

public class AudioSwitchButton : MonoBehaviour
{
    public enum Channel { Music, SFX }
    public Channel channel = Channel.Music;

    [Header("UI")]
    public Image targetImage;   // Image công tắc
    public Sprite spriteOn;     // Bật
    public Sprite spriteOff;    // Tắt

    void OnEnable()
    {
        var am = AudioManager.Instance;
        if (!am) return;

        am.OnMusicChanged += HandleMusicChanged;
        am.OnSfxChanged   += HandleSfxChanged;
        Refresh();
    }

    void OnDisable()
    {
        var am = AudioManager.Instance;
        if (!am) return;
        am.OnMusicChanged -= HandleMusicChanged;
        am.OnSfxChanged   -= HandleSfxChanged;
    }

    void HandleMusicChanged(bool on) { if (channel == Channel.Music) SetSprite(on); }
    void HandleSfxChanged(bool on)   { if (channel == Channel.SFX)   SetSprite(on); }

    void Refresh()
    {
        var am = AudioManager.Instance;
        if (!am) return;
        bool on = (channel == Channel.Music) ? am.MusicOn : am.SfxOn;
        SetSprite(on);
    }

    void SetSprite(bool on)
    {
        if (targetImage) targetImage.sprite = on ? spriteOn : spriteOff;
    }

    // Gán vào Button.OnClick
    public void OnClickToggle()
    {
        var am = AudioManager.Instance;
        if (!am) return;
        if (channel == Channel.Music) am.ToggleMusic();
        else                           am.ToggleSfx();
        // sprite tự cập nhật nhờ event
    }
}
