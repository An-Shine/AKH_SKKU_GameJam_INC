using System;
using System.Collections.Generic;
using System.Linq;

// 한 등급 후보에서 이미지 있는 카드를 N장 겹치지 않게 뽑기
public static class CardPicker
{
    public static IReadOnlyList<CardCandidate> Pick(IReadOnlyList<CardCandidate> candidates, int count, IRandomSource random)
    {
        // 후보 목록과 난수 없음 거부
        if (candidates == null)
        {
            throw new ArgumentNullException(nameof(candidates));
        }

        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        // 음수 개수 거부
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "뽑을 개수는 0 이상");
        }

        // 이미지 있는 후보만 남기기
        var pool = candidates.Where(candidate => candidate.HasImage).ToList();

        // count장이 되거나 후보가 떨어질 때까지 하나씩 꺼내기 (꺼낸 카드는 후보에서 빼서 겹침 방지)
        var picked = new List<CardCandidate>();
        while (picked.Count < count && pool.Count > 0)
        {
            var index = random.Next(pool.Count);
            picked.Add(pool[index]);
            pool.RemoveAt(index);
        }

        return picked;
    }
}