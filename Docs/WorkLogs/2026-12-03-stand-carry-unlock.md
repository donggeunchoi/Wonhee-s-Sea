# HW-044 마을 운반 및 접근형 매대 해금

요청: 휴대폰에서 운반 아이템은 머리에 보이지만 도마로 전달되지 않음. 각 매대에 잠금 이미지, 가격과 골드 해금 버튼 추가. 후속 확정: 잠금 패널은 플레이어가 매대 콜라이더 근처에 접근할 때만 표시. PC 검증부터 수행.

## 원인과 구현

- `PlayerInteractStand.FindNearestTargetStand`가 진열 매대를 무조건 우선 반환했다. 재료를 받을 수 없는 진열 매대가 도마와 함께 검출되면 도마 투입을 가로막았다. 보유 재료를 받을 수 있는 시설, 회수 가능한 완성품, 창고 순으로 선택하고 동일 우선순위에서는 콜라이더 표면까지의 거리를 비교한다.
- 잠긴 제작대는 상호작용 대상에서 제외되지만 기존 잠금 Canvas는 Default 정렬 레이어로 배경/전경 뒤에 가려졌다. ForeGround / order 50으로 표시하고 기존 WorldSpaceUIRaycaster로 HUD·팝업과 조이스틱 입력 우선순위를 유지한다.
- `StandLockUI`의 별도 `StandLock` 오브젝트에 새 투명 잠금 Sprite, 번역 가능한 해금 버튼과 차트 골드 가격을 표시한다. 기존 크림/갈색/노란색 UI 톤. 매대 부모 배율을 보정한다.
- 플레이어의 기존 range와 매대 Collider2D.ClosestPoint로 접근을 판정한다. 패널만 숨기므로 StandLockUI의 LateUpdate는 계속 동작한다. 접근 시 표시, 이탈 시 숨김, 해금 후 제거한다.
- 도마와 조합대는 기존 해금 후 생산 등록을 사용한다. 진열 매대에도 동일 해금/등록 흐름을 적용한다. 창고와 계산대는 기존 공용 시설로 유지한다.
- 골드가 충분하면 과거 재료 획득 여부와 관계없이 해금한다. `UserManager.TryUnlockStand`에서 ID/비용/보유 골드/기해금을 검사하고 이벤트 이전에 해금과 차감을 반영해 재진입을 막는다. 기존 UnlockedStands, UnlockStand 집계와 SaveData 사용. 신규 저장 칼럼 없음. 기존 계정 해금/레거시 이전 보존.
- StringID 99는 해금하기 / Unlock / 解锁 / 解放する. 기존 UserManager.GetString과 OnLanguageChanged 사용. 원천 JSON/서버 차트/엑셀은 변경하지 않았다.

## 이미지 제작

Built-in image_gen 사용. 프롬프트: Unity 모바일 해산물 식당 게임의 닫힌 자물쇠 아이콘, 노란 금색 몸체·크림 하이라이트·두꺼운 따뜻한 갈색 테두리, 둥근 손그림 2D, 정면, 투명 배경, 글자/배지/주변 사물 없음. 최종 `Assets/Resources/UI/stand_lock.png`, Sprite 단일/알파/밉맵 없음. Resources.Load 경로 UI/stand_lock. 생성 원본을 복사했으며 수정하지 않았다.

## 검증 범위

별도 Unity 2022.3.62f2 프로젝트와 전용 뒤끝 QA 계정 사용. 원본 사용자 계정 및 현재 편집 씬을 조작하지 않는다. 생재료·부재료와 테스트 골드는 통제 입력으로 공급하고 플레이어 위치를 제어한다. 완성품 지급, 생산 시간 주입, Interact 직접 호출 없이 실제 PlayerInteractStand.Update와 UserManager.Update가 도마 투입→생산→회수→조합대 투입→생산→회수→진열을 수행한다. 버튼은 실제 EventSystem raycast와 IPointerClickHandler를 사용한다. 물리 키보드/터치 이동 및 휴대폰 플레이를 대체하지 않는다.

테스트 코드/결과는 외부 SDD 로컬 Markdown에 보관한다. SDK 원본 로그·계정·자격 정보는 커밋하지 않는다. `Docs/References/StandUnlock`은 실제 씬 카메라의 4언어 렌더 검토 자료이며 전체 화면 Overlay HUD 캡처가 아니다.

## 결과

PC 기능·재접속·참조 검증을 완료했으며 상세 결과는 아래와 같다. Android는 사용자 후속 지시에 따라 PC 검증 이후로 분리한다. 기존 BackendManager/ChartValidation, 두 진열 매대 프리팹의 ID 수정 및 Android 빌드/폰트 변경은 이번 기능 변경과 분리한다. 검증 복사본은 이번 기능 소스와 검사 당시 프리팹을 대상으로 한다.

최종 PC 필수 범위 완료: 기능72 + 재접속10 = 82 PASS. 로그인/마을 및 손님·던전 제외 관련 프리팹3268 컴포넌트 Missing 오류0. 기능·재접속 C# 오류 및 NullReferenceException/MissingReferenceException 각각0. 4언어 렌더 직접 검토 완료. 기존 손님 Inventory.itemAssetManager 경고7건 잔존. 물리 키보드/마우스 이동·전체 HUD 화면·Android는 후속이며 PC 통제 입력 검증과 구분한다.

검증 원본/복사본의 수정 C#7개 및 이미지/meta2개 SHA256 일치. 상세 근거: E:/wonheeseaMD/06-verification/stand-carry-unlock-validation.md 및 local-text-records/2026-12-03/stand-*.md. 원격 push 없음.

## 전체 HUD에서 창고 슬롯 입력 복구

마을에서 방향키로 창고 앞까지 걸었을 때 숭어와 쌀 슬롯이 상단 HUD와 겹쳤다. 두 슬롯의 클릭 위치에서 EventSystem의 첫 적중 대상은 투명한 `TopBackPanel`이었다. 슬롯은 그 뒤에 있어 화면에 보여도 재고가 줄지 않았다.

`TownScene_Stage1`에서 배경 전용 Image인 `TopBackPanel`과 `InfoPanel`의 Raycast Target을 껐다. 설정 버튼은 그대로 클릭해 열고 닫을 수 있다. 같은 창고 위치에서 숭어와 쌀을 받아 밥솥, 도마, 조합대, 진열 매대까지 방향키로 이동했다. 매대 네 곳에 총 4,100골드를 지불했고 마지막에 운반 인벤토리가 비면서 진열 재고가 1개가 됐다. 입력 환경과 단계별 실측값은 [PC 검증 기록](../QualityChecks/2026-12-03-stand-carry-unlock.md)에 남겼다.
