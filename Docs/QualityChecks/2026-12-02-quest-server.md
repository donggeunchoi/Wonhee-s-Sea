# 2026-12-02-quest-server

원본 파일 `Docs/QualityChecks/2026-12-02-quest-server.txt`

원본 SHA256 `424A51D2E10D2AB9E3B32E3DD88FFD755E6E5E99FD33BA567F16152FF824A6D0`

```text
2026-12-02 Unity 2022.3.62f2 / dedicated quest test account / real BACKND / nographics

=== Seed ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Fresh account begins quest 1
PASS No runtime exception during quest action and save
State {"quest":1,"completed":0,"gold":0,"baseline":0.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== Entry ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Actual dungeon scene entry selects fish quest
PASS Scene entry grants exactly quest 1 chart reward
PASS No runtime exception during quest action and save
State {"quest":2,"completed":1,"gold":100,"baseline":0.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== Return ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Actual dungeon scene entry selects fish quest
PASS Reentering dungeon does not repeat quest 1 reward
PASS Actual dungeon player inventory exists
PASS Controlled catch enters actual dungeon inventory
PASS Actual dungeon settlement advances quest 2 and grants chart gold once
PASS No runtime exception during quest action and save
State {"quest":3,"completed":2,"gold":200,"baseline":0.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== Unlock ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Quest rewards provide actual facility unlock cost
PASS Actual facility unlock button consumes cost and grants quest 3 reward once
PASS No runtime exception during quest action and save
State {"quest":4,"completed":3,"gold":200,"baseline":0.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== Ingredient ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Actual ingredient grant accepted; acquisition input is controlled test setup
PASS Quest 4 ingredient type and ID grant exactly chart reward
PASS No runtime exception during quest action and save
State {"quest":5,"completed":4,"gold":300,"baseline":1.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== Verify ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Final reconnect preserves completed first four quests
PASS No runtime exception during reconnect verification

=== references ===
CHECKED Assets/02 Scenes/LoginScene.unity components=68
CHECKED Assets/02 Scenes/TownScene_Stage1.unity components=1470
CHECKED Assets/02 Scenes/Gwang_DungeonScene.unity components=194
Missing reference errors=0
Unassigned optional/required fields with instance ID zero require a separate semantic check.
PASS Dedicated quest test account authenticated without guest login or game data writes.
PASS Live chart 282342 has 10 quests; targets 1-4 match specification.
PASS Quest 3 InVaccum=1; Quest 4 CollectionType3=20000.
NOT RUN Gameplay, rewards, save, reconnect, shutdown recovery.

=== Boundary ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Noncumulative fish quest starts from actual prior catch baseline
PASS Prepare eight actual fish grants before nine-fish quest boundary
PASS One remaining fish does not grant early reward
PASS No runtime exception during quest action and save
State {"quest":5,"completed":4,"gold":300,"baseline":1.0}
NOT RUN Manual capture input, real ingredient production, network loss, forced termination, mobile rendering.

=== KillBefore ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Last save acknowledged before abrupt shutdown
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

=== VerifyBefore ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Forced shutdown reconnect has no runtime exception
State {"quest":5,"completed":4,"gold":300,"baseline":1.0}

=== KillPending ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Stored precompletion state restored before pending-save test
PASS Final fish accepted through actual grant method
PASS Completion changes quest and exactly one reward before save
PASS Save request is pending at abrupt process termination
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

=== VerifyPending ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Abrupt in-flight termination restores one coherent acknowledged or submitted quest/reward state
PASS Fish collection and quest reward agree after in-flight shutdown
OBSERVED Server kept previous acknowledged state; unacknowledged fish and reward were not durable.
PASS Post-crash completion check never duplicates reward

=== KillSaved ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Last save acknowledged before abrupt shutdown
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

=== VerifySaved ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Forced shutdown reconnect has no runtime exception
State {"quest":5,"completed":4,"gold":300,"baseline":1.0}
FAIL DURABILITY REQUIREMENT: last unacknowledged fish and completion reward were not recovered after pending-save process termination.
PASS Dedicated quest test account authenticated without guest login or game data writes.
PASS Live chart 282342 has 10 quests and all nine required columns; targets 1-4 match specification.
PASS All IDs 1-10, positive goal amounts and 100-gold chart rewards match specification.
PASS Quest 3 InVaccum=1; Quest 4 CollectionType3=20000.
NOT RUN Gameplay, rewards, save, reconnect, shutdown recovery in this read-only check.

```
