// 웹 요청 결과, 서버에 닿지 못하면 Status 0
public readonly struct WebResponse
{
    public WebResponse(long status, string body)
    {
        // 값 저장
        Status = status;
        Body = body;
    }

    public long Status { get; }

    public string Body { get; }

    public bool IsSuccess => Status >= 200 && Status < 300;
}
