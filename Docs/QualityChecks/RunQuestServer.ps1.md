# RunQuestServer.ps1

원본 파일 `Docs/QualityChecks/RunQuestServer.ps1.txt`

원본 SHA256 `AA4434ABFA2F5A9D7E529C7C0E8E08B618C8DC992528F8866FD888A021DA8E71`

```powershell
param([string]$Method = 'QuestChartReadOnlyCheck.Run', [ValidateSet('Seed','Entry','Return','Unlock','Ingredient','Verify','Boundary','KillBefore','VerifyBefore','KillPending','VerifyPending','KillSaved','VerifySaved','VerifyDurable','Edges','KillQueued','VerifyQueued','KillEquipment','VerifyEquipment','VerifyComplete','EdgesFinal','KillLatest','VerifyLatest','RetryEdges','SettlementLocked','SettlementKill','VerifySettlement')][string]$Mode = 'Seed')
$ErrorActionPreference = 'Stop'
$questLock = 'E:/Git/Wonhee-s-Sea/outputs/quest-validation-project/Temp/UnityLockfile'
if( Test-Path -LiteralPath $questLock )
{
    $questLockStream = [IO.File]::Open($questLock, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    $questLockStream.Dispose()
    Remove-Item -LiteralPath $questLock -Force
}
$questRoot = 'E:/Git/Wonhee-s-Sea/outputs/quest-server-validation'
$credentialPath = Join-Path $questRoot 'test-account.xml'
if( -not (Test-Path -LiteralPath $credentialPath) )
{
    $questName = 'qaq' + [guid]::NewGuid().ToString('N').Substring(0,16)
    $questPassword = [guid]::NewGuid().ToString('N').Substring(0,16) + 'A7!'
    $questSecurePassword = ConvertTo-SecureString -String $questPassword -AsPlainText -Force
    [pscredential]::new($questName,$questSecurePassword) | Export-Clixml -LiteralPath $credentialPath
}
$questCredential = Import-Clixml -LiteralPath $credentialPath
[Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_ID',$questCredential.UserName,'Process')
[Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_PASSWORD',$questCredential.GetNetworkCredential().Password,'Process')
[Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_MODE',$Mode,'Process')
try
{
    $questLaunchUtc = [DateTime]::UtcNow
    $questProcess = Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/2022.3.62f2/Editor/Unity.exe' -ArgumentList '-batchmode','-nographics','-projectPath','E:/Git/Wonhee-s-Sea/outputs/quest-validation-project','-executeMethod',$Method,'-logFile',($questRoot + '/unity-' + $Method + '-' + $Mode + '.log') -WindowStyle Hidden -PassThru
}
finally
{
    [Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_ID',$null,'Process')
    [Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_PASSWORD',$null,'Process')
    [Environment]::SetEnvironmentVariable('WONHEE_QUEST_QA_MODE',$null,'Process')
}
Write-Output "Quest QA PID: $($questProcess.Id)"
$questProcess.WaitForExit()
if( $Mode.StartsWith('Kill') -or $Mode -eq 'SettlementKill' )
{
    $questCrashReport = 'E:/Git/Wonhee-s-Sea/outputs/quest-validation-project/QualityResults/QuestServer/' + $Mode + '.txt'
    if( (Test-Path -LiteralPath $questCrashReport) -and (Get-Item -LiteralPath $questCrashReport).LastWriteTimeUtc -ge $questLaunchUtc -and ([IO.File]::ReadAllText($questCrashReport).Contains('PLANNED abrupt termination of this isolated Unity process')) )
    {
        Write-Output "Observed planned abrupt termination: $Mode / exit=$($questProcess.ExitCode)"
        exit 0
    }
}
exit $questProcess.ExitCode

```
