using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 조립과 화면 흐름 및 저장 시점을 맡고, 화면은 Changed를 받아 다시 그리기
public sealed class GameRunner : MonoBehaviour
{
    private const string LoadFailedMessage = "불러오지 못했어요";
    private const float NewAccountMessageSeconds = 1.5f;
    private const float FirstPackImageWaitSeconds = 8f;

    // 마지막 판매의 동전이 모두 도착한 뒤 클리어 화면까지 두는 틈
    private const float EndingDelaySeconds = 0.3f;

    // 많이 동시에 받으면 한 장씩 끝나는 시간만 늦어짐
    private const int ImageConcurrency = 4;

    [SerializeField] private ScreenCurtain _curtain;

    private readonly IRandomSource _random = new SystemRandomSource();
    private AuthClient _auth;
    private SaveStore _store;
    private SaveTiming _saveTiming;
    private Func<UniTask> _retry;

    // 새 게임 준비의 진행
    private LoadingProgress _newGameProgress;
    private bool _isStartingNewGame;

    // 이번 판의 이미지 미리 받기를 멈추는 신호
    private CancellationTokenSource _imageLoading;

    // 화면에 보일 값이 바뀔 때마다 알림
    public event Action Changed;

    public GameScreen Screen { get; private set; } = GameScreen.Loading;

    // 안내 문구, 없으면 null
    public string Message { get; private set; }

    // 안내 문구가 실패를 알리는지 여부
    public bool IsError { get; private set; }

    // 로딩 화면에 보일 새 게임 준비의 진행, 새 게임 준비가 아니면 None
    public LoadingProgress Progress => _isStartingNewGame ? _newGameProgress : default;

    // 통신을 기다리는 중, 버튼 입력 막기
    public bool IsBusy { get; private set; }

    // 기획 표, 읽기 전이면 null
    public GameSpec Spec { get; private set; }

    // 진행 중이거나 방금 클리어한 판, 없으면 null
    public Game Game { get; private set; }

    // 엔딩 화면에 보일 결과, 클리어한 판이 아니면 null
    public ClearResult ClearResult { get; private set; }

    // 이번 접속에서 클리어해 축하 연출을 보일지 여부
    public bool IsJustCleared { get; private set; }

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

        // 일시정지 중에 창을 닫아도 진행이 남게 저장은 멈추지 않기
        if (_saveTiming.Tick((decimal)Time.unscaledDeltaTime))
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
        if (Screen != GameScreen.Playing || !Finish(Game.TryBuy(packIndex), null))
        {
            return false;
        }

        SoundPlayer.Play(Sound.PackBuy);
        return true;
    }

    public bool TryBuyItem(ShopItem item)
    {
        // 팩 구매처럼 다음 저장 때 함께 저장
        if (Screen != GameScreen.Playing || !Finish(Game.TryBuyItem(item), null))
        {
            return false;
        }

        SoundPlayer.Play(Sound.PackBuy);
        return true;
    }

    // 본 안내는 다음 저장 때 함께 저장
    public void FinishTutorial(Tutorial tutorial)
    {
        Game?.FinishTutorial(tutorial);
        Changed?.Invoke();
    }

    public void SkipTutorials()
    {
        Game?.SkipTutorials();
        Changed?.Invoke();
    }

    public bool TryStartNextPack()
    {
        // 다음 예약 팩 개봉
        return Screen == GameScreen.Playing && Finish(Game.TryStartNextPack(), null);
    }

    // register: 도감에 등록하면 true, 판매 바구니에 넣으면 false
    public bool TryProcessNextCard(bool register)
    {
        if (Screen != GameScreen.Playing)
        {
            return false;
        }

        // 카드 한 장 분류, 히트 카드는 바로 저장하고 이 카드로 팩 도감을 완성했으면 완성 소리
        var completedCount = CountCompleted();
        var isHit = Game.IsBusy && Game.ActiveCards[Game.NextCardIndex].IsHit;
        var isDone = Finish(Game.TryProcessNextCard(register), isHit ? SaveTrigger.HitResolved : (SaveTrigger?)null);
        if (Screen == GameScreen.Playing && CountCompleted() > completedCount)
        {
            SoundPlayer.Play(Sound.PackComplete);
        }

        return isDone;
    }

    public bool TryUnregister(string cardId)
    {
        if (Screen != GameScreen.Playing || !Game.TryUnregister(cardId))
        {
            return false;
        }

        // 등록할 때처럼 히트 카드만 바로 저장
        SoundPlayer.Play(Sound.BasketDrop);
        return Finish(true, Game.Dex.SellBasket.Last().IsHit ? SaveTrigger.HitResolved : (SaveTrigger?)null);
    }

    public decimal Settle()
    {
        if (Screen != GameScreen.Playing)
        {
            return 0m;
        }

        // 정산으로 팩이 해금되면 바로 저장, 아니면 최소 간격 적용
        var unlockedCount = CountUnlocked();
        var effectSeconds = SaleEffect.FlyEnd + (Game.SaleBonusRate > 0m ? SaleEffect.BonusHold : 0f);
        var hadCards = Game.Dex.SellBasket.Count > 0;
        var amount = Game.Settle();
        var hasUnlocked = CountUnlocked() > unlockedCount;
        Finish(hadCards && Game.Dex.SellBasket.Count == 0, hasUnlocked ? SaveTrigger.PackUnlocked : SaveTrigger.Settled, effectSeconds + EndingDelaySeconds);

        // 해금 소리는 판매 연출의 동전이 모두 도착한 뒤, 엔딩이면 생략
        if (hasUnlocked && Game.CanPlay)
        {
            SoundPlayer.PlayAfter(effectSeconds, Sound.PackUnlock);
        }

        return amount;
    }

    private int CountCompleted()
    {
        // 도감을 완성한 팩 수
        return Game.Packs.Count(pack => Game.Dex.IsPackComplete(pack.Cards));
    }

    private int CountUnlocked()
    {
        // 해금된 팩 수
        return Enumerable.Range(0, Game.Packs.Count).Count(Game.IsUnlocked);
    }

    // endingDelay: 클리어했을 때 엔딩 화면으로 넘어가기 전에 기다리는 시간
    private bool Finish(bool isDone, SaveTrigger? trigger, float endingDelay = 0f)
    {
        // 아무 일도 없었으면 저장과 화면 갱신 생략
        if (!isDone)
        {
            return false;
        }

        // 클리어했으면 바로 저장하고, 보여 줄 연출이 끝난 뒤 엔딩 화면으로
        if (!Game.CanPlay)
        {
            Save(SaveTrigger.GameCleared);
            ClearResult = new ClearResult(Game.ToSave());
            IsJustCleared = true;
            if (endingDelay > 0f)
            {
                Changed?.Invoke();
                ShowEndingAsync(endingDelay).Forget();
            }
            else
            {
                Show(GameScreen.Ending, null);
            }

            return true;
        }

        if (trigger.HasValue)
        {
            Save(trigger.Value);
        }

        Changed?.Invoke();
        return true;
    }

    private async UniTaskVoid ShowEndingAsync(float seconds)
    {
        // 기다리는 동안 로그아웃했으면 엔딩 생략
        var game = Game;
        await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: destroyCancellationToken);
        if (Screen == GameScreen.Playing && Game == game)
        {
            Show(GameScreen.Ending, null);
        }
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
        var wasFailed = IsSaveFailed;
        await _store.SaveAsync(Game.ToSave());
        if (!wasFailed && IsSaveFailed)
        {
            SoundPlayer.Play(Sound.Error);
        }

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
            ShowRetry(step, LoadFailedMessage);
        }
        finally
        {
            IsBusy = false;
        }

        Changed?.Invoke();
    }

    private void Show(GameScreen screen, string message, bool isError = false)
    {
        // 화면과 안내 문구를 함께 교체
        Screen = screen;
        Message = message;
        IsError = isError;
        Changed?.Invoke();
    }

    private void ShowRetry(Func<UniTask> step, string message)
    {
        // 다시 시도할 단계 기억
        _retry = step;
        _isStartingNewGame = false;
        SoundPlayer.Play(Sound.Error);
        Show(GameScreen.Retry, message, true);
    }

    private void ReportProgress(LoadingStep step, int count, int total)
    {
        _newGameProgress = new LoadingProgress(step, count, total);
        Changed?.Invoke();
    }

    private async UniTask ShowPlayingAsync()
    {
        // 차양을 내려 가린 동안 게임 화면으로 바꾸고 다시 올리기
        await _curtain.CloseAsync();
        _isStartingNewGame = false;
        Show(GameScreen.Playing, null);
        _curtain.Open();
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
            Show(GameScreen.Login, result.Message, true);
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
            SoundPlayer.Play(Sound.Error);
            Show(GameScreen.Login, result.Message, true);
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
        Show(GameScreen.Loading, "저장한 게임 불러오는 중");
        _store = new SaveStore(_auth, destroyCancellationToken);
        _saveTiming = new SaveTiming(Spec.Settings.SaveMinIntervalSeconds);
        var load = await _store.LoadAsync();

        // 읽기 실패면 새 게임으로 덮어쓰지 않고, 세이브가 없으면 바로 새 게임
        if (load.State == SaveLoadState.Failed)
        {
            ShowRetry(LoadSaveAsync, "저장한 게임을 불러오지 못했어요");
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
            ClearResult = new ClearResult(load.Save);
            IsJustCleared = false;
            Show(GameScreen.Ending, null);
            return;
        }

        if (Game.TryRestore(load.Save, _random, out var game, Spec.Packs.Select(pack => pack.Slots.FeverLimit).ToArray()))
        {
            Game = game;
            PreloadImagesAsync().Forget();
            await ShowPlayingAsync();
            return;
        }

        SoundPlayer.Play(Sound.Error);
        Show(GameScreen.BrokenSave, null, true);
    }

    private async UniTask StartNewGameAsync()
    {
        // 빌드에 넣어 둔 카드 목록과 시세로 카드풀과 가격을 정하고 바로 저장
        Game = null;
        ClearResult = null;
        _isStartingNewGame = true;
        _newGameProgress = new LoadingProgress(LoadingStep.Images, 0, 0);
        Show(GameScreen.Loading, null);
        if (!NewGameDraft.TryCreate(Spec, CardList.CandidatesByGrade, _random, out var draft))
        {
            ShowRetry(StartNewGameAsync, LoadFailedMessage);
            return;
        }

        Game = draft.Complete(CardPrices.ById);
        Save(SaveTrigger.NewGameStarted);

        // 첫 팩 이미지까지 기다리되, 느리면 먼저 시작하고 나머지는 플레이 중에 받기
        var firstPack = new UniTaskCompletionSource();
        PreloadImagesAsync(firstPack).Forget();
        await UniTask.WhenAny(firstPack.Task,
            UniTask.Delay(TimeSpan.FromSeconds(FirstPackImageWaitSeconds), DelayType.Realtime, cancellationToken: destroyCancellationToken));
        await ShowPlayingAsync();
    }

    private async UniTaskVoid PreloadImagesAsync(UniTaskCompletionSource firstPack = null)
    {
        // 지난 판의 받기를 멈추고 이미지 지우기
        StopImageLoading();
        CardImages.Clear();
        _imageLoading = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        var cancellationToken = _imageLoading.Token;

        // 작은 이미지를 주로 살 비싼 해금 팩부터, 그다음 잠긴 팩을 해금 순서대로
        var game = Game;
        var unlockedCount = CountUnlocked();
        var order = Enumerable.Range(0, unlockedCount).Reverse()
            .Concat(Enumerable.Range(unlockedCount, game.Packs.Count - unlockedCount)).ToArray();

        // 이어하기면 지금 화면에 보이는 작업대와 바구니, 도감 카드의 작은 이미지부터
        var visibleIds = game.ActiveCards.Concat(game.Dex.SellBasket).Where(opened => !opened.Card.IsUnknown).Select(opened => opened.Card.Id).Concat(game.Dex.RegisteredIds).Distinct();
        await CardImages.PreloadAsync(visibleIds, false, ImageConcurrency, cancellationToken);
        foreach (var packIndex in order)
        {
            // 로딩 화면이 기다리는 첫 팩만 진행 표시
            var isWaited = firstPack != null && firstPack.Task.Status == UniTaskStatus.Pending;
            await CardImages.PreloadAsync(ImageCardIds(game.Packs[packIndex]), false, ImageConcurrency, cancellationToken,
                isWaited ? (count, total) => ReportProgress(LoadingStep.Images, count, total) : (Action<int, int>)null);
            firstPack?.TrySetResult();
        }

        // 작업대에 쓸 큰 이미지는 같은 순서로, 잠긴 팩은 해금될 때까지 대기
        foreach (var packIndex in order)
        {
            await UniTask.WaitUntil(() => game.IsUnlocked(packIndex), cancellationToken: cancellationToken);
            await CardImages.PreloadAsync(ImageCardIds(game.Packs[packIndex]), true, ImageConcurrency, cancellationToken);
        }
    }

    private IEnumerable<string> ImageCardIds(GamePack pack)
    {
        // 팩에 수록한 카드 중 이미지가 있는 것
        return Spec.Grades.SelectMany(row => pack.Cards.CardsOf(row.Grade)).Where(card => card.HasImage).Select(card => card.Id);
    }

    private void StopImageLoading()
    {
        // 남은 이미지 요청 취소
        _imageLoading?.Cancel();
        _imageLoading?.Dispose();
        _imageLoading = null;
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
                SoundPlayer.Play(Sound.Error);
                Show(Game.CanPlay ? screen : GameScreen.Ending, "저장하지 못해 로그아웃하지 않았어요", true);
                return;
            }
        }

        // 토큰과 판을 지우고 로그인 화면으로
        StopImageLoading();
        _auth.SignOut();
        _store = null;
        Game = null;
        ClearResult = null;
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
