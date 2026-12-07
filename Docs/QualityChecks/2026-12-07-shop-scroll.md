PASS transparent viewport raycast reaches original ScrollRect
PASS original disabled viewport reproduces missing drag target
PASS drag moves content; normalized bottom reachable; content=2364 viewport=700
Current project reference validation: Components 3268, Errors 0
Current project C# compile errors 0; existing warning types CS0618/CS0414
Final scroll fixture/current reference logs: NullReferenceException/MissingReferenceException 0
S21 updated APK/touch/render regression: NOT RUN

## S21 후속 검증 완료

- 수정 커밋 c0ada0d 기반 APK 빌드 성공: errors0, 기존 warnings4.
- S21 데이터 삭제 없는 업데이트 설치 및 Google 자동 인증·마을 진입 성공.
- 실제 장비/스킨 스와이프와 하단 구매 버튼 표시, 카드 사이 빈 공간·카드 위 드래그, 4개 탭·열기/닫기/재열기 통과.
- 4언어 설정/상점 표시·스크롤, 홈 복귀 후 재입력 통과. 한국어·화면 꺼짐 시간 복원.
- PID10008의 앱 시작~12:18:53 수집 로그: NullReferenceException/MissingReferenceException/FATAL EXCEPTION/Fatal signal/E Unity 각0.
- 실제 구매·재화 소비·저장 수량 보존·던전은 이번 범위 제외.
- 상세·해시·증거: Docs/WorkLogs/2026-12-07-shop-scroll.md의 S21 후속 기록. 위 NOT RUN은 이 후속 검증 이전 상태다.
