using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 조립과 화면 흐름 및 저장 시점을 맡고, 화면은 Changed를 받아 다시 그리기
public sealed class GameRunner : MonoBehaviour
{
    private const string BrokenSaveMessage = "저장된 게임을 불러올 수 없습니다";
    private const float NewAccountMessageSeconds = 1.5f;

    private readonly IRandomSource _random = new SystemRandomSource();
    private AuthClient _auth;
    private SaveStore _store;
    private SaveTiming _saveTiming;
    private Func<UniTask> _retry;
    private int _preloadedPackCount;

    // 화면에 보일 값이 바뀔 때마다 알림
    public event Action Changed;

    public GameScreen Screen { get; private set; } = GameScreen.Loading;

    // 안내 문구, 없으면 null
    public string Message { get; private set; }

    // 통신을 기다리는 중, 버튼 입력 막기
    public bool IsBusy { get; private set; }

    // 기획 표, 읽기 전이면 null
    public GameSpec Spec { get; private set; }

    // 진행 중이거나 방금 클리어한 판, 없으면 null
    public Game Game { get; private set; }

    // 엔딩 화면에 보일 최고 카드, 없으면 null
    public BestCardSave LastBestCard { get; private set; }

    // "저장 실패" 표시 여부
    public bool IsSaveFailed => _store != null && _store.HasFailed;

    private void Start()
    {
        // 기획 표를 읽고 자동 로그인 시도
        Run(BootAsync);
    }

    private void Update()
    {
        // 플레이 중에만 자동 수익과 미룬 정산 저장 처리
        if (Screen != GameScreen.Playing)
        {
            return;
        }

        var elapsedSeconds = (decimal)Time.deltaTime;
        if (Game.Tick(elapsedSeconds, Spec.PassiveIncome) > 0m)
        {
            Changed?.Invoke();
        }

        if (_saveTiming.Tick(elapsedSeconds))
        {
            UploadAsync().Forget();
        }
    }

    // 로그인하고 없는 계정이면 가입
    public void Submit(string email, string password)
    {
        if (Screen == GameScreen.Login)
        {
            Run(() => EnterAsync(email, password));
        }
    }

    public void Retry()
    {
        // 실패한 단계부터 다시
        if (Screen == GameScreen.Retry)
        {
            Run(_retry);
        }
    }

    public void StartNewGame()
    {
        // 클리어했거나 불러올 수 없는 세이브만 새 판으로 덮어쓰기
        if (Screen == GameScreen.Ending || Screen == GameScreen.BrokenSave)
        {
            Run(StartNewGameAsync);
        }
    }

    public void SignOut()
    {
        // 로그인한 뒤에만 가능
        if (_store != null)
        {
            Run(SignOutAsync);
        }
    }

    public bool TryBuy(int packIndex)
    {
        // 구매는 저장 시점이 아니라서 다음 저장 때 함께 저장
        return Screen == GameScreen.Playing && Finish(Game.TryBuy(packIndex), null);
    }

    public bool TryStartNextPack()
    {
        // 다음 예약 팩 개봉
        return Screen == GameScreen.Playing && Finish(Game.TryStartNextPack(), null);
    }

    public bool TryProcessNextCard()
    {
        // 카드 한 장 분류
        return Screen == GameScreen.Playing && Finish(Game.TryProcessNextCard(), null);
    }

    public bool TryResolveHit(bool keep)
    {
        // 히트 카드를 보관하거나 판매하면 바로 저장
        return Screen == GameScreen.Playing && Finish(Game.TryResolveHit(keep), SaveTrigger.HitResolved);
    }

    public decimal Settle()
    {
        if (Screen != GameScreen.Playing)
        {
            return 0m;
        }

        // 정산으로 팩이 해금되면 바로 저장, 아니면 최소 간격 적용
        var unlockedCount = CountUnlocked();
        var amount = Game.Settle();
        Finish(amount > 0m, CountUnlocked() > unlockedCount ? SaveTrigger.PackUnlocked : SaveTrigger.Settled);
        return amount;
    }

    private int CountUnlocked()
    {
        // 해금된 팩 수
        return Enumerable.Range(0, Game.Packs.Count).Count(Game.IsUnlocked);
    }

    private bool Finish(bool isDone, SaveTrigger? trigger)
    {
        // 아무 일도 없었으면 저장과 화면 갱신 생략
        if (!isDone)
        {
            return false;
        }

        // 클리어했으면 바로 저장하고 엔딩 화면으로
        if (!Game.CanPlay)
        {
            Save(SaveTrigger.GameCleared);
            LastBestCard = Game.ToSave().BestCard;
            Show(GameScreen.Ending, null);
            return true;
        }

        if (trigger.HasValue)
        {
            Save(trigger.Value);
        }

        PreloadUnlockedPacks();

        Changed?.Invoke();
        return true;
    }

    private void Save(SaveTrigger trigger)
    {
        // 저장할 시점일 때만 보내기
        if (_saveTiming.Notify(trigger))
        {
            UploadAsync().Forget();
        }
    }

    private async UniTaskVoid UploadAsync()
    {
        // 게임을 멈추지 않고 저장한 뒤 "저장 실패" 표시 갱신
        await _store.SaveAsync(Game.ToSave());
        Changed?.Invoke();
    }

    private void Run(Func<UniTask> step)
    {
        // 앞 단계가 끝나기 전의 입력은 무시
        if (!IsBusy)
        {
            RunAsync(step).Forget();
        }
    }

    private async UniTaskVoid RunAsync(Func<UniTask> step)
    {
        // 예상하지 못한 오류에도 화면이 멈추지 않게 같은 단계의 다시 시도로 이동
        IsBusy = true;
        try
        {
            Changed?.Invoke();
            await step();
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            Debug.LogException(exception);
            ShowRetry(step);
        }
        finally
        {
            IsBusy = false;
        }

        Changed?.Invoke();
    }

    private void Show(GameScreen screen, string message)
    {
        // 화면과 안내 문구를 함께 교체
        Screen = screen;
        Message = message;
        Changed?.Invoke();
    }

    private void ShowRetry(Func<UniTask> step)
    {
        // 다시 시도할 단계 기억
        _retry = step;
        Show(GameScreen.Retry, AuthRules.Unreachable);
    }

    private async UniTask BootAsync()
    {
        // 표를 못 읽으면 SpecSource가 기본값 사용
        Show(GameScreen.Loading, null);
        Spec = await new SpecSource().LoadAsync(destroyCancellationToken);
        _auth = new AuthClient(Spec.Settings.PasswordMinLength);

        // 저장한 토큰으로 자동 로그인, 안 되면 로그인 화면
        var result = await _auth.RefreshAsync(destroyCancellationToken);
        if (!result.IsSuccess)
        {
            Show(GameScreen.Login, result.Message);
            return;
        }

        await LoadSaveAsync();
    }

    private async UniTask EnterAsync(string email, string password)
    {
        // 앞 안내 문구를 지우고 로그인
        Show(GameScreen.Login, null);
        var result = await _auth.EnterAsync(email, password, destroyCancellationToken);
        if (!result.IsSuccess)
        {
            Show(GameScreen.Login, result.Message);
            return;
        }

        // 이메일을 잘못 쳤으면 알아차리게 가입한 이메일을 잠시 표시
        if (result.IsNewAccount)
        {
            Show(GameScreen.Login, $"회원가입 완료\n{email}");
            await UniTask.Delay(TimeSpan.FromSeconds(NewAccountMessageSeconds), cancellationToken: destroyCancellationToken);
        }

        await LoadSaveAsync();
    }

    private async UniTask LoadSaveAsync()
    {
        // 저장소와 저장 시점은 로그인할 때마다 새로 준비
        Show(GameScreen.Loading, "저장된 게임 불러오는 중");
        _store = new SaveStore(_auth, destroyCancellationToken);
        _saveTiming = new SaveTiming(Spec.Settings.SaveMinIntervalSeconds);
        var load = await _store.LoadAsync();

        // 읽기 실패면 새 게임으로 덮어쓰지 않고, 세이브가 없으면 바로 새 게임
        if (load.State == SaveLoadState.Failed)
        {
            ShowRetry(LoadSaveAsync);
            return;
        }

        if (load.State == SaveLoadState.Empty)
        {
            await StartNewGameAsync();
            return;
        }

        // 클리어한 판은 엔딩 화면, 진행 중인 판은 바로 이어서 시작
        if (load.Save != null && load.Save.HasCleared)
        {
            LastBestCard = load.Save.BestCard;
            Show(GameScreen.Ending, null);
            return;
        }

        if (Game.TryRestore(load.Save, _random, out var game))
        {
            Game = game;
            StartPlaying();
            return;
        }

        Show(GameScreen.BrokenSave, BrokenSaveMessage);
    }

    private async UniTask StartNewGameAsync()
    {
        // 등급별 후보를 받아 카드풀과 팩별 수록 카드 정하기
        Show(GameScreen.Loading, "카드 시세 받는 중");
        var source = new CardSource(Spec.Settings);
        var candidates = await source.LoadCandidatesAsync(Spec.Grades, destroyCancellationToken);
        if (candidates == null || !NewGameDraft.TryCreate(Spec, candidates, _random, out var draft))
        {
            ShowRetry(StartNewGameAsync);
            return;
        }

        // 시세로 가격을 정해 판을 완성하고 바로 저장
        Game = draft.Complete(await source.LoadMarketPricesAsync(draft.CardIdsToPrice, destroyCancellationToken));
        LastBestCard = null;
        Save(SaveTrigger.NewGameStarted);
        StartPlaying();
    }

    private void StartPlaying()
    {
        // 지난 판의 이미지를 지우고 해금한 팩의 이미지부터 받기
        CardImages.Clear();
        _preloadedPackCount = 0;
        PreloadUnlockedPacks();
        Show(GameScreen.Playing, null);
    }

    private void PreloadUnlockedPacks()
    {
        // 새로 해금한 팩이 있을 때만, 주로 살 비싼 팩부터 수록 카드 이미지 받기
        var unlockedCount = CountUnlocked();
        if (unlockedCount <= _preloadedPackCount)
        {
            return;
        }

        var urls = Enumerable.Range(_preloadedPackCount, unlockedCount - _preloadedPackCount)
            .Reverse()
            .SelectMany(packIndex => Spec.Grades.SelectMany(row => Game.Packs[packIndex].Cards.CardsOf(row.Grade)))
            .Where(card => card.HasImage)
            .Select(card => CardUrl.HighImage(card.Id))
            .Distinct()
            .ToArray();
        _preloadedPackCount = unlockedCount;
        CardImages.PreloadAsync(urls, Spec.Settings.ApiConcurrency, destroyCancellationToken).Forget();
    }

    private async UniTask SignOutAsync()
    {
        // 마지막 상태가 서버에 올라갈 때까지 대기
        if (Game != null)
        {
            var screen = Screen;
            Show(GameScreen.Loading, "저장하는 중");
            Save(SaveTrigger.ExitedToStart);
            await UniTask.WaitWhile(() => _store.IsSaving, cancellationToken: destroyCancellationToken);

            // 저장하지 못했으면 진행을 잃지 않게 남기, 세션이 끝난 계정은 다시 로그인해야 하므로 내보내기
            if (_store.HasFailed && _auth.Session != null)
            {
                Show(screen, "저장하지 못해 로그아웃하지 않았습니다");
                return;
            }
        }

        // 토큰과 판을 지우고 로그인 화면으로
        _auth.SignOut();
        _store = null;
        Game = null;
        LastBestCard = null;
        Show(GameScreen.Login, null);
    }

    // Core에 넣는 난수
    private sealed class SystemRandomSource : IRandomSource
    {
        private readonly System.Random _random = new System.Random();

        public int Next(int maxExclusive)
        {
            // 0 이상 maxExclusive 미만
            return _random.Next(maxExclusive);
        }
    }
}
