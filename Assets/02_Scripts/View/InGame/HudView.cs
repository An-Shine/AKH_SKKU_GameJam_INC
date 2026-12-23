using System;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보유금과 누적 판매액, 다음 팩 해금(모두 해금하면 판매 엔딩)까지의 막대, 안내 문구와 로그아웃 버튼
public sealed class HudView : MonoBehaviour
{
    // 도트 한 개의 화면 크기
    private const float DotSize = 4f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private TMP_Text _moneyLabel;
    [SerializeField] private TMP_Text _salesLabel;
    [SerializeField] private TMP_Text _goalLabel;

    // 칸 그림을 되풀이해 채우는 막대
    [SerializeField] private RectTransform _goalFill;
    [SerializeField] private float _goalCellWidth = 16f;
    [SerializeField] private int _goalCellCount = 19;

    // 문구가 있을 때만 보이는 종이띠
    [SerializeField] private GameObject _notice;
    [SerializeField] private TMP_Text _noticeLabel;
    [SerializeField] private Button _signOutButton;
    [SerializeField] private Color _arriveColor = new Color(1f, 0.89f, 0.54f);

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
        transform.localScale = Vector3.one * (1f + 0.03f * pulse);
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
        _moneyLabel.text = MoneyText.Format(Math.Max(0m, _runner.Game.Money - _pendingIncome));
        var sales = Math.Max(0m, _runner.Game.TotalSales - _pendingIncome);
        _salesLabel.text = MoneyText.Format(sales);

        // 화면의 누적 판매액으로 아직 못 연 첫 팩의 이름과 해금 금액, 모두 열었으면 판매 엔딩 금액을 센트를 올려 두 줄로 표시
        var packs = _runner.Game.Packs;
        var next = Enumerable.Range(0, packs.Count).Where(i => packs[i].Price.UnlockCost > sales).DefaultIfEmpty(-1).First();
        var goal = next >= 0 ? packs[next].Price.UnlockCost.Value : _runner.Game.SalesEndingAmount;
        _goalLabel.text = (next >= 0 ? _runner.Spec.Packs[next].Name + "\n해금 $" : "목표 금액\n$")
            + Math.Ceiling(goal).ToString("N0", CultureInfo.InvariantCulture);

        // 막대는 달성 비율만큼 도트 단위로 올려 첫 판매부터 보이게 늘리기
        var fillWidth = Mathf.Clamp01((float)(sales / goal)) * _goalCellCount * _goalCellWidth;
        _goalFill.sizeDelta = new Vector2(Mathf.Ceil(fillWidth / DotSize) * DotSize, _goalFill.sizeDelta.y);

        // 저장 실패나 로그아웃 실패 안내
        _noticeLabel.text = _runner.Message ?? (_runner.IsSaveFailed ? "저장 실패" : "");
        _notice.SetActive(_noticeLabel.text != "");
        _signOutButton.interactable = !_runner.IsBusy;
    }
}
