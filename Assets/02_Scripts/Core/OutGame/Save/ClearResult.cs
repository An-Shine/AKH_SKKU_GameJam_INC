using System.Collections.Generic;
using System.Linq;

// 클리어 화면에 보일 한 판의 결과
public sealed class ClearResult
{
    public ClearResult(GameSave save)
    {
        // 저장 데이터에 이미 있는 값 옮기기
        BestCard = save.BestCard;
        TotalSales = save.TotalSales;

        // 등급마다 정한 칸을 모두 채운 팩만 완성으로 세기, 칸 수가 없던 세이브는 수록 카드 전부
        var registeredIds = new HashSet<string>(save.RegisteredIds);
        var slots = save.Packs.Select(pack => pack.CardsByGrade.Select(pair => (
            Total: pack.DexCountByGrade == null ? pair.Value.Count : pack.DexCountByGrade.TryGetValue(pair.Key, out int count) ? count : 0,
            Registered: pair.Value.Count(card => registeredIds.Contains(card.Id)))).ToArray()).ToArray();
        RegisteredCount = registeredIds.Count;
        CardCount = slots.SelectMany(grades => grades).Sum(grade => grade.Total);
        CompletedPackCount = slots.Count(grades => grades.All(grade => grade.Registered >= grade.Total));
    }

    // 없으면 null
    public BestCardSave BestCard { get; }

    public decimal TotalSales { get; }

    public int RegisteredCount { get; }

    // 모든 팩의 도감 칸 수
    public int CardCount { get; }

    public int CompletedPackCount { get; }
}
