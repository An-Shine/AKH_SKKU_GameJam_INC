using System;

// 카드풀 후보 카드 한 장 (이 이슈에서는 ID와 이미지 유무만)
public readonly struct CardCandidate
{
    // 수록 목록에 없는 카드의 ID
    public const string UnknownId = "???";

    public CardCandidate(string id, bool hasImage)
    {
        // id는 null과 빈 글자 거부
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("id가 비어 있음", nameof(id));
        }

        // 값 저장
        Id = id;
        HasImage = hasImage;
    }

    public string Id { get; }

    public bool HasImage { get; }

    public bool IsUnknown => Id == UnknownId;
}