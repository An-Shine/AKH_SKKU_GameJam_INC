using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 받는 중 안내와 통신 실패 때의 다시 시도 화면
public sealed class LoadingView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _retryButton;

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
        // 다시 시도 버튼은 실패했을 때만 표시
        var isFailed = _runner.Screen == GameScreen.Retry;
        _panel.SetActive(isFailed || _runner.Screen == GameScreen.Loading);
        _retryButton.gameObject.SetActive(isFailed);
        _retryButton.interactable = !_runner.IsBusy;
        _messageText.text = _runner.Message ?? "불러오는 중";
    }
}
