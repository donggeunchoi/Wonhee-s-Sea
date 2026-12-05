# 2026-12-02-pending-save-retry-after

원본 파일 `Docs/QualityChecks/2026-12-02-pending-save-retry-after.txt`

원본 SHA256 `C30958B1574B641A85BD6498F3AF8151E22A6CDCFB4129FA945E9C59F7F19E9B`

```text
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS New Unity process restores quest IDs gold and noncumulative baseline
PASS Repeated completion check grants no duplicate reward
PASS Server acknowledgment removes durable journal after recovery
PASS Acknowledged recovery journal removed before edge tests
PASS Queued mutations receive distinct durable journal IDs
PASS Old acknowledgment cannot delete a newer queued journal
PASS Acknowledged intermediate in-flight snapshot permits latest queued recovery
PASS Queued latest state restores exactly once without adding reward again
PASS Recovery retains server baseline so a real transaction is still required
PASS First timed-out submission remains a valid server state after retry and another queued edit
PASS Multiple unanswered submissions recover latest queued total exactly once
PASS Another recovery attempt retains older unanswered submissions
PASS Recovery replay never adds the pending delta twice
PASS Unchanged repeated retries do not duplicate persisted history
PASS Already committed target clears stale acknowledgment file without replay
PASS Unexpected newer server state rejects stale journal replay (expected error log)
PASS Conflict preserves server model and recovery file for diagnosis
PASS Separate account never reads the original account journal
PASS Malformed journal stops recovery instead of silently discarding progress (expected error log)
PASS Malformed journal neither mutates data nor deletes its evidence
PASS Embedded account mismatch rejects journal even at matching filename (expected error log)
EXPECTED_ERROR_LOGS 3: stale server conflict, malformed file, embedded account mismatch
PASS Durable recovery and edge tests have no runtime exception
State {"quest":8,"completed":7,"gold":508,"baseline":4.0}

```
