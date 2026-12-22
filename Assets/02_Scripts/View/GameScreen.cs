// 지금 보여 줄 화면
public enum GameScreen
{
    // 이메일과 비밀번호 입력
    Login,

    // 세이브나 카드를 받는 중
    Loading,

    // 플레이 중
    Playing,

    // 클리어한 판의 최고 카드와 새 게임 버튼
    Ending,

    // 불러올 수 없는 세이브, 새 게임 버튼
    BrokenSave,

    // 통신 실패, 다시 시도 버튼
    Retry
}
