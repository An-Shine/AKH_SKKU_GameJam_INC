using System;
using System.Linq;
using NUnit.Framework;

// 빌드에 넣어 둔 등급별 카드 후보 테스트
public class CardListTests
{
    [Test]
    public void 등급마다_카드_수가_기획서의_표와_같다()
    {
        var counts = CardList.CandidatesByGrade.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value.Count));
        Assert.That(counts, Is.EqualTo(new[] { (1, 1455), (2, 1027), (3, 358), (4, 327), (5, 373), (6, 74), (7, 507), (8, 228) }));
    }

    [Test]
    public void 이미지_없는_sve_세트만_빼고_이름_표의_카드와_같다()
    {
        // 준비: 이름 표의 카드 ID 전체에서 이미지가 없어 카드풀에 넣지 않는 기본 에너지 세트 제외
        var named = CardNameData.Text.Split('\n').Where(line => line.Contains("=")).SelectMany(line => line.Trim().Split('=')[1].Split(','))
            .Where(id => !id.StartsWith("sve-", StringComparison.Ordinal));

        // 실행과 확인: 순서만 다르고 겹치거나 빠진 카드 없음
        Assert.That(CardList.CandidatesByGrade.Values.SelectMany(cards => cards).Select(card => card.Id).OrderBy(id => id, StringComparer.Ordinal),
            Is.EqualTo(named.OrderBy(id => id, StringComparer.Ordinal)));
    }

    [TestCase(1, "me04-001")]
    [TestCase(5, "sv06.5-080")]
    [TestCase(8, "sv06.5-090")]
    public void 카드가_제_등급에_들어_있다(int grade, string cardId)
    {
        Assert.That(CardList.CandidatesByGrade[grade].Select(card => card.Id), Does.Contain(cardId));
    }
}
