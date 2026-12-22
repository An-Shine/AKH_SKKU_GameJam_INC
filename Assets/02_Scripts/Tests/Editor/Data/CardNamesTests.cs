using System.IO;
using System.Linq;
using NUnit.Framework;

// 카드 ID로 한글 이름 찾기와 이름 표의 모양 검증
public class CardNamesTests
{
    private static string[] Lines()
    {
        // 표의 빈 줄 제외
        return CardNameData.Text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
    }

    [TestCase("sv02-269", "모야모")]
    [TestCase("sv10-220", "MC의 분위기 띄우기")]
    [TestCase("sv09-185", "N의 조로아크 ex")]
    [TestCase("sv01-079", "찌리비크")]
    [TestCase("me01-121", "메가시그널")]
    [TestCase("me02.5-001", "민화의 뚜벅쵸")]
    public void 표에_있는_카드는_한글_이름이다(string cardId, string expected)
    {
        // 실행과 확인: 한 줄에 카드가 여럿이어도 각각 찾기
        Assert.That(CardNames.Find(cardId), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("sv99-001")]
    [TestCase("모야모")]
    public void 표에_없는_카드는_null이다(string cardId)
    {
        // 실행과 확인: 이름 없이 계속 진행
        Assert.That(CardNames.Find(cardId), Is.Null);
    }

    [Test]
    public void 표의_모든_카드를_찾을_수_있다()
    {
        // 준비: 표의 카드 ID 전체
        var ids = Lines().SelectMany(line => line.Split('=')[1].Split(',')).ToArray();
        // 실행: 이름 없는 카드와 두 번 적힌 카드 찾기
        var wrong = ids.Where(id => string.IsNullOrWhiteSpace(CardNames.Find(id)))
            .Concat(ids.GroupBy(id => id).Where(group => group.Count() > 1).Select(group => group.Key));
        // 확인: 없음
        Assert.That(wrong, Is.Empty);
    }

    [Test]
    public void 이름의_모든_글자는_폰트_글자_목록에_있다()
    {
        // 준비: 폰트를 구울 때 쓰는 글자 목록
        var baked = File.ReadAllText("Assets/05_Fonts/UsedCharacters.txt");
        // 실행: 목록에 없는 글자 찾기
        var missing = Lines().SelectMany(line => line.Split('=')[0]).Distinct().Where(letter => baked.IndexOf(letter) < 0);
        // 확인: 없음 (있으면 목록에 더하고 폰트를 다시 굽기)
        Assert.That(missing, Is.Empty);
    }
}
