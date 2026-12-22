using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 이메일과 비밀번호를 받는 가게 앞 로그인 화면
public sealed class LoginView : MonoBehaviour
{
    private const string DefaultHint = "처음 온 이메일이면\n자동으로 가입돼요";
    private const float BulbSeconds = 0.5f;

    // 로그인 화면의 진열장이 로딩 화면의 진열장과 겹치는 크기와 위치
    private const float EnterScale = 1.592f;
    private const float EnterSeconds = 0.4f;
    private static readonly Vector2 EnterOffset = new Vector2(541f, 291f);

    [SerializeField] private GameRunner _runner;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private CanvasGroup _panelGroup;
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private GameObject _emailFocus;
    [SerializeField] private GameObject _passwordFocus;
    [SerializeField] private Button _startButton;

    // 실패 때 흔드는 입력 창
    [SerializeField] private RectTransform _window;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private GameObject _errorBox;
    [SerializeField] private TMP_Text _errorText;

    // 번갈아 켜지는 간판 전구와 불이 켜지기 전 가게를 덮는 어둠
    [SerializeField] private GameObject[] _bulbs;
    [SerializeField] private Image _night;

    private Sequence _motion;
    private Vector2 _windowPosition;
    private string _shownError;
    private bool _isShown;
    private bool _needsFocus;

    private void Awake()
    {
        // 흔든 뒤 돌아올 위치 보관
        _windowPosition = _window.anchoredPosition;
        _panel.gameObject.SetActive(false);
    }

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
        _motion?.Kill();
        _window.DOKill();
    }

    private void Update()
    {
        if (!_isShown)
        {
            return;
        }

        // 불이 켜진 뒤 전구 두 묶음을 번갈아 켜기
        var litIndex = Mathf.FloorToInt(Time.unscaledTime / BulbSeconds) % _bulbs.Length;
        for (int i = 0; i < _bulbs.Length; i++)
        {
            _bulbs[i].SetActive(!_night.enabled && i == litIndex);
        }

        // 입력 중인 칸의 테두리 표시와 Tab으로 칸 이동
        _emailFocus.SetActive(_emailInput.isFocused);
        _passwordFocus.SetActive(_passwordInput.isFocused);
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            (_emailInput.isFocused ? _passwordInput : _emailInput).ActivateInputField();
        }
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
        // 화면이 바뀌는 순간에만 들어오고 나가는 연출
        var isShown = _runner.Screen == GameScreen.Login;
        if (_isShown != isShown)
        {
            _isShown = isShown;
            if (isShown)
            {
                PlayOpen();
            }
            else
            {
                PlayEnter();
            }
        }

        if (!isShown)
        {
            return;
        }

        // 요청 중에는 입력 막기
        _emailInput.interactable = !_runner.IsBusy;
        _passwordInput.interactable = !_runner.IsBusy;
        _startButton.interactable = !_runner.IsBusy;

        // 실패는 붉은 상자로, 가입 안내는 도움말 자리에 표시
        var error = _runner.IsError ? _runner.Message : null;
        _errorBox.SetActive(error != null);
        _errorText.text = error ?? "";
        _hintText.text = error != null ? "" : _runner.Message ?? DefaultHint;
        if (error != null && error != _shownError)
        {
            Shake();
        }

        _shownError = error;
        FocusInput();
    }

    private void FocusInput()
    {
        // 입력할 수 있게 된 뒤, 처음에는 이메일이고 실패한 뒤에는 비밀번호부터
        if (_needsFocus && !_runner.IsBusy)
        {
            _needsFocus = false;
            (_emailInput.text == "" ? _emailInput : _passwordInput).ActivateInputField();
        }
    }

    private void Shake()
    {
        // 입력 창을 좌우로 짧게 흔들기
        _needsFocus = true;
        _window.DOKill();
        _window.anchoredPosition = _windowPosition;
        _window.DOPunchAnchorPos(new Vector2(14f, 0f), 0.25f, 12, 0f).SetUpdate(true)
            .OnComplete(() => _window.anchoredPosition = _windowPosition);
    }

    private void PlayOpen()
    {
        // 지난 연출의 크기와 위치 되돌리기
        _motion?.Kill();
        _panel.gameObject.SetActive(true);
        _panel.localScale = Vector3.one;
        _panel.anchoredPosition = Vector2.zero;
        _panelGroup.alpha = 1f;
        _panelGroup.blocksRaycasts = true;
        _needsFocus = true;

        // 어두운 가게에 불이 한 번 깜빡인 뒤 켜지기
        _night.enabled = true;
        _night.color = new Color(_night.color.r, _night.color.g, _night.color.b, 0.7f);
        _motion = DOTween.Sequence().SetUpdate(true)
            .AppendInterval(0.3f)
            .Append(_night.DOFade(0.25f, 0.05f))
            .Append(_night.DOFade(0.6f, 0.1f))
            .AppendInterval(0.1f)
            .Append(_night.DOFade(0f, 0.25f))
            .OnComplete(() => _night.enabled = false);
    }

    private void PlayEnter()
    {
        // 비밀번호를 지우고, 가게로 다가가며 뒤의 로딩 화면으로 이어지기
        _passwordInput.text = "";
        _motion?.Kill();
        _panelGroup.blocksRaycasts = false;
        _motion = DOTween.Sequence().SetUpdate(true)
            .Append(_panel.DOScale(EnterScale, EnterSeconds).SetEase(Ease.InOutCubic))
            .Join(_panel.DOAnchorPos(EnterOffset, EnterSeconds).SetEase(Ease.InOutCubic))
            .Insert(EnterSeconds * 0.5f, _panelGroup.DOFade(0f, EnterSeconds * 0.5f))
            .OnComplete(() => _panel.gameObject.SetActive(false));
    }
}
