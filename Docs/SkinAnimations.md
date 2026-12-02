# 마을 플레이어 스킨 장착

요구사항 SKIN-001~005, 작업 HW-043 (신규). 사용자 확정 범위는 스킨 2~20 전체의 마을 애니메이션이다. 던전 외형과 수영은 범위 밖이다.

- SKIN-001: 보유 스킨의 상점 상세에서 기존 장착 버튼으로 장착하고 기존 해제 버튼으로 기본 외형으로 돌아간다. 미보유/애니메이션 누락/중복 장착 요청은 거절한다.
- SKIN-002: UserManager.TryEquipSkin에서 기존 PEquipInfo.EquipSKin을 변경하고 OnSkinEquipChanged를 성공 시 한 번 발행한다. TownPlayerAnimation은 AddTo(this) 구독과 Start/OnEnable에서 장착 외형을 적용한다.
- SKIN-003: 기존 Player_T.controller의 이동 상태/조건/클립 타이밍을 유지한다. 각 스킨 AnimatorOverrideController가 대기와 앞/뒤/옆 이동 4클립만 바꾼다. 왼쪽 이동은 기존 flipX를 재사용한다.
- SKIN-004: EquipSKin을 PEquipInfo.FormatJsonData에 포함하고 IsDifferent로 장착 변경을 감지한다. BackendManager의 기존 DeserializeObject 복원과 상점의 저장 요청을 재사용한다. 필드명이 없는 과거 데이터는 0이다. 0과 80001은 기본 Animator를 사용한다.
  실제 검사에서 뒤끝 내장 JSON 역직렬화가 SkinEquipData의 List<int>를 복원하지 못하는 문제가 재현되어 장비 복사와 EquipInfo 로드에 한해 프로젝트의 기존 Newtonsoft.Json을 사용한다. 저장 필드 형식은 유지한다.
- SKIN-005: Resources/SkinAnimations의 19개 PNG, 152서브스프라이트, 76클립, 19개 overrideController를 사용한다. SkinAnimationBuilder.Build로 자산을 재생성한다. 원본 스킨 아이콘은 교체하지 않는다.
- SKIN-006: 2~20번의 152개 프레임은 투명 여백에 관계없이 기본 스킨의 실제 발 높이에 맞춰 접지한다. 프레임별 Y피벗으로 보정하고 이동/충돌체/그림자 Transform은 바꾸지 않는다.

아틀라스는 4열×2행이다. 1행은 Idle_01/02, Down_01/02, 2행은 Up_01/02, Side_01/02이다. 실제 PNG 크기로 좌표를 계산하며 Y축 원점을 Unity 방식으로 전환한다. PPU128, X피벗 0.5, 밉맵 없음, 알파 투명, 비압축으로 임포트한다. Y피벗은 각 프레임의 실제 발 아래 알파 경계가 기본 스킨 대기 프레임의 발 높이와 같아지도록 계산한다. 고정 0.1은 투명 여백 차이로 발이 뜨는 문제가 있어 사용하지 않는다. 알파192 이상 픽셀이 프레임 너비의 2%(최소4개) 이상인 첫 행을 발 아래 경계로 사용해 고립된 잔상 픽셀을 제외한다. 원본 PNG, 플레이어 Transform/충돌/그림자 위치는 변경하지 않는다.

검증은 Docs/QualityChecks/SkinAnimationChecks.cs.txt와 작업 로그에서 관리한다. 생성 원화의 세부 의상/보폭 품질은 기능 연결 검증과 구분한다. 실제 서버 저장 후 앱 재시작과 Android 검증은 따로 기록한다.
