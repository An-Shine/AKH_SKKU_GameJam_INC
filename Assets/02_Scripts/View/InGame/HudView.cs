using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보유금과 누적 판매액, 안내 문구와 로그아웃 버튼
public sealed class HudView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private TMP_Text _moneyLabel;
    [SerializeField] private TMP_Text _salesLabel;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private Button _signOutButton;

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _signOutButton.onClick.AddListener(_runner.SignOut);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _signOutButton.onClick.RemoveListener(_runner.SignOut);
        _runner.Changed -= Refresh;
    }

    private void Refresh()
    {
        // 플레이 중에만 갱신
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        _moneyLabel.text = "보유금 " + MoneyText.Format(_runner.Game.Money);
        _salesLabel.text = "누적 판매 " + MoneyText.Format(_runner.Game.TotalSales);
        _noticeLabel.text = _runner.Message ?? (_runner.IsSaveFailed ? "저장 실패" : "");
        _signOutButton.interactable = !_runner.IsBusy;
    }
}
