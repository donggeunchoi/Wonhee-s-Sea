# 던전 정산 저장 경계

대상: HW-003. 기존 DungeonManager / UserManager.AddDungeonFish / BackendManager 저장 흐름을 유지한다.

## 요구사항

- DSR-001: 정산 시작과 귀환 입력을 반복해도 어획과 퀘스트 보상을 한 번만 반영한다.
- DSR-002: 귀환 전 로컬 복구 체크포인트를 기록한다. 기록 실패 시 결과 화면을 유지하고 귀환 재시도를 허용한다.
- DSR-003: 이미 반영한 어획은 대기 목록에서 제거하여 저장 재시도 때 다시 지급하지 않는다. 지급 거절 항목은 남겨 두고 씬 전환을 중단한다.
- DSR-004: 서버 응답이 없더라도 체크포인트 기록이 성공한 정산은 기존 복구 흐름으로 재접속 후 복원한다. 실제 프로세스 종료로 검증한다.
- DSR-005: 기존 SaveData의 public void API와 호출 시점을 유지한다. 새 TrySaveCheckpoint 반환값은 서버 성공이 아닌 로컬 복구 기록 성공을 뜻한다. 실제 통신 오류는 기존 지연 재시도로 처리한다.

## 구현 위치

BackendManager.SaveData는 TrySaveCheckpoint를 호출한다. 로그인/필수 테이블/모델 준비 또는 로컬 기록 실패는 false다. 기록 성공 후 서버 요청 대기·재시도·전송 오류는 복구 파일이 있으므로 true다. 변화가 없는 상태는 기존 서버 확인 상태를 유지한다.

DungeonManager.ReturnToTown은 먼저 준비 상태를 검사하고 성공한 어획만 대기 목록에서 제거한다. 기존 OnTossFish, AdvanceMainQuest를 재사용한다. 체크포인트 기록과 모든 어획 반영이 성공한 뒤에만 기존 마을 씬으로 이동한다. 기존 SerializeField 이름과 결과 화면 배치는 유지한다.

## 검증 계획

전용 계정과 Unity 독립 복사본에서 실제 PlayerInventory / RequestReturn / ReturnToTown을 사용한다. 임시 체크포인트 파일을 실제로 잠가 쓰기 실패를 발생시키고 결과 씬 유지·재시도·중복 방지를 검사한다. 성공 정산은 서버 확인 전 실제 테스트 프로세스를 종료하고 새 프로세스로 복구한다. 테스트용 어획은 AddFish로 공급하므로 물리 공격·포획 조작 검증과 구분한다. Android 실기기 검증은 사용자 답변에 따라 후속으로 둔다.

대상 PC 검사 통과: 실제 결과창 버튼의 EventSystem 포인터 입력, 파일 잠금 실패·재시도·지급 상한 거절·중복 입력 및 실제 강제 종료 후 새 프로세스 복구. 컴파일/NullReferenceException/MissingReferenceException 0건, 대상 3개 씬 1,732개 컴포넌트 Missing0. 실제 네트워크 단절 및 Android는 미실행이다. 상세: WorkLogs/2026-12-02-dungeon-settlement-checkpoint.md 및 QualityChecks/2026-12-02-dungeon-settlement.txt.
