using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 안내하는 곳만 뚫고 화면을 어둡게 덮는 그림, 뚫린 곳만 클릭 통과
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialDim : MaskableGraphic, ICanvasRaycastFilter, IPointerClickHandler
{
    // 밝힐 사각형, 서로 겹쳐도 됨
    private readonly List<Rect> _holes = new List<Rect>();
    private bool _isBlockingAll;

    // 어두운 곳이나 막은 화면을 클릭
    public event Action Clicked;

    // isBlockingAll: 밝힌 곳의 클릭도 막을지 여부
    public void SetHoles(IReadOnlyList<Rect> holes, bool isBlockingAll)
    {
        _isBlockingAll = isBlockingAll;
        if (_holes.SequenceEqual(holes))
        {
            return;
        }

        _holes.Clear();
        _holes.AddRange(holes);
        SetVerticesDirty();
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var point);
        return _isBlockingAll || !IsInHole(point);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Clicked?.Invoke();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        // 구멍의 모서리로 화면을 바둑판처럼 나누고 구멍 밖의 칸만 그리기
        vh.Clear();
        var area = rectTransform.rect;
        var xs = Edges(area.xMin, area.xMax, _holes.SelectMany(hole => new[] { hole.xMin, hole.xMax }));
        var ys = Edges(area.yMin, area.yMax, _holes.SelectMany(hole => new[] { hole.yMin, hole.yMax }));
        for (int y = 0; y < ys.Length - 1; y++)
        {
            for (int x = 0; x < xs.Length - 1; x++)
            {
                if (!IsInHole(new Vector2((xs[x] + xs[x + 1]) / 2f, (ys[y] + ys[y + 1]) / 2f)))
                {
                    AddQuad(vh, xs[x], ys[y], xs[x + 1], ys[y + 1]);
                }
            }
        }
    }

    private static float[] Edges(float min, float max, IEnumerable<float> values)
    {
        return values.Where(value => value > min && value < max).Append(min).Append(max).Distinct().OrderBy(value => value).ToArray();
    }

    private bool IsInHole(Vector2 point)
    {
        return _holes.Any(hole => hole.Contains(point));
    }

    private void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax)
    {
        var start = vh.currentVertCount;
        vh.AddVert(new Vector3(xMin, yMin), color, Vector2.zero);
        vh.AddVert(new Vector3(xMin, yMax), color, Vector2.zero);
        vh.AddVert(new Vector3(xMax, yMax), color, Vector2.zero);
        vh.AddVert(new Vector3(xMax, yMin), color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
