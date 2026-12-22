# 이슈 1. 기획 표 읽기와 기본값

- 기준: [issues.md](issues.md) 이슈 1
- 상태: REFACTOR 완료
- 테스트 파일: Assets/02_Scripts/Tests/Editor/Data/SpecParserTests.cs

## 만든 것

| 파일 | 하는 일 |
| --- | --- |
| Core/OutGame/Spec/GameSpec.cs, PackRow.cs, GradeRow.cs, SettingsSpec.cs | 검사를 마친 기획 값 |
| Data/OutGame/Spec/SpecParser.cs | 표마다 검사하고 문제가 있는 표만 기본값으로 바꾸기 |
| Data/OutGame/Spec/DefaultSpecJson.cs | 서버 응답과 같은 모양의 빌드 기본값 |
| Data/OutGame/Spec/SpecSource.cs | 표 4개를 동시에 읽어 SpecParser에 넘기기 |
| Data/Web/WebClient.cs, WebResponse.cs | 예외 없이 상태 코드로 돌려주는 웹 요청, 통신 실패는 0 |
| Data/Web/SupabaseConfig.cs | 프로젝트 주소와 공개 키 |

서버의 표 값을 바꾸면 `DefaultSpecJson.cs`도 같이 바꾼다.

## 완료 조건 대조

| 완료 조건 | 테스트 |
| --- | --- |
| AC-1 | 올바른_표면_팩_5개와_등급_8개와_구간_2개다, 에픽_팩의_슬롯과_비율이_표와_같다, 에픽_팩의_등급별_수록_수가_표와_같다 |
| AC-2 | 팩_행이_섞여_와도_해금_순서대로다 |
| AC-3 | 팩_순서_설정은_0부터_세는_인덱스가_된다 |
| AC-4 | 팩_한_줄이_잘못되면_팩_표만_기본값이다 |
| AC-5 | 설정_하나가_빠지거나_잘못되면_설정_표만_기본값이다 |
| AC-6 | 저장_간격은_서버_값이_5면_5이고_기본값은_3이다 |
| AC-7 | 네_표를_모두_읽지_못하면_예외_없이_기본값으로_시작한다 |
| AC-8 | 상한_없음을_뜻하는_null은_잘못된_값이_아니다 |

## 결과 (2026-12-22)

- RED: 새 테스트 52개 모두 실패, 기존 483개 통과
- GREEN: 전체 535개 통과, lint 통과
- 깨뜨려 보기: 목표 비율 `>`를 `>=`로, 튜토리얼 팩 순서의 `- 1` 빼기. 각각 테스트 1개가 실패했고 되돌린 뒤 535개 통과
- 리팩터: 고칠 것 없음
- 직접 확인: Unity 에디터에서 서버 표 4개를 읽음. 저장 간격이 `3.0000`(기본값은 `3`)이라 `settings`는 서버 값이다. 오류 응답은 401, 없는 주소는 0으로 돌아온다. WebGL 빌드에서는 아직 확인하지 않음
