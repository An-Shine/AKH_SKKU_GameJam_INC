using System;
using Cysharp.Threading.Tasks;

// 저장을 한 번에 하나만 보내고 밀린 저장은 최신 것만 이어서 보내기
public sealed class SaveQueue
{
    private readonly Func<string, UniTask<bool>> _send;
    private string _pending;

    public SaveQueue(Func<string, UniTask<bool>> send)
    {
        // 실제 전송 보관
        _send = send;
    }

    public bool IsSending { get; private set; }

    // 마지막으로 보낸 저장의 실패 여부
    public bool HasFailed { get; private set; }

    public async UniTask SaveAsync(string json)
    {
        // 보내는 중이면 밀린 저장을 최신 것으로 바꾸고 끝
        _pending = json;
        if (IsSending)
        {
            return;
        }

        // 밀린 저장이 없을 때까지 차례로 보내고 실패한 저장은 되풀이하지 않기
        IsSending = true;
        try
        {
            while (_pending != null)
            {
                var next = _pending;
                _pending = null;
                HasFailed = !await _send(next);
            }
        }
        finally
        {
            // 취소되어도 다음 저장을 받을 수 있게 비우기
            _pending = null;
            IsSending = false;
        }
    }
}
