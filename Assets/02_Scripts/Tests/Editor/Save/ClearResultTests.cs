using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 클리어 결과의 도감 수와 완성한 팩 수 확인
public sealed class ClearResultTests
{
    [Test]
    public void 두_팩에_들어간_카드는_한_번만_세고_모두_등록한_팩만_완성이다()
    {
        // 준비: 카드 b를 함께 쓰는 두 팩, 첫 팩만 모두 등록
        var save = new GameSave
        {
            Packs = new List<PackSave> { Pack("a", "b"), Pack("b", "c") },
            RegisteredIds = new List<string> { "a", "b" },
            TotalSales = 12.5m,
            SalesEndingAchieved = true
        };

        // 실행: 결과 만들기
        var result = new ClearResult(save);

        // 확인: 등록 수, 전체 수, 완성 팩 수, 누적 판매, 엔딩 종류
        Assert.That((result.RegisteredCount, result.CardCount, result.CompletedPackCount, result.TotalSales, result.IsSalesEnding),
            Is.EqualTo((2, 3, 1, 12.5m, true)));
    }

    private static PackSave Pack(params string[] ids)
    {
        // 한 등급에 카드를 모두 넣은 팩
        return new PackSave
        {
            CardsByGrade = new Dictionary<int, List<CardSave>> { [1] = ids.Select(id => new CardSave { Id = id }).ToList() }
        };
    }
}
