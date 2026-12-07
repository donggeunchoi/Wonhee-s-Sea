# 재고 추가 실패 시 부분 반영 수정 (HW-028)

## 원인과 수정

StorageStand.TryAddStock은 남은 공간만큼 먼저 추가하고, 요청 전량이 들어가지 않으면 false를 반환했다. 공간 2에 3개를 요청하면 실패하면서 재고가 2개 증가했다. 실패 시 원본 아이템을 복원하는 호출부와 조합하면 수량 보존이 깨질 수 있는 계약이었다.

Assets/03 Scripts/Operation/DisPlayStands/StorageStand.cs의 TryAddStock에서 FreeSpace가 요청 수량보다 작으면 변경 전에 false를 반환한다. 성공한 경우에만 전량을 추가하고 기존 CaptureStock→RefreshAll→SaveData를 실행한다. 0 이하 입력은 기존처럼 성공하는 무변경 동작을 유지한다. public API, Inspector 필드, 데이터 형식, 저장 시점은 유지한다.

현재 프로젝트 C#·씬·프리팹·asset 검색에서 이 함수의 실제 호출 연결은 없었다. 현재 플레이어/직원 경로는 TryDepositInput을 사용한다. 실제 게임에서 복제가 발생한 것으로 확대하지 않는다. 기존 Interact는 남은 공간만큼 수량을 계산해 TryDepositInput에 전달하므로 가능한 만큼 진열하는 동작을 그대로 유지한다.

## 검증

현재 원본 소스를 Unity 2022.3.62f2 격리 프로젝트에 복사해 컴파일 및 FullGameAudit를 실행한다. 실제 StorageStand, Inventory, PBuildingInfo와 TMP 수량 표시를 사용한다. 서버 인증/쓰기 없이 메모리 상태를 검사한다.

검사 조건: 공간 부족, 저장 데이터 보존, 실패 시 UI 무변경, int.MaxValue 요청, 기존 0/음수 무변경, 정확한 여유 공간, 성공 시 저장 데이터/UI 갱신, 가득 찬 매대, 용량 0, 여유 있는 추가, 원본 제거 후 추가 실패의 롤백, 용량 증가 후 재시도, 기존 TryDepositInput의 전량 실패, 기존 Interact의 가능한 수량만 진열 및 저장 반영.

재고 조건 15/15 통과. 기본 회귀 PASS177/TEST_ERROR0/런타임 예외0. 기존 손님 생성/인원수 ISSUE2는 별도 잔여이며 이번 수정 범위가 아니다. 활성 빌드 씬·대상 프리팹3935개 컴포넌트 깨진 Script/Object 참조0, 기존 프리팹 필수값 미할당 경고6 유지. 최종 실행 로그의 컴파일 오류·NullReferenceException·MissingReferenceException0. 기존 C# 경고는 유지한다.

초기 검사 코드의 비공개 buildingInfo 직접 접근으로 검사 프로젝트 컴파일이 실패했고, 기존 Get 리플렉션 도우미를 사용하도록 바로잡았다. 최종 재실행으로 위 결과를 확인했으며 제품 공개 API는 변경하지 않았다.

원본과 검사 복사본 StorageStand.cs SHA256은 모두 CF61DA2A5843EEBF4A6352AF53DCFEDA5E05AABF64984789AF34FA76C9012550. 검사 코드는 [재고 검사 구간](../QualityChecks/StockAdditionChecks.cs.md), 원본 로그·결과는 outputs/stock-atomic-add-20261207/unity-validation.log, logic-results.txt, references.txt에 보존한다. 수정 전 부분 반영 재현은 2026-12-07-full-game-audit-results.txt에 남아 있다.

이번 재고 추가 실패의 원자성 수정 범위는 검증 완료했다. 새 UI를 제작하지 않았으며 물리 터치·폰 입력, 수정 APK 빌드, 실서버 재접속 및 전체 직원 이동은 이번 검증 범위가 아니다.
