using System;
using System.Linq;
using DG.Tweening;
using UnityEngine;

// 효과음마다 변형 하나를 무작위로 재생하고 배경음악을 반복, 씬에 하나만 배치
public sealed class SoundPlayer : MonoBehaviour
{
    private static SoundPlayer _instance;

    [SerializeField] private AudioSource _source;

    // 도중에 끊는 소리 전용, 다른 효과음은 함께 끊기지 않게 분리
    [SerializeField] private AudioSource _chargeSource;
    [SerializeField] private SoundClips[] _sounds;

    // 배경음악, 이 AudioSource에 곡을 넣으면 바로 반복 재생하고 볼륨 값은 100%일 때의 크기
    [SerializeField] private AudioSource _musicSource;

    private float _musicBaseVolume;

    [Serializable]
    private sealed class SoundClips
    {
        [SerializeField] private Sound _sound;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;
        [SerializeField] private AudioClip[] _clips;

        public Sound Sound => _sound;

        public float Volume => _volume;

        public AudioClip[] Clips => _clips;
    }

    private void Awake()
    {
        _instance = this;
        _musicBaseVolume = _musicSource.volume;
        ApplyVolumes();
    }

    // 0~1, 바꾸면 바로 들리고 이 브라우저에 저장
    public static float MusicVolume
    {
        get => LocalVolume.Music;
        set
        {
            LocalVolume.Music = value;
            _instance.ApplyVolumes();
        }
    }

    public static float EffectVolume
    {
        get => LocalVolume.Effect;
        set
        {
            LocalVolume.Effect = value;
            _instance.ApplyVolumes();
        }
    }

    private void ApplyVolumes()
    {
        _musicSource.volume = _musicBaseVolume * LocalVolume.Music;
        _source.volume = LocalVolume.Effect;
        _chargeSource.volume = LocalVolume.Effect;
    }

    public static void Play(Sound sound)
    {
        PlayOn(_instance ? _instance._source : null, sound);
    }

    // StopCharge를 부르면 도중에 끊기는 소리 재생
    public static void PlayCharge(Sound sound)
    {
        PlayOn(_instance ? _instance._chargeSource : null, sound);
    }

    public static void StopCharge()
    {
        if (_instance && _instance._chargeSource)
        {
            _instance._chargeSource.Stop();
        }
    }

    private static void PlayOn(AudioSource source, Sound sound)
    {
        // 씬에 재생기가 없으면 소리 없이 진행
        if (!source)
        {
            return;
        }

        // 효과음 파일은 저장소에 없으므로 빠진 소리는 건너뛰기
        var entry = _instance._sounds.FirstOrDefault(row => row.Sound == sound);
        var clip = entry == null || entry.Clips.Length == 0 ? null : entry.Clips[UnityEngine.Random.Range(0, entry.Clips.Length)];
        if (clip)
        {
            source.PlayOneShot(clip, entry.Volume);
        }
    }

    public static void PlayAfter(float seconds, Sound sound)
    {
        // 연출 트윈과 같은 시간으로 기다린 뒤 재생
        DOVirtual.DelayedCall(seconds, () => Play(sound));
    }
}
