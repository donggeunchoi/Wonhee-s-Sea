# 로그인 재시도 및 저장 복구 작업 로그

일자: 2026-12-02. 손님·던전 로직은 이번 수정 범위에서 제외했다. 실제 커밋은 수행하지 않았다.

## 문제와 변경

- 인증 후 데이터/차트 로딩 실패 시 인증 버튼이 숨겨진 채 남던 문제를 수정했다.
- 기존 게스트 버튼을 재시도 버튼으로 재사용하고, 재시도 중에는 Google 버튼을 숨긴다. 재시도가 끝나면 기존 표시로 복구한다.
- 초기화 실패는 초기화를 재요청한다. 인증 이후 실패는 기존 인증 계정을 유지한 채 데이터와 차트만 다시 요청한다.
- 데이터 로딩 45초 초과와 동기 초기화/로드 예외에서도 재시도를 제공한다.
- LoadAll 요청 버전으로 이전 GetMyData/Insert 콜백의 상태 반영과 완료 이벤트를 차단한다.
- 필수 테이블 로드 전 저장을 보류한다. null/잘못된 rows 응답은 로딩 실패 이벤트로 처리한다.
- null 사용자 데이터, 저장 큐의 동기 예외, null/실패 저장 응답에서 잠금을 풀고 기존 지연 재시도를 예약한다.
- 재시도 문구 stringID 98과 4언어 기본 문구를 추가했다. 직접 JSON 원천 파일은 생성하지 않았다.
- 빌드 전 로그인 버튼/진행 텍스트 및 대상 씬 연결 검사도 추가했다.

관련 파일: LoginManager.cs, BackendManager.cs, StringID.cs, ProjectQualityChecks.cs.

## 검증 결과

| 구분 | 실제 수행한 검증 | 결과 |
| --- | --- | --- |
| 로그인 로직 | 실제 메서드 + UI/SDK 대체물 | 16개 통과 |
| 뒤끝 요청/저장 복구 | 실제 메서드 + SDK/시간 대체물 | 23개 통과 |
| 실제 Unity 플레이 | 게스트 로그인, 재시도 UI, 4언어 버튼, 상점 아이콘, 무기 구매와 저장 | 59개 항목 통과 |
| 새 프로세스 재접속 | 실제 서버에서 구매 무기 및 정확한 골드 차감 복원 | 7개 항목 통과 |
| 최신 null 방어 재검사 | 새 프로세스로 실제 재로그인 | 7개 항목 통과 |
| 실제 Unity 참조 검사 | 대상 컴포넌트 3,178개 | Missing 0건 |
| Windows64 릴리스 빌드 | 최신 코드의 별도 검증 프로젝트 | 성공, 오류 0건, 경고 9건 |

무기 구매 테스트는 실제 게스트 계정의 게임 골드로 미보유 무기 1개를 구입했다. 같은 보유 무기를 다시 구매할 때 추가 골드 차감이 없는 것도 확인했다. 실제 결제는 수행하지 않았다. 언어 선택은 테스트 전 상태로 복원했다.

실패/지연/늦은 콜백 검증은 제어 가능한 대체물 테스트다. 실제 네트워크 차단과 강제 종료 복구를 검증한 것으로 해석하지 않는다. 실제 Unity 플레이는 별도 복사본에서 batchmode/nographics로 실행했으므로 화면 렌더링이나 모바일 실기기 검증을 대체하지 않는다.

## 증거

- outputs/localization-all-texts/LoginRetryChecks.cs 및 test-login-retry.py
- outputs/localization-all-texts/BackendRecoveryChecks.cs 및 test-backend-recovery.py
- outputs/pm-quality-project/QualityResults/login-shop-play.txt
- outputs/pm-quality-project/QualityResults/reconnect-play.txt
- outputs/pm-quality-project/QualityResults/references.txt 및 build.txt
- outputs/pm-quality-project/quality-play.log, quality-reconnect-guards.log, quality-recovery-build.log

## 현재 평가와 남은 작업

PM 잠정 평가: 85/100. 실행 안정성 19/20, 저장·복구 17/20, 상점·성장 14/15, 생산·직원 11/15, UI·설정·번역 16/20, 출시 준비 8/10.

95점 목표는 계속 진행 중이다. 실제 직원 운반·생산 수량 보존과 재접속, 음향 연결 및 전체 UI 번역, 새 계정·장시간 플레이·Android 실기기 검증 등이 남아 있다. 통신 실패 중 강제 종료 복구는 아직 확인하지 않았다.

## 커밋 메시지 초안

```text
fix: 로그인 재시도 흐름과 뒤끝 저장 실패 복구 보완

- 초기화·데이터·차트 로딩 실패 시 기존 버튼으로 재시도 제공
- 인증 유지 후 데이터 재요청 및 로딩 시간 초과 복구
- 요청 버전으로 이전 읽기·삽입 콜백 반영 차단
- 필수 테이블 로드 전 저장 보류 및 null 응답 방어
- 저장 큐 예외와 실패 응답에서 잠금 해제 및 재시도 예약
- 4언어 재시도 문구와 로그인 필수 연결 검사 추가

검증: 로그인 16개·뒤끝 복구 23개 테스트 통과
실제 Unity 플레이 59개 및 서버 재접속 검증 통과
참조 오류 0건, Windows 릴리스 빌드 성공
```
