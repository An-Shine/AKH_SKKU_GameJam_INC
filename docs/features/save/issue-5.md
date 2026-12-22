# 이슈 5. 저장 시점 판단

- 기준: [issues.md](issues.md) 이슈 5
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Save/SaveTimingTests.cs

## 시그니처

기존 코드는 고치지 않고 파일 두 개를 더한다. (새)는 이슈·기획서에 없어 새로 만든 이름이다.

파일: Assets/02_Scripts/Core/OutGame/Save/SaveTrigger.cs

```csharp
// 저장을 부르는 일의 종류
public enum SaveTrigger                                // (새)
{
    Settled,                                           // (새) 정산, 최소 간격 적용
    PackUnlocked,                                      // (새) 팩 해금
    HitResolved,                                       // (새) 히트 카드 보관·판매
    GameCleared,                                       // (새) 게임 클리어
    ExitedToStart,                                     // (새) 시작 화면으로 나가기
    NewGameStarted                                     // (새) 새 게임 시작
}
```

파일: Assets/02_Scripts/Core/OutGame/Save/SaveTiming.cs

```csharp
// 저장할 일과 지난 시간으로 지금 저장할지 판단
public sealed class SaveTiming                         // (새)
{
    public SaveTiming(decimal minIntervalSeconds);

    // 일어난 일을 알리고 지금 저장할지 반환
    public bool Notify(SaveTrigger trigger);           // (새)

    // 지난 시간을 더하고 건너뛴 정산을 지금 저장할지 반환
    public bool Tick(decimal elapsedSeconds);
}
```

- `true`는 "지금 저장을 시도하라"는 뜻이다. `true`를 반환하는 순간을 마지막 저장으로 보고 지난 시간을 0으로, 건너뛴 정산을 없음으로 되돌린다. 저장 성공 여부는 받지 않는다.
- `Notify(Settled)`는 지난 시간이 간격 이상이면 `true`, 모자라면 건너뛴 정산으로 기억하고 `false`다. 나머지 다섯 가지는 지난 시간과 관계없이 `true`다.
- `Tick`은 건너뛴 정산이 있고 지난 시간이 간격 이상이 된 때만 `true`다. 한 번에 간격보다 긴 시간이 들어와도 한 번만 알리고, 남은 시간은 다음 간격으로 넘기지 않는다.
- 만든 직후의 지난 시간은 0이다. 새 게임은 `NewGameStarted`로 바로 저장하고, 이어하기는 판을 연 때부터 간격을 잰다.
- 간격 0은 허용한다. 정산할 때마다 저장한다.

### 실패하는 경우

| 대상 | 경우 | 결과 |
| --- | --- | --- |
| SaveTiming 생성자 | minIntervalSeconds가 음수 | ArgumentOutOfRangeException |
| SaveTiming.Tick | elapsedSeconds가 음수 | ArgumentOutOfRangeException, 지난 시간과 건너뛴 정산은 그대로 |

## 테스트 시나리오

공통 준비: 간격 3초로 `SaveTiming`을 만들고 `Notify(NewGameStarted)`로 바로 저장한 직후에서 시작한다. "저장 뒤 n초"는 그 상태에서 `Tick(n)`을 부른 것이다. 시나리오에 적은 간격은 이 값 대신 쓴다.

### SaveTiming.Notify

- [x] [경계] Notify — 저장 뒤 2.99초에 Settled면 false다 (AC-1)
- [x] [경계] Notify — 저장 뒤 3초에 Settled면 true다 (AC-2)
- [x] [정상] Notify — 저장 뒤 1초에 PackUnlocked면 true다 (AC-4)
- [x] [정상] Notify — 저장 뒤 1초에 HitResolved면 true다 (AC-4)
- [x] [정상] Notify — 저장 뒤 1초에 GameCleared면 true다 (AC-4)
- [x] [정상] Notify — 저장 뒤 1초에 ExitedToStart면 true다 (AC-4)
- [x] [정상] Notify — 저장 뒤 1초에 NewGameStarted면 true다 (AC-4)
- [x] [정상] Notify — 저장 뒤 5초에 PackUnlocked로 바로 저장하고 2초 뒤 Settled면 false다 (AC-6)
- [x] [정상] Notify — 간격 10초, 저장 뒤 3초에 Settled면 false다 (AC-8)
- [x] [경계] Notify — 간격 10초, 저장 뒤 10초에 Settled면 true다 (AC-8)
- [x] [경계] Notify — 저장 뒤 3초에 Settled로 저장하고 2.99초 뒤 다시 Settled면 false다 (추가)
- [x] [경계] Notify — 저장 뒤 1초에 Settled를 건너뛰고 Tick(2)로 저장한 뒤 2.99초에 Settled면 false다 (추가)
- [x] [경계] Notify — 간격 3초로 만든 직후 아무 저장 없이 Settled면 false다 (추가)
- [x] [경계] Notify — 간격 0초, 저장 직후 Settled면 true다 (추가)

### SaveTiming.Tick

- [x] [정상] Tick — 저장 뒤 1초에 Settled를 건너뛰고 Tick(2)면 true다 (AC-3)
- [x] [정상] Tick — 저장 뒤 1초에 Settled를 건너뛰고 Tick(2)로 저장한 뒤 Tick(3)이면 false다 (AC-3)
- [x] [경계] Tick — 저장 뒤 1초에 Settled를 건너뛰고 Tick(1.99)면 false다 (추가)
- [x] [경계] Tick — 저장 뒤 1초와 2초에 Settled를 두 번 건너뛰고 Tick(1)로 저장한 뒤 Tick(3)이면 false다 (추가)
- [x] [정상] Tick — 저장 뒤 1초에 Settled를 건너뛰고 2초에 PackUnlocked로 바로 저장한 뒤 Tick(3)이면 false다 (AC-5)
- [x] [정상] Tick — 저장 뒤 5초에 PackUnlocked로 바로 저장하고 2초 뒤 Settled를 건너뛴 다음 Tick(1)이면 true다 (AC-6)
- [x] [정상] Tick — 저장 뒤 아무 일 없이 Tick(60)이면 false다 (AC-7)
- [x] [예외] Tick — elapsedSeconds가 -1이면 ArgumentOutOfRangeException이다 (추가)
- [x] [예외] Tick — 저장 뒤 1초에 Settled를 건너뛰고 Tick(-1)이 실패한 다음 Tick(2)면 true다 (추가)

### SaveTiming 생성자

- [x] [예외] 생성자 — minIntervalSeconds가 -1이면 ArgumentOutOfRangeException이다 (추가)

## 완료 조건 대조

| 완료 조건 | 시나리오 |
| --- | --- |
| AC-1 | Notify 저장 뒤 2.99초 정산 |
| AC-2 | Notify 저장 뒤 3초 정산 |
| AC-3 | Tick 건너뛴 정산 뒤 2초, 저장한 뒤 다시 알리지 않음 |
| AC-4 | Notify 팩 해금, 히트 보관·판매, 클리어, 나가기, 새 게임 |
| AC-5 | Tick 바로 저장이 건너뛴 정산을 대신함 |
| AC-6 | Notify 바로 저장 뒤 2초 정산, Tick 1초 더 |
| AC-7 | Tick 아무 일 없이 60초 |
| AC-8 | Notify 간격 10초에서 3초 정산, 10초 정산 |

## 자율 루프 결과

| 단계 | 결과 | 요약 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 정상 12, 경계 9, 예외 3 |
| RED | OK | 새 테스트 24개 중 24개 실패(구현 없음 24) |
| GREEN | OK | 1번째 시도, 실패 24 → 0, 깨뜨려 보기 8개 실패 확인 |
| 검증 | OK | ✅ 8 |
| 리팩터 | OK | 고칠 것 없음, 테스트 483개 통과 |
| 커밋 | OK | 이 문서가 든 커밋 |

### 사람이 볼 것

- 새로 지은 이름: SaveTiming(Notify, Tick), SaveTrigger와 그 값 6개
- 검증 제안 시나리오: 없음
