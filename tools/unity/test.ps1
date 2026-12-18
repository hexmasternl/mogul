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
    # Print the shards and stop, without starting Unity.
    [switch]$DryRun,
    [string]$Unity = $(if ($env:MOGUL_UNITY) { $env:MOGUL_UNITY } else { 'D:\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' })
)

$ErrorActionPreference = 'Stop'
$Project = (Resolve-Path $Project).Path
$testFolder = Join-Path $Project ('Assets\Tests\' + $(if ($Platform -eq 'PlayMode') { 'PlayMode.Tests' } else { 'Simulation.Tests' }))

# ---------- Pick the classes and split them into shards ----------

# Every top-level or nested class declaration (not the word "class" in a comment), weighted by the test attributes
# between it and the next declaration. Every class of a file with tests is included (weight 0 is fine): a nested helper
# class takes the attributes that follow it, and its fixture must still run. A filter that matches no test is harmless.
$weights = @{}
foreach ($file in Get-ChildItem $testFolder -Recurse -Filter *.cs -File) {
    $text = Get-Content $file.FullName -Raw
    if (-not [regex]::IsMatch($text, '\[(UnityTest|Test|TestCase|TestCaseSource)\b')) { continue }
    $declarations = [regex]::Matches($text, '(?m)^[ \t]*(?:(?:public|internal|private|protected|sealed|static|abstract|partial)\s+)*class\s+(\w+)')
    for ($i = 0; $i -lt $declarations.Count; $i++) {
        $start = $declarations[$i].Index
        $end = if ($i + 1 -lt $declarations.Count) { $declarations[$i + 1].Index } else { $text.Length }
        $count = ([regex]::Matches($text.Substring($start, $end - $start), '\[(UnityTest|Test|TestCase|TestCaseSource)\b')).Count
        $weights[$declarations[$i].Groups[1].Value] = $count
    }
}

if ($Filter) {
    $classes = @($Filter.Split('|') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
} else {
    $classes = @($weights.Keys | Sort-Object)
}

if ($Shards -gt $classes.Count) { $Shards = [Math]::Max(1, $classes.Count) }

# Seconds per class from earlier runs' result files in Logs (the newest file wins). A class with no measurement is
# estimated from its test count and the measured average per test; with no measurements at all, the test count is
# the weight. Slow and Balance classes take minutes while most take a second, so measured times balance far better.
$seconds = @{}
foreach ($xml in Get-ChildItem (Join-Path $Project 'Logs') -Filter "tests-$($Platform.ToLower())-*.xml" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime) {
    try { [xml]$doc = Get-Content $xml.FullName -Raw } catch { continue }
    foreach ($suite in $doc.SelectNodes("//test-suite[@type='TestFixture' or @type='ParameterizedFixture']")) {
        $class = $suite.name -replace '\(.*$', ''
        $seconds[$class] = [double]$suite.duration
    }
}
$measured = @($classes | Where-Object { $seconds.ContainsKey($_) })
$perTest = 0.0
if ($measured.Count -gt 0) {
    $tests = ($measured | ForEach-Object { [Math]::Max(1, $(if ($weights.ContainsKey($_)) { $weights[$_] } else { 1 })) } | Measure-Object -Sum).Sum
    $perTest = ($measured | ForEach-Object { $seconds[$_] } | Measure-Object -Sum).Sum / [Math]::Max(1, $tests)
}
$weightOf = {
    param($c)
    if ($seconds.ContainsKey($c)) { return [Math]::Max(0.1, $seconds[$c]) }
    $count = $(if ($weights.ContainsKey($c)) { $weights[$c] } else { 1 })
    if ($perTest -gt 0) { return [Math]::Max(0.1, $count * $perTest) }
    return [double][Math]::Max(1, $count)
}

# Greedy: the heaviest class first, each to the shard with the least work so far.
$groups = @(); for ($i = 0; $i -lt $Shards; $i++) { $groups += , (New-Object System.Collections.ArrayList) }
$load = New-Object double[] $Shards
foreach ($c in ($classes | Sort-Object { - (& $weightOf $_) }, { $_ })) {
    $k = 0
    for ($j = 1; $j -lt $Shards; $j++) { if ($load[$j] -lt $load[$k]) { $k = $j } }
    [void]$groups[$k].Add($c)
    $load[$k] += & $weightOf $c
}
$load = $load | ForEach-Object { [Math]::Round($_) }
$unit = $(if ($seconds.Count) { 's (estimated)' } else { 'tests' })

# Unity's -testFilter is a regex on the full test name: anchor each class so 'Source' can't match 'SlopeSourceTests'.
function Get-ClassFilter($group) { ($group | ForEach-Object { '\.' + [regex]::Escape($_) + '[.(]' }) -join '|' }

if ($DryRun) {
    for ($k = 0; $k -lt $Shards; $k++) { Write-Host "Shard $k ($($groups[$k].Count) classes, weight $($load[$k]) $unit): $(Get-ClassFilter $groups[$k])" }
    exit 0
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
    # Some tests read the repository around the project (docs, design-system, art, .gitattributes): mirror it too,
    # without the project, other worktrees, git's own folder and builds.
    $repo = Split-Path $Project -Parent
    $mirrorRoot = Split-Path $target -Parent
    & robocopy $repo $mirrorRoot /MIR /XD (Join-Path $repo 'game') (Join-Path $repo 'worktrees') (Join-Path $repo '.git') (Join-Path $repo 'Builds') `
        /XF (Join-Path $repo '.git') /NFL /NDL /NJH /NJS /NP /MT:16 /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy of the repository around the project failed with $LASTEXITCODE" }
    $projects += $target
}

# ---------- Run ----------

$logs = Join-Path $Project 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null

function Start-Shard([int]$k, [string]$projectPath, [string]$suffix = '') {
    $xml = Join-Path $logs "tests-$($Platform.ToLower())-$k$suffix.xml"
    $log = Join-Path $logs "tests-$($Platform.ToLower())-$k$suffix.log"
    Remove-Item $xml -ErrorAction SilentlyContinue
    $arguments = @('-batchmode', '-projectPath', "`"$projectPath`"", '-runTests', '-testPlatform', $Platform,
        '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
    if ($Filter -or $Shards -gt 1) { $arguments += @('-testFilter', "`"$(Get-ClassFilter $groups[$k])`"") }
    if ($Category) { $arguments += @('-testCategory', "`"$Category`"") }
    if ($Platform -eq 'EditMode') { $arguments = @('-nographics') + $arguments }
    [pscustomobject]@{ Shard = $k; Project = $projectPath; Xml = $xml; Log = $log; Started = Get-Date
        Process = (Start-Process -FilePath $Unity -ArgumentList $arguments -PassThru -NoNewWindow) }
}

$deadline = (Get-Date).AddMinutes($TimeoutMinutes)
function Wait-Shard($run) {
    $left = [int][Math]::Max(1, ($deadline - (Get-Date)).TotalMilliseconds)
    if (-not $run.Process.WaitForExit($left)) {
        Write-Host "Shard $($run.Shard) timed out after $TimeoutMinutes min; stopping it."
        Stop-Process -Id $run.Process.Id -Force
        $run | Add-Member -NotePropertyName TimedOut -NotePropertyValue $true -Force
    }
}

for ($k = 0; $k -lt $Shards; $k++) { Write-Host "Shard $k ($($groups[$k].Count) classes, weight $($load[$k]) $unit): $($groups[$k] -join ', ')" }

# Shard 0 starts at once in the project. A mirror first warms up on its own, one mirror at a time: Unity recompiles the
# scripts (its Library was copied from another path) and Mogul.Editor.Testing.TestShardWarmup reimports every script.
# Without that reimport the copied script records stay stale and every scene-loading test fails: the scene's
# MonoBehaviours (MainMenuController) don't resolve. Then its tests start, while the next mirror warms up.
$runs = @(Start-Shard 0 $Project)
for ($k = 1; $k -lt $Shards; $k++) {
    $warm = Join-Path $logs "tests-warmup-$k.log"
    $w = Start-Process -FilePath $Unity -PassThru -NoNewWindow -ArgumentList @('-batchmode', '-nographics', '-quit',
        '-projectPath', "`"$($projects[$k])`"", '-executeMethod', 'Mogul.Editor.Testing.TestShardWarmup.ReimportScripts',
        '-logFile', "`"$warm`"")
    $w.WaitForExit()
    $runs += Start-Shard $k $projects[$k]
}
foreach ($r in $runs) { Wait-Shard $r }

# A mirror that fails most of its tests is broken, not the code: rerun those classes in the project.
for ($i = 1; $i -lt $runs.Count; $i++) {
    $r = $runs[$i]
    if ($r.TimedOut) { continue } # out of time: no point in a rerun
    $broken = -not (Test-Path $r.Xml)
    if (-not $broken) {
        [xml]$doc = Get-Content $r.Xml -Raw
        $broken = [int]$doc.'test-run'.total -gt 0 -and [int]$doc.'test-run'.failed * 2 -gt [int]$doc.'test-run'.total
    }
    if ($broken) {
        Write-Host "Shard $($r.Shard) looks broken (no results, or most tests failed); rerunning its classes in the project."
        $runs[$i] = Start-Shard $r.Shard $Project '-rerun'
        Wait-Shard $runs[$i]
    }
}

$elapsed = foreach ($r in $runs) { "shard $($r.Shard) $([int]((Get-Date) - $r.Started).TotalMinutes) min" }
Write-Host ("Wall time: " + ($elapsed -join ', '))

# ---------- Report ----------

# Reads one result file: totals, and the failed cases as (class name, full name, message).
function Read-Results([string]$xml) {
    [xml]$doc = Get-Content $xml -Raw
    $cases = foreach ($case in $doc.SelectNodes("//test-case[@result='Failed']")) {
        [pscustomobject]@{
            Class = $case.classname -replace '^.*\.', ''
            Name = $case.fullname
            Message = ($case.failure.message.'#cdata-section' -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 3) -join ' / '
        }
    }
    [pscustomobject]@{ Total = [int]$doc.'test-run'.total; Passed = [int]$doc.'test-run'.passed; Failed = @($cases) }
}

$total = 0; $passed = 0; $missing = 0; $failures = @()
foreach ($r in $runs) {
    if (-not (Test-Path $r.Xml)) {
        $missing++
        Write-Host "Shard $($r.Shard): no results. Compile errors or a crash? See $($r.Log)"
        if (Test-Path $r.Log) { Select-String -Path $r.Log -Pattern 'error CS' | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique | Select-Object -First 20 | ForEach-Object { Write-Host "  $_" } }
        continue
    }
    $res = Read-Results $r.Xml
    $total += $res.Total; $passed += $res.Passed; $failures += $res.Failed
}

# Parallel Unity instances load the machine, and wall-clock budgets (performance tests) can miss under that load. After a
# sharded run, the classes with failures (up to 10) run once more, alone, in the project; a test that passes then is
# reported as load-sensitive, not as failed.
$loadSensitive = @()
$failedClasses = @($failures | ForEach-Object Class | Sort-Object -Unique)
if ($runs.Count -gt 1 -and $failedClasses.Count -gt 0 -and $failedClasses.Count -le 10 -and -not ($runs | Where-Object TimedOut)) {
    Write-Host "Rerunning $($failedClasses.Count) class(es) with failures alone: $($failedClasses -join ', ')"
    $groups = @(, $failedClasses)
    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    $again = Start-Shard 0 $Project '-failures'
    Wait-Shard $again
    if (Test-Path $again.Xml) {
        $stillFailing = @((Read-Results $again.Xml).Failed | ForEach-Object Name)
        $loadSensitive = @($failures | Where-Object { $stillFailing -notcontains $_.Name })
        $failures = @($failures | Where-Object { $stillFailing -contains $_.Name })
    }
}

foreach ($f in $failures) {
    Write-Host "FAILED $($f.Name)"
    Write-Host "    $($f.Message)"
}
foreach ($f in $loadSensitive) { Write-Host "PASSED ON RERUN (load-sensitive) $($f.Name)" }

$failed = $failures.Count
Write-Host ("$Platform tests: $total run, $($total - $failed) passed, $failed failed" +
    $(if ($loadSensitive.Count) { " ($($loadSensitive.Count) more failed only under the parallel load and passed alone)" }) +
    $(if ($missing) { ", $missing shard(s) without results" }) + ".")
if ($failed -gt 0 -or $missing -gt 0 -or $total -eq 0) { exit 1 }
exit 0
