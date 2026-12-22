// 로그인 시도 결과, 성공이면 세션이 있고 실패면 안내 문구가 있음
public sealed class AuthResult
{
    private AuthResult(AuthSession session, string message)
    {
        // 값 저장
        Session = session;
        Message = message;
    }

    public AuthSession Session { get; }

    public string Message { get; }

    public bool IsSuccess => Session != null;

    public static AuthResult Succeeded(AuthSession session)
    {
        // 안내 문구 없는 성공
        return new AuthResult(session, null);
    }

    public static AuthResult Failed(string message)
    {
        // 세션 없는 실패
        return new AuthResult(null, message);
    }
}
