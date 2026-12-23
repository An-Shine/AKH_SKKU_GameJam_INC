using System.Linq;
using NUnit.Framework;

// 빌드에 넣어 둔 카드 시세 테스트
public class CardPricesTests
{
    [Test]
    public void 시세_등급_카드는_두_장만_빼고_모두_시세가_있다()
    {
        // 준비: 시세로 가격을 정하는 5~8등급 카드 ID
        var ids = Enumerable.Range(5, 4).SelectMany(grade => CardList.CandidatesByGrade[grade]).Select(card => card.Id).ToList();

        // 실행과 확인: 시세를 구하지 못한 두 장만 빠짐
        Assert.That(ids.Where(id => !CardPrices.ById.ContainsKey(id)), Is.EquivalentTo(new[] { "sv07-174", "sv09-178" }));
        Assert.That(CardPrices.ById.Keys.Except(ids), Is.Empty);
    }

    [Test]
    public void 시세는_모두_0보다_크다()
    {
        Assert.That(CardPrices.ById.Where(pair => pair.Value <= 0m), Is.Empty);
    }
}
