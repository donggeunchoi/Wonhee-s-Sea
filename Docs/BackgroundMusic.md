# 로그인 배경음과 설정

관련 작업: HW-036. 요구사항 BGM-001~004. 2026-12-02 사용자 요청.

| ID | 동작 |
| --- | --- |
| BGM-001 | LoginScene 진입 즉시 생성된 항구 배경음을 자동 재생한다. 인증/서버 응답과 무관하게 시작한다. |
| BGM-002 | 동일 AudioSource가 씬 이동에도 유지되고 반복 재생한다. 로그인 씬에 재진입해도 중복 재생하거나 처음부터 다시 시작하지 않는다. |
| BGM-003 | 기존 설정의 배경음 슬라이더(0~100%)와 음소거가 즉시 반영된다. 효과음 설정은 배경음에 영향을 주지 않는다. |
| BGM-004 | 기존 PlayerPrefs의 Settings.BgmVolume(float, 기본 1)과 Settings.BgmVolume.Muted(int, 기본 0)를 유지한다. 재시작 때 저장값을 재생 전 적용한다. |

## 구현

LoginScene의 독립 루트 BackgroundMusic에 음원과 AudioSource를 연결한다. BackgroundMusic.Awake에서 중복을 제거하고 DontDestroyOnLoad, 2D 재생, loop와 저장 볼륨/음소거를 적용한 뒤 Play한다. 음원 누락은 오류 로그로 식별한다. 음소거는 AudioSource.mute를 사용하므로 재생 위치와 선택 볼륨이 유지된다.

PopupBoxSetting의 기존 슬라이더·음소거 이벤트와 OnDisable의 PlayerPrefs.Save를 재사용한다. ApplyVolume의 BGMVolume 분기만 BackgroundMusic.ReflashVolume으로 연결한다. 현재 배경음은 Mixer를 거치지 않으므로 미할당 audioMixer 없이 동작하고 이중 볼륨 적용도 없다. 효과음의 기존 Mixer 경로는 유지한다. Inspector의 기존 필드 이름과 UI 배치/문자열을 바꾸지 않는다.

음원: Assets/07 Sound/WonheesSea_HarborKitchen.mp3 (186.540초, 2채널, 44.1kHz, 스트리밍). 곡 전체를 반복하며 끝과 시작이 무봉제로 연결되는 편집을 추가하지 않았다. 다른 씬을 단독 실행할 때의 자동 생성은 범위에 포함하지 않는다. 정상 진입은 LoginScene부터다.

## 검증

2026-12-02 Unity 2022.3.62f2의 전용 프로젝트 복사본에서 C# 컴파일 통과(오류 0, 기존 경고 7종), 실제 게스트 로그인과 두 번의 Play 진입을 수행했다. [검증 기록](QualityChecks/2026-12-02-bgm-play.txt)에 PASS 36개를 남겼다.

- 로그인 전 배경음 자동 재생과 재생 위치 증가, 2D/loop 설정을 확인했다.
- 중복 오브젝트 생성 후 한 개만 남고 기존 재생이 유지됐다. 실제 로그인 후 경영 씬에서도 같은 AudioSource가 계속 재생됐다.
- 기존 설정 Slider.value와 Button.onClick 이벤트로 0/23/42/100% 볼륨, 음소거, 음소거 중 볼륨 변경, 해제와 효과음 독립 동작을 확인했다. 실제 포인터 드래그 검증은 이번 검사에 포함하지 않았다.
- 4언어 음소거 표시와 설정 재열기 유지, 저장 후 두 번째 Play의 로그인에서 42%/음소거 복원을 확인했다. 테스트 종료 후 원래 배경음 설정값을 복원했다.
- 배경음 컴포넌트 및 음원 참조 검사 통과. 재생 검증 로그의 NullReferenceException/MissingReferenceException 0건. 기존 설정 audioMixer는 여전히 미할당이며 배경음은 직접 AudioSource 제어로 동작한다. 효과음 Mixer는 별도 후속 범위다.
- [설정 렌더링](References/UI/settings-bgm-korean.png)을 직접 확인했다. 기존 패널 배치와 번역을 유지한다.

실제 스피커 청취, Android, 새 앱 프로세스 재실행, 전체 곡 반복 경계는 미검증이다. 두 번째 Play는 Unity 에디터의 플레이 재진입 검증이며 독립 앱 재실행으로 보고하지 않는다. HW-036의 서비스 주소 등 다른 미완료 범위는 유지한다.
