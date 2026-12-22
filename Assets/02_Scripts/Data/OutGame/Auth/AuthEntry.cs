using System;
using Cysharp.Threading.Tasks;

// 시작 버튼 하나로 로그인하고 없는 계정이면 가입
public static class AuthEntry
{
    public static async UniTask<AuthResult> EnterAsync(Func<UniTask<AuthResult>> signIn, Func<UniTask<AuthResult>> signUp)
    {
        // 서버가 없는 계정과 틀린 비밀번호를 같은 오류로 알려 주므로 그때만 가입 시도
        var signedIn = await signIn();
        if (signedIn.Message != AuthRules.WrongCredentials)
        {
            return signedIn;
        }

        // 가입되면 새 계정, 이미 가입된 이메일이면 틀린 비밀번호
        var signedUp = await signUp();
        if (signedUp.IsSuccess)
        {
            return AuthResult.Succeeded(signedUp.Session, true);
        }

        return signedUp.Message == AuthRules.AlreadyRegistered ? AuthResult.Failed(AuthRules.WrongPassword) : signedUp;
    }
}
