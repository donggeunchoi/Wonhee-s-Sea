# 마을 운반·매대 해금 PC 검증

- HW-044, 2026-12-03, Unity 2022.3.62f2, 전용 뒤끝 QA 계정 및 독립 검증 프로젝트.
- 72개 기능 판정, 10개 새 프로세스 재접속 판정 통과. 실패 판정 0.
- 근처 매대의 콜라이더로 잠금 패널 표시/이탈 시 숨김. 부족 골드 차단과 동일 매대 중복 결제 차단.
- 실제 EventSystem raycast 및 PointerClickHandler로 해금. 도마/조합대/진열 매대 즉시 등록.
- 실제 PlayerInteractStand.Update와 UserManager.Update로 도마→조합대→진열 전달. 시간 주입 및 완성품 직접 지급 없음. 테스트 원재료/부재료/골드 공급과 플레이어 위치는 제어했다.
- 새 프로세스 재접속에서 해금1000/2000/4000 및 차감 후 골드·진열 재고 유지, 잠금 UI 재생성 없음.
- 로그인/마을 및 관련 프리팹3268 컴포넌트 Missing 오류0. 손님·던전 프리팹은 기존 검사 정책상 제외.
- 두 실행 컴파일 오류·NullReferenceException·MissingReferenceException 각각0. 기존 손님 Inventory.itemAssetManager 미할당 경고7건은 별도 잔존. 해당 경고와 플레이어 운반은 구분한다.
- 4언어 라벨 잘림 검사 및 실제 씬 카메라 이미지 직접 검토. 물리 키보드·마우스 이동, 전체 HUD, Android 실플레이 미검증.

소스7개 및 이미지/meta2개의 원본/검증 복사본 SHA256 일치. 테스트 코드·판정 원문·해시는 `E:/wonheeseaMD/06-verification/local-text-records/2026-12-03/stand-*.md`에 보관하며, 자격 정보와 원본 SDK 로그는 커밋하지 않는다.

명세와 구현 이유: [작업 로그](../WorkLogs/2026-12-03-stand-carry-unlock.md). 실제 렌더링: [한국어](../References/StandUnlock/lock-korean.png), [영어](../References/StandUnlock/lock-english.png), [중국어](../References/StandUnlock/lock-chinese.png), [일본어](../References/StandUnlock/lock-japanese.png).

## PC 에디터 전체 HUD에서 방향키 이동과 클릭

Unity 게임 뷰(858×779)에서 전용 QA 계정으로 실행했다. 방향키는 Windows 창에 입력했다. 자동 조작 마우스의 누름·뗌은 Unity 창에 도착했지만 새 입력 시스템에 잡히지 않아, 검증용 복사본에서만 같은 창 이벤트의 좌표와 왼쪽 버튼 상태를 가상 Mouse에 전달했다. 버튼 선택부터 처리는 실제 게임의 EventSystem이 수행했다. 캐릭터 이동, 재료 수령, 구매, 생산, 진열은 게임 입력과 프레임 갱신으로 진행했다.

| 확인 구간 | 관찰 결과 |
| --- | --- |
| 창고 앞, 수정 전후 | 수정 전 투명한 TopBackPanel이 두 슬롯 위에서 클릭을 받았다. 수정 후 같은 화면 좌표에서 숭어·쌀이 각각 4개에서 3개로 줄고 캐릭터가 한 개씩 받았다. 상단 설정 버튼의 열기·닫기도 확인했다. |
| 밥솥과 도마 | 10,000골드에서 밥솥 800골드, 도마 100골드가 각각 차감됐다. 쌀 1개가 밥 1개로, 숭어 1마리가 회 1개로 바뀌어 캐릭터에게 돌아왔다. |
| 조합대 | 900골드 차감 후 회·밥 각 1개를 투입했고 숭어초밥 1개를 회수했다. 잔액 8,200골드. |
| 숭어초밥 진열 매대 | 접근·이탈·재접근 때 해당 잠금 패널이 표시·숨김·표시됐다. 2,300골드 결제 직후 잔액 5,900골드. 캐릭터의 초밥이 1개에서 0개로 줄고 매대 재고가 0개에서 1개로 늘었다. |

전체 HUD 캡처는 [창고 수령](../References/StandUnlock/pc-warehouse.png)과 [초밥 진열](../References/StandUnlock/pc-sushi-stock.png)에 보관했다. 검증 복사본과 원본 마을 씬의 SHA256이 일치했다. 로그인 68개, 마을 1,470개 컴포넌트에서 Missing 참조 0건. 플레이와 참조 검사에서 C# 컴파일 오류, NullReferenceException, MissingReferenceException 각각 0건. 이번 플레이에서 기존 손님 생성 경로의 Inventory.itemAssetManager 미할당 경고가 11건 발생했다. Android 기기 터치와 물리 마우스 장치 입력은 별도 검증 대상으로 남았다.
