#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Target,
    [Parameter(Mandatory)][ValidateSet('Preflight', 'EditMode', 'PlayMode')][string]$Mode,
    [string]$UnityEditorPath = "$env:ProgramFiles/Unity/Hub/Editor/6000.4.0f1/Editor/Unity.exe",
    [ValidatePattern('^[A-Za-z0-9_.]+$')][string]$TestFilter
)

$ErrorActionPreference = 'Stop'
$project = Get-Item -LiteralPath $Target
$temp = (Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName.TrimEnd('\', '/')
if (!$project.PSIsContainer -or $project.LinkTarget -or $project.Parent.FullName -ne $temp -or
    $project.Name -notmatch '^BrownHoodTests-[a-f0-9]{32}$') {
    throw 'Select the temporary project returned by New-Sandbox.ps1.'
}
$root = $project.FullName
if ((Get-Content -LiteralPath "$root/.brownhood-test-sandbox" -Raw).Trim() -ne 'Phase342Offline' -or
    !(Test-Path -LiteralPath "$root/Assets/Editor/SandboxIdentity.cs" -PathType Leaf)) {
    throw 'Incomplete sandbox. Recreate it from the checkout.'
}
$editor = Get-Item -LiteralPath $UnityEditorPath
if ($editor.VersionInfo.ProductVersion -notmatch '^6000\.4\.0f1(?:_|$)') {
    throw 'Select Unity.exe from the 6000.4.0f1 installation.'
}

$runs = Join-Path $root 'TestRuns'
$verified = Join-Path $runs 'verified-root.txt'
if ($Mode -ne 'Preflight' -and (!(Test-Path -LiteralPath $verified) -or
    (Get-Content -LiteralPath $verified -Raw).Trim() -ne $root)) {
    throw 'Run Preflight successfully for this sandbox first.'
}
$run = Join-Path $runs ("$Mode-" + [guid]::NewGuid().ToString('N'))
$null = [IO.Directory]::CreateDirectory($run)
$log = Join-Path $run 'Editor.log'
$xml = Join-Path $run 'results.xml'
$arguments = @('-batchmode', '-projectPath', ('"{0}"' -f $root), '-buildTarget', 'Win64',
    '-job-worker-count', '2', '-logFile', ('"{0}"' -f $log))
if ($Mode -eq 'Preflight') {
    if (Test-Path -LiteralPath $verified) { Clear-Content -LiteralPath $verified }
    $arguments += @('-executeMethod', 'SandboxIdentity.Check', '-quit')
} else {
    $arguments += @('-runTests', '-testPlatform', $Mode, '-assemblyNames', "BrownHood.$($Mode)Tests",
        '-testResults', ('"{0}"' -f $xml))
}

if ($TestFilter -and $Mode -ne 'Preflight') { $arguments += @('-testFilter', $TestFilter) }
Write-Host "Unity $Mode output: $run"
$process = Start-Process -FilePath $editor.FullName -ArgumentList $arguments -PassThru -WindowStyle Hidden -Environment @{ TBH_TEST_ROOT = $root }
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with code $($process.ExitCode). See $run" }

if ($Mode -eq 'Preflight') {
    $identity = "TBH_SANDBOX_VERIFIED $root\Assets | org.brownhoodfixture.phase342 |"
    if (!(Select-String -LiteralPath $log -SimpleMatch $identity -Quiet)) {
        throw "Unity did not confirm the sandbox identity. See $log"
    }
    Set-Content -LiteralPath $verified -Value $root -Encoding utf8
    Write-Host 'Sandbox identity verified.'
} else {
    $document = [xml](Get-Content -LiteralPath $xml -Raw)
    $result = $document.'test-run'
    $cases = @($document.SelectNodes('//test-case'))
    if (!$result -or $cases.Count -eq 0 -or [int]$result.total -ne $cases.Count -or
        $result.result -ne 'Passed' -or [int]$result.failed -ne 0 -or [int]$result.passed -eq 0) {
        throw "No successful test run in $xml"
    }
    [pscustomobject]@{
        Mode = $Mode
        Total = $cases.Count
        Passed = [int]$result.passed
        Failed = [int]$result.failed
        Skipped = [int]$result.skipped
        Results = $xml
    }
}
