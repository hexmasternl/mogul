<#
.SYNOPSIS
    Runs Unity tests in batch mode, optionally split across several Unity instances in parallel, and prints only the
    totals and the failures.

.DESCRIPTION
    Unity locks a project folder while it runs, so parallel test runs need separate copies of the project. With
    -Shards N (N > 1) the script splits the selected test classes into N groups of about equal size (by their number
    of test attributes), runs the first group in the project itself and every other group in a mirror of the project
    under `worktrees/.shards/<project-name>-<k>/game` (Assets, Packages, ProjectSettings and Library, copied with
    robocopy /MIR: the first copy takes a little while, later ones only copy what changed). The mirrors include
    uncommitted changes, so nothing needs to be committed first.

    PlayMode tests spend much of their time waiting for frames and real time, so 2-3 shards cut the wall time of a
    run almost proportionally. More shards than the machine's cores and memory allow make every shard slower.

    Results go to <project>/Logs/tests-<platform>-<k>.xml and .log. Exit code 0 when every test passed.

.EXAMPLE
    pwsh tools/unity/test.ps1 -Project worktrees/my-change/game -Platform PlayMode -Filter 'DetailsPanelTests|HudLayoutTests' -Shards 2

.EXAMPLE
    pwsh tools/unity/test.ps1 -Project worktrees/my-change/game -Platform EditMode
#>
param(
    [Parameter(Mandatory = $true)][string]$Project,
    [ValidateSet('EditMode', 'PlayMode')][string]$Platform = 'PlayMode',
    # Test class names separated by '|' (as Unity's -testFilter regex). Empty: every test class of the platform.
    [string]$Filter = '',
    # Optional Unity -testCategory value, for example '!Slow;!Balance'.
    [string]$Category = '',
    [ValidateRange(1, 8)][int]$Shards = 1,
    [int]$TimeoutMinutes = 40,
    [string]$Unity = $(if ($env:MOGUL_UNITY) { $env:MOGUL_UNITY } else { 'D:\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' })
)

$ErrorActionPreference = 'Stop'
$Project = (Resolve-Path $Project).Path
$testFolder = Join-Path $Project ('Assets\Tests\' + $(if ($Platform -eq 'PlayMode') { 'PlayMode.Tests' } else { 'Simulation.Tests' }))

# ---------- Pick the classes and split them into shards ----------

$weights = @{}
foreach ($file in Get-ChildItem $testFolder -Recurse -Filter *.cs -File) {
    $text = Get-Content $file.FullName -Raw
    $count = ([regex]::Matches($text, '\[(UnityTest|Test|TestCase)\b')).Count
    foreach ($m in [regex]::Matches($text, '\bclass\s+(\w+)')) {
        if ($count -gt 0) { $weights[$m.Groups[1].Value] = [Math]::Max(1, $count) }
    }
}

if ($Filter) {
    $classes = $Filter.Split('|') | ForEach-Object { $_.Trim() } | Where-Object { $_ }
} else {
    $classes = $weights.Keys | Sort-Object
}

if ($Shards -gt 1 -and $classes.Count -lt $Shards) { $Shards = [Math]::Max(1, $classes.Count) }

$groups = @(); for ($i = 0; $i -lt $Shards; $i++) { $groups += , (New-Object System.Collections.ArrayList) }
$load = New-Object int[] $Shards
foreach ($c in ($classes | Sort-Object { - $(if ($weights.ContainsKey($_)) { $weights[$_] } else { 1 }) })) {
    $k = [Array]::IndexOf($load, ($load | Measure-Object -Minimum).Minimum)
    [void]$groups[$k].Add($c)
    $load[$k] += $(if ($weights.ContainsKey($c)) { $weights[$c] } else { 1 })
}

# ---------- Prepare the mirrors ----------

$repoWorktrees = $null
$dir = Split-Path $Project -Parent
while ($dir) {
    if (Test-Path (Join-Path $dir '.git')) {
        $root = $dir
        if ((Split-Path (Split-Path $dir -Parent) -Leaf) -eq 'worktrees') { $root = Split-Path (Split-Path $dir -Parent) -Parent }
        $repoWorktrees = Join-Path $root 'worktrees'
        break
    }
    $dir = Split-Path $dir -Parent
}
$name = Split-Path (Split-Path $Project -Parent) -Leaf

$projects = @($Project)
for ($k = 1; $k -lt $Shards; $k++) {
    $target = Join-Path $repoWorktrees ".shards\$name-$k\game"
    Write-Host "Mirroring the project to $target ..."
    foreach ($part in 'Assets', 'Packages', 'ProjectSettings', 'Library') {
        $src = Join-Path $Project $part
        if (Test-Path $src) {

            & robocopy $src (Join-Path $target $part) /MIR /NFL /NDL /NJH /NJS /NP /MT:16 /R:1 /W:1 | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "robocopy of $part failed with $LASTEXITCODE" }
        }
    }
    $projects += $target
}

# ---------- Run ----------

$runs = @()
for ($k = 0; $k -lt $Shards; $k++) {
    $logs = Join-Path $Project 'Logs'
    New-Item -ItemType Directory -Force $logs | Out-Null
    $xml = Join-Path $logs "tests-$($Platform.ToLower())-$k.xml"
    $log = Join-Path $logs "tests-$($Platform.ToLower())-$k.log"
    Remove-Item $xml -ErrorAction SilentlyContinue
    $arguments = @('-batchmode', '-projectPath', "`"$($projects[$k])`"", '-runTests', '-testPlatform', $Platform,
        '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
    if ($Filter -or $Shards -gt 1) { $arguments += @('-testFilter', "`"$($groups[$k] -join '|')`"") }
    if ($Category) { $arguments += @('-testCategory', "`"$Category`"") }
    if ($Platform -eq 'EditMode') { $arguments = @('-nographics') + $arguments }
    Write-Host "Shard $k ($($groups[$k].Count) classes): $($groups[$k] -join ', ')"
    $runs += [pscustomobject]@{ Shard = $k; Xml = $xml; Log = $log; Process = (Start-Process -FilePath $Unity -ArgumentList $arguments -PassThru -NoNewWindow) }
}

$deadline = (Get-Date).AddMinutes($TimeoutMinutes)
foreach ($r in $runs) {
    $left = [int][Math]::Max(1, ($deadline - (Get-Date)).TotalMilliseconds)
    if (-not $r.Process.WaitForExit($left)) {
        Write-Host "Shard $($r.Shard) timed out after $TimeoutMinutes min; stopping it."
        Stop-Process -Id $r.Process.Id -Force
    }
}

# ---------- Report ----------

$total = 0; $passed = 0; $failed = 0; $missing = 0
foreach ($r in $runs) {
    if (-not (Test-Path $r.Xml)) {
        $missing++
        Write-Host "Shard $($r.Shard): no results. Compile errors or a crash? See $($r.Log)"
        Select-String -Path $r.Log -Pattern 'error CS' -ErrorAction SilentlyContinue | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique | Select-Object -First 20 | ForEach-Object { Write-Host "  $_" }
        continue
    }
    [xml]$doc = Get-Content $r.Xml -Raw
    $run = $doc.'test-run'
    $total += [int]$run.total; $passed += [int]$run.passed; $failed += [int]$run.failed
    foreach ($case in $doc.SelectNodes("//test-case[@result='Failed']")) {
        $message = ($case.failure.message.'#cdata-section' -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 3) -join ' / '
        Write-Host "FAILED $($case.fullname)"
        Write-Host "    $message"
    }
}

Write-Host "$Platform tests: $total run, $passed passed, $failed failed$(if ($missing) { ", $missing shard(s) without results" })."
if ($failed -gt 0 -or $missing -gt 0 -or $total -eq 0) { exit 1 }
exit 0
