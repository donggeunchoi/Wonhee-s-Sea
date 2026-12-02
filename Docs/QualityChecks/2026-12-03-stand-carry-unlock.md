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
