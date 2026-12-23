using UnityEngine;
using UnityEngine.UI;

// 카드 이미지 파일의 네 모서리에 칠해진 검은색이 보이지 않게 둥글게 잘라 그리기
public sealed class RoundedCorners : BaseMeshEffect
{
    // 카드 이미지(600×825)의 모서리 둥글기를 가로와 세로 비율로 나타낸 값, 번진 테두리까지 잘리게 조금 크게
    private const float RadiusX = 0.055f;
    private const float RadiusY = 0.04f;
    private const int StepsPerCorner = 8;

    // 가장자리를 부드럽게 흐리는 너비
    private const float Feather = 1f;

    public override void ModifyMesh(VertexHelper vertexHelper)
    {
        if (!IsActive())
        {
            return;
        }

        // 가운데 점에서 부채꼴로 채우고 바깥 한 겹은 투명하게
        var rect = graphic.rectTransform.rect;
        var color = graphic.color;
        var clear = new Color(color.r, color.g, color.b, 0f);
        var radius = new Vector2(rect.width * RadiusX, rect.height * RadiusY);
        vertexHelper.Clear();
        AddVertex(vertexHelper, rect, rect.center, color);
        for (int i = 0; i < 4 * (StepsPerCorner + 1); i++)
        {
            // 오른쪽 위부터 시계 반대 방향으로 모서리마다 90도씩
            var corner = i / (StepsPerCorner + 1);
            var angle = (corner + (float)(i % (StepsPerCorner + 1)) / StepsPerCorner) * Mathf.PI / 2f;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var arcCenter = new Vector2(
                corner == 0 || corner == 3 ? rect.xMax - radius.x : rect.xMin + radius.x,
                corner < 2 ? rect.yMax - radius.y : rect.yMin + radius.y);
            AddVertex(vertexHelper, rect, arcCenter + direction * (radius - Vector2.one * Feather), color);
            AddVertex(vertexHelper, rect, arcCenter + direction * radius, clear);
        }

        var count = 4 * (StepsPerCorner + 1);
        for (int i = 0; i < count; i++)
        {
            var inner = 1 + i * 2;
            var next = 1 + (i + 1) % count * 2;
            vertexHelper.AddTriangle(0, next, inner);
            vertexHelper.AddTriangle(inner, next, next + 1);
            vertexHelper.AddTriangle(inner, next + 1, inner + 1);
        }
    }

    private static void AddVertex(VertexHelper vertexHelper, Rect rect, Vector2 position, Color color)
    {
        // 이미지에서 같은 자리의 색 사용
        vertexHelper.AddVert(position, color, Rect.PointToNormalized(rect, position));
    }
}
