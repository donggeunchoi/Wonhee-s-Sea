# quest-KillLatest

원본 파일 `Docs/QualityChecks/CommitRevalidation/quest-KillLatest.txt`

원본 SHA256 `C19F999B4E4C2E1FA1A547ED7452CEFF913B0188D64740563E441BE4D34897F4`

```text
PASS Dedicated quest account; guest login never called
PASS Dedicated quest account authentication
PASS Fresh crash test begins from acknowledged server state
PASS Latest mutation accepted through existing UserManager
PASS Latest mutation save is in flight before actual process kill
PASS Recovery journal exists before process termination
PASS No runtime exception before planned shutdown
PLANNED abrupt termination of this isolated Unity process

```
