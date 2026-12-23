using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 받는 중 진열장과 진행 막대, 통신 실패 때의 다시 시도 화면
public sealed class LoadingView : MonoBehaviour
{
    private const string Tip = "팩 도감을 완성하면 모든 카드를 더 비싸게 팔 수 있어요";
    private const string RetryGuide = "연결을 확인하고 다시 시도해 주세요";
    // 팩 하나가 좌우로 한 번 기우는 시간과 각도, 다섯 팩이 끝난 뒤 쉬는 시간
    private const float ShakeSeconds = 0.5f;
    private const float ShakeAngle = 9f;
    private const float ShakeRestSeconds = 0.5f;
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
    private float _shakeTime;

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

    private void Update()
    {
        // 받는 동안 왼쪽 팩부터 하나씩 흔들고, 화면을 닫거나 실패하면 똑바로 세우고 처음부터
        _shakeTime = _runner.Screen == GameScreen.Loading ? _shakeTime + Time.deltaTime : 0f;
        var time = _shakeTime % (_packs.Length * ShakeSeconds + ShakeRestSeconds);
        for (int i = 0; i < _packs.Length; i++)
        {
            var progress = Mathf.Clamp01(time / ShakeSeconds - i);
            _packs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * 2f * Mathf.PI) * ShakeAngle);
        }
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

        // 다시 시도 버튼은 실패했을 때만, 막대와 퍼센트는 새 게임을 준비할 때만
        var progress = _runner.Progress;
        var isPreparing = !isFailed && progress.Step != LoadingStep.None;
        _retryButton.gameObject.SetActive(isFailed);
        _retryButton.interactable = !_runner.IsBusy;
        _titleText.text = TitleOf(isPreparing);
        _guideText.text = isFailed ? RetryGuide : Tip;
        _countText.text = isPreparing ? $"{Mathf.FloorToInt(progress.Ratio * 100f)} %" : "";
        _bar.SetActive(isPreparing);
        _barFill.sizeDelta = new Vector2(Mathf.FloorToInt(progress.Ratio * _barCellCount) * _barCellWidth, _barFill.sizeDelta.y);
        RefreshPacks(isFailed);
        RefreshPrices();
    }

    private string TitleOf(bool isPreparing)
    {
        // 새 게임을 준비할 때는 하는 일, 그 밖에는 실패 이유나 안내 표시
        return isPreparing ? "작업대 정리하는 중" : _runner.Message ?? "불러오는 중";
    }

    private void RefreshPacks(bool isFailed)
    {
        // 실패하면 진열장의 불 끄기
        foreach (var pack in _packs)
        {
            pack.color = isFailed ? UnlitColor : Color.white;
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
