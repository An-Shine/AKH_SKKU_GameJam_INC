using System.Globalization;
using System.Linq;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 클리어한 판의 최고 카드 화면, 불러올 수 없는 세이브의 새 게임 안내도 함께 담당
public sealed class EndingView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private RawImage _cardImage;
    [SerializeField] private TMP_Text _cardText;
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _signOutButton;

    private string _shownCardId;

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _newGameButton.onClick.AddListener(_runner.StartNewGame);
        _signOutButton.onClick.AddListener(_runner.SignOut);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _newGameButton.onClick.RemoveListener(_runner.StartNewGame);
        _signOutButton.onClick.RemoveListener(_runner.SignOut);
        _runner.Changed -= Refresh;
    }

    private void Refresh()
    {
        // 엔딩과 불러올 수 없는 세이브에서만 표시
        var isEnding = _runner.Screen == GameScreen.Ending;
        _panel.SetActive(isEnding || _runner.Screen == GameScreen.BrokenSave);
        _titleText.text = isEnding ? "게임 클리어" : "";
        _messageText.text = _runner.Message ?? (_runner.IsSaveFailed ? "저장 실패" : "");
        _newGameButton.interactable = !_runner.IsBusy;
        _signOutButton.interactable = !_runner.IsBusy;
        ShowCard(isEnding ? _runner.LastBestCard : null);
    }

    private void ShowCard(BestCardSave best)
    {
        // 최고 카드의 등급과 시세, 5등급 이상을 못 뽑은 판이면 비우기
        var row = best == null ? null : _runner.Spec.Grades.FirstOrDefault(grade => grade.Grade == best.Grade);
        _cardText.text = row == null
            ? ""
            : $"{row.Label} ★{best.Grade}\n${best.MarketPrice.ToString("N2", CultureInfo.InvariantCulture)}";

        // 같은 카드면 이미지를 다시 받지 않기
        var cardId = row == null ? null : best.Card.Id;
        if (cardId == _shownCardId)
        {
            return;
        }

        _shownCardId = cardId;
        _cardImage.enabled = false;
        if (cardId != null)
        {
            LoadImageAsync(cardId).Forget();
        }
    }

    private async UniTaskVoid LoadImageAsync(string cardId)
    {
        // 받는 동안 다른 카드로 바뀌었거나 받지 못했으면 등급과 시세만 표시
        var texture = await CardImages.LoadAsync(CardUrl.HighImage(cardId), destroyCancellationToken);
        if (texture != null && cardId == _shownCardId)
        {
            _cardImage.texture = texture;
            _cardImage.enabled = true;
        }
    }
}
