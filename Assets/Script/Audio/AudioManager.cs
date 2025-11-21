using UnityEngine;
using System;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    // PlayerPrefs keys
    const string PP_MUSIC = "am_music_on";
    const string PP_SFX   = "am_sfx_on";

    [Header("Sources")]
    public AudioSource musicSource;   // Loop, playOnAwake = Off
    public AudioSource sfxSource;     // For PlayOneShot

    // Dedicated source for typing (looping)
    [Tooltip("AudioSource used for looping typing sound. Should not PlayOnAwake.")]
    public AudioSource typingSource;

    [Header("Clips")]
    public AudioClip musicClip;       // 1 bài nhạc nền
    public AudioClip sfxClick;        // SFX 1 (vd click)
    public AudioClip sfxMine;         // SFX 2 (vd đào)
    public AudioClip sfxPickup;       // SFX 3 (tuỳ chọn)
    public AudioClip sfxVictory;      // victory SFX
    public AudioClip sfxLose;         // lose SFX

    [Header("Typing SFX")]
    public AudioClip sfxTyping;       // short looping clip for typing/beep

    public bool MusicOn  { get; private set; }
    public bool SfxOn    { get; private set; }

    // UI có thể lắng nghe để đổi sprite
    public event Action<bool> OnMusicChanged;
    public event Action<bool> OnSfxChanged;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        MusicOn = PlayerPrefs.GetInt(PP_MUSIC, 1) == 1;
        SfxOn   = PlayerPrefs.GetInt(PP_SFX,   1) == 1;

        ApplyMusicMute();
        ApplySfxMute();

        // Ensure typingSource initial state
        if (typingSource != null)
        {
            typingSource.loop = true;
            typingSource.playOnAwake = false;
            typingSource.clip = sfxTyping; // optional initial assign
            typingSource.mute = !SfxOn;
        }
    }

    // ====== PUBLIC API ======
    public void SetMusic(bool on)
    {
        if (MusicOn == on) return;
        MusicOn = on;
        PlayerPrefs.SetInt(PP_MUSIC, on ? 1 : 0);
        ApplyMusicMute();
        // Resume music if turning back on and a clip is loaded
        if (on && musicSource && musicSource.clip != null && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
        OnMusicChanged?.Invoke(on);
    }
    public void ToggleMusic() => SetMusic(!MusicOn);

    public void SetSfx(bool on)
    {
        if (SfxOn == on) return;
        SfxOn = on;
        PlayerPrefs.SetInt(PP_SFX, on ? 1 : 0);
        ApplySfxMute();
        OnSfxChanged?.Invoke(on);
    }
    public void ToggleSfx() => SetSfx(!SfxOn);

    // Phát nhạc mặc định (1 bài)
    public void PlayMusic(bool loop = true, float volume = 1f)
    {
        if (!musicSource || !musicClip) return;
        musicSource.clip = musicClip;
        musicSource.loop = loop;
        musicSource.volume = volume;
        musicSource.mute = !MusicOn;  // Ensure mute is set correctly before play
        if (MusicOn) musicSource.Play();
    }

    // Overload: nếu muốn phát clip khác tạm thời
    public void PlayMusic(AudioClip clip, bool loop = true, float volume = 1f)
    {
        if (!musicSource) return;
        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.volume = volume;
        musicSource.mute = !MusicOn;  // Ensure mute is set correctly before play
        if (clip && MusicOn) musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource) musicSource.Stop();
    }

    // ==== SFX ====
    public enum SfxType { Click, Mine, Pickup }

    public void PlaySFX(SfxType type, float volume = 1f)
    {
        if (!sfxSource || !SfxOn) return;
        AudioClip clip = null;
        switch (type)
        {
            case SfxType.Click:  clip = sfxClick;  break;
            case SfxType.Mine:   clip = sfxMine;   break;
            case SfxType.Pickup: clip = sfxPickup; break;
        }
        if (clip) sfxSource.PlayOneShot(clip, volume);
    }

    // Play an arbitrary clip as SFX (respecting SfxOn)
    public void PlayClip(AudioClip clip, float volume = 1f)
    {
        if (!sfxSource || !SfxOn || clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayVictory(float volume = 1f)
    {
        if (!sfxSource || !SfxOn) return;
        if (sfxVictory != null) sfxSource.PlayOneShot(sfxVictory, volume);
    }

    public void PlayLose(float volume = 1f)
    {
        if (!sfxSource || !SfxOn) return;
        if (sfxLose != null) sfxSource.PlayOneShot(sfxLose, volume);
    }

    // ===== Typing sound API (looped) =====
    public void StartTypingSound()
    {
        if (!typingSource) return;
        if (!SfxOn) { typingSource.mute = true; return; }
        typingSource.mute = false;

        // If clip not assigned on source, try assign sfxTyping
        if (typingSource.clip == null && sfxTyping != null)
            typingSource.clip = sfxTyping;

        if (typingSource.clip == null) return;

        if (!typingSource.isPlaying)
            typingSource.Play();
    }

    public void StopTypingSound()
    {
        if (!typingSource) return;
        if (typingSource.isPlaying)
        {
            typingSource.Stop();
        }
    }

    // ====== INTERNALS ======
    void ApplyMusicMute()
    {
        if (musicSource) musicSource.mute = !MusicOn;
    }
    void ApplySfxMute()
    {
        if (sfxSource) sfxSource.mute = !SfxOn;
        if (typingSource) typingSource.mute = !SfxOn;
    }
}
