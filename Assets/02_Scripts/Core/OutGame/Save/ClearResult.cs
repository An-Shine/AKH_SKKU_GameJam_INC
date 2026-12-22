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
        IsSalesEnding = save.SalesEndingAchieved;

        // 여러 팩에 들어간 카드는 한 번만 세고, 모든 카드를 등록한 팩만 완성으로 세기
        var registeredIds = new HashSet<string>(save.RegisteredIds);
        var packIds = save.Packs.Select(pack => pack.CardsByGrade.Values.SelectMany(cards => cards).Select(card => card.Id).ToArray()).ToArray();
        RegisteredCount = registeredIds.Count;
        CardCount = packIds.SelectMany(ids => ids).Distinct().Count();
        CompletedPackCount = packIds.Count(ids => ids.All(registeredIds.Contains));
    }

    // 없으면 null
    public BestCardSave BestCard { get; }

    public decimal TotalSales { get; }

    // 판매 목표를 채웠으면 true, 도감만 완성했으면 false
    public bool IsSalesEnding { get; }

    public int RegisteredCount { get; }

    public int CardCount { get; }

    public int CompletedPackCount { get; }
}
