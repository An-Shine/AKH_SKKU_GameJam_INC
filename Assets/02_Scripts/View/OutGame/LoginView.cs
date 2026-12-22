using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 이메일과 비밀번호를 받는 로그인 화면
public sealed class LoginView : MonoBehaviour
{
    [SerializeField] private GameRunner _runner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private Button _startButton;
    [SerializeField] private TMP_Text _messageText;

    private void OnEnable()
    {
        // 시작 버튼과 비밀번호 칸의 Enter를 같은 동작으로 연결
        _startButton.onClick.AddListener(Submit);
        _passwordInput.onSubmit.AddListener(SubmitByEnter);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제
        _startButton.onClick.RemoveListener(Submit);
        _passwordInput.onSubmit.RemoveListener(SubmitByEnter);
        _runner.Changed -= Refresh;
    }

    private void SubmitByEnter(string password)
    {
        // Enter로 시작
        Submit();
    }

    private void Submit()
    {
        // 앞뒤 공백은 복사할 때 자주 섞여 이메일에서만 제거
        _runner.Submit(_emailInput.text.Trim(), _passwordInput.text);
    }

    private void Refresh()
    {
        // 다른 화면으로 넘어가면 비밀번호 지우기
        var isShown = _runner.Screen == GameScreen.Login;
        _panel.SetActive(isShown);
        if (!isShown)
        {
            _passwordInput.text = "";
            return;
        }

        // 요청 중에는 입력 막기
        _emailInput.interactable = !_runner.IsBusy;
        _passwordInput.interactable = !_runner.IsBusy;
        _startButton.interactable = !_runner.IsBusy;
        _messageText.text = _runner.Message ?? "";
    }
}
