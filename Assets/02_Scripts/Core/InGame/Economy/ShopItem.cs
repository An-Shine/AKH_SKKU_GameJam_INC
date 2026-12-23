// 자판기에서 파는 아이템, 세이브에 순서대로 저장되므로 새 값은 맨 뒤에만 추가
public enum ShopItem
{
    // 자동 수익 증가
    PiggyBank,

    // 판매 금액 증가
    RegularCustomer,

    // 앞 4장의 상위 등급 확률 증가
    LuckyCharm,

    // 모든 팩의 Fever 천장 감소
    FeverBooster
}
