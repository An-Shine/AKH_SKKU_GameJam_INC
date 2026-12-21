using System;
using System.Collections.Generic;

// rarity 글자로 등급을 찾는 표
public sealed class GradeTable
{
    private readonly Dictionary<string, int> _gradeByRarity = new Dictionary<string, int>(StringComparer.Ordinal);

    public GradeTable(IReadOnlyList<GradeSpec> specs)
    {
        // 표 없음 거부
        if (specs == null)
        {
            throw new ArgumentNullException(nameof(specs));
        }

        foreach (var spec in specs)
        {
            // 같은 rarity 두 줄 거부
            if (_gradeByRarity.ContainsKey(spec.Rarity))
            {
                throw new ArgumentException($"같은 rarity가 두 줄: {spec.Rarity}", nameof(specs));
            }

            // rarity와 등급 등록
            _gradeByRarity.Add(spec.Rarity, spec.Grade);
        }
    }

    public bool TryGetGrade(string rarity, out int grade)
    {
        // null은 표에 없는 글자로 처리
        if (rarity == null)
        {
            grade = 0;
            return false;
        }

        // 대소문자·공백까지 같은 글자만 찾기 (못 찾으면 grade 0)
        return _gradeByRarity.TryGetValue(rarity, out grade);
    }
}