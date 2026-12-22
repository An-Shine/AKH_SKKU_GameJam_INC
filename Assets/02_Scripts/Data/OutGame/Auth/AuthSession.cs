// 로그인한 계정의 토큰과 ID
public sealed class AuthSession
{
    public AuthSession(string accessToken, string refreshToken, string userId)
    {
        // 값 저장
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        UserId = userId;
    }

    public string AccessToken { get; }

    public string RefreshToken { get; }

    public string UserId { get; }
}
