using System.Collections.Generic;

// 한 판의 저장 데이터
public sealed class GameSave
{
    // 지금 저장 버전
    public const int CurrentVersion = 2;

    // 저장 버전, 빠진 데이터는 0
    public int Version { get; set; }

    // 클리어한 판(완료 세이브) 여부
    public bool HasCleared { get; set; }

    public List<PackSave> Packs { get; set; }

    // 카드 ID → 판매가
    public Dictionary<string, decimal> CardValues { get; set; }

    public decimal RegistrationBonusRate { get; set; }

    public decimal CompletionBonusPerPack { get; set; }

    public decimal SalesEndingAmount { get; set; }

    // 0부터 셈
    public int TutorialHitPackIndex { get; set; }

    // 0부터 셈
    public int AutoProcessPackIndex { get; set; }

    public decimal Money { get; set; }

    public decimal TotalSales { get; set; }

    public decimal IncomeRemainderSeconds { get; set; }

    // 팩 인덱스, 산 순서
    public List<int> Reservations { get; set; }

    // 도감에 등록한 카드 ID
    public List<string> RegisteredIds { get; set; }

    // 담긴 순서
    public List<OpenedCardSave> SellBasket { get; set; }

    // 팩 순서대로 히트가 연속으로 안 나온 팩 수, 천장을 넣기 전의 세이브는 null
    public List<int> FeverCounts { get; set; }

    // ShopItem 순서대로 산 단계, 아이템을 넣기 전의 세이브는 null
    public List<int> ItemLevels { get; set; }

    // 레전더리·미스틱 팩에서 이미 나온 카드 ID, 기록하기 전의 세이브는 null
    public List<string> DrawnIds { get; set; }

    public bool TutorialHitUsed { get; set; }

    // 지금까지 산 팩 수, 세기 전의 세이브는 0
    public int PurchasedPackCount { get; set; }

    // 아직 보여 주지 않은 안내, 안내를 넣기 전의 세이브는 null
    public List<Tutorial> PendingTutorials { get; set; }

    // 최고 카드가 없으면 null
    public BestCardSave BestCard { get; set; }

    // 처리 중인 팩 인덱스, 유휴면 null
    public int? ActivePackIndex { get; set; }

    // 뽑힌 순서
    public List<OpenedCardSave> ActiveCards { get; set; }

    // 처리한 장수
    public int NextCardIndex { get; set; }

    public bool SalesEndingAchieved { get; set; }
}
