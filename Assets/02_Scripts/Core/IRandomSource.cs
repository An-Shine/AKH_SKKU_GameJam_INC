// Core 밖에서 넣는 난수
public interface IRandomSource
{
    // 0 이상 maxExclusive 미만 정수
    int Next(int maxExclusive);
}