# 원희의 바다 작업 지침

## SDD 문서 우선 확인

사용자는 앞으로 제작 과정에서 `E:\wonheeseaMD`의 Markdown 문서를 읽고 참고하도록 요청했다.
코드 작성 또는 수정 전에 다음 순서로 읽는다.

1. `E:\wonheeseaMD\README.md`
   이후 `E:\wonheeseaMD\HomeWork.md`에서 현재 우선순위와 대상 미완료 작업을 읽는다.
2. `E:\wonheeseaMD\00-governance\development-policy.md`
3. `E:\wonheeseaMD\00-governance\code-style.md`
4. 작업 대상 기능의 `04-features` 문서
5. 관련 `03-data` 계약과 `05-delivery\backlog.md`

현재 상태는 `00-governance\current-state.md`, 결정되지 않은 사항은 `00-governance\open-questions.md`에서 확인한다.
문서 경로가 없거나 오래된 경우 그 사실을 알리고 현재 코드와 사용자 지시로 확인 가능한 작업을 진행한다. 미확정 제안을 구현된 사실로 취급하지 않는다.

## 변경 진행

- 기존 코드와 Manager, 데이터, Subject, 저장 흐름을 먼저 읽는다.
- 수정 목적, 재사용할 흐름, 수정 파일과 함수, 해당 위치가 적절한 이유를 짧게 설명한 뒤 구현한다.
- 사용자 지시를 우선하며, 이미 허용된 작업에 문서 검토를 이유로 추가 승인을 요구하지 않는다.
- 기능 동작이나 데이터 계약을 바꾸면 관련 스펙, 구현 작업, 검증 기록도 갱신한다.
- 앞으로 해야 할 작업의 기준은 `HomeWork.md`다. 작업 시작 시 대상 HW ID를 확인하고 완료 후 실제 검증 결과와 남은 작업을 갱신한다.
- 코드 변경만으로 검증 완료를 선언하지 않는다. 실제 수행한 컴파일, 테스트, 플레이 확인만 기록한다.
- 관련 없는 변경과 기존 Inspector 연결은 유지한다.
- 기능 변경 후 기본 검증에 컴파일, 해당 UI/씬 참조 누락(Missing), NullReferenceException 및 MissingReferenceException 로그 확인을 포함한다. 실제 확인 범위와 남은 미할당 경고를 구분해 보고한다.

## 패널 UI 공통 기준

- 앞으로 제작하거나 수정하는 패널은 설정·상점 패널과 같은 톤을 사용한다. 작업 전에 `E:\wonheeseaMD\04-features\panel-ui.md`를 읽는다. 외부 경로가 없으면 저장소의 `Docs/PanelUI.md`를 기준으로 한다.
- 기존 두루마리 프레임, 크림색 바탕, 갈색 글자와 테두리, 노란 버튼/선택 탭, 기존 폰트와 아이콘을 우선 재사용한다. 화면 목적에 맞게 배치를 조정하되 새로운 시각 스타일을 임의로 추가하지 않는다.
- 이미지에는 언어별 글자를 넣지 않고 번역 가능한 텍스트를 분리한다. 문자열은 기존 ID/조회/언어 변경 이벤트를 사용하고 4언어 표시와 잘림을 검증한다.
- 구현 완료 후 컴파일, Missing/Null, 입력 동작, 실제 렌더링 화면 및 작업 로그를 확인한다. 세부 기준과 참조 이미지는 위 문서에서 관리한다.

## Unity C# 핵심 스타일

- 기존 구조를 유지하고 최소 수정한다. Manager.Ins와 기존 UniRx 이벤트를 재사용한다.
- Allman 중괄호, 4칸 들여쓰기, `if( condition )`, `Call( value )`, `list[ i ]`를 사용한다.
- 함수 인자는 가능한 한 줄에 둔다. 간단한 return/continue의 중괄호 생략은 허용한다.
- `Reflash`, `InitData`, `OnClick`, `obj/img/tx/bt/trans/rect/dic`, enum의 E 접두사 관례를 유지한다.
- public API와 SerializeField 이름을 임의 변경하지 않는다.
- JSON, 리소스, 컴포넌트 및 컬렉션 범위를 검사한다. Subscribe에는 AddTo 또는 Dispose로 수명을 관리한다.
- UI에서 공통 계산을 중복 구현하지 않으며 저장 요청을 중복 추가하지 않는다.
