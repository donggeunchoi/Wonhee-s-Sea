# HW-003 던전 정산 체크포인트

## 문제와 수정

기존 ReturnToTown은 SaveData의 로컬 파일 기록 실패 여부를 확인하지 않고 마을로 이동했다. AddDungeonFish가 거절한 어획도 정산 목록에 남기지 않았다.

기존 void SaveData API를 유지하고 같은 구현을 사용하는 bool TrySaveCheckpoint를 추가했다. 반환값은 서버 응답이 아닌 로컬 복구 가능 상태 기록의 성공이다. DungeonManager는 성공한 어획을 대기 목록에서 제거하고 거절 항목은 남긴다. 모든 항목이 반영되고 체크포인트가 기록되어야 마을로 이동한다. 기록 실패 시 _returning을 해제하여 결과 화면에서 재시도한다. 기존 필드·씬·UI 배치와 이벤트 및 퀘스트 판정을 재사용한다.

## 실제 검증과 범위

Unity 2022.3.62f2 독립 복사본의 전용 서버 계정에서 실제 PlayerInventory와 던전 결과창 귀환 버튼을 사용한다. 버튼 입력은 실제 EventSystem의 PointerClickHandler로 전달하며 물리 마우스 조작과 구분한다. 어획은 실제 AddFish 메서드로 공급하므로 실제 공격/포획 입력 검증을 대신하지 않는다.

- SettlementLocked: 임시 복구 파일에 FileShare.None 잠금을 걸어 실제 파일 쓰기 실패를 만든다. 결과 씬 유지, 재시도 가능, 반복 입력 중복 지급 없음, 잠금 해제 후 마을 이동/서버 확인을 검사한다.
- 같은 잠금 동안 모델의 어획 보유량을 잠시 int.MaxValue로 설정해 지급 거절을 검사한다. 거절 어획은 대기 목록에 남고 집계되지 않는다. 잠금 해제 전 원래 보유량을 복원하며 임시 상한값은 서버에 전송하지 않는다. 기대 로그: 파일 실패 Error 3건 및 정산 대기 Warning 1건.
- SettlementKill / VerifySettlement: 체크포인트 존재와 서버 응답 대기 상태를 확인하고 전용 테스트 프로세스를 실제 강제 종료한다. 새 프로세스에서 어획/진행/보상 복원, 중복 지급 방지, 서버 확인 후 파일 정리를 검사한다.
- 컴파일, NullReferenceException/MissingReferenceException 및 최신 대상 씬 참조 검사를 수행한다.

최종 SettlementLocked / SettlementKill / VerifySettlement 및 씬 참조 검사 통과. 세 플레이 실행의 C# 컴파일 오류/NullReferenceException/MissingReferenceException 각각 0건. 로그인·마을·던전 1,732개 컴포넌트의 Missing 스크립트/깨진 참조 0건. instance ID 0 미할당 필드의 의미상 필수 여부 전수 검사를 뜻하지 않는다. 증거: QualityChecks/2026-12-02-dungeon-settlement.txt. git diff --check 통과.

판정: 이번 로컬 기록 실패 시 던전 전환 차단·재시도·정산 중복 방지 결함 수정의 PC 필수 검증은 완료했다. 관련 파일만 기능별 커밋한다. 실제 네트워크 단절과 사용자가 추후 진행하기로 한 Android 검증은 미실행이며 전체 HW-003·004의 모든 장애 조건을 완료한 것으로 보고하지 않는다.
