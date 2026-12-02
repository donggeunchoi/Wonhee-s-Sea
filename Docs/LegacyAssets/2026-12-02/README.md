# 구형 제작대 템플릿 보관

AssembleStand 및 SashimiStand 프리팹과 meta의 원본을 보존한다. 이 파일의 RecipeStand/출력 UI 스크립트는 과거 커밋 b4861b2f에서 제거됐지만 템플릿에는 참조가 남아 있었다. 2026-12-02 전체 Assets의 씬/프리팹/데이터/코드에서 두 템플릿 GUID를 참조하는 파일이 없음을 확인했다. 현재 CT/CB 제작대와 플레이 씬은 유지한다.

운영 프로젝트에서 사용할 수 없는 구형 파일을 Unity의 자산 임포트 영역 밖으로 보관했다. 재사용하려면 현재 CTStandContent/CBStandContent 및 차트 구조로 명시적으로 마이그레이션해야 한다. 손님·던전 기능은 변경하지 않았다.

원래 경로:

- Assets/05 Prefabs/DisPlayStands/AssemblesStand(CT)/AssembleStand.prefab
- Assets/05 Prefabs/DisPlayStands/SashimiStand(CB)/SashimiStand.prefab
