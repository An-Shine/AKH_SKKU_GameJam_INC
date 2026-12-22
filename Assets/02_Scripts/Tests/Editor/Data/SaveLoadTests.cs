using NUnit.Framework;
using UnityEngine;

// 서버 응답과 로컬 사본으로 불러오기 결과를 정하는 테스트
public class SaveLoadTests
{
    private const string UserA = "test-user-a";
    private const string UserB = "test-user-b";

    [TearDown]
    public void TearDown()
    {
        // 시험용 로컬 사본 지우기
        PlayerPrefs.DeleteKey("save_" + UserA);
        PlayerPrefs.DeleteKey("save_" + UserB);
        PlayerPrefs.Save();
    }

    [Test]
    public void 서버에_세이브가_없으면_로컬_사본이_있어도_세이브_없음이다()
    {
        // 실행과 확인: 서버가 정상으로 답한 빈 목록
        Assert.That(SaveLoad.Decide(new WebResponse(200, "[]"), "{\"Version\":1}").State, Is.EqualTo(SaveLoadState.Empty));
    }

    [Test]
    public void 서버에_세이브가_있으면_로컬_사본_대신_서버_데이터다()
    {
        // 실행: 두 곳의 보유금이 다른 경우
        var load = SaveLoad.Decide(new WebResponse(200, "[{\"data\":{\"Version\":1,\"Money\":12.375}}]"), "{\"Version\":1,\"Money\":5}");

        // 확인: 서버 값
        Assert.That((load.State, load.Save.Money), Is.EqualTo((SaveLoadState.Loaded, 12.375m)));
    }

    [TestCase("[{\"data\":7}]")]
    [TestCase("[{\"data\":{\"Packs\":7}}]")]
    [TestCase("[{}]")]
    public void 서버_세이브의_내용이_깨졌으면_데이터_없는_세이브_있음이다(string body)
    {
        // 실행: 행은 있지만 데이터를 읽을 수 없는 응답
        var load = SaveLoad.Decide(new WebResponse(200, body), "{\"Version\":1}");

        // 확인: 이어하기만 막히고 읽기 실패는 아님
        Assert.That((load.State, load.Save), Is.EqualTo((SaveLoadState.Loaded, (GameSave)null)));
    }

    [TestCase(0, null)]
    [TestCase(500, "[]")]
    [TestCase(401, "{}")]
    [TestCase(200, "<html></html>")]
    [TestCase(200, "{}")]
    [TestCase(200, null)]
    public void 서버를_읽지_못하면_같은_계정의_로컬_사본이다(long status, string body)
    {
        // 준비: 같은 계정의 로컬 사본
        LocalSave.Write(UserA, "{\"Version\":1,\"Money\":5}");

        // 실행: 읽기 실패
        var load = SaveLoad.Decide(new WebResponse(status, body), LocalSave.Read(UserA));

        // 확인: 로컬 값
        Assert.That((load.State, load.Save?.Money), Is.EqualTo((SaveLoadState.Loaded, (decimal?)5m)));
    }

    [Test]
    public void 서버를_읽지_못했고_다른_계정의_로컬_사본만_있으면_읽기_실패다()
    {
        // 준비: 다른 계정의 로컬 사본
        LocalSave.Write(UserB, "{\"Version\":1}");

        // 실행과 확인: 새 게임도 막는 읽기 실패
        Assert.That(SaveLoad.Decide(new WebResponse(0, null), LocalSave.Read(UserA)).State, Is.EqualTo(SaveLoadState.Failed));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("{\"Version\":")]
    public void 서버를_읽지_못했고_쓸_로컬_사본이_없으면_읽기_실패다(string localJson)
    {
        // 실행과 확인: 새 게임도 막는 읽기 실패
        Assert.That(SaveLoad.Decide(new WebResponse(0, null), localJson).State, Is.EqualTo(SaveLoadState.Failed));
    }

    [Test]
    public void 로컬_사본은_계정마다_따로_남는다()
    {
        // 실행: 두 계정이 차례로 저장
        LocalSave.Write(UserA, "a");
        LocalSave.Write(UserB, "b");

        // 확인: 서로 덮지 않음
        Assert.That((LocalSave.Read(UserA), LocalSave.Read(UserB)), Is.EqualTo(("a", "b")));
    }
}
