using Cysharp.Threading.Tasks;
using NUnit.Framework;

// 로그인과 가입을 합친 흐름 테스트
public class AuthEntryTests
{
    private static readonly AuthSession Session = new AuthSession("access-1", "refresh-1", "user-1");

    private int _signUpCount;

    [SetUp]
    public void SetUp()
    {
        // 가입 요청 횟수 초기화
        _signUpCount = 0;
    }

    private AuthResult Enter(AuthResult signIn, AuthResult signUp)
    {
        // 정한 결과를 돌려주는 가짜 로그인과 가입
        return AuthEntry.EnterAsync(() => UniTask.FromResult(signIn), () =>
        {
            _signUpCount++;
            return UniTask.FromResult(signUp);
        }).GetAwaiter().GetResult();
    }

    [Test]
    public void 로그인에_성공하면_가입하지_않고_새_계정이_아니다()
    {
        // 실행: 있는 계정
        var result = Enter(AuthResult.Succeeded(Session), AuthResult.Succeeded(Session));

        // 확인: 가입 요청 없음
        Assert.That((result.Session, result.IsNewAccount, _signUpCount), Is.EqualTo((Session, false, 0)));
    }

    [Test]
    public void 로그인_정보가_틀리고_가입에_성공하면_새_계정이다()
    {
        // 실행: 없는 계정
        var result = Enter(AuthResult.Failed(AuthRules.WrongCredentials), AuthResult.Succeeded(Session));

        // 확인: 가입한 세션
        Assert.That((result.Session, result.IsNewAccount), Is.EqualTo((Session, true)));
    }

    [TestCase(AuthRules.AlreadyRegistered, AuthRules.WrongPassword)]
    [TestCase(AuthRules.Unreachable, AuthRules.Unreachable)]
    [TestCase(AuthRules.TooManyRequests, AuthRules.TooManyRequests)]
    public void 로그인_정보가_틀리고_가입도_실패하면_원인에_맞는_문구다(string signUpMessage, string message)
    {
        // 실행과 확인: 화면에 보일 문구
        Assert.That(Enter(AuthResult.Failed(AuthRules.WrongCredentials), AuthResult.Failed(signUpMessage)).Message, Is.EqualTo(message));
    }

    [TestCase(AuthRules.Unreachable)]
    [TestCase(AuthRules.TooManyRequests)]
    [TestCase(AuthRules.InvalidInput)]
    public void 다른_이유로_로그인에_실패하면_가입하지_않고_그_문구다(string message)
    {
        // 실행: 가입하면 안 되는 실패
        var result = Enter(AuthResult.Failed(message), AuthResult.Succeeded(Session));

        // 확인: 그 문구와 가입 요청 없음
        Assert.That((result.Message, _signUpCount), Is.EqualTo((message, 0)));
    }
}
