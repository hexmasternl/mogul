<#
.SYNOPSIS
    Fast compile check for the Unity project: `dotnet build` of Unity's generated solution, without starting Unity.

.DESCRIPTION
    A Unity batch-mode compile starts a whole editor (1-2 minutes) and locks the project folder. This script builds
    the generated `game.sln` with the .NET SDK instead (a few seconds incremental, 20-30 s from scratch) and takes no
    project lock, so it can run while a test run or another agent uses Unity elsewhere.

    Unity's generated .csproj files list every source file, and Unity only writes them when they don't exist yet. So
    the script keeps them current itself: every .cs file under Assets/ is added to the project of its assembly (the
    nearest .asmdef's name; Assembly-CSharp otherwise), and entries for deleted files are dropped. Only when there is
    no solution at all (a fresh worktree) does it run Unity once in batch mode with `UnityEditor.SyncVS.SyncSolution`
    (about 15 s with an imported Library; the project must not be open in another Unity instance).

    New .cs files have no .meta file until Unity imports them; the script lists them. Run a Unity test run (or any
    batch-mode run) before committing them, so their .meta files are committed too.

    Run it for one worktree at a time: two builds of the same solution at once collide on obj/.

    Prints only errors (each once) and a one-line result. Exit code 0 when the build succeeds.

.EXAMPLE
    pwsh tools/unity/compile.ps1 -Project worktrees/my-change/game
#>
param(
    # The Unity project folder (the `game` folder of the repository or of a worktree).
    [Parameter(Mandatory = $true)][string]$Project,
    # Regenerate the solution with Unity even if it exists.
    [switch]$Sync,
    # The Unity editor executable.
    [string]$Unity = $(if ($env:MOGUL_UNITY) { $env:MOGUL_UNITY } else { 'D:\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' })
)

$ErrorActionPreference = 'Stop'
$Project = (Resolve-Path $Project).Path
$sln = Join-Path $Project 'game.sln'
$assets = Join-Path $Project 'Assets'

# ---------- Generate the solution once ----------

if ($Sync -or -not (Test-Path $sln)) {
    Write-Host 'Generating the solution with Unity (SyncVS)...'
    $log = Join-Path $Project 'Logs\sync.log'
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
        '-batchmode', '-nographics', '-quit', '-projectPath', "`"$Project`"",
        '-executeMethod', 'UnityEditor.SyncVS.SyncSolution', '-logFile', "`"$log`"")
    if ($p.ExitCode -ne 0 -or -not (Test-Path $sln)) {
        Write-Host "Solution sync failed (exit $($p.ExitCode)); see $log. Is the project open in another Unity instance?"
        Select-String -Path $log -Pattern 'error CS' | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique | ForEach-Object { Write-Host $_ }
        exit 1
    }
}

# ---------- Keep the generated projects' file lists current ----------

$asmdefNames = @{}
function Get-AssemblyOf([string]$file) {
    $dir = Split-Path $file -Parent
    while ($dir.Length -ge $assets.Length) {
        if (-not $asmdefNames.ContainsKey($dir)) {
            $asmdef = Get-ChildItem $dir -Filter *.asmdef -File -ErrorAction SilentlyContinue | Select-Object -First 1
            $asmdefNames[$dir] = if ($asmdef) { (Get-Content $asmdef.FullName -Raw | ConvertFrom-Json).name } else { $null }
        }
        if ($asmdefNames[$dir]) { return $asmdefNames[$dir] }
        $dir = Split-Path $dir -Parent
    }
    if ($file -match '\\Editor\\') { return 'Assembly-CSharp-Editor' }
    return 'Assembly-CSharp'
}

$sources = Get-ChildItem $assets -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch '~\\' }
$byAssembly = @{}
foreach ($cs in $sources) {
    $assembly = Get-AssemblyOf $cs.FullName
    if (-not $byAssembly.ContainsKey($assembly)) { $byAssembly[$assembly] = New-Object System.Collections.ArrayList }
    [void]$byAssembly[$assembly].Add($cs.FullName.Substring($Project.Length + 1))
}

foreach ($assembly in $byAssembly.Keys) {
    $csproj = Join-Path $Project "$assembly.csproj"
    if (-not (Test-Path $csproj)) {
        Write-Host "No generated project for assembly $assembly; run with -Sync once."
        continue
    }
    $text = [IO.File]::ReadAllText($csproj)
    $listed = [regex]::Matches($text, '<Compile Include="(Assets\\[^"]+)" />') | ForEach-Object { $_.Groups[1].Value }
    $wanted = $byAssembly[$assembly]
    $missing = $wanted | Where-Object { $listed -notcontains $_ }
    $gone = $listed | Where-Object { -not (Test-Path (Join-Path $Project $_)) }
    if (-not $missing -and -not $gone) { continue }
    foreach ($g in $gone) { $text = $text.Replace("    <Compile Include=`"$g`" />`r`n", '').Replace("    <Compile Include=`"$g`" />`n", '') }
    if ($missing) {
        $anchor = [regex]::Match($text, '    <Compile Include="')
        $insert = ($missing | ForEach-Object { "    <Compile Include=`"$_`" />" }) -join "`r`n"
        $text = $text.Insert($anchor.Index, $insert + "`r`n")
        $missing | ForEach-Object { Write-Host "Added to $assembly.csproj: $_" }
    }
    $gone | ForEach-Object { Write-Host "Removed from $assembly.csproj: $_" }
    [IO.File]::WriteAllText($csproj, $text)
}

$noMeta = $sources | Where-Object { -not (Test-Path ($_.FullName + '.meta')) }
foreach ($cs in $noMeta) { Write-Host "No .meta yet (run Unity once before committing): $($cs.FullName.Substring($Project.Length + 1))" }

# ---------- Build ----------

$watch = [Diagnostics.Stopwatch]::StartNew()
$output = & dotnet build $sln -nologo -v q -clp:NoSummary 2>&1
$code = $LASTEXITCODE
$errors = $output | Where-Object { $_ -match ': error ' } | ForEach-Object { ($_ -replace '\s*\[[^\]]+\.csproj\]\s*$', '').Trim() } | Sort-Object -Unique
$errors | ForEach-Object { Write-Host $_ }
if ($code -eq 0) {
    Write-Host "Compile OK in $([int]$watch.Elapsed.TotalSeconds) s."
} else {
    Write-Host "Compile FAILED in $([int]$watch.Elapsed.TotalSeconds) s: $($errors.Count) error(s)."
}
exit $code
