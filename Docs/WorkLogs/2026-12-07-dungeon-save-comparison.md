# 던전 능력치 저장 변경 감지 수정 (HW-007)

## 원인과 변경

PDungeonInfo.FormatJsonData는 HP, Speed, Attack, HPRegen, Oxygen을 저장하지만 IsDifferent는 HP와 Attack만 비교했다. 따라서 Speed/Oxygen/HPRegen만 바뀌면 BackendManager.TrySaveCheckpoint에서 DungeonInfo 트랜잭션이 생성되지 않을 수 있었다.

Assets/03 Scripts/ETC/Invar.cs의 PDungeonInfo.IsDifferent에 Speed, HPRegen, Oxygen 비교를 추가했다. 기존 BackendManager의 변경 검사→스냅샷 복제→트랜잭션→서버 ACK 후 기준 스냅샷 갱신 흐름을 그대로 사용한다. 서버 칼럼, 데이터 형식, 저장 호출 시점 및 UI/Inspector 연결은 변경하지 않았다.

## 검증 조건

현재 수정 소스를 격리 Unity 2022.3.62f2 프로젝트에 복사해 컴파일하고 기존 FullGameAudit를 실행한다. 비교 함수는 각 필드 단독 변경 5개, 동일 값, 같은 인스턴스, null 기준, 복합 변경, 직렬화 복원 후 동일 스냅샷의 총 10개 조건을 검사한다. 과거 실패했던 Speed/Oxygen/HPRegen 3개가 통과해야 한다.

대상은 데이터 비교 변경이며 새 UI 입력은 없다. 기존 씬·프리팹 참조 검사와 기본 모델 회귀를 함께 수행한다. 실제 서버 쓰기·네트워크 장애·수정 APK 빌드·실기기 검증은 이번 범위에 포함하지 않는다. 이 수정만으로 HW-007 전체 완료를 선언하지 않는다.

## 결과

Unity 컴파일 및 실제 검사 실행 완료: 비교 조건 10/10 통과. 기본 회귀 PASS 162, TEST_ERROR 0, 런타임 예외 0. 기존 손님 상품 생성/인원수 결함 2개는 별도 ISSUE로 남았으며 이번 수정 범위 밖이다. 이전 전체 검사 문서는 당시 결함 재현 기록으로 유지한다.

활성 빌드 씬·대상 프리팹 3,935개 컴포넌트에서 깨진 Script/Object 참조 0. 기존 템플릿 미할당 경고 6개는 유지한다. 실행 로그의 컴파일 오류·NullReferenceException·MissingReferenceException 0. 기존 경고는 유지한다.

원본과 검증 복사본 Invar.cs의 SHA256은 모두 E537E8DF2798B36F082DD9B7022FC86274BA5729EE6B1682638530EF6D504CBE. 증거: outputs/dungeon-save-comparison-20261207/unity-validation.log 및 results.txt. 기존 하네스 Docs/QualityChecks/FullGameAudit.cs.md의 PDungeonInfo 구간에 다음 조건을 추가해 실행했다.

```csharp
var baseline = new PDungeonInfo();
Check( !baseline.IsDifferent( new PDungeonInfo() ), "동일 값" );
Check( !baseline.IsDifferent( baseline ), "동일 인스턴스" );
Check( baseline.IsDifferent( null ), "저장 기준 없음" );
Check( baseline.IsDifferent( new PDungeonInfo { HP = baseline.HP + 1 } ), "HP 변경" );
Check( baseline.IsDifferent( new PDungeonInfo { Attack = baseline.Attack + 1 } ), "공격력 변경" );
Check( baseline.IsDifferent( new PDungeonInfo { Speed = baseline.Speed + 1 } ), "이동속도 변경" );
Check( baseline.IsDifferent( new PDungeonInfo { Oxygen = baseline.Oxygen + 1 } ), "산소 변경" );
Check( baseline.IsDifferent( new PDungeonInfo { HPRegen = baseline.HPRegen + 1 } ), "체력 재생 변경" );
Check( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 }.IsDifferent( baseline ), "복합 변경" );
var restored = Newtonsoft.Json.JsonConvert.DeserializeObject<PDungeonInfo>( Newtonsoft.Json.JsonConvert.SerializeObject( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 } ) );
Check( !restored.IsDifferent( new PDungeonInfo { Speed = 3, Oxygen = 150, HPRegen = 2 } ), "동일 저장 스냅샷 복원" );
```
