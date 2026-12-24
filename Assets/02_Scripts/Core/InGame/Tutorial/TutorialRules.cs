using System;
using System.Linq;

// 첫 팩 안내의 진행 단계와 상황별 안내를 보여 줄 때 판정
public static class TutorialRules
{
    // 첫 팩 안내의 마지막 단계
    public const int LastStep = 13;

    // Fever 안내를 보여 줄 게이지와 바구니 안내를 보여 줄 남은 자리
    private const int FeverCountToShow = 2;
    private const int BasketRoomToShow = 3;

    // 아이템 자판기를 열어 줄 구매한 팩 수
    private const int PurchasesToShowItemShop = 3;

    // 끝낸 단계 번호: 1 시작, 2 구매, 3 개봉, 4 뒤집기, 5 판매 바구니, 6 도감 등록, 7 남은 카드, 8 정산
    // 9단계부터의 설명과 도감 열기는 게임 상태에 남지 않아 화면이 판단
    // isCardFaceUp: 맨 윗장을 뒤집었는지 여부
    public static int DoneStep(Game game, bool isCardFaceUp)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        // 한 번이라도 팔았으면 정산까지 배운 것
        if (game.TotalSales > 0m)
        {
            return 8;
        }

        // 처리 중이면 넘긴 장수로 판정
        if (game.IsBusy)
        {
            return game.NextCardIndex == 0 ? (isCardFaceUp ? 4 : 3) : Math.Min(4 + game.NextCardIndex, 6);
        }

        // 팩이 없으면 처리한 카드와 예약으로 판정
        var hasHandledCard = game.Dex.SellBasket.Count > 0 || game.Dex.RegisteredIds.Count > 0;
        return hasHandledCard ? 7 : game.Reservations.Count > 0 ? 2 : 1;
    }

    // 게임 상태만으로 정해지는 상황별 안내의 때, 화면 동작이 필요한 안내는 항상 false
    public static bool IsDue(Game game, Tutorial tutorial)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        switch (tutorial)
        {
            case Tutorial.Fever:
                return Enumerable.Range(0, game.Packs.Count).Any(index => game.FeverCount(index) >= FeverCountToShow);
            case Tutorial.ItemShop:
                // 팩을 충분히 사 보고 가장 싼 아이템을 살 수 있을 때
                return game.PurchasedPackCount >= PurchasesToShowItemShop
                    && Enumerable.Range(0, ItemShop.ItemCount).Any(index => ItemShop.NextPrice((ShopItem)index, 0) <= game.Money);
            case Tutorial.NewPack:
                return game.Packs.Count > 1 && game.IsUnlocked(1);
            case Tutorial.BasketLimit:
                return game.Dex.SellBasket.Count >= Game.MaxBasketCards - BasketRoomToShow;
            case Tutorial.DexComplete:
                return game.CompletionBonusRate > 0m;
            case Tutorial.AllPacks:
                return Enumerable.Range(0, game.Packs.Count).All(game.IsUnlocked);
            default:
                return false;
        }
    }
}
