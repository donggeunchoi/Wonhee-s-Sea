# RunRevalidation.ps1

원본 파일 `Docs/QualityChecks/CommitRevalidation/RunRevalidation.ps1.txt`

원본 SHA256 `158834EFBFBBB6EDBFC8591762E52D32EB8FF46887E102E3EDCBBD1B6E5FFFC6`

```powershell
param([ValidateSet('Skin','Shop','Bgm','References','Build','Ground','Quest','Pending')][string]$Mode, [string]$QuestMode = 'Seed')
$qaRoot = 'E:/Git/Wonhee-s-Sea/outputs/commit-revalidation'
$qaCredentialPath = Join-Path $qaRoot 'account.xml'
if( -not (Test-Path -LiteralPath $qaCredentialPath) )
{
    $qaName = 'qaprev' + [guid]::NewGuid().ToString('N').Substring(0,14)
    $qaPassword = ConvertTo-SecureString ([guid]::NewGuid().ToString('N') + 'A7!') -AsPlainText -Force
    [pscredential]::new($qaName,$qaPassword) | Export-Clixml -LiteralPath $qaCredentialPath
}
$qaCredential = Import-Clixml -LiteralPath $qaCredentialPath
$env:WONHEE_RECHECK_ID = $qaCredential.UserName
$env:WONHEE_RECHECK_PASSWORD = $qaCredential.GetNetworkCredential().Password
$env:WONHEE_QUEST_QA_ID = $env:WONHEE_RECHECK_ID
$env:WONHEE_QUEST_QA_PASSWORD = $env:WONHEE_RECHECK_PASSWORD
$env:WONHEE_QUEST_QA_MODE = $QuestMode
$qaMethod = @{Skin='SkinAnimationChecks.Run';Shop='PMUILanguageChecks.Run';Bgm='BgmPlayChecks.Run';References='ProjectQualityChecks.Validate';Build='ProjectQualityChecks.BuildWindows';Ground='SkinGroundChecks.Run';Quest='QuestServerPlayCheck.Run';Pending='PendingRevalidation.Run'}[$Mode]
$qaLabel = if($Mode -eq 'Quest'){"Quest-$QuestMode"}else{$Mode}
try
{
    $qaArgs = @('-batchmode','-projectPath',"$qaRoot/project",'-executeMethod',$qaMethod,'-logFile',"$qaRoot/$qaLabel.log")
    if( $Mode -eq 'References' -or $Mode -eq 'Build' ) { $qaArgs += '-nographics' }
    $qaProcess = Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/2022.3.62f2/Editor/Unity.exe' -ArgumentList $qaArgs -WindowStyle Hidden -PassThru
    $qaProcess.WaitForExit()
    "Mode: $qaLabel / Exit: $($qaProcess.ExitCode)" | Tee-Object -FilePath "$qaRoot/$qaLabel-exit.txt"
    exit $qaProcess.ExitCode
}
finally
{
    Remove-Item Env:WONHEE_RECHECK_ID -ErrorAction SilentlyContinue
    Remove-Item Env:WONHEE_RECHECK_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:WONHEE_QUEST_QA_ID -ErrorAction SilentlyContinue
    Remove-Item Env:WONHEE_QUEST_QA_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:WONHEE_QUEST_QA_MODE -ErrorAction SilentlyContinue
}

```
