# S21 상점 세로 스크롤 수정 — 2026-12-07

대상: HW-035/040. 사용자가 S21에서 재현한 상점 하단 상품·구매 버튼 접근 불가.

## 원인과 수정

PopupBoxStore.prefab의 StoreScrollView와 Viewport Image가 모두 비활성화되어 있었다. 카드 사이 빈 공간에는 ScrollRect까지 드래그를 전달할 Graphic 레이캐스트 대상이 없었다. 기존 ScrollRect의 vertical=true, ContentSizeFitter의 PreferredSize 및 2열 GridLayoutGroup은 유지한다.

Viewport Image(fileID 3553363791569906583)를 활성화하고 alpha를 0으로 변경했다. 투명한 입력 영역이므로 기존 디자인과 RectMask2D를 유지한다. C#·구매·저장·문자열·Inspector 참조 변경은 없다. TownScene_Stage1에 해당 Image를 덮어쓰는 오버라이드는 없음을 정적으로 확인했다.

## 실제 검증

- Unity 2022.3.62f2 독립 복사본 플레이 모드, 수정 프리팹 SHA256 일치 확인.
- 기존 ScrollRect/Viewport/Content에 20개 비입력 이미지 카드를 넣은 통제 fixture를 사용했다. 게임 로그인·실상품·네이티브 터치 검증이 아니다.
- 수정 후 GraphicRaycaster가 Viewport를 적중하고 IDragHandler가 기존 ScrollRect임을 확인.
- 같은 fixture에서 Viewport Image를 다시 비활성화하면 레이캐스트 대상이 사라져 수정 전 결함을 재현.
- 드래그 이벤트에 따른 Content 이동 및 normalizedPosition=0의 하단 위치 도달 확인. Content 높이 2364, Viewport 높이 700.
- 최종 실행 로그에 C# 컴파일 오류, NullReferenceException, MissingReferenceException 없음.
- 초기 검증 도구는 Canvas 갱신 전 검사하여 실패했고, 콜백 형식 컴파일 오류도 수정했다. 최종 검사는 Canvas 갱신을 기다린 뒤 통과했다.
- git diff --check 통과. 제품 변경은 프리팹 속성 2개뿐이다.

증거: outputs/pm-quality-project/QualityResults/shop-scroll.txt, shop-scroll-play.log. 재현 코드는 Docs/QualityChecks/ShopScrollChecks.cs.md.

## 남은 검증

현재 프로젝트 컴파일·참조 검사 결과는 아래 후속 기록에 추가한다. 수정 APK 재빌드/설치, S21 실제 장비·스킨 목록 스와이프와 마지막 구매 버튼 접근, 탭 전환·열기·닫기·4언어·배경 복귀 및 실제 화면/로그 회귀는 아직 미실행이다. 기존 S21 오류 0건 기록을 수정 후 결과로 간주하지 않는다. ADB 기기 연결만 재확인했다.

초기에는 필수 실제 입력·렌더링/실기기 검증 미완료로 커밋을 보류했다. 이후 사용자가 수정 내용을 먼저 커밋하고 빌드·폰 검증을 진행하도록 명시적으로 요청했다. 이번 커밋은 수정 및 현재까지의 검증 기록이며 기기 검증 완료를 뜻하지 않는다. 기존 Android 의존성·ProjectSettings 변경은 이번 수정에 포함하지 않는다.

## 현재 프로젝트 후속 검사

- 원본 프로젝트 Unity 2022.3.62f2 batchmode/nographics에서 ProjectQualityChecks.Validate 실행 완료.
- C# 컴파일 오류 0. 해당 실행의 기존 C# 경고는 spritesheet obsolete 1종과 EditorTool 미사용 필드 2종이다.
- Town/Login 및 기존 검사기가 포함하는 프리팹 3268개 컴포넌트, 참조 오류 0. 검사기의 Customer/Dungeon/Sea/Fish 제외 범위는 미검증이다. 참조 결과에 별도 필수 미할당 오류는 없다.
- 해당 검사 로그에 NullReferenceException/MissingReferenceException 없음. 실제 로그인·플레이 로그 검사와 구분한다.
- 증거: outputs/shop-scroll-current-references.log, QualityResults/references.txt.
- 이번 프리팹 변경의 diff 공백 검사 통과. 전체 작업 트리 diff 검사에서는 작업 시작 전 Android 파일의 기존 줄 끝 공백이 보고되어 해당 파일은 수정하지 않았다.

## S21 수정 APK 실기기 검증 완료 — 2026-12-07

사용자 요청에 따라 수정 커밋 c0ada0d를 먼저 생성한 뒤 동일 키스토어로 빌드·업데이트 설치·검증했다. 아래 결과가 위의 기기 미검증 상태를 대체한다. HW-035/040 전체 출시 검증이 아닌 이번 상점 스크롤 결함 범위 완료다.

### 빌드·설치

- Unity 2022.3.62f2 Android IL2CPP 빌드 성공: errors 0, warnings 4. 기존 C# 경고 3종과 Android Active Input Handling Both 경고 1종이다.
- 소스: c0ada0d + 작업 시작 전 존재한 Android 의존성 복구 설정. 해당 설정은 상점 수정 커밋에 포함하지 않았다.
- APK: outputs/shop-scroll-s21-20261207/WonheesSea-ShopScroll.apk, 145042925 bytes. SHA256 DF795F7ABC4519263113D1CB188E2E35A68F89430496166D729AAA52B72476CA.
- apksigner verify 성공, 인증서 SHA-1 4bdb93efe71de28b1277fd6794e66557b6643636으로 이전 APK와 일치.
- S21 SM-G991N / Android 15 / 1080x2400에 adb install -r Success. 버전 1.00.04 (4), lastUpdateTime 2026-12-07 12:13:06. firstInstallTime 2026-12-02 23:41:14 유지. 앱 삭제·데이터 초기화 없음.
- Google 자동 인증 성공 및 TownScene_Stage1 진입 확인.

### 실제 터치·렌더링 결과

- 장비: 위로 스와이프(540,1700→540,1100 / 700ms) 후 마지막 수중총의 구매 버튼 전체가 Viewport 안에 표시됨.
- 스킨: 카드 사이 빈 공간 스와이프(540,1700→540,1080 / 1200ms)로 스킨1~4에서 다음 행으로 이동. 추가 스와이프로 스킨9/10과 구매 버튼 전체 표시, 추가 입력에서 하단 경계 유지.
- 재료/장비/직원/스킨 탭 전환, 닫기·재열기 확인. 카드 위에서 시작하는 드래그도 동작.
- 한국어/영어/중국어/일본어 설정과 상점 표시 및 각 언어의 스크롤 확인. 검토 화면에서 고정 라벨의 글리프 누락이나 잘림 발견 없음. 스크롤 도중 Viewport 경계에서 카드가 잘리는 정상 마스킹과 구분. 전체 상품·전체 게임 번역 검수는 아님. 한국어 복원.
- 홈 이동 후 앱 재호출, PID10008 유지. 복귀 후 상점 재열기·장비 스크롤 성공.
- 업데이트 앱 PID10008의 시작부터 최종 수집(12:18:53)까지 NullReferenceException, MissingReferenceException, FATAL EXCEPTION, Fatal signal, E Unity 각0. 글리프 누락 로그0. OS 그래픽 계층 전체 경고0을 뜻하지 않는다.
- 재화 3종은 화면에서 모두0 유지. 구매·지급·강화·장착 입력은 수행하지 않았으며 실제 구매 성공/서버 수량 보존 판정은 포함하지 않는다. 던전 미진입.
- 화면 꺼짐을 테스트 동안600000ms로 늘렸다가 기존30000ms로 복원.

### 증거·정리

outputs/shop-scroll-s21-20261207의 build-result.txt, unity-build.log, initial-logcat.txt, final-logcat.txt, resume-pid.txt와 equipment-before/after.png, skin-before/gap-after/bottom/bottom-clamped.png, settings-*.png, shop-*-scroll.png, resume-equipment-scroll.png, final-town.png. 원시 앱 로그는 공유 전 개인정보 검토가 필요하다.

사용자 정리 요청에 따라 임시 Editor 빌드 소스와 meta, 로컬 서명 입력창 스크립트3개를 삭제했다. Git 비추적 파일0. APK·검증 증거는 outputs에 유지하며 Git 제외 대상이다. 기존 Android 의존성 복구21개 파일은 빌드에 필요하여 삭제/되돌리기/상점 커밋 혼입하지 않았다. ProjectSettings.asset는 git diff상 의미 변경이 없는 줄 끝 차이만 남아 있다. 원격 push는 수행하지 않았다.
