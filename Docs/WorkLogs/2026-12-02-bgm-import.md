# 원희의 바다 배경음 제작

사용자 요청: 현재 이미지를 분석해 어울리는 배경음을 생성하고 Unity 프로젝트에 임포트한다.

## 이미지와 음악 방향

LoginBackground.png와 Docs/References/UI/shop-korean.png를 직접 확인했다. 청록 바다, 항구의 나무 초밥 가게, 고양이 요리사와 크림/갈색 UI에서 따뜻하고 여유로운 해변 경영 분위기를 읽었다. 보컬 없는 피아노, 나일론 기타, 둥근 베이스, 작은 마림바와 브러시 타악기 편성 및 약 84 BPM의 가벼운 6/8 리듬으로 생성 요청했다. 편성과 템포는 생성 지시이며 실제 청취 분석 결과가 아니다.

## 산출물

- 기본 후보: Assets/07 Sound/WonheesSea_HarborKitchen.mp3
- 비교 후보: outputs/bgm-import/WonheesSea_HarborKitchen_Alternate.mp3 (Git 제외)
- VARCO 작업: 175161018155009
- 기본 fileId: 06c4e18e-a942-4ecf-a4c7-0f9087486f61 (서비스 표시 186.5초)
- 비교 fileId: 1323f70f-9be4-4cda-88e8-f3d018aa3d18 (서비스 표시 178.6초)
- 생성기: VARCO Sound. 한 번의 음악 생성 요청에서 두 후보가 반환됨.

## 적용 범위와 검증

기존 07 Sound 폴더를 사용한다. 게임 C#과 씬에는 변경을 추가하지 않았다. 현재 AudioSource/BGM 재생 구현은 없으며 설정 창에는 Mixer 볼륨 제어만 있다. 자동 재생, 씬별 전환 및 설정 Mixer 연결은 별도 후속 작업이다. 무봉제 반복 가공을 하지 않았으며 청취와 실제 게임 재생은 미수행이다.

독립 프로젝트 복사본에서 BgmImportCheck를 실행하여 AudioClip 임포트와 Streaming/Vorbis 품질 0.8, 샘플레이트 유지, 스테레오 유지, 백그라운드 로드 설정을 확인한다. 실제 결과는 Docs/QualityChecks/2026-12-02-bgm-import.txt를 기준으로 한다. 최초 검사 스크립트의 구형 preloadAudioData API 컴파일 오류는 SampleSettings 속성으로 수정했다. 게임 기능 변경이나 데이터 계약 변경은 없다. 관련 작업은 HW-036 음향 설정의 선행 음원 준비이며 설정 기능 전체 완료로 보지 않는다.

Powered by VARCO Sound
