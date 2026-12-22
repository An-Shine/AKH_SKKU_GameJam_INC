using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 받는 중 진열장과 진행 막대, 통신 실패 때의 다시 시도 화면
public sealed class LoadingView : MonoBehaviour
{
    private const string Tip = "히트 카드를 보관하면 그 팩의 히트 확률이 올라요";
    private const string RetryGuide = "연결을 확인하고 다시 시도해 주세요";
    private static readonly Color UnlitColor = new Color(0.5f, 0.38f, 0.34f);

    [SerializeField] private GameRunner _runner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _countText;
    [SerializeField] private TMP_Text _guideText;
    [SerializeField] private Button _retryButton;

    // 칸 그림을 되풀이해 채우는 막대
    [SerializeField] private GameObject _bar;
    [SerializeField] private RectTransform _barFill;
    [SerializeField] private float _barCellWidth = 28f;
    [SerializeField] private int _barCellCount = 35;

    // 팩 순서대로 진열장의 팩과 가격표
    [SerializeField] private Image[] _packs;
    [SerializeField] private RectTransform[] _priceTags;
    [SerializeField] private TMP_Text[] _priceTexts;

    private bool _hasPrices;

    private void OnEnable()
    {
        // 다시 시도 버튼과 화면 갱신 연결
        _retryButton.onClick.AddListener(_runner.Retry);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _retryButton.onClick.RemoveListener(_runner.Retry);
        _runner.Changed -= Refresh;
    }

    private void Refresh()
    {
        // 받는 중이거나 실패했을 때만 표시
        var isFailed = _runner.Screen == GameScreen.Retry;
        var isShown = isFailed || _runner.Screen == GameScreen.Loading;
        _panel.SetActive(isShown);
        if (!isShown)
        {
            return;
        }

        // 다시 시도 버튼은 실패했을 때만, 막대와 개수는 새 게임을 준비할 때만
        var progress = _runner.Progress;
        var hasCount = progress.Total > 0;
        _retryButton.gameObject.SetActive(isFailed);
        _retryButton.interactable = !_runner.IsBusy;
        _titleText.text = TitleOf(progress.Step);
        _guideText.text = isFailed ? RetryGuide : Tip;
        _countText.text = hasCount ? $"{progress.Count}/{progress.Total}" : "";
        _bar.SetActive(progress.Step != LoadingStep.None);
        _barFill.sizeDelta = new Vector2(Mathf.FloorToInt(progress.Ratio * _barCellCount) * _barCellWidth, _barFill.sizeDelta.y);
        RefreshPacks(isFailed, progress);
        RefreshPrices();
    }

    private string TitleOf(LoadingStep step)
    {
        // 새 게임 준비는 단계마다 하는 일 표시
        switch (step)
        {
            case LoadingStep.Cards: return "카드 목록 받는 중";
            case LoadingStep.Prices: return "가격표 붙이는 중";
            case LoadingStep.Images: return "카드 그림 받는 중";
            default: return _runner.Message ?? "불러오는 중";
        }
    }

    private void RefreshPacks(bool isFailed, LoadingProgress progress)
    {
        // 시세를 받은 만큼 왼쪽 팩부터 밝히기
        var litCount = isFailed || progress.Step == LoadingStep.Cards ? 0
            : progress.Step == LoadingStep.Prices ? Mathf.FloorToInt(progress.Ratio * _packs.Length)
            : _packs.Length;
        for (int i = 0; i < _packs.Length; i++)
        {
            _packs[i].color = i < litCount ? Color.white : UnlitColor;
        }
    }

    private void RefreshPrices()
    {
        // 가격이 정해진 판이 생긴 순간 가격표를 하나씩 붙이기
        var game = _runner.Game;
        var hasPrices = game != null;
        for (int i = 0; i < _priceTags.Length; i++)
        {
            _priceTags[i].gameObject.SetActive(hasPrices);
            if (!hasPrices || _hasPrices)
            {
                continue;
            }

            _priceTexts[i].text = MoneyText.Format(game.Packs[i].Price.Price);
            _priceTags[i].DOKill();
            _priceTags[i].localScale = Vector3.zero;
            DOTween.Sequence().SetUpdate(true).SetLink(_priceTags[i].gameObject)
                .AppendInterval(i * 0.06f)
                .Append(_priceTags[i].DOScale(1f, 0.2f).From(1.4f, false).SetEase(Ease.OutCubic));
        }

        _hasPrices = hasPrices;
    }
}
