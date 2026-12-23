// 게임에서 내는 효과음, 씬에 번호로 저장되므로 새 값은 맨 뒤에만 추가
public enum Sound
{
    // 버튼
    Click,
    Tab,
    Back,
    Error,

    // 팩 구매와 개봉
    PackBuy,
    PackChoose,
    PackTear,
    PackOpen,
    CardDeal,

    // 카드 공개
    CardFlip,
    RevealCommon,
    RevealRare,
    RevealHit,
    RevealTop,

    // 카드 분류
    DexRegister,
    BasketDrop,
    HitPickUp,
    HitKeep,

    // 판매 연출
    SaleCount,
    SaleDone,
    Coin,

    // 도감과 진행
    DexOpen,
    PackComplete,
    PackUnlock,
    GameClear,

    // 5번째 카드의 빛 승급
    GlowUpgrade,

    // 히트 카드가 터지기 전 빛 모으기
    HitCharge
}
