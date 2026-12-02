# 직원 운반 검증 재실행

2026-12-02 Unity 2022.3.62f2에서 실행했다. 실제 결과는 2026-12-02-employee-results.txt에 보존한다.

테스트는 원본 프로젝트가 아닌 독립 복사본에서 수행한다. PMEmployeeFixtures.cs.txt를 복사본 Assets/PMEmployeeFixtures.cs로, PMPlayChecks.cs.txt를 Assets/Editor/PMPlayChecks.cs로 복사한다. Editor를 batchmode/nographics로 실행하고 `-executeMethod PMPlayChecks.RunEmployee`를 지정한다. 비동기 플레이가 종료되기 전에 프로세스가 닫히지 않도록 `-quit`은 전달하지 않는다. 종료 코드 0과 QualityResults/employee-play.txt를 확인한다.

이 검사는 실제 게스트 로그인을 사용한다. 원본과 동시에 플레이하지 않는다. 기존 계정의 정상 로그인/일반 저장이 발생하지만 직원 구매 및 가상 생산 완료를 수행하지 않는다. Run/RunReconnect는 별도 상점 구매 검증이므로 직원 검사에는 실행하지 않는다.

가상 시설은 실제 유저 시설 목록과 분리하고 마지막에 제거한다. 실제 직원 경로 이동·서버 생산 재접속 및 화면 검증은 포함하지 않는다. 런타임에 붙는 검사 스크립트는 배포 Assets에 추가하지 않는다.
