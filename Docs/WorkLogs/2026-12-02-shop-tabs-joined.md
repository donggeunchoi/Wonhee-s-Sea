# 상점 탭 간격 제거

사용자 요청: 네 분류 탭이 간격 없이 이어지도록 수정한다.

`PopupBoxStore.prefab`의 네 탭 RectTransform을 조정했다. 이미지 자체에 포함된 투명 여백을 보정하기 위해 인접 영역을 조금 겹치고, 바깥쪽은 기존 그룹 경계를 유지한다. 이미지 파일·번역 라벨·클릭 함수는 변경하지 않는다.

실제 Unity 네 언어 UI 검사 2104개 기록 항목 통과. 포인터로 네 분류 선택, 라벨 한 줄 표시와 잘림, 기본/선택 Sprite 로드를 확인했다. NullReferenceException/MissingReferenceException 및 런타임 예외 0건. 실제 UI 렌더링에서 네 탭의 하단과 측면 테두리가 이어지는 것을 확인했다. 둥근 상단 모서리의 형태는 유지한다.

화면: `Docs/References/UI/shop-tabs-joined-korean.png`. 검사 기록: `Docs/QualityChecks/2026-12-02-shop-tabs-joined.txt`. 이번 변경은 RectTransform 8개 숫자 값만 바꾸며 C# 변경은 없다. Unity 컴파일/플레이는 성공했다. Windows 빌드는 이번 배치 변경 후 재실행하지 않았다.

Login/Town 및 고객·던전 제외 프리팹 참조 검사: 컴포넌트3267개, 오류0. 외부 SDD의 패널 기준과 검증 문서도 갱신했다.
