# 2026-12-02-pending-save-recovery

원본 파일 `Docs/QualityChecks/2026-12-02-pending-save-recovery.txt`

원본 SHA256 `829A1368585793DA8419F2F863F6E8CA37D37C93B12FB10F251BA3B87A4FD6B9`

```text
2026-12-02 / Unity 2022.3.62f2 / dedicated real BACKND test account / PC process termination recovery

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
OBSERVED Server committed complete submitted quest and reward despite client termination.
PASS Post-crash completion check never duplicates reward

=== VerifyDurable ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Recovered final fish and 100-gold completion reward remain durable on another process login
PASS Server acknowledgment removes durable journal after recovery
PASS Durable recovery and edge tests have no runtime exception
State {"quest":6,"completed":5,"gold":400,"baseline":0.0}

=== Edges ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Recovered final fish and 100-gold completion reward remain durable on another process login
PASS Server acknowledgment removes durable journal after recovery
PASS Acknowledged recovery journal removed before edge tests
PASS Queued mutations receive distinct durable journal IDs
PASS Old acknowledgment cannot delete a newer queued journal
PASS Acknowledged intermediate in-flight snapshot permits latest queued recovery
PASS Queued latest state restores exactly once without adding reward again
PASS Recovery retains server baseline so a real transaction is still required
PASS Already committed target clears stale acknowledgment file without replay
PASS Unexpected newer server state rejects stale journal replay (expected error log)
PASS Conflict preserves server model and recovery file for diagnosis
PASS Separate account never reads the original account journal
PASS Malformed journal stops recovery instead of silently discarding progress (expected error log)
PASS Malformed journal neither mutates data nor deletes its evidence
PASS Embedded account mismatch rejects journal even at matching filename (expected error log)
EXPECTED_ERROR_LOGS 3: stale server conflict, malformed file, embedded account mismatch
PASS Durable recovery and edge tests have no runtime exception
State {"quest":6,"completed":5,"gold":400,"baseline":0.0}

=== KillQueued ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Queued scenario starts from durable recovered state
PASS Actual next quest fish grant accepted
PASS First pending transaction contains quest reward
PASS First transaction still in flight
PASS Mutation queued behind in-flight save is journaled before process termination
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

=== VerifyQueued ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Abrupt shutdown restores exactly the latest submitted state including all queued mutations
PASS First in-flight reward and newer queued seven-gold change both persist
PASS Another completion check never reissues restored gold or equipment reward
PASS Recovered multi-table or queued snapshot acknowledged and journal cleared
PASS Queued and equipment recovery have no runtime exception
State {"quest":7,"completed":6,"gold":507,"baseline":1.0}

=== KillEquipment ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Equipment scenario starts after queued recovery
PASS Injected equipment reward references an actual chart weapon
CONTROLLED_TEST Only in-memory quest 7 reward changed to weapon; deployed chart unchanged.
PASS Actual fish grant meets noncumulative equipment test quest
PASS Actual quest grant records weapon and completion before save
PASS User and equipment transaction pending before termination
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

=== VerifyEquipment ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Abrupt shutdown restores exactly the latest submitted state including all queued mutations
PASS Weapon ownership and quest completion recover together without substituting chart gold reward
PASS Another completion check never reissues restored gold or equipment reward
PASS Recovered multi-table or queued snapshot acknowledged and journal cleared
PASS Queued and equipment recovery have no runtime exception
State {"quest":8,"completed":7,"gold":507,"baseline":4.0}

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
State {"quest":6,"completed":5,"gold":400,"baseline":0.0}

=== VerifyComplete ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Latest main-code login preserves recovered fish, queued gold, weapon and quest baseline together
PASS Server acknowledgment removes durable journal after recovery
PASS Durable recovery and edge tests have no runtime exception
State {"quest":8,"completed":7,"gold":507,"baseline":4.0}

=== EdgesFinal ===
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Latest main-code login preserves recovered fish, queued gold, weapon and quest baseline together
PASS Server acknowledgment removes durable journal after recovery
PASS Acknowledged recovery journal removed before edge tests
PASS Queued mutations receive distinct durable journal IDs
PASS Old acknowledgment cannot delete a newer queued journal
PASS Acknowledged intermediate in-flight snapshot permits latest queued recovery
PASS Queued latest state restores exactly once without adding reward again
PASS Recovery retains server baseline so a real transaction is still required
PASS Already committed target clears stale acknowledgment file without replay
PASS Unexpected newer server state rejects stale journal replay (expected error log)
PASS Conflict preserves server model and recovery file for diagnosis
PASS Separate account never reads the original account journal
PASS Malformed journal stops recovery instead of silently discarding progress (expected error log)
PASS Malformed journal neither mutates data nor deletes its evidence
PASS Embedded account mismatch rejects journal even at matching filename (expected error log)
EXPECTED_ERROR_LOGS 3: stale server conflict, malformed file, embedded account mismatch
PASS Durable recovery and edge tests have no runtime exception
State {"quest":8,"completed":7,"gold":507,"baseline":4.0}

=== references ===
CHECKED Assets/02 Scenes/LoginScene.unity components=68
CHECKED Assets/02 Scenes/TownScene_Stage1.unity components=1470
CHECKED Assets/02 Scenes/Gwang_DungeonScene.unity components=194
Missing reference errors=0
Unassigned optional/required fields with instance ID zero require a separate semantic check.
Actual journal replay log / VerifyPending = True
Actual journal replay log / VerifyQueued = True
Actual journal replay log / VerifyEquipment = True
VerifyPending OBSERVED text describes the final server state after journal replay, not proof that the original interrupted request committed.
PASS completion scope: PC requested-save termination recovery. Remaining: HW-001 manual full-play/rendering; HW-004 Android and actual network-loss scenarios.

```
