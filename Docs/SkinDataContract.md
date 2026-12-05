# 장착 스킨 저장 계약

- 기존 PEquipInfo.EquipSKin 이름과 int 자료형을 유지한다. 0은 기본 외형이며 80001도 기존 첫 스킨 Animator를 사용한다.
- SkinEquipData는 보유한 스킨의 아이템 ID 목록(List<int>)이다. 보유 여부와 장착 ID는 별도 필드이다.
- EquipInfo 저장 Param에 EquipSKin을 추가한다. 장착 ID만 달라도 IsDifferent는 true를 반환하여 기존 저장 흐름에서 감지한다.
- 과거 서버 행에 EquipSKin이 없으면 기존 필드 초기값 0으로 복원한다.
- 뒤끝 내장 JSON 역직렬화가 숫자 목록에서 실패하는 재현 사례가 있어, 장비 데이터 복사 및 EquipInfo 로드에는 기존 Newtonsoft.Json을 사용한다. 필드명/목록 형식/서버 테이블은 바꾸지 않는다.
- UI 장착/해제 성공 시 기존 BackendManager.SaveData를 한 번 요청한다. OnSkinEquipChanged는 저장을 요청하지 않으며 마을 외형 갱신만 담당한다.
- 누락/미보유 장착 ID의 외형은 기본 Animator로 표시하며, 장착 요청은 거절한다. 저장 데이터 자체를 UI에서 임의 초기화하지 않는다.
