using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 오른쪽 위 일시정지 버튼, 누르면 게임을 멈추고 계산대에서 영수증 모양 메뉴 꺼내기
public sealed class PauseView : MonoBehaviour
{
    private const float PrintSeconds = 0.25f;

    // 도트 한 개의 화면 크기
    private const float DotSize = 4f;

    [SerializeField] private GameRunner _runner;
    [SerializeField] private Button _pauseButton;
    [SerializeField] private GameObject _panel;
    [SerializeField] private RectTransform _receipt;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private TMP_Text _musicLabel;
    [SerializeField] private Slider _effectSlider;
    [SerializeField] private TMP_Text _effectLabel;
    [SerializeField] private Button _signOutButton;

    // 웹에서는 게임을 끌 수 없어 로그아웃과 같은 동작
    [SerializeField] private Button _quitButton;

    private float _printTime;

    private void Awake()
    {
        _panel.SetActive(false);
    }

    private void OnEnable()
    {
        // 버튼과 화면 갱신 연결
        _pauseButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _signOutButton.onClick.AddListener(SignOut);
        _quitButton.onClick.AddListener(SignOut);
        _musicSlider.onValueChanged.AddListener(ChangeMusic);
        _effectSlider.onValueChanged.AddListener(ChangeEffect);
        _runner.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // 연결 해제와 멈춘 시간 복구
        _pauseButton.onClick.RemoveListener(Open);
        _closeButton.onClick.RemoveListener(Close);
        _signOutButton.onClick.RemoveListener(SignOut);
        _quitButton.onClick.RemoveListener(SignOut);
        _musicSlider.onValueChanged.RemoveListener(ChangeMusic);
        _effectSlider.onValueChanged.RemoveListener(ChangeEffect);
        _runner.Changed -= Refresh;
        SetPaused(false);
    }

    private void Update()
    {
        // 게임 시간이 멈춰 있어도 영수증은 도트 단위로 출력
        if (_panel.activeSelf && _printTime < PrintSeconds)
        {
            _printTime += Time.unscaledDeltaTime;
            PoseReceipt();
        }
    }

    private void Open()
    {
        if (_runner.Screen != GameScreen.Playing)
        {
            return;
        }

        // 저장된 볼륨을 소리 없이 표시하고 멈추기
        SetPaused(true);
        _musicSlider.SetValueWithoutNotify(SoundPlayer.MusicVolume * _musicSlider.maxValue);
        _effectSlider.SetValueWithoutNotify(SoundPlayer.EffectVolume * _effectSlider.maxValue);
        RefreshVolumes();
        _printTime = 0f;
        PoseReceipt();
        _panel.SetActive(true);
    }

    private void Close()
    {
        _panel.SetActive(false);
        SetPaused(false);
    }

    private void SignOut()
    {
        // 저장 화면으로 넘어가기 전에 멈춘 시간 복구
        Close();
        _runner.SignOut();
    }

    private void ChangeMusic(float value)
    {
        SoundPlayer.MusicVolume = value / _musicSlider.maxValue;
        RefreshVolumes();
    }

    private void ChangeEffect(float value)
    {
        // 바뀐 크기를 바로 들을 수 있게 한 칸마다 소리 내기
        SoundPlayer.EffectVolume = value / _effectSlider.maxValue;
        RefreshVolumes();
        SoundPlayer.Play(Sound.Click);
    }

    private void RefreshVolumes()
    {
        _musicLabel.text = Mathf.RoundToInt(_musicSlider.normalizedValue * 100f) + "%";
        _effectLabel.text = Mathf.RoundToInt(_effectSlider.normalizedValue * 100f) + "%";
    }

    private void PoseReceipt()
    {
        // 입구에 가려진 위쪽에서 점점 느리게 내려오기
        var left = 1f - Mathf.Clamp01(_printTime / PrintSeconds);
        var offset = _receipt.rect.height * left * left * left;
        _receipt.anchoredPosition = new Vector2(0f, Mathf.Round(offset / DotSize) * DotSize);
    }

    private void Refresh()
    {
        // 통신 중에는 열지 못하고, 다른 화면으로 넘어가면 바로 닫기
        _pauseButton.interactable = !_runner.IsBusy;
        if (_panel.activeSelf && _runner.Screen != GameScreen.Playing)
        {
            Close();
        }
    }

    private static void SetPaused(bool isPaused)
    {
        // 게임 시간과, 시간 배율을 따르지 않는 트윈까지 함께 멈추기
        Time.timeScale = isPaused ? 0f : 1f;
        DOTween.unscaledTimeScale = Time.timeScale;
    }
}
