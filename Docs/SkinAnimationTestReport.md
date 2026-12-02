# 플레이어 스킨 장착·이동 테스트 결과

검증일: 2026-12-02. 대상: HW-043 / SKIN-001~005. Unity 2022.3.62f2, Windows PC.

후속 SKIN-006: 스킨 2~20의 떠 보이는 발 위치를 프레임별 피벗으로 보정했다. 152프레임 모두 기본 스킨과 1픽셀 이내로 정렬되고, 보정 자산에서 415개 기능 검사를 다시 통과했다. 아래 마을 캡처 6장도 보정 후 화면으로 갱신했다. [접지 보정 전후와 검증 기록](WorkLogs/2026-12-02-skin-ground-alignment.md).

## 결과

스킨 2~20번을 장착하면 실제 마을 플레이어의 외형이 변경되고, 기존 이동 입력에 맞춰 대기·앞·뒤·옆 걷기가 재생되도록 연결했다. 해제하면 기존 첫 스킨의 외형과 애니메이션으로 복원된다. **최종 테스트 415개 항목 통과**, 최종 실행의 Error/NullReferenceException/MissingReferenceException은 0건이다. 실제 화면 캡처 6장을 함께 보존했다.

| 확인 항목 | 결과 및 근거 |
| --- | --- |
| 실제 로그인 후 마을 입장 | 실제 로그인과 데이터 로드 완료 후 테스트 시작 |
| 2~20번 스킨 장착 | 19종 모두 실제 마을 플레이어의 Animator 교체 확인 |
| 이동 애니메이션 | 대기/앞/뒤/옆 상태 선택과 각 2프레임 재생 확인 |
| 실제 플레이어 이동 | PlayerMovement.FixedUpdate를 통해 네 방향 속도와 스킨 프레임 적용 확인 |
| 좌우 반전 | 왼쪽 반전 및 앞/뒤/대기로 돌아갈 때 반전 해제 확인 |
| 상점 상세 | 실제 씬의 장착·해제 Button 이벤트로 외형 변경과 기본 외형 복원 확인 |
| 비정상 요청 | 미보유/중복/애니메이션 없는 스킨 장착 거절, 성공 이벤트 1회 확인 |
| 저장·복원 형식 | EquipSKin 저장 필드, 장착만 변경 시 저장 감지, 실제 Backend 로드 메서드와 보유 목록 복원 확인 |
| Missing 참조 | 로그인/마을 및 손님·던전 제외 프리팹 컴포넌트 3267개, 오류 0건 |
| C# 컴파일 | 오류 0개. 기존 경고 7종과 생성 도구의 spritesheet API 경고 1종은 남음 |

테스트 장비 모델을 연결한 동안 서버 쓰기를 차단했고, 원래 장비 데이터와 스냅샷·저장 플래그를 복원했다. 실제 계정에 테스트 스킨을 지급하거나 테스트 장착 상태를 저장하지 않았다.

## 실제 화면 캡처

아래 화면은 생성 이미지 목업이 아닌 실제 Unity 마을 씬의 렌더링이다. 이동 화면은 플레이어가 시설에 가려지지 않도록 마을 안에서 위치를 잠시 옮기고 검증용 카메라로 확대했다. UI 화면은 1080×1920 출력용 카메라로 촬영했다. 이 렌더링은 물리 포인터 입력 검증과 구분한다.

### 스킨 2 장착 상태

실제 상점 상세에서 장착 버튼을 실행한 뒤 `장착 중`과 `장착 해제` 버튼이 표시된다.

![실제 상점의 스킨 2 장착 상태](References/Characters/skin-02-equipped-detail.png)

### 옆 걷기 프레임 교대

같은 마을 플레이어의 실제 Animator에서 약 0.43초 간격으로 첫 번째와 두 번째 프레임을 캡처했다.

| 첫 번째 프레임 | 두 번째 프레임 |
| --- | --- |
| ![옆 걷기 첫 프레임](References/Characters/skin-02-walk-side-01.png) | ![옆 걷기 두 번째 프레임](References/Characters/skin-02-walk-side-02.png) |

### 앞·뒤 이동

| 앞 이동 | 뒤 이동 |
| --- | --- |
| ![앞 걷기](References/Characters/skin-02-walk-down.png) | ![뒤 걷기](References/Characters/skin-02-walk-up.png) |

### 해제 후 기본 외형

실제 씬의 상세 팝업에서 장착 해제를 실행한 후 기존 외형으로 복원된 화면이다.

![스킨 해제 후 기존 외형](References/Characters/skin-default-unequipped.png)

## 실행 기록과 변경 위치

- [최종 테스트 기록](QualityChecks/2026-12-02-skin-animation.txt)
- [참조 검사](QualityChecks/2026-12-02-skin-references.txt)
- [검증 소스 SHA256](QualityChecks/2026-12-02-skin-source-hashes.txt)
- [전체 작업 기록](WorkLogs/2026-12-02-skin-animation-integration.md)
- [기능 명세](SkinAnimations.md), [저장 계약](SkinDataContract.md)
- [19종 렌더링](References/Characters/skin-town-19-render.png)

UserManager.TryEquipSkin, TownPlayerAnimation, PopupBoxShop.ShowItemInfo, PopupBoxItemInfo.OnClickEquip, PEquipInfo 저장/비교 및 장비 JSON 복원 경로를 수정했다. Resources/SkinAnimations에 아틀라스·프레임·클립·OverrideController를 추가했다. 기존 Inspector 필드와 원본 스킨 아이콘은 유지했다.

## 이번에 확인하지 않은 범위

실제 계정에서 구매한 스킨을 서버에 저장한 뒤 앱을 재시작하는 검증, 물리 마우스/터치 클릭, Android 실기기는 별도 후속이다. 현재 테스트는 실제 UI의 Button 이벤트와 실제 플레이어 이동 메서드를 호출했다. 던전 스킨 외형과 수영은 사용자 확정 범위에서 제외했다. 생성 원화의 보폭·의상 세부 미술 품질은 기능 연결 검증과 구분한다.
