using NUnit.Framework;

// 로그인 입력 검사와 서버 응답 판단 테스트
public class AuthRulesTests
{
    private const string SessionJson = @"{""access_token"":""access-1"",""token_type"":""bearer"",""expires_in"":3600,""refresh_token"":""refresh-1"",""user"":{""id"":""user-1"",""email"":""a@b.co""}}";

    [Test]
    public void 성공_응답이면_토큰_두_개와_계정_ID가_나온다()
    {
        // 실행: 가입·로그인·갱신이 함께 쓰는 성공 응답 해석
        var session = AuthRules.Read(new WebResponse(200, SessionJson)).Session;

        // 확인: 세 값
        Assert.That((session.AccessToken, session.RefreshToken, session.UserId), Is.EqualTo(("access-1", "refresh-1", "user-1")));
    }

    [Test]
    public void 성공이면_안내_문구가_없다()
    {
        // 실행과 확인: 문구 없음
        Assert.That(AuthRules.Read(new WebResponse(200, SessionJson)).Message, Is.Null);
    }

    [TestCase(@"{""id"":""user-1"",""email"":""a@b.co"",""confirmation_sent_at"":""2026-12-22T00:00:00Z""}")]
    [TestCase(@"{""access_token"":""access-1"",""user"":{""id"":""user-1""}}")]
    [TestCase(@"{""access_token"":""access-1"",""refresh_token"":""refresh-1""}")]
    [TestCase(@"{""access_token"":"""",""refresh_token"":""refresh-1"",""user"":{""id"":""user-1""}}")]
    [TestCase("<html></html>")]
    [TestCase(null)]
    public void 상태가_200이어도_세션이_온전하지_않으면_성공이_아니다(string body)
    {
        // 실행과 확인: 실패
        Assert.That(AuthRules.Read(new WebResponse(200, body)).IsSuccess, Is.False);
    }

    [TestCase(422, @"{""code"":422,""error_code"":""user_already_exists"",""msg"":""User already registered""}", AuthRules.AlreadyRegistered)]
    [TestCase(422, @"{""code"":422,""error_code"":""email_exists"",""msg"":""""}", AuthRules.AlreadyRegistered)]
    [TestCase(400, @"{""code"":400,""error_code"":""invalid_credentials"",""msg"":""Invalid login credentials""}", AuthRules.WrongCredentials)]
    [TestCase(400, @"{""code"":400,""error_code"":""validation_failed"",""msg"":""""}", AuthRules.InvalidInput)]
    [TestCase(400, @"{""code"":400,""error_code"":""email_address_invalid"",""msg"":""""}", AuthRules.InvalidInput)]
    [TestCase(422, @"{""code"":422,""error_code"":""weak_password"",""msg"":""""}", AuthRules.InvalidInput)]
    [TestCase(429, @"{""code"":429,""error_code"":""over_request_rate_limit"",""msg"":""""}", AuthRules.TooManyRequests)]
    [TestCase(429, "Too Many Requests", AuthRules.TooManyRequests)]
    [TestCase(0, null, AuthRules.Unreachable)]
    [TestCase(500, @"{""error_code"":""unexpected_failure""}", AuthRules.Unreachable)]
    [TestCase(502, "<html></html>", AuthRules.Unreachable)]
    [TestCase(400, "{}", AuthRules.Unreachable)]
    [TestCase(400, @"{""error_code"":7}", AuthRules.Unreachable)]
    public void 실패하면_원인에_맞는_안내_문구다(long status, string body, string message)
    {
        // 실행과 확인: 화면에 보일 문구
        Assert.That(AuthRules.Read(new WebResponse(status, body)).Message, Is.EqualTo(message));
    }

    [TestCase("a@b.co", "123456", true)]
    [TestCase("a@b.co", "12345", false)]
    [TestCase("abc", "123456", false)]
    [TestCase("a@b", "123456", false)]
    [TestCase("@b.co", "123456", false)]
    [TestCase("a@b@c.co", "123456", false)]
    [TestCase("a b@c.co", "123456", false)]
    [TestCase("", "123456", false)]
    [TestCase(null, "123456", false)]
    [TestCase("a@b.co", null, false)]
    public void 이메일_형식과_비밀번호_길이가_맞아야_보낼_수_있다(string email, string password, bool expected)
    {
        // 실행과 확인: 최소 6자 검사
        Assert.That(AuthRules.IsValidInput(email, password, 6), Is.EqualTo(expected));
    }

    [Test]
    public void 비밀번호_최소_길이는_기획_값을_따른다()
    {
        // 실행과 확인: 최소 8자면 6자는 거부
        Assert.That(AuthRules.IsValidInput("a@b.co", "123456", 8), Is.False);
    }

    [TestCase(400, true)]
    [TestCase(401, true)]
    [TestCase(403, true)]
    [TestCase(429, false)]
    [TestCase(500, false)]
    [TestCase(0, false)]
    [TestCase(200, false)]
    public void 서버가_거부한_토큰만_지운다(long status, bool expected)
    {
        // 실행과 확인: 통신 실패와 요청 제한이면 토큰을 남겨 다음에 다시 시도
        Assert.That(AuthRules.IsTokenRejected(new WebResponse(status, null)), Is.EqualTo(expected));
    }
}
