using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// 세이브 불러오기 결과의 종류
public enum SaveLoadState
{
    // 세이브 없음, 새 게임만 가능
    Empty,

    // 세이브 있음, 이어하기는 Game.CanResume과 Game.TryRestore로 판정
    Loaded,

    // 읽기 실패, 새 게임도 막고 다시 시도만 가능
    Failed
}

// 세이브 불러오기 결과
public sealed class SaveLoad
{
    private SaveLoad(SaveLoadState state, GameSave save)
    {
        // 값 저장
        State = state;
        Save = save;
    }

    public SaveLoadState State { get; }

    // 세이브가 없거나 내용이 깨졌으면 null
    public GameSave Save { get; }

    // localJson: 같은 계정의 로컬 사본, 없으면 null
    public static SaveLoad Decide(WebResponse response, string localJson)
    {
        // 서버가 목록으로 답했으면 로컬 사본을 보지 않음
        if (response.IsSuccess && WebJson.Read(response.Body) is JArray rows)
        {
            if (rows.Count == 0)
            {
                return new SaveLoad(SaveLoadState.Empty, null);
            }

            // 내용이 깨진 행은 데이터 없이 돌려줘 새 게임은 막지 않기
            SaveJson.TryRead((rows[0] as JObject)?["data"]?.ToString(Formatting.None), out var serverSave);
            return new SaveLoad(SaveLoadState.Loaded, serverSave);
        }

        // 서버를 읽지 못했으면 로컬 사본, 그것도 없으면 읽기 실패
        return SaveJson.TryRead(localJson, out var localSave)
            ? new SaveLoad(SaveLoadState.Loaded, localSave)
            : new SaveLoad(SaveLoadState.Failed, null);
    }
}
