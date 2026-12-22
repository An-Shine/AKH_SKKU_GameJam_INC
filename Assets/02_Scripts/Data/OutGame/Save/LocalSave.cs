using UnityEngine;

// 계정마다 따로 두는 세이브의 로컬 사본
public static class LocalSave
{
    public static void Write(string userId, string json)
    {
        // 브라우저가 닫혀도 남게 바로 기록
        PlayerPrefs.SetString(KeyOf(userId), json);
        PlayerPrefs.Save();
    }

    // 그 계정의 사본이 없으면 null
    public static string Read(string userId)
    {
        // 계정 ID가 든 키로 찾기
        return PlayerPrefs.GetString(KeyOf(userId), null);
    }

    private static string KeyOf(string userId)
    {
        // 계정마다 다른 키
        return $"save_{userId}";
    }
}
