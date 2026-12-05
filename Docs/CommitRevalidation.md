# 커밋된 기능 독립 재검증 — 2026-12-02

사용자 요청: 자동으로 등록된 기능 커밋을 다시 검증한다. 원본 프로젝트의 미커밋 변경과 다른 작업의 스테이징은 수정하지 않았다. Git archive로 커밋 상태를 별도 프로젝트에 추출하고 Unity 2022.3.62f2에서 실행했다.

## 대상과 기준

| 커밋 | 대상 | 재검증 결과 |
| --- | --- | --- |
| 83d679b | 배경음 자동 재생·설정 | 실제 재생/씬 이동/설정/두 번째 Play 32개 통과 |
| 3afc385 | 검증 후 자동 커밋 정책 | AGENTS.md의 검증·선별·미완료 구분 확인 |
| 1304197 | 저장 응답 제한과 생산 복구 | 원래 커밋 계열 메서드 추출 검사 28개, 실제 생산 클래스 검사 24개 통과 |
| c60c585 / f1fb28c | 상점 분류 이미지·간격 | 전용 계정의 4언어 UI 검사 PASS 1,938개 |
| 0446ac3 | 마을 스킨 장착·이동 | 실제 로그인 경유 장착/해제/Animator/화면 검사 415개 통과 |
| 4a7f271 | 스킨 발 높이 | 152프레임 검사 통과, 최대 오차 0.0078125 Unity 단위(1픽셀) |
| 2a38072 | 저장 중 종료 복구 | 기존 파일 경계 13개 통과. 반복 재시도 경계에서 복구 거절 재현 |
| f7e3d30 | 미확인 저장 요청 이력 보존 | 같은 실패 조건 포함 19개 통과. 실제 프로세스 종료/새 프로세스 복구 통과 |

최초 독립 기준은 0446ac3, 통합 플레이/첫 빌드는 2a38072, 저장 보완본의 최종 기준은 f7e3d30이다. 실행 도중 등록된 새 커밋을 구분해 반영했다. 이후 작업 트리의 BackendManager/DungeonManager 변경은 이 검증에 포함하지 않는다. 이전의 모든 커밋이나 모든 HW 항목을 전수 검증한 결과는 아니다.

## 저장 복구에서 재현한 결함과 수정 확인

2a38072에서는 서버 기준값 → 미확인 요청 A → 새 요청 B → B의 재시도 순서로 파일을 기록하면, 서버가 A를 반영했을 가능성이 복구 파일에서 사라진다. 실제 파일과 실제 TryPersistPendingSave/TryRestorePendingSave를 사용해 서버 스냅샷 A의 복구가 거절되는 것을 재현했다. 사용자 계정 대신 전용 테스트 계정과 메모리 모델을 사용했으며 경계 검사 중 서버 쓰기를 차단했다.

같은 시점에 별도 작업에서 등록한 f7e3d30은 미확인 이전 요청의 history를 보존한다. 해당 커밋 파일만 독립 프로젝트에 반영한 뒤 기존 경계와 추가 재시도 조건 19개가 통과했다. 이 재검증 작업에서 게임 코드를 새로 수정하지 않았다.

- [수정 전 실패](QualityChecks/CommitRevalidation/pending-before.md): 기존 13개 고유 단언 통과 후 추가 조건 실패. 초기 드라이버가 기존 결과를 두 번 기록한 중복 행은 두 번의 실행으로 계산하지 않는다.
- [수정 후 통과](QualityChecks/CommitRevalidation/pending-after.md): 18개 파일 경계와 추가 재시도 조건 1개 통과.
- 충돌/손상/계정 불일치의 예상 Error 로그 3개는 거부 동작 검증이다. 일반 플레이의 예외와 구분한다.
- 전용 계정에서 Seed → KillLatest → VerifyLatest를 새 Unity 프로세스로 실행했다. KillLatest는 종료 직전 저널 존재와 IsSaving을 확인하고 해당 검증 프로세스만 실제 강제 종료했다. 종료 코드 -1은 계획된 종료 표식과 함께 확인했다. VerifyLatest는 종료 코드 0, 마지막 제출 상태 복원/보상 중복 없음/저널 정리 통과다.

## 컴파일·참조·플레이

첫 기준 0446ac3 및 통합 기준 2a38072에서 Login/Town과 고객·던전을 제외한 대상 프리팹 컴포넌트 3,267개, 참조 오류 0개를 확인했다. UI/스킨/BGM 실행 로그의 C# 컴파일 오류, NullReferenceException, MissingReferenceException은 0건이다. 필수 필드의 의미상 미할당 전체나 제외된 씬까지 통과한 의미는 아니다.

2a38072 Windows 릴리스 빌드는 성공, 오류 0개·경고 9개다. f7e3d30 최종 Windows 릴리스 빌드도 성공, 오류 0개·경고 6개다. 기존 메서드 숨김/미사용 필드 및 에디터 API 경고 등은 별도이며 경고 0개로 보고하지 않는다. 최종 빌드의 참조 검사도 3,267개 오류 0개다.

상점 검사는 테스트 계정의 카드 수에 따라 기록 수가 달라지므로 이전 계정의 2,104개와 같은 수를 요구하지 않는다. 스킨 검사는 실제 UI Button 이벤트와 이동 메서드를 사용했고 장착 상세 PNG를 직접 시각 확인했다. 물리 마우스·터치 입력을 대신한 것으로 보고하지 않는다. 배경음 32개는 Run 결과이며 이전 36개에 포함됐던 Configure 참조 단언 4개를 합산하지 않았다.

## 재실행과 증거

독립 작업 폴더는 `outputs/commit-revalidation/project`다. 실제 테스트 계정 자격 정보는 outputs의 로컬 암호화 파일에만 두며 Git 자료나 원시 SDK 로그에 포함하지 않는다. 게스트 로그인 호출은 테스트 전용 RevalidationAuth.Login으로 교체했다. 인증 후에는 기존 LoginGetUserInfo/데이터/차트/씬 전환을 사용하며 배포 소스는 변경하지 않는다.

재실행 도구는 [RunRevalidation.ps1.md](QualityChecks/CommitRevalidation/RunRevalidation.ps1.md), [인증 도구](QualityChecks/CommitRevalidation/RevalidationAuth.cs.md), [추가 저장 검사](QualityChecks/CommitRevalidation/PendingRevalidation.cs.md)다. 각 문서의 코드 블록을 해당 .ps1 또는 .cs 파일로 저장한다. 기존 BgmPlayChecks/SkinAnimationChecks/PMShopTabsChecks도 코드 블록을 꺼내 각각 별도 복사본 Assets/Editor에 배치하고 게스트 호출만 전용 인증으로 치환한다. PMShopTabsChecks의 실제 클래스명은 PMUILanguageChecks다. PendingSaveEdgeChecks는 f7e3d30의 도구를 사용한다. 파일 경계 결과를 실패 전에도 보존하도록 check 성공 시 파일에 기록했다. QuestServerPlayCheck는 2a38072의 도구에서 허용 테스트 계정 접두사 qaq를 qaprev로 바꿨다. 최초 계정은 다른 플레이 검사에서 생성한 뒤 Quest Seed를 실행했다. SkinGroundChecks는 Run으로 기존 자산만 검사했으며 BuildAndRun으로 재생성하지 않았다.

배포 소스 동일성은 [Git blob 비교](QualityChecks/CommitRevalidation/commit-source-match.md), 실행 소스 해시는 [SHA256](QualityChecks/CommitRevalidation/source-sha256.md)에 기록했다. SkinAnimationBuilder의 과거 해시와 최초 archive 파일의 바이트 차이는 LF/CRLF 정규화 후 일치했으며 기능 차이로 판정하지 않았다.

기능별 증거는 [생산](QualityChecks/CommitRevalidation/production.md), [이전 저장 메서드](QualityChecks/CommitRevalidation/backend-baseline.md), [상점](QualityChecks/CommitRevalidation/ui-language-play.md), [스킨](QualityChecks/CommitRevalidation/skin-animation.md), [접지](QualityChecks/CommitRevalidation/skin-ground.md), [배경음](QualityChecks/CommitRevalidation/bgm-play.md), [참조](QualityChecks/CommitRevalidation/references.md), [빌드](QualityChecks/CommitRevalidation/build.md), [실행 로그 오류 집계](QualityChecks/CommitRevalidation/log-summary.md)에 보존한다. 실제 프로세스 종료 근거는 [종료 전](QualityChecks/CommitRevalidation/quest-KillLatest.md)과 [재접속](QualityChecks/CommitRevalidation/quest-VerifyLatest.md)이다.

## 남은 범위

Android/실제 네트워크 단절, 물리 포인터와 실기기 화면 비율, 실제 스피커 청취와 곡 전체 반복 경계, 모든 씬/프리팹, 대규모 콘텐츠/장시간 성능은 이번 재검증에 포함하지 않는다. 실제 프로세스 종료 재검증은 마지막 1골드 변경의 내구성 경로이며, 퀘스트 1~4 전체 수동 플레이와 어획·장비 보상 전체를 새로 실행한 것으로 확대하지 않는다. HW-004 전체 및 출시 검증 완료 판정은 하지 않는다.
