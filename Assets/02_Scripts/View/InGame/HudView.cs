using System;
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
    [SerializeField] private Color _arriveColor = new Color(0.77f, 0.4f, 0.04f);

    // 판매 연출에서 아직 동전이 닿지 않아 표시를 미룬 금액
    private decimal _pendingIncome;
    private Color _salesColor;

    // 판매 연출의 동전이 도착할 누적 판매 글자 중심
    public Vector3 SalesPosition => _salesLabel.rectTransform.TransformPoint(_salesLabel.rectTransform.rect.center);

    private void Awake()
    {
        // 동전 도착 뒤 되돌릴 글자 색 보관
        _salesColor = _salesLabel.color;
    }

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

    // pulse: 동전이 막 닿았으면 1, 시간이 지나면 0
    public void ShowIncome(decimal pendingIncome, float pulse)
    {
        // 동전이 닿은 만큼 커진 숫자판과 글자 색
        transform.localScale = Vector3.one * (1f + 0.07f * pulse);
        _salesLabel.color = pulse > 0f ? _arriveColor : _salesColor;

        // 표시할 금액이 바뀐 경우에만 갱신
        if (_pendingIncome != pendingIncome)
        {
            _pendingIncome = pendingIncome;
            Refresh();
        }
    }

    private void Refresh()
    {
        // 플레이 중에만 갱신
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        // 연출 중 구매로 보유금이 미룬 금액보다 적어도 음수로 보이지 않게 제한
        _moneyLabel.text = "보유금 " + MoneyText.Format(Math.Max(0m, _runner.Game.Money - _pendingIncome));
        _salesLabel.text = "누적 판매 " + MoneyText.Format(Math.Max(0m, _runner.Game.TotalSales - _pendingIncome));
        _noticeLabel.text = _runner.Message ?? (_runner.IsSaveFailed ? "저장 실패" : "");
        _signOutButton.interactable = !_runner.IsBusy;
    }
}
