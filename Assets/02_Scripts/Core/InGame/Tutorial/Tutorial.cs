// 새 게임에서 한 번씩 보여 줄 안내, 겹치면 앞의 것부터
public enum Tutorial
{
    // 첫 팩을 사서 팔 때까지 따라 하는 안내
    FirstPack,

    // 등록할 수 없는 싼 카드가 저절로 바구니로 갈 때
    AutoBasket,

    Fever,
    ItemShop,
    NewPack,
    BasketLimit,
    DexComplete,

    // 마지막 팩까지 해금해 목표 금액만 남았을 때
    AllPacks
}
