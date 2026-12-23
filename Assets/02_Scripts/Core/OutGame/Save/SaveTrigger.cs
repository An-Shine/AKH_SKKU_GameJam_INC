// 저장을 부르는 일의 종류
public enum SaveTrigger
{
    // 정산, 최소 간격 적용
    Settled,

    // 팩 해금
    PackUnlocked,

    // 히트 카드 등록·판매
    HitResolved,

    // 게임 클리어
    GameCleared,

    // 시작 화면으로 나가기
    ExitedToStart,

    // 새 게임 시작
    NewGameStarted
}
