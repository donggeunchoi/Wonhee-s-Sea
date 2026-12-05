# 2026-12-02-dungeon-settlement

원본 파일 `Docs/QualityChecks/2026-12-02-dungeon-settlement.txt`

원본 SHA256 `FD41068A63C888FE4797BE027A38E6F3DE9307FF78F21982F00535B514EAE43F`

```text
## SettlementLocked
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Settlement test begins from acknowledged dedicated account
PASS Actual dungeon inventory exists for settlement boundary
PASS Controlled catch enters actual inventory once
PASS Repeated finish input does not duplicate settlement list
PASS Actual result return button and EventSystem are available
PASS Rejected capacity-bound fish remains pending instead of being discarded
PASS Rejected fish never advances collection or reward
PASS Rejected fish prevents scene transition
PASS Actual result return button and EventSystem are available
PASS Local checkpoint write failure keeps dungeon result scene
PASS Local checkpoint failure permits another return attempt
PASS Actual result return button and EventSystem are available
PASS Repeated blocked return never grants settled fish twice
EXPECTED_ERROR_LOGS 3 and EXPECTED_WARNING_LOGS 1: rejected capacity-bound fish and locked checkpoint writes; temporary boundary model never sent to server
PASS Actual result return button and EventSystem are available
PASS Return input grants collection exactly once
PASS Return input adds exactly one owned fish
PASS Unlocked retry reaches town and receives server acknowledgment
PASS Settlement file-failure and retry have no runtime exception
Compile errors=0; NullReferenceException=0; MissingReferenceException=0
## SettlementKill
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Settlement test begins from acknowledged dedicated account
PASS Actual dungeon inventory exists for settlement boundary
PASS Controlled catch enters actual inventory once
PASS Repeated finish input does not duplicate settlement list
PASS Actual result return button and EventSystem are available
PASS Return input grants collection exactly once
PASS Return input adds exactly one owned fish
PASS Settlement save is pending before abrupt process termination
PASS Settlement checkpoint exists before process kill
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process
Compile errors=0; NullReferenceException=0; MissingReferenceException=0
## VerifySettlement
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Settlement checkpoint restores quest and reward after actual process termination
PASS Settlement fish collection survives pending-save process kill
PASS Settlement recovery does not issue reward twice
PASS Settlement recovery is acknowledged and journal cleared
PASS Settlement reconnect has no runtime exception
Compile errors=0; NullReferenceException=0; MissingReferenceException=0
CHECKED Assets/02 Scenes/LoginScene.unity components=68
CHECKED Assets/02 Scenes/TownScene_Stage1.unity components=1470
CHECKED Assets/02 Scenes/Gwang_DungeonScene.unity components=194
Missing reference errors=0
Unassigned optional/required fields with instance ID zero require a separate semantic check.

```
