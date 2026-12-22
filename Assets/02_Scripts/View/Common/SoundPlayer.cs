using System;
using System.Linq;
using DG.Tweening;
using UnityEngine;

// 효과음마다 변형 하나를 무작위로 재생, 씬에 하나만 배치
public sealed class SoundPlayer : MonoBehaviour
{
    private static SoundPlayer _instance;

    [SerializeField] private AudioSource _source;
    [SerializeField] private SoundClips[] _sounds;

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
    }

    public static void Play(Sound sound)
    {
        // 씬에 재생기가 없으면 소리 없이 진행
        if (!_instance)
        {
            return;
        }

        // 효과음 파일은 저장소에 없으므로 빠진 소리는 건너뛰기
        var entry = _instance._sounds.FirstOrDefault(row => row.Sound == sound);
        var clip = entry == null || entry.Clips.Length == 0 ? null : entry.Clips[UnityEngine.Random.Range(0, entry.Clips.Length)];
        if (clip)
        {
            _instance._source.PlayOneShot(clip, entry.Volume);
        }
    }

    public static void PlayAfter(float seconds, Sound sound)
    {
        // 게임 시간 배율과 관계없이 기다린 뒤 재생
        DOVirtual.DelayedCall(seconds, () => Play(sound));
    }
}
