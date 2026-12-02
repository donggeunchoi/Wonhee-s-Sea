# 직원 운반 연결 및 수량 보존 검증 로그

일자: 2026-12-02. 대상: HW-005, HW-026, HW-027. 손님·던전 동작은 수정하지 않았다. 커밋은 수행하지 않았다.

## 원인과 수정

직원 프리팹의 Inventory.itemAssetManager가 비어 있고 생성 시 연결하는 코드가 없었다. 실제 직원이 물건을 받아도 머리 위 운반 이미지가 생성되지 않는 원인이다.

- EmployeeSpawner.Start에서 기존 씬 ItemAssetManager를 한 번 조회하고 필수 설정을 확인한다.
- TryCreateEmployee에서 Inventory 존재를 검사하고 실제 업무 시작 전에 관리자를 전달한다.
- Inventory.SetItemAssetManager는 유효한 새 연결일 때만 기존 SyncVisualFromSlots를 호출한다. 기존 SerializeField 이름과 손님 생성 경로는 유지한다.

## 실제 수행한 검증

- 전체 게임 C# 컴파일: 오류 0, 기존 경고 5.
- 최신 Unity 참조 검사: 대상 컴포넌트 3,178개, 오류 0. Windows64 릴리스 빌드: Succeeded, 오류 0, 경고 6, 538,007,395 bytes. 증거: quality-employee-build.log 및 QualityResults/build.txt.
- Unity 2022.3.62f2 별도 복사본에서 실제 게스트 로그인 후 27개 기록 항목 통과. 로그인 요청 기록 1개를 포함하므로 27개 독립 테스트라는 뜻은 아니다.
- 실제 직원 프리팹을 기존 생성 함수로 초기화하고 차트 경로 연결 및 운반 프리팹 표시/제거를 확인했다. 테스트 직원은 종료 시 제거했고 고용 데이터는 변경하지 않았다.
- 실제 CTStandContent/Inventory 클래스를 사용하는 독립 메모리 시설에서 예약, 중복 예약 거절, 배달 거절 후 복원, 반복 취소, 재예약, 성공 배달 및 중복 지급 차단을 확인했다. 시설은 실제 유저 생산 목록에 등록하지 않았다.
- 실제 BuildingProduction 클래스에서 재료 소비, 부분 진행, 독립 스냅샷, 진행 시간과 재료 복원을 확인했다. 가상 제작 완료를 유저 컬렉션에 기록하지 않았다.
- 실행 중 NullReferenceException/MissingReferenceException을 포함한 런타임 예외 0건. batchmode/nographics이므로 화면 캡처 및 실기기 검증을 대신하지 않는다.

증거: Docs/QualityChecks/2026-12-02-employee-results.txt, PMEmployeeFixtures.cs.txt, PMPlayChecks.cs.txt. 원본 실행 로그: outputs/pm-quality-project/quality-employee.log.

## 남은 검증

실제 직원의 전체 경로 이동, 이동 실패 후 예약 해제, 실제 생산 중 서버 저장과 새 프로세스 재접속은 미완료다. 테스트의 성공 배달 대상은 수량을 세는 콜백이므로 실제 목표 시설의 재료 투입 검증과 구분한다. 손님 관련 Inventory 경고까지 해결한 것으로 판단하지 않는다.

## 커밋 메시지 초안

```text
fix: 생성 직원의 운반 아이템 리소스 연결 보완

- 직원 생성 시 씬 ItemAssetManager를 Inventory에 전달
- 필수 관리자 및 직원 Inventory 누락 방어
- 실제 Unity 운반 예약·취소·배달 수량 보존 검증 기록
```
