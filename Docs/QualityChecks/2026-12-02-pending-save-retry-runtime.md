# 2026-12-02-pending-save-retry-runtime

원본 파일 `Docs/QualityChecks/2026-12-02-pending-save-retry-runtime.txt`

원본 SHA256 `564DF190B52D7FD830ECE37758354B62E6C3B3543C28EF6305EC48A1ABB24181`

```text
## KillLatest
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Fresh crash test begins from acknowledged server state
PASS Latest mutation accepted through existing UserManager
PASS Latest mutation save is in flight before actual process kill
PASS Recovery journal exists before process termination
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process
Compile errors=0; NullReferenceException=0; MissingReferenceException=0
## VerifyLatest
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New process must recover latest submitted mutation; old acknowledged state fails
PASS Recovery does not duplicate quest reward
PASS Recovered save is acknowledged and journal removed
PASS Latest crash recovery has no runtime exception
Compile errors=0; NullReferenceException=0; MissingReferenceException=0
CHECKED Assets/02 Scenes/LoginScene.unity components=68
CHECKED Assets/02 Scenes/TownScene_Stage1.unity components=1470
CHECKED Assets/02 Scenes/Gwang_DungeonScene.unity components=194
Missing reference errors=0
Unassigned optional/required fields with instance ID zero require a separate semantic check.

```
