# 직원 운반 검증 재실행

2026-12-03 보관용 검증 텍스트 66개를 같은 위치의 Markdown으로 이관했다. 각 문서는 원본 경로와 SHA256, 전체 내용을 담는다. 재실행용 C#과 PowerShell은 문서 안의 코드 블록 내용만 꺼내 해당 `.cs` 또는 `.ps1` 파일로 저장한다.

2026-12-02 Unity 2022.3.62f2에서 실행했다. 실제 결과는 2026-12-02-employee-results.md에 보존한다.

테스트는 원본 프로젝트가 아닌 독립 복사본에서 수행한다. PMEmployeeFixtures.cs.md의 코드 블록을 복사본 Assets/PMEmployeeFixtures.cs로, PMPlayChecks.cs.md의 코드 블록을 Assets/Editor/PMPlayChecks.cs로 저장한다. Editor를 batchmode/nographics로 실행하고 `-executeMethod PMPlayChecks.RunEmployee`를 지정한다. 비동기 플레이가 종료되기 전에 프로세스가 닫히지 않도록 `-quit`은 전달하지 않는다. 종료 코드 0과 QualityResults/employee-play.txt를 확인한다.

이 검사는 실제 게스트 로그인을 사용한다. 원본과 동시에 플레이하지 않는다. 기존 계정의 정상 로그인/일반 저장이 발생하지만 직원 구매 및 가상 생산 완료를 수행하지 않는다. Run/RunReconnect는 별도 상점 구매 검증이므로 직원 검사에는 실행하지 않는다.

가상 시설은 실제 유저 시설 목록과 분리하고 마지막에 제거한다. 실제 직원 경로 이동·서버 생산 재접속 및 화면 검증은 포함하지 않는다. 런타임에 붙는 검사 스크립트는 배포 Assets에 추가하지 않는다.

## 상점·아이템 정보 UI 최종 입력 검증

최신 검증 코드는 [로컬 Markdown](E:/wonheeseaMD/06-verification/local-text-records/2026-12-02/ui-language-checks-code.md)의 코드 블록에서 꺼내 독립 프로젝트 복사본의 Assets/Editor/PMUILanguageChecks.cs로 저장한다. Unity 2022.3.62f2를 `-batchmode -executeMethod PMUILanguageChecks.Run`으로 실행하고 `-quit`은 전달하지 않는다. 그래픽 장치를 사용하며 앱은 숨김 실행한다. 코드가 플레이 종료와 프로세스 종료를 처리한다.

- Run: 실제 게스트 로그인 후 4언어·배치·분류·카드·닫기와 하단 HUD 입력 차단을 검사한다. QualityResults/ui-language-play.txt에 기록한다.
- RunActions: 실제 UI와 복사한 유저/장비 모델에서 구매·강화·장착 및 거절 경로를 검사한다. 임시 모델을 연결하기 전 서버 준비 상태를 보류하고 종료 시 원본과 저장 플래그를 복원한다. QualityResults/ui-action-pointers.txt에 기록한다.
- RunRender: 캔버스를 임시로 별도 렌더 카메라에 맞춰 1080×1920 검토 이미지를 만든다. 변환 중 입력 검사는 하지 않으며 해당 증거는 Run/RunActions를 사용한다. QualityResults/ui-language-render.txt와 UI 하위 PNG에 기록한다.

이 검사는 원본 Editor와 동시에 플레이하지 않는다. 실제 게스트 로그인을 사용하고 언어/음소거 설정은 검사 전 값으로 복원한다. UI 검사 중 생산은 보류한다. 성공은 종료 코드 0과 로그의 PASS로 확인하며 Android 실기기 검증으로 해석하지 않는다.

사용자 요청으로 이관한 미커밋 텍스트 로그와 검증 코드 사본은 [로컬 기록 목록](E:/wonheeseaMD/06-verification/local-text-records/2026-12-02/index.md)에 보관한다. 이번에 정리한 저장소의 기존 검증 자료는 같은 위치의 Markdown에서 읽을 수 있다.
