using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 클리어 결과의 도감 수와 완성한 팩 수 확인
public sealed class ClearResultTests
{
    [Test]
    public void 도감_칸_수를_더하고_등급마다_칸을_모두_채운_팩만_완성이다()
    {
        // 준비: 카드 3종 가운데 2칸인 두 팩, 첫 팩만 두 칸 등록
        var save = new GameSave
        {
            Packs = new List<PackSave> { Pack("a", "b", "c"), Pack("d", "e", "f") },
            RegisteredIds = new List<string> { "a", "c", "d" },
            TotalSales = 12.5m
        };

        // 실행: 결과 만들기
        var result = new ClearResult(save);

        // 확인: 등록 수, 전체 칸 수, 완성 팩 수, 누적 판매
        Assert.That((result.RegisteredCount, result.CardCount, result.CompletedPackCount, result.TotalSales),
            Is.EqualTo((3, 4, 1, 12.5m)));
    }

    private static PackSave Pack(params string[] ids)
    {
        // 한 등급에 카드를 모두 넣고 도감은 두 칸인 팩
        return new PackSave
        {
            CardsByGrade = new Dictionary<int, List<CardSave>> { [1] = ids.Select(id => new CardSave { Id = id }).ToList() },
            DexCountByGrade = new Dictionary<int, int> { [1] = 2 }
        };
    }
}
