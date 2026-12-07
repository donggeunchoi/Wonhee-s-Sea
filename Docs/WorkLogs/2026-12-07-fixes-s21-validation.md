# 능력치 저장 비교·재고 추가 수정 S21 검증

## 일반 APK 빌드와 설치

수정 커밋 07f9480(던전 능력치 비교), 1649215(재고 실패 시 무변경)을 포함한 현재 작업 트리를 Unity2022.3.62f2로 Android 빌드했다. 기존 Android 의존성 복구 설정도 포함되며 해당 설정을 새 수정 커밋에 포함한 것으로 보고하지 않는다.

- 결과: Succeeded, 오류0, 경고7(기존 C# 경고6 및 Active Input Handling Both 경고).
- 파일: outputs/fixes-s21-20261207/WonheesSea-Fixes.apk, 145,045,317바이트.
- SHA256: B41D0C4F842BF68B0FFC47850E5A8D85E5862AED17416875A018009F00C568EB.
- 인증서 SHA1: 4bdb93efe71de28b1277fd6794e66557b6643636, 기존 설치와 동일.
- 패키지: com.wonheessea.bootcampmate / 버전1.00.04 / 코드4.
- S21 SM-G991N Android15에 adb install -r 성공. 업데이트13:14:06, 최초설치2026-12-02 23:41:14 유지.

서명 비밀번호는 프로세스 환경에서만 사용했고 파일·문서에 기록하지 않았다. 임시 원본 프로젝트 빌드 스크립트와 meta는 빌드 후 제거했다.

## 일반 앱의 실제 입력·화면

| 캡처(로컬 outputs/fixes-s21-20261207 기준) | 검사 목적과 관찰 |
| --- | --- |
| update-login-town.png | 업데이트 후 자동 인증·마을 진입, 기존100골드 및 숭어 잡고 귀환0/1 유지 |
| shop-equipment-scroll.png | 장비 스크롤 후 마지막 수중총 구매 버튼까지 접근 |
| shop-skin-gap-scroll.png | 스킨 카드 사이 빈 공간 스와이프로 스킨9/10 하단 버튼 접근 |
| dungeon-entry.png | 던전 진입, HP100/산소57/깊이5/무게0 표시 |
| dungeon-surface-confirm.png, dungeon-confirm-paused.png | 이동·공격 입력 후 수면 귀환 확인창, 두 이미지 동일 SHA256 및 산소18 유지로 일시정지 확인 |
| dungeon-normal-result.png | 귀환 확인 후 결과창, 잡은 물고기0·무게0 |
| dungeon-return-town.png | 결과창 귀환 입력으로 마을 복귀,100골드·퀘스트 유지 |
| background-resume-shop.png | 홈으로 나갔다 복귀한 뒤 상점 열기 입력 성공 |
| relaunch-town.png | 재실행6초 시점의 로그인 화면. 마을 진입 완료 증거로 사용하지 않음 |
| relaunch-final-state.png | 자동 인증 완료 후 실제 마을·100골드·퀘스트 유지 확인 |
| fix-runtime-25-results.png | 별도 Android 검사 앱의 PASS25/FAIL0 결과 화면 |
| final-game-restored.png | 임시 검사 앱 제거 후 일반 게임 마을·100골드·퀘스트 유지 확인 |

일반 앱 PID20376 및 재실행 PID21438의 수집 로그에서 NullReferenceException/MissingReferenceException/FATAL EXCEPTION/Fatal signal/E Unity 각0건. 실제 구매·재화 주입은 하지 않았다. 이번 잠수의 포획0을 포획 성공으로 확대하지 않는다.

## 별도 Android 실행 검사

TryAddStock의 일반 앱 호출 경로가 없어 일반 플레이만으로 해당 수정의 실행 검증을 선언할 수 없다. 현재 수정 소스와 같은 파일을 별도 패키지 com.wonheessea.validation의 격리 APK로 컴파일해 S21에서 직접 실행한다. 게임 계정 인증·BackendManager 생성 없이 메모리 사용자·매대·인벤토리를 사용한다. 원본 일반 APK에는 진단 코드가 포함되지 않는다.

비교 조건10개와 재고 조건15개를 실제 S21에서 실행해 PASS25/FAIL0을 확인했다. 결과 화면 fix-runtime-25-results.png와 기기에서 가져온 S21FixChecks.txt가 일치한다. 이는 실제 Android 런타임에서의 통제 검사이며 서버 저장 완료·전체 직원 생산/운반/판매·기기 물리 조작 검증과 구분한다.

검증 APK: Development 빌드, 오류0/경고7, 123,974,191바이트, SHA256 47A918302C177BDDE45DFCBF67A0B0A7E237264FFD00BDAD2F6A66B61017EE95. 원본과 검증 복사본 소스 SHA256 일치: Invar.cs E537E8DF2798B36F082DD9B7022FC86274BA5729EE6B1682638530EF6D504CBE, StorageStand.cs CF61DA2A5843EEBF4A6352AF53DCFEDA5E05AABF64984789AF34FA76C9012550.

검증 앱 PID22165의 수집 로그에서 NullReferenceException/MissingReferenceException/FATAL EXCEPTION/Fatal signal/E Unity 각0건. 실제 실행 코드는 [Android 검사 코드](../QualityChecks/S21FixRuntimeChecks.cs.md), 기기 결과 원문은 [25조건 결과](2026-12-07-s21-fix-runtime-results.txt)에 보존한다.

## 정리와 판정

임시 검증 패키지 com.wonheessea.validation은 제거하고 일반 게임을 다시 실행했다. 최종 PID21438 유지 및 마을 화면을 확인했고 최종 수집 로그도 Null/Missing/Fatal/E Unity0이었다. 화면 꺼짐 시간30000ms를 복원하고 기기의 임시 캡처 파일을 제거했다. 일반 게임 계정의 재화는100골드/다이아0/강화석0으로 유지했다. 이번 검사에서 실제 구매·성장이나 테스트 재화 지급을 하지 않았다. 검증 프로젝트의 임시 C#2개·씬1개 및 각 meta도 제거하고, 검사 코드와 결과는 Markdown/텍스트로 보존했다.

두 수정의 Android 통제 실행과 일반 APK의 위 실기기 회귀 범위를 검증 완료했다. 실제 서버에서 세 능력치를 변경·저장·재로그인하는 시나리오, 전체 생산/운반/판매 순환 및 물고기 포획 성공은 이번 완료 범위가 아니다. 기존 손님 상품 생성·퇴장 인원수 결함은 별도 미해결이다.
