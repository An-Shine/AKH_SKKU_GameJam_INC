using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

// 로그인 입력 검사와 서버 응답 판단
public static class AuthRules
{
    public const string AlreadyRegistered = "이미 가입한 이메일이에요\n다시 로그인해 주세요";
    public const string WrongCredentials = "이메일이나 비밀번호가\n맞지 않아요";
    public const string WrongPassword = "비밀번호가 맞지 않아요\n다시 입력해 주세요";
    public const string TooManyRequests = "요청이 많아요\n잠시 후 다시 시도해 주세요";
    public const string Unreachable = "서버에 연결하지 못했어요\n다시 시도해 주세요";
    public const string InvalidInput = "이메일 형식과\n비밀번호 길이를 확인해 주세요";

    // 보내기 전 검사
    public static bool IsValidInput(string email, string password, int passwordMinLength)
    {
        // 글자@글자.글자 모양과 최소 길이 검사
        return email != null && password != null
            && Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")
            && password.Length >= passwordMinLength;
    }

    // 가입과 로그인 및 갱신 응답 해석
    public static AuthResult Read(WebResponse response)
    {
        // 토큰 두 개와 계정 ID가 모두 있어야 성공
        var body = WebJson.Read(response.Body);
        if (response.IsSuccess)
        {
            var accessToken = WebJson.ReadText(body, "access_token");
            var refreshToken = WebJson.ReadText(body, "refresh_token");
            var userId = WebJson.ReadText((body as JObject)?["user"], "id");
            return string.IsNullOrEmpty(accessToken) || string.IsNullOrEmpty(refreshToken) || string.IsNullOrEmpty(userId)
                ? AuthResult.Failed(Unreachable)
                : AuthResult.Succeeded(new AuthSession(accessToken, refreshToken, userId));
        }

        // 요청 제한은 본문과 상관없이 상태로 판단
        if (response.Status == 429)
        {
            return AuthResult.Failed(TooManyRequests);
        }

        // 오류 코드에 맞는 안내 문구
        return AuthResult.Failed(WebJson.ReadText(body, "error_code") switch
        {
            "user_already_exists" or "email_exists" => AlreadyRegistered,
            "invalid_credentials" => WrongCredentials,
            "validation_failed" or "email_address_invalid" or "weak_password" => InvalidInput,
            _ => Unreachable
        });
    }

    // 서버가 저장한 토큰을 거부했는지, 통신 실패와 요청 제한은 거부가 아님
    public static bool IsTokenRejected(WebResponse response)
    {
        // 요청 제한을 뺀 4xx만 거부
        return response.Status >= 400 && response.Status < 500 && response.Status != 429;
    }
}
