# 마을 스킨 장착 및 이동 애니메이션 연결

2026-12-02, HW-043 신규, SKIN-001~005. 앞선 이미지 납품 초안을 실제 마을 플레이어에 연결했다. 던전 수영/외형은 사용자 최종 범위에서 제외한다.

## 구현

- Resources/SkinAnimations에 19개 아틀라스와 meta, 152서브스프라이트, 76클립, 19개 AnimatorOverrideController를 추가했다. 원본 첫 스킨의 클립 타이밍과 Player_T.controller 상태 전이를 유지한다.
- UserManager.TryEquipSkin에서 보유/애니메이션 존재/중복 요청을 검사하고 EquipSKin 변경 후 OnSkinEquipChanged를 한 번 발행한다.
- TownPlayerAnimation의 Start/OnEnable과 AddTo(this) 구독에서 외형을 적용한다. 기존 PlayerMovement.FixedUpdate, isMove/moveDir 및 좌우 반전을 재사용하고 정면/후면/대기에서는 이전 좌우 반전을 해제한다.
- PopupBoxShop.ShowItemInfo에 보유 스킨의 기존 장착/해제 버튼을 연결했다. PopupBoxItemInfo의 동일 버튼 콜백은 현재 장착 여부에 따라 true/false를 전달한다. 성공한 사용자 액션에서 기존 SaveData를 호출한다.
- PEquipInfo의 기존 EquipSKin을 저장 Param과 변경 비교에 포함했다. 과거 행은 0으로 복원한다. 장비 목록을 뒤끝 내장 JSON으로 역직렬화할 때 숫자 목록에서 실패하는 문제를 실제 검증으로 재현하여 장비 복사와 EquipInfo 로드에만 기존 Newtonsoft.Json을 사용했다. 새 필드 이름이나 별도 저장 시스템은 만들지 않았다.

## 실제 검증

- Unity 2022.3.62f2 독립 복사본(outputs/bgm-play-project)에서 실제 로그인 후 마을로 진입했다. 검사 중 별도 장비 모델을 연결하고 서버 로그인 플래그/저장 요청을 보류하여 테스트 장착 데이터의 서버 쓰기를 차단했다. 검사 후 원래 장비 모델과 저장 스냅샷/플래그를 복원했다.
- 최종 405개 PASS: 19종 장착 즉시 실제 마을 플레이어와 검증 Animator 교체, 대기/앞/뒤/옆 상태 선택 및 2프레임 재생, 좌우 반전 및 정면 복원, 중복/미보유/리소스 없는 장착 거절, 이벤트 횟수, 기본/첫 스킨 복원, 저장 Param과 실제 Backend.ApplyLoadedData 및 스냅샷 복원, 실제 상세 버튼 장착/해제, 실제 PlayerMovement.FixedUpdate의 네 방향 속도/스킨 적용.
- 최종 실행에서 Error/NullReferenceException/MissingReferenceException 0건. C# 컴파일 오류 0개. 기존 C# 경고 7종과 생성 도구의 TextureImporter.spritesheet 사용 경고 1종은 남아 있다. Unity 버전은 2022.3.62f2로 고정하여 실행 검증했다.
- 로그인/마을 씬과 손님·던전 제외 프리팹 참조: 대상 컴포넌트 3267개, 오류 0건. 처음 발견된 16개 Missing은 최신 상점 이미지가 검증 복사본에 빠져 있었던 것으로, 원본 Assets를 동기화한 뒤 재검사했다. 원본 UI 파일을 이번 스킨 작업으로 변경하지 않았다.
- Unity 렌더 카메라로 19종 Side_01 표시를 생성하고 실제 이미지를 확인했다. 이미지 누락/잘림 없이 표시됨. 전체 애니메이션의 미술적 보폭/의상 세부 정합성 품질은 기능 검증과 구분한다.
- 검증한 7개 C# 파일과 원본 작업 파일의 SHA256 일치를 확인했다.

## 증거와 재실행

- Docs/QualityChecks/2026-12-02-skin-animation.md (405 PASS)
- Docs/QualityChecks/2026-12-02-skin-references.md
- Docs/QualityChecks/2026-12-02-skin-source-hashes.md
- Docs/References/Characters/skin-town-19-render.png
- Docs/QualityChecks/SkinAnimationChecks.cs.md의 코드 블록을 독립 복사본 Assets/Editor/SkinAnimationChecks.cs로 저장하고 Unity를 -batchmode -executeMethod SkinAnimationChecks.Run으로 실행한다. -quit은 전달하지 않는다. 실제 로그인 후 테스트 장비 모델의 서버 쓰기를 차단한다. 원본과 동시에 로그인 플레이하지 않는다.
- 자산 재생성: SkinAnimationBuilder.Build. 참조 검사: ProjectQualityChecks.Validate.

## 남은 범위

실제 계정의 스킨 구매 후 서버 저장/앱 재시작 재접속, 물리 포인터 클릭과 Android 실기기는 이번 자동 PC 검증에 포함하지 않았다. 테스트는 실제 UI Button 이벤트와 플레이어 이동 메서드를 호출했다. 던전 외형은 변경하지 않았다. 생성 원화의 추가 미술 보정은 별도 후속이다.

## 사용자 요청에 따른 실제 화면 증거 추가

최종 확장 검증은 415 PASS로 완료했다. 실제 씬의 상점에서 장착 중/장착 해제 버튼 상태와 장착·해제를 다시 실행했고, 마을 플레이어의 옆 걷기 2프레임, 앞/뒤 걷기, 해제 후 기본 외형을 촬영했다. 실제 씬 렌더링을 사용하고 마을 내 위치를 잠시 이동해 시설의 가림을 피했으며 카메라를 확대했다. 캡처 도구의 RenderTexture 정리 순서에서 발생한 오류를 수정한 뒤 다시 실행해 최종 Error/Null/Missing 예외 0건을 확인했다. 게임 코드의 추가 변경은 없다.

이미지 6장은 Docs/References/Characters/skin-02-*.png 및 skin-default-unequipped.png이며, 사용자용 결과와 캡처는 Docs/SkinAnimationTestReport.md에 정리했다. 기존 405 PASS 기록은 최초 기능 검증 범위이고 현재 보존된 테스트 로그는 캡처 검사를 포함한 415 PASS다.
