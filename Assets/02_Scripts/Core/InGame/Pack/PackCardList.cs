using System;
using System.Collections.Generic;
using System.Linq;

// 팩 하나의 카드풀과 등급별 도감 칸 수
public sealed class PackCardList
{
    private readonly Dictionary<int, IReadOnlyList<CardCandidate>> _cardsByGrade;

    private PackCardList(Dictionary<int, IReadOnlyList<CardCandidate>> cardsByGrade, IReadOnlyDictionary<int, int> dexCountByGrade)
    {
        _cardsByGrade = cardsByGrade;
        DexCountByGrade = dexCountByGrade;
    }

    // 등급 → 도감 칸 수, 수록 카드를 모두 등록하는 팩이면 null
    public IReadOnlyDictionary<int, int> DexCountByGrade { get; }

    // cardPoolByGrade: 등급 → 그 등급 카드풀 후보
    public static PackCardList Draw(PackSpec spec, IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> cardPoolByGrade, IRandomSource random)
    {
        // 구성·카드풀·난수 없음 거부
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec));
        }

        if (cardPoolByGrade == null)
        {
            throw new ArgumentNullException(nameof(cardPoolByGrade));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 같은 난수 순서면 같은 결과가 나오도록 등급 오름차순으로 뽑기
        var cardsByGrade = new Dictionary<int, IReadOnlyList<CardCandidate>>();
        foreach (var pair in spec.CardCountByGrade.OrderBy(pair => pair.Key))
        {
            // 카드풀에 없는 등급은 건너뛰어 빈 목록으로 두기
            if (!cardPoolByGrade.TryGetValue(pair.Key, out var candidates))
            {
                continue;
            }

            // 수록 등급의 후보 목록 null 거부
            if (candidates == null)
            {
                throw new ArgumentException($"{pair.Key}등급 후보 목록이 null", nameof(cardPoolByGrade));
            }

            // 그 등급에서 수록 종류 수만큼 겹치지 않게 뽑기
            cardsByGrade[pair.Key] = CardPicker.Pick(candidates, pair.Value, random);
        }

        return new PackCardList(cardsByGrade, spec.DexCountByGrade);
    }

    // 이미 정해진 수록 목록으로 만들기 (뽑기·이미지 유무 거르기 없음)
    public static PackCardList Restore(IReadOnlyDictionary<int, IReadOnlyList<CardCandidate>> cardsByGrade, IReadOnlyDictionary<int, int> dexCountByGrade = null)
    {
        // 등급별 카드 없음 거부
        if (cardsByGrade == null)
        {
            throw new ArgumentNullException(nameof(cardsByGrade));
        }

        // 넣은 목록이 바뀌어도 영향받지 않게 등급별 복사
        var copied = new Dictionary<int, IReadOnlyList<CardCandidate>>();
        foreach (var pair in cardsByGrade)
        {
            // 등급의 카드 목록 null 거부
            if (pair.Value == null)
            {
                throw new ArgumentException($"{pair.Key}등급 카드 목록이 null", nameof(cardsByGrade));
            }

            copied[pair.Key] = pair.Value.ToArray();
        }

        return new PackCardList(copied, dexCountByGrade);
    }

    public IReadOnlyList<CardCandidate> CardsOf(int grade)
    {
        // 수록하지 않는 등급은 빈 목록
        return _cardsByGrade.TryGetValue(grade, out var cards) ? cards : Array.Empty<CardCandidate>();
    }

    // 그 등급에서 도감에 등록할 카드 수
    public int DexCountOf(int grade)
    {
        // 칸 수를 정하지 않았으면 수록 카드 전부
        return DexCountByGrade == null ? CardsOf(grade).Count
            : DexCountByGrade.TryGetValue(grade, out int count) ? count : 0;
    }
}
