using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 구매 목록의 접기 버튼과 중단 가능한 좌우 슬라이드
public sealed class PrototypePackPanelView : MonoBehaviour
{
    [SerializeField] private RectTransform _panel;
    [SerializeField] private Button _toggleButton;
    [SerializeField] private TMP_Text _toggleLabel;
    [SerializeField] private TMP_Text[] _gradeLabels;

    private Tween _slide;
    private float _openX;
    private bool _isCollapsed;

    private void Awake()
    {
        // 열린 위치 저장과 접기 입력 연결
        _openX = _panel.anchoredPosition.x;
        _toggleButton.onClick.AddListener(Toggle);
        _toggleLabel.text = "<";

        // 빌드 기본 기획 표의 팩 등급 이름을 영문 UI 표기로 연결
        if (_gradeLabels != null)
        {
            var packs = SpecParser.Parse(null, null, null, null).Packs;
            for (int i = 0; i < _gradeLabels.Length && i < packs.Count; i++)
            {
                _gradeLabels[i].text = EnglishGrade(packs[i].Name);
            }
        }
    }

    private static string EnglishGrade(string name)
    {
        // 한글 폰트 연결 전 데이터 이름의 영문 대응 표기
        switch (name)
        {
            case "레어 팩": return "Rare";
            case "에픽 팩": return "Epic";
            case "유니크 팩": return "Unique";
            case "레전더리 팩": return "Legendary";
            case "미스틱 팩": return "Mystic";
            default: return name;
        }
    }

    private void Toggle()
    {
        // 진행 중 슬라이드를 현재 위치에서 반대 방향으로 전환
        _isCollapsed = !_isCollapsed;
        _toggleLabel.text = _isCollapsed ? ">" : "<";
        _slide?.Kill();
        float target = _isCollapsed ? -_panel.rect.width : _openX;
        _slide = _panel.DOAnchorPosX(target, 0.24f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    private void OnDestroy()
    {
        // 잔여 트윈과 직접 연결한 입력 정리
        _slide?.Kill();
        if (_toggleButton)
        {
            _toggleButton.onClick.RemoveListener(Toggle);
        }
    }
}
