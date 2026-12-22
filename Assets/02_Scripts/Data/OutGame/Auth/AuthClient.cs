using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Supabase 이메일 가입과 로그인 및 토큰 갱신, 이메일과 비밀번호와 토큰은 로그에 남기지 않음
public sealed class AuthClient
{
    private const string RefreshTokenKey = "refresh_token";

    private static readonly Dictionary<string, string> Headers = new Dictionary<string, string>
    {
        { "apikey", SupabaseConfig.PublishableKey }
    };

    private readonly int _passwordMinLength;

    public AuthClient(int passwordMinLength)
    {
        // 기획 표의 비밀번호 최소 길이
        _passwordMinLength = passwordMinLength;
    }

    // 로그인한 계정, 로그인 전이면 null
    public AuthSession Session { get; private set; }

    public UniTask<AuthResult> SignUpAsync(string email, string password, CancellationToken cancellationToken)
    {
        // 가입하면 바로 로그인 상태
        return SendCredentialsAsync("signup", email, password, cancellationToken);
    }

    public UniTask<AuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        // 이메일과 비밀번호로 로그인
        return SendCredentialsAsync("token?grant_type=password", email, password, cancellationToken);
    }

    // 저장한 토큰으로 자동 로그인하거나 만료된 세션 갱신
    public async UniTask<AuthResult> RefreshAsync(CancellationToken cancellationToken)
    {
        // 저장한 토큰이 없으면 안내 문구 없는 실패
        var refreshToken = PlayerPrefs.GetString(RefreshTokenKey);
        if (string.IsNullOrEmpty(refreshToken))
        {
            return AuthResult.Failed(null);
        }

        // 기다리는 동안 로그아웃했거나 다시 로그인했으면 결과 버리기
        var response = await PostAsync("token?grant_type=refresh_token", new JObject { ["refresh_token"] = refreshToken }, cancellationToken);
        if (PlayerPrefs.GetString(RefreshTokenKey) != refreshToken)
        {
            return AuthResult.Failed(null);
        }

        // 서버가 거부한 토큰은 지우고 문구 없이 로그인 칸으로, 통신 실패면 토큰 남기기
        if (AuthRules.IsTokenRejected(response))
        {
            SignOut();
            return AuthResult.Failed(null);
        }

        return Keep(AuthRules.Read(response));
    }

    public void SignOut()
    {
        // 세션과 저장한 토큰 지우기
        Session = null;
        PlayerPrefs.DeleteKey(RefreshTokenKey);
        PlayerPrefs.Save();
    }

    private async UniTask<AuthResult> SendCredentialsAsync(string path, string email, string password, CancellationToken cancellationToken)
    {
        // 형식이 틀리면 요청 없이 실패
        if (!AuthRules.IsValidInput(email, password, _passwordMinLength))
        {
            return AuthResult.Failed(AuthRules.InvalidInput);
        }

        return Keep(AuthRules.Read(await PostAsync(path, new JObject { ["email"] = email, ["password"] = password }, cancellationToken)));
    }

    private AuthResult Keep(AuthResult result)
    {
        // 성공하면 세션을 바꾸고 다음 실행에 쓸 토큰 저장 (갱신할 때마다 새 토큰이 옴)
        if (result.IsSuccess)
        {
            Session = result.Session;
            PlayerPrefs.SetString(RefreshTokenKey, result.Session.RefreshToken);
            PlayerPrefs.Save();
        }

        return result;
    }

    private static UniTask<WebResponse> PostAsync(string path, JObject body, CancellationToken cancellationToken)
    {
        // 공개 키로 Auth 요청
        return WebClient.SendAsync("POST", $"{SupabaseConfig.Url}/auth/v1/{path}", Headers, body.ToString(Formatting.None),
            SupabaseConfig.TimeoutSeconds, cancellationToken);
    }
}
