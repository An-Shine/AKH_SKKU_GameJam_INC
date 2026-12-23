using System;
using UnityEngine;

// 대화 항목의 Target 이름으로 찾는, 안내할 곳과 말풍선 자리
[Serializable]
public sealed class TutorialTarget
{
    [SerializeField] private string _name;

    // 비워 두면 작업대에 놓인 카드
    [SerializeField] private RectTransform _rect;

    // 안내할 곳에서 말풍선이 있는 방향, 상하좌우 중 하나
    [SerializeField] private Vector2 _side;
    [SerializeField] private Vector2 _offset;

    // 꼬리와 금색 테두리로 가리킬지 여부
    [SerializeField] private bool _isPointed;

    public string Name => _name;

    public RectTransform Rect => _rect;

    public Vector2 Side => _side;

    public Vector2 Offset => _offset;

    public bool IsPointed => _isPointed;
}
