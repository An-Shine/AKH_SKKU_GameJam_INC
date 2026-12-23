using UnityEngine;

// 이 브라우저에 남기는 배경음악과 효과음 볼륨(0~1), 계정과 관계없이 공유
public static class LocalVolume
{
    private const string MusicKey = "volume_music";
    private const string EffectKey = "volume_effect";

    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, 1f);
        set => Write(MusicKey, value);
    }

    public static float Effect
    {
        get => PlayerPrefs.GetFloat(EffectKey, 1f);
        set => Write(EffectKey, value);
    }

    private static void Write(string key, float volume)
    {
        // 브라우저가 닫혀도 남게 바로 기록
        PlayerPrefs.SetFloat(key, volume);
        PlayerPrefs.Save();
    }
}
