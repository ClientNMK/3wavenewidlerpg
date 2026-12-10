using System.Collections.Generic;
using UnityEngine;

// 사운드 경로 : Resources/Sound/BGM/{BGMType}, Resources/Sound/SFX/{SFXType}
public enum BGMType
{
    Title = 1,
    InGame,
}

public enum SFXType
{
    Click = 1,
}

// 채널별 AudioSource. 팝업이 열리면 InGame 채널을 끔
public enum SFXPlayType
{
    InGame = 0,
    UI,
}

public class SoundManager : Singleton<SoundManager>
{
    const string BgmVolumeKey = "BgmVolume";
    const string SfxVolumeKey = "SfxVolume";

    AudioSource bgmSource = null;
    AudioSource[] sfxSources = new AudioSource[2];
    Dictionary<SFXType, AudioClip> sfxClips = new();

    protected override void Awake()
    {
        base.Awake();
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        for (int i = 0; i < sfxSources.Length; i++)
            sfxSources[i] = gameObject.AddComponent<AudioSource>();

        bgmSource.volume = PlayerPrefs.GetFloat(BgmVolumeKey, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
    }

    public float BgmVolume
    {
        get { return bgmSource.volume; }
        set { bgmSource.volume = value; PlayerPrefs.SetFloat(BgmVolumeKey, value); }
    }
    public float SfxVolume
    {
        get { return sfxSources[0].volume; }
        set
        {
            foreach (AudioSource source in sfxSources)
                source.volume = value;
            PlayerPrefs.SetFloat(SfxVolumeKey, value);
        }
    }

    public void PlayBgm(BGMType _type)
    {
        AudioClip clip = Resources.Load<AudioClip>($"Sound/BGM/{_type}");
        if (bgmSource.clip == clip)
            return;

        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void PlaySFX(SFXType _type, SFXPlayType _playType = SFXPlayType.UI)
    {
        if (!sfxClips.TryGetValue(_type, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>($"Sound/SFX/{_type}");
            sfxClips.Add(_type, clip);
        }

        if (clip != null)
            sfxSources[(int)_playType].PlayOneShot(clip);
    }

    public void SetSFX(SFXPlayType _playType, bool _active)
    {
        AudioSource source = sfxSources[(int)_playType];
        source.mute = !_active;
        if (!_active)
            source.Stop();
    }
}
