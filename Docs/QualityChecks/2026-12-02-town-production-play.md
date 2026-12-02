# 2026-12-02-town-production-play

원본 파일 `Docs/QualityChecks/2026-12-02-town-production-play.txt`

원본 SHA256 `CC4EB6E5CBECC7FB9966B63203D3031B0D68CF86B5436E581E4A9A6E49DA8C75`

```text
## TownPlay
PASS Dedicated account; no guest login or credential reset
PASS Dedicated account login succeeds
PASS Actual town player carry inventory initialized
PASS Actual unlocked first processing stand exists
PASS Actual chart recipe and runtime production are ready
PASS Stand begins without another unfinished or finished batch
PASS Output chart exists and no extra carried raw material is present
PASS Controlled setup supplies exactly one raw-material batch to actual carry inventory
CONTROLLED_SETUP Raw material supplied and player position controlled; no production Advance, stand Interact or finished-item grant is called by test.
PASS Existing physics proximity selection targets actual processing stand
PASS Graphics device and actual scene camera available
PASS PlayerInteractStand Update deposited the raw batch through normal proximity interaction
PASS Starting production grants no early collection credit
PASS Graphics device and actual scene camera available
PASS Real UserManager Update completes exactly one chart batch without injected elapsed time
PASS Actual completion records exact ingredient type and item collection
PASS Graphics device and actual scene camera available
PASS Normal proximity interaction collects exactly one batch into actual carry inventory
PASS No raw material or phantom second batch remains
PASS Graphics device and actual scene camera available
PASS No runtime exception during town production or reconnect
PASS Runtime scene camera render was written; separate from physical screen capture
PASS Entire test remains in town; no dungeon scene entered
C# errors=0; NullReferenceException=0; MissingReferenceException=0
## TownVerify
PASS Dedicated account; no guest login or credential reset
PASS Dedicated account login succeeds
PASS Actual town player carry inventory initialized
PASS Fresh process restores carried production output
PASS Fresh process restores exact production collection without duplicate credit
PASS Fresh process preserves quest and reward alongside town inventory
PASS Graphics device and actual scene camera available
PASS No runtime exception during town production or reconnect
PASS Runtime scene camera render was written; separate from physical screen capture
PASS Entire test remains in town; no dungeon scene entered
C# errors=0; NullReferenceException=0; MissingReferenceException=0
CHECKED Assets/02 Scenes/LoginScene.unity components=68
CHECKED Assets/02 Scenes/TownScene_Stage1.unity components=1470
Missing reference errors=0
Unassigned optional/required fields with instance ID zero require a separate semantic check.

```
