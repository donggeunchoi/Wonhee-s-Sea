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
