using DG.Tweening;
using TMPro;
using UnityEngine;

// 정산한 카드 장수와 실제 판매 금액의 짧은 결과 표시
public sealed class SaleResultView : MonoBehaviour
{
    private const float DisplaySeconds = 2f;

    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _countLabel;
    [SerializeField] private TMP_Text _amountLabel;

    private Tween _hideDelay;

    private void Awake()
    {
        // 첫 판매 전에는 결과 박스 숨기기
        _panel.SetActive(false);
    }

    public void Show(int cardCount, decimal amount)
    {
        // 판매가 없거나 실제 수입이 없는 호출 차단
        if (cardCount <= 0 || amount <= 0m)
        {
            return;
        }

        // 연속 정산은 이전 결과를 교체하고 표시 시간 재시작
        _hideDelay?.Kill();
        _countLabel.text = $"총 {cardCount}장 판매";
        _amountLabel.text = MoneyText.Format(amount);
        _panel.SetActive(true);
        _hideDelay = DOVirtual.DelayedCall(DisplaySeconds, Hide).SetUpdate(true);
    }

    public void Hide()
    {
        // 화면 전환과 표시 시간 종료 시 타이머와 결과 정리
        _hideDelay?.Kill();
        _hideDelay = null;
        if (_panel)
        {
            _panel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        // 종료 뒤 이전 판매 결과가 다시 뜨지 않게 정리
        Hide();
    }
}
