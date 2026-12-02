# 로컬 미확인 저장 계약

서버 테이블과 퀘스트 차트 칼럼은 변경하지 않는다. 로컬 파일은 `Application.persistentDataPath/PendingSaves/{SHA256(account)}.json`이며 인증 토큰과 비밀번호를 포함하지 않는다.

| 필드 | 형식 | 의미 |
| --- | --- | --- |
| version | int | 현재 1. 지원하지 않는 형식은 복구를 중단한다. |
| id | string | 저장 요청별 GUID. 이전 확인 응답이 최신 파일을 지우지 못하게 비교한다. |
| account | string | 인증된 사용자 ID. 경로와 별도로 일치를 검사한다. |
| baseline | string[4] | 서버에서 확인한 모델의 JSON. |
| previous | string[4] 또는 null | 최신 저장 요청 시 진행 중이던 요청의 목표 JSON. |
| target | string[4] | 복원할 최신 모델의 JSON. |

배열 순서는 `RequiredGameData`와 동일한 UserInfo, DungeonInfo, BuildingInfo, EquipInfo다. 각 모델은 Newtonsoft JSON으로 직렬화하며, 비교는 속성 순서와 무관한 JToken.DeepEquals를 사용한다. 파일은 임시 파일 쓰기와 Flush(true) 후 원자적으로 교체한다.

서버 상태가 각 테이블의 baseline/previous/target 중 하나와 일치할 때만 전체 target을 적용한다. 이미 전체 target과 같으면 재지급 없이 파일을 제거한다. 서버와 다른 값, 손상 형식, 계정 불일치는 파일을 보존하고 기존 로그인 실패/재시도 경로로 처리한다.

범위와 검증: [저장 종료 복구](PendingSaveRecovery.md), [실서버 검증](QuestServerValidation.md).
