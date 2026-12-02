# 마을 생산 상호작용과 재접속 검증

사용자 지시: 던전 작업은 잠시 중단한다. 본 검증은 로그인과 마을만 실행했으며 던전 씬·공격·포획·정산 검사를 실행하지 않았다. 기존 미커밋 9개 파일은 수정하거나 포함하지 않는다.

## 목적과 기존 흐름

HW-001의 생산 관련 미검증 부분과 HW-027의 운반·생산 연결을 확인한다. 기존 PlayerInteractStand의 물리 근접 대상 검색과 Update, CBStandContent의 재료 투입/회수, UserManager의 정상 프레임 생산과 기록, BackendManager 저장을 그대로 사용했다. 게임 코드·씬·데이터 계약 변경은 없다.

검증용 생재료 1회분만 실제 플레이어 Inventory.TryAdd로 공급하고 플레이어 위치를 제어했다. 완성품 지급, 제작대 Interact 직접 호출, BuildingProduction.Advance 직접 호출 또는 경과 시간 주입은 하지 않았다. 위치 제어는 물리 키보드/터치 이동 입력을 대신하지 않으며 HW-001 전체 수동 플레이 완료를 뜻하지 않는다.

## 실제 결과

- Unity 2022.3.62f2 독립 복사본과 기존 전용 커스텀 테스트 계정으로 로그인했다. 게스트 로그인·계정 초기화는 호출하지 않았다.
- 해금된 실제 1000번 제작대와 서버 레시피를 사용했다. 물리 근접 검색이 해당 제작대를 선택한 뒤 정상 Update가 생재료를 투입하고 제작을 시작했다. 시작 직후 집계는 증가하지 않았다.
- 정상 시간 경과와 UserManager.Update로 정확히 1회 제작분이 완료됐다. 실제 출력 수량과 Ingredient 타입/아이템 집계 증가가 일치했다.
- 플레이어가 다시 접근했을 때 기존 자동 상호작용이 완성품을 운반 Inventory로 옮겼다. 재료/대기 완성품/추가 제작은 남지 않았다.
- 저장 확인 후 새 Unity 프로세스에서 운반 완성품, 생산 집계, 퀘스트 ID/완료 ID/골드가 함께 유지됐다. 재접속으로 생산 집계가 추가 증가하지 않았다.
- 두 플레이 실행의 C# 컴파일 오류, NullReferenceException 및 MissingReferenceException 각각 0건. 로그인·마을 두 씬의 Missing 스크립트/깨진 직렬화 참조 0건. instance ID 0인 미할당 필드의 의미상 필수 여부 전수 검사를 대신하지 않는다.
- 해당 생산 경로의 원본/복사본 소스 7개와 마을 씬 1개의 SHA256 일치를 실행 전후 확인했다. 다른 모든 에셋과 플랫폼의 동작을 증명하는 검사는 아니다.

## 화면과 재실행

배치 모드의 ScreenCapture는 파일을 만들지 않아 해당 실행을 전체 통과 처리하지 않았다. 검증 도구의 플레이 모드 전환 제한시간 초기화도 수정했다. 최종 재실행은 모두 통과했다.

그래픽 장치가 있는 배치 실행에서 실제 런타임 오브젝트를 별도 씬 카메라로 렌더링했다. completed.png의 제작대 출력 1개와 collected.png의 운반 스택을 직접 확인했다. 이 이미지는 물리 화면 캡처나 Overlay HUD 검증을 대신하지 않는다.

- 결과: QualityChecks/2026-12-02-town-production-play.txt
- 원본/복사본 대조: QualityChecks/2026-12-02-town-production-sources.txt
- 검증 코드: QualityChecks/TownProductionPlayCheck.cs.txt, TownSceneReferenceCheck.cs.txt
- 실행: RunTownProduction.ps1.txt를 출력 폴더의 .ps1로 복사하고 TownPlay / TownVerify 순서로 실행한다. 전용 테스트 계정 자격 정보가 필요하며 Git에 포함하지 않는다.
- 화면: References/Production/completed.png, collected.png

## 판정과 남은 항목

이번 범위의 마을 생산 접근·완료·회수·재접속 검증은 완료했다. 새로운 게임 결함은 발견하지 않아 게임 코드를 수정하지 않았다. HW-001의 실제 이동 입력/전체 퀘스트 UI와 중단된 던전 플레이, 실제 네트워크 단절은 미완료다. Android 검증은 사용자가 추후 진행하기로 했다. 전체 작업 목표는 계속 진행 중이다.
