using System;

// 기획 표 grades의 한 줄 (이 이슈에서는 등급과 rarity만)
public readonly struct GradeSpec
{
    public GradeSpec(int grade, string rarity)
    {
        // 등급은 1 이상만 허용
        if (grade < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(grade), grade, "등급은 1 이상");
        }

        // rarity는 null과 빈 글자 거부
        if (string.IsNullOrEmpty(rarity))
        {
            throw new ArgumentException("rarity가 비어 있음", nameof(rarity));
        }

        // 값 저장
        Grade = grade;
        Rarity = rarity;
    }

    public int Grade { get; }

    public string Rarity { get; }
}