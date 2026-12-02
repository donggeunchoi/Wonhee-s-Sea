# 스킨 2~20 접지 높이 보정

2026-12-02, HW-043 후속 / SKIN-006.

## 원인과 변경

아틀라스의 모든 프레임에 고정 Y피벗 0.1을 적용해, 발 아래 투명 여백이 많은 프레임의 발이 기존 그림자보다 높게 표시됐다. 프레임의 바닥 여백이 달라 고정 오프셋으로는 모든 스킨과 방향을 맞출 수 없었다.

SkinAnimationBuilder.Build에서 원본 첫 스킨의 대기 프레임을 기준으로 실제 발 경계와 피벗의 차이를 구한다. 기본 접지 기준은 스프라이트 로컬 Y -0.4이다. 새 프레임마다 알파192 이상 픽셀이 너비의 2%(최소4개) 이상 존재하는 첫 행을 발 경계로 사용하고, PPU128과 이 기준에 맞춰 Y피벗을 계산한다. 19개 PNG의 .meta 안에 있는 152개 피벗만 갱신했다.

원본 PNG, 플레이어 Transform/충돌체/그림자 위치와 이동 코드는 변경하지 않았다. 재생성할 때 기존 OverrideController 이름이 빈 값으로 덮이지 않도록 생성 도구에서 이름도 명시했다. 컨트롤러/클립과 Sprite 참조 GUID는 유지된다.

## 실제 검증

- Unity 2022.3.62f2 독립 검증 복사본에서 자산 재생성과 C# 컴파일 통과. 컴파일 오류0. 기존 경고와 기존 spritesheet API 경고는 남아 있다.
- 독립적인 알파 경계 검사로 19종/152프레임을 원본 첫 스킨과 비교했다. 최대 발 높이 차이 0.0078125 로컬 유닛, 새 스킨 기준 1픽셀 이내. 이전 피벗의 값과 보정 후 값을 프레임별로 기록했다.
- 실제 로그인 후 기존 장착·해제/네 방향 이동/애니메이션 재생/저장 형식/실제 UI Button 이벤트/실제 PlayerMovement.FixedUpdate 및 화면 캡처 검사 415 PASS. 최종 Error/NullReferenceException/MissingReferenceException 0건.
- 실제 마을의 옆/앞/뒤 걷기 렌더링을 확인했다. 캐릭터 발과 기존 그림자가 맞닿는다. 확인을 위해 검증 카메라를 확대하고 마을 내 위치만 잠시 이동한 후 복원했다.
- 최종 로그인/마을 및 손님·던전 제외 프리팹 참조 검사: 컴포넌트3267개, 오류0. 기록: Docs/QualityChecks/2026-12-02-skin-ground-references.md.
- 원본에 반영한 생성 도구 SHA256, 19개 PNG 및 줄 끝 공백을 정규화한 19개 meta와 검증 복사본의 일치를 확인했다.
- 이 검사와 캡처는 스킨 기능 검증 복사본 기준이다. 병행 중인 공통 저장 코드 변경의 전체 검증으로 해석하지 않는다. 테스트 장비 모델의 서버 쓰기를 차단하고 원래 모델/스냅샷/저장 플래그를 복원했다.

## 화면 비교

같은 스킨의 옆 걷기 첫 프레임이다. 확대 카메라가 캐릭터 중심을 따라가므로 배경 위치는 달라질 수 있다. 발과 그림자 사이 간격을 비교한다.

| 수정 전 | 수정 후 |
| --- | --- |
| ![수정 전 떠 있는 발](../References/Characters/skin-ground-before.png) | ![수정 후 접지](../References/Characters/skin-ground-after.png) |

앞/뒤 방향도 각각 skin-ground-front.png, skin-ground-back.png로 보존했다.

## 증거와 재실행

- Docs/QualityChecks/2026-12-02-skin-ground.md: 152개 프레임 비교와 최대 오차.
- Docs/QualityChecks/2026-12-02-skin-ground-play.md: 415 PASS.
- Docs/QualityChecks/2026-12-02-skin-ground-source.md: 반영 자산/소스 일치.
- Docs/QualityChecks/SkinGroundChecks.cs.md의 코드 블록을 독립 복사본 Assets/Editor/SkinGroundChecks.cs로 저장한다. SkinAnimationChecks.cs.md의 코드 블록도 같은 방식으로 저장한다.
- Unity -batchmode -executeMethod SkinGroundChecks.BuildAndRun으로 자산 재생성, 접지 검사, 로그인 경유 검증과 캡처를 수행한다. -quit은 전달하지 않는다.

실제 서버 구매/저장 후 재접속, 물리 포인터/Android 및 던전 스킨은 기존 후속 범위다. 이번 변경은 마을 렌더링의 접지 보정이다.
