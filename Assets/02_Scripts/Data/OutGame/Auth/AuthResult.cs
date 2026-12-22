// 로그인 시도 결과, 성공이면 세션이 있고 실패면 안내 문구가 있음
public sealed class AuthResult
{
    private AuthResult(AuthSession session, string message, bool isNewAccount)
    {
        // 값 저장
        Session = session;
        Message = message;
        IsNewAccount = isNewAccount;
    }

    public AuthSession Session { get; }

    public string Message { get; }

    // 이번에 가입한 계정인지, "회원가입 완료" 표시용
    public bool IsNewAccount { get; }

    public bool IsSuccess => Session != null;

    public static AuthResult Succeeded(AuthSession session, bool isNewAccount = false)
    {
        // 안내 문구 없는 성공
        return new AuthResult(session, null, isNewAccount);
    }

    public static AuthResult Failed(string message)
    {
        // 세션 없는 실패
        return new AuthResult(null, message, false);
    }
}
