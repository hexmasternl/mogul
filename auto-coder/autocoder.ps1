<#
.SYNOPSIS
  Mogul auto-coder: lets Claude Code implement, unattended, every OpenSpec change that is linked
  to an issue in the Ready lane of GitHub project #6. Started by claude.cmd.

.DESCRIPTION
  1. Finds the issues in the Ready lane and the OpenSpec change(s) each one refers to (a change
     folder name under openspec/changes on origin/development, mentioned in the issue's title or body).
  2. If there are any, creates one worktree + branch autocoder/session-xxxx from origin/development,
     pushes it, and opens a draft PR into development.
  3. Runs Claude Code headless in that worktree with the prompt in prompt.md and a $150 budget.
     Claude orders the changes, moves the issues across the lanes, commits per task, pushes, and
     marks the PR ready when every issue is in In review.
  4. Prints every [autocoder] status line to the terminal; the full stream goes to logs/.

  With -Resume session-xxxx (or --resume) it continues an earlier session instead: it reuses that
  session's worktree, branch and open draft PR (recreating the worktree from the branch if it was
  removed), takes the issues listed in the session's start commit that are not yet In review or
  Done, and starts a new Claude run with a fresh budget that picks up at the first unticked task.
#>
param(
    [switch] $DryRun,
    [switch] $ShowTools,
    [string] $Model,
    [decimal] $MaxBudgetUsd = 150,
    # Continue an earlier session: 'session-quyh', 'quyh' or 'autocoder/session-quyh'.
    [string] $Resume,
    # Shut the computer down (shutdown -s -t 60) when, and only when, the session succeeds.
    [switch] $Shutdown,
    # How many times the runner may resume the session by itself when Claude stops early.
    [int] $MaxAutoResumes = 3,
    # Set by the runner when it resumes itself: how many automatic resumes came before this run.
    [int] $AutoResumeCount = 0
)

$ErrorActionPreference = 'Stop'
$utf8 = [System.Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = $utf8
$OutputEncoding = $utf8

$Owner         = 'hexmasternl'
$ProjectNumber = 6
$Repo          = 'hexmasternl/mogul'
$BaseBranch    = 'development'
$ReadyLane     = 'Ready'

$ScriptDir  = $PSScriptRoot
$RepoRoot   = (Resolve-Path (Join-Path $ScriptDir '..')).Path
$MoveScript = Join-Path $ScriptDir 'move-issue.ps1'
$LogDir     = Join-Path $ScriptDir 'logs'

# --- terminal output ---------------------------------------------------------------------------

$EventColors = @{
    PLAN = 'Cyan'; START = 'Cyan'; LANE = 'Magenta'; TASK = 'Green'; PUSH = 'DarkGreen'
    DONE = 'Green'; PR = 'Yellow'; BLOCKED = 'Red'; ERROR = 'Red'; INFO = 'Gray'
    FINISH = 'Yellow'; SETUP = 'Blue'; COST = 'Yellow'; SHUTDOWN = 'Red'
    COMMIT = 'Green'; AGENT = 'DarkCyan'
}

function Write-Event([string] $Event, [string] $Text) {
    $time  = Get-Date -Format 'HH:mm:ss'
    $color = $EventColors[$Event]; if (-not $color) { $color = 'White' }
    Write-Host "$time [autocoder] " -NoNewline -ForegroundColor DarkGray
    Write-Host ('{0,-8}' -f $Event) -NoNewline -ForegroundColor $color
    Write-Host $Text
}

function Exit-Session([bool] $Success) {
    if ($Success -and $Shutdown -and -not $DryRun) {
        Write-Event SHUTDOWN "Session succeeded: the computer shuts down in 60 seconds. Cancel with: shutdown -a"
        & shutdown -s -t 60
    } elseif ($Shutdown -and -not $DryRun) {
        Write-Event SHUTDOWN "Session did not succeed: the computer stays on."
    }
    if ($Success) { exit 0 } else { exit 1 }
}

# No param block on purpose: native flags such as -C or -b must reach the tool, not PowerShell.
function Invoke-Native {
    $Exe, $Rest = $args
    $out = & $Exe @Rest 2>&1
    if ($LASTEXITCODE -ne 0) { throw "$Exe $($Rest -join ' ') failed ($LASTEXITCODE): $($out -join "`n")" }
    return ($out -join "`n")
}

# --- preflight ---------------------------------------------------------------------------------

foreach ($tool in 'git', 'gh', 'claude') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        Write-Event ERROR "'$tool' is not on PATH."; exit 1
    }
}
& gh auth status *> $null
if ($LASTEXITCODE -ne 0) { Write-Event ERROR "gh is not logged in. Run: gh auth login"; exit 1 }

Write-Event SETUP "Repository $RepoRoot"
Invoke-Native git -C $RepoRoot fetch origin --prune | Out-Null
$BaseRef = "origin/$BaseBranch"
& git -C $RepoRoot rev-parse --verify --quiet $BaseRef *> $null
if ($LASTEXITCODE -ne 0) {
    # git-workflow: when development is missing, it is created from main.
    if ($DryRun) {
        Write-Event INFO "$BaseRef does not exist; a real run creates it from origin/main. Using origin/main for now."
        $BaseRef = 'origin/main'
    } else {
        Invoke-Native git -C $RepoRoot push origin "refs/remotes/origin/main:refs/heads/$BaseBranch" | Out-Null
        Invoke-Native git -C $RepoRoot fetch origin | Out-Null
        Write-Event SETUP "Created $BaseBranch from origin/main and pushed it."
    }
}

# --- Ready issues and their OpenSpec changes ---------------------------------------------------

function Get-ChangeNames([string] $Ref) {
    return @((Invoke-Native git -C $RepoRoot ls-tree -d --name-only "${Ref}:openspec/changes") -split "`n" |
        ForEach-Object { $_.Trim() } | Where-Object { $_ -and $_ -ne 'archive' })
}

# A change counts when its folder name appears as a whole word in the issue's title or body.
function New-WorkItem($Item, [string[]] $ChangeNames) {
    $text  = "$($Item.content.title)`n$($Item.content.body)"
    $found = @($ChangeNames | Where-Object {
        $text -match ('(?i)(?<![\w-])' + [regex]::Escape($_) + '(?![\w-])')
    })
    if ($found.Count -eq 0) { return $null }
    return [pscustomobject]@{
        Number   = [int]$Item.content.number
        Title    = $Item.content.title
        Url      = $Item.content.url
        Changes  = $found
        Priority = $Item.priority
        Size     = $Item.size
        Lane     = $Item.status
    }
}

$items = @((Invoke-Native gh project item-list $ProjectNumber --owner $Owner --format json --limit 1000 |
    ConvertFrom-Json).items | Where-Object {
        $_.content.type -eq 'Issue' -and
        ($_.content.repository -eq $Repo -or $_.content.url -like "*github.com/$Repo/issues/*")
    })

$work = @()

if (-not $Resume) {
    $changeNames = Get-ChangeNames $BaseRef
    $ready = @($items | Where-Object { $_.status -ieq $ReadyLane })

    Write-Event SETUP "$($ready.Count) issue(s) in the $ReadyLane lane of project #$ProjectNumber; $($changeNames.Count) open OpenSpec change(s) on $BaseRef"

    foreach ($item in $ready | Sort-Object { $_.content.number }) {
        $w = New-WorkItem $item $changeNames
        if (-not $w) {
            Write-Event INFO "#$($item.content.number) $($item.content.title): no OpenSpec change referenced, skipped"
            continue
        }
        $work += $w
        Write-Event SETUP "#$($w.Number) $($w.Title) -> $($w.Changes -join ', ')"
    }

    if ($work.Count -eq 0) {
        Write-Event FINISH "Nothing to do: no Ready issue refers to an OpenSpec change."
        Exit-Session $true
    }
    if ($DryRun) {
        Write-Event FINISH "Dry run: $($work.Count) issue(s) would be implemented. Nothing was created."
        exit 0
    }
}

# --- resume: the earlier session's worktree, branch, PR and unfinished issues -------------------

if ($Resume) {
    $session = $Resume.Trim() -replace '^(autocoder/)?session-', ''
    if ($session -notmatch '^[a-z0-9]+$') {
        Write-Event ERROR "'$Resume' is not a session name. Use for example: --resume session-quyh"; exit 1
    }
    $branch    = "autocoder/session-$session"
    $remoteRef = "origin/$branch"
    $worktree  = Join-Path $RepoRoot "worktrees/autocoder/session-$session"

    & git -C $RepoRoot rev-parse --verify --quiet "refs/remotes/$remoteRef" *> $null
    if ($LASTEXITCODE -ne 0) { Write-Event ERROR "Branch $branch does not exist on origin."; exit 1 }

    $prs  = @(Invoke-Native gh pr list --repo $Repo --head $branch --state all --json 'number,url,state,isDraft' |
        ConvertFrom-Json)
    $open = $prs | Where-Object { $_.state -eq 'OPEN' } | Select-Object -First 1
    if (-not $open) {
        $why = if ($prs.Count) { "its PR #$($prs[0].number) is $($prs[0].state.ToLower())" } else { 'it has no PR' }
        Write-Event ERROR "Session $session cannot be resumed: $why."; exit 1
    }
    $prUrl    = $open.url
    $prNumber = "$($open.number)"
    Write-Event SETUP "Resuming session $session on $branch, PR #$prNumber ($(if ($open.isDraft) { 'draft' } else { 'ready for review' }))"

    # The session's issues are listed in its start commit; the PR body is the fallback.
    $startMsg = & git -C $RepoRoot log -1 --format=%B --fixed-strings --grep "Start auto-coder session $session" $remoteRef 2>$null
    $numbers  = @([regex]::Matches(($startMsg -join "`n"), '(?m)^- #(\d+) ') | ForEach-Object { [int]$_.Groups[1].Value })
    if ($numbers.Count -eq 0) {
        $prBodyNow = Invoke-Native gh pr view $prNumber --repo $Repo --json body --jq .body
        $numbers   = @([regex]::Matches($prBodyNow, '(?i)Refs #(\d+)') | ForEach-Object { [int]$_.Groups[1].Value })
    }
    $numbers = @($numbers | Sort-Object -Unique)
    if ($numbers.Count -eq 0) { Write-Event ERROR "Could not find the issues of session $session."; exit 1 }

    # Changes as they are on the session's branch: that is where the tasks are being ticked.
    $changeNames = Get-ChangeNames $remoteRef
    foreach ($n in $numbers) {
        $item = $items | Where-Object { [int]$_.content.number -eq $n } | Select-Object -First 1
        if (-not $item) { Write-Event INFO "#${n}: not on project #$ProjectNumber any more, skipped"; continue }
        if ($item.status -in 'In review', 'Done') {
            Write-Event INFO "#$n $($item.content.title): already $($item.status), skipped"; continue
        }
        $w = New-WorkItem $item $changeNames
        if (-not $w) { Write-Event INFO "#$n $($item.content.title): no open OpenSpec change on $branch, skipped"; continue }
        $work += $w
        Write-Event SETUP "#$n $($w.Title) [$($w.Lane)] -> $($w.Changes -join ', ')"
    }

    if ($work.Count -eq 0) {
        Write-Event FINISH "Nothing left to resume: every issue of session $session is In review or Done. PR: $prUrl"
        Exit-Session (-not $open.isDraft)
    }
    if ($DryRun) {
        Write-Event FINISH "Dry run: $($work.Count) issue(s) would be resumed in $worktree. Nothing was changed."
        exit 0
    }

    # Bring the worktree back, or make sure it matches the pushed branch.
    if (-not (Test-Path (Join-Path $worktree '.git'))) {
        Invoke-Native git -C $RepoRoot worktree prune | Out-Null
        New-Item -ItemType Directory -Force (Split-Path $worktree) | Out-Null
        & git -C $RepoRoot show-ref --verify --quiet "refs/heads/$branch"
        if ($LASTEXITCODE -eq 0) {
            Invoke-Native git -C $RepoRoot worktree add $worktree $branch | Out-Null
        } else {
            Invoke-Native git -C $RepoRoot worktree add --track -b $branch $worktree $remoteRef | Out-Null
        }
        Write-Event SETUP "Worktree recreated at $worktree"
    }
    $current = (Invoke-Native git -C $worktree rev-parse --abbrev-ref HEAD).Trim()
    if ($current -ne $branch) {
        Write-Event ERROR "$worktree is on '$current', not on $branch. Check it out by hand, then resume."; exit 1
    }
    $counts = (Invoke-Native git -C $worktree rev-list --left-right --count "$branch...$remoteRef").Trim() -split '\s+'
    $ahead, $behind = [int]$counts[0], [int]$counts[1]
    if ($ahead -gt 0 -and $behind -gt 0) {
        Write-Event ERROR "$branch and $remoteRef have diverged ($ahead ahead, $behind behind). Sort it out by hand, then resume."; exit 1
    } elseif ($behind -gt 0) {
        Invoke-Native git -C $worktree merge --ff-only $remoteRef | Out-Null
        Write-Event SETUP "Fast-forwarded $branch by $behind commit(s) from origin"
    } elseif ($ahead -gt 0) {
        Invoke-Native git -C $worktree push origin $branch | Out-Null
        Write-Event PUSH "${branch}: pushed $ahead commit(s) the earlier session had not pushed"
    }
    $dirty = @(& git -C $worktree status --porcelain 2>$null | Where-Object { $_ })
    if ($dirty.Count) { Write-Event INFO "$($dirty.Count) uncommitted change(s) left in the worktree; Claude will look at them first." }
    & git -C $worktree branch --set-upstream-to $remoteRef *> $null
}

# --- new session: worktree, branch and draft PR ------------------------------------------------

if (-not $Resume) {
do {
    $session = -join (1..4 | ForEach-Object { [char](Get-Random -Minimum 97 -Maximum 123) })
    $branch  = "autocoder/session-$session"
    & git -C $RepoRoot show-ref --verify --quiet "refs/heads/$branch"; $local = ($LASTEXITCODE -eq 0)
    $remote = [bool](& git -C $RepoRoot ls-remote --heads origin $branch)
} while ($local -or $remote)

$worktree = Join-Path $RepoRoot "worktrees/autocoder/session-$session"
New-Item -ItemType Directory -Force (Split-Path $worktree) | Out-Null
Invoke-Native git -C $RepoRoot worktree add --no-track -b $branch $worktree $BaseRef | Out-Null
Write-Event SETUP "Worktree $worktree on branch $branch (from $BaseRef)"

$issueList = ($work | ForEach-Object { "- #$($_.Number) $($_.Title) ($($_.Changes -join ', '))" }) -join "`n"

# GitHub refuses a PR without commits, so the session starts with an empty one.
Invoke-Native git -C $worktree commit --allow-empty -m "Start auto-coder session $session`n`n$issueList" | Out-Null
Invoke-Native git -C $worktree push -u origin $branch | Out-Null
Write-Event PUSH "$branch pushed"

$prBody = @"
Unattended auto-coder session ``$session``. Work in progress: this PR stays a draft until every issue below is in **In review**.

$(($work | ForEach-Object { "- [ ] Refs #$($_.Number) $($_.Title) (``$($_.Changes -join '``, ``')``)" }) -join "`n")

🤖 Generated with [Claude Code](https://claude.com/claude-code)
"@
$prUrl = (Invoke-Native gh pr create --repo $Repo --base $BaseBranch --head $branch --draft `
    --title "Auto-coder session ${session}: $($work.Count) change(s)" --body $prBody).Trim().Split("`n")[-1]
$prNumber = ($prUrl -split '/')[-1]
Write-Event PR "Draft PR #$prNumber created: $prUrl"
}

# --- prompt ------------------------------------------------------------------------------------

$issuesMd = ($work | ForEach-Object {
    $p = if ($_.Priority) { $_.Priority } else { '-' }
    $s = if ($_.Size)     { $_.Size }     else { '-' }
    $lane = if ($Resume) { " - lane $($_.Lane)" } else { '' }
    "- #$($_.Number) **$($_.Title)** - change(s): ``$($_.Changes -join '``, ``')`` - priority $p, size $s$lane - $($_.Url)"
}) -join "`n"

if ($Resume) {
    $issuesIntro = "These issues of the earlier session are not finished yet (they are not in ``In review`` or ``Done``). Their OpenSpec changes are on ``$branch``:"
    $resumeMd = (Get-Content (Join-Path $ScriptDir 'resume.md') -Raw -Encoding utf8)
} else {
    $issuesIntro = 'These issues are in the `Ready` lane and refer to OpenSpec changes that exist on `development`:'
    $resumeMd = ''
}

$prompt = (Get-Content (Join-Path $ScriptDir 'prompt.md') -Raw -Encoding utf8).
    Replace('{{RESUME}}', $resumeMd).Replace('{{ISSUES_INTRO}}', $issuesIntro).
    Replace('{{SESSION}}', $session).Replace('{{WORKTREE}}', $worktree).Replace('{{BRANCH}}', $branch).
    Replace('{{PR_URL}}', $prUrl).Replace('{{PR_NUMBER}}', $prNumber).Replace('{{MOVE_SCRIPT}}', $MoveScript).
    Replace('{{REPO_ROOT}}', $RepoRoot).Replace('{{ISSUES}}', $issuesMd).Replace('{{BUDGET}}', "$MaxBudgetUsd")

# --- run Claude --------------------------------------------------------------------------------

# Broad permissions so the session never stalls: file edits, any shell command, skills, subagents
# and web lookups. Destructive git/GitHub operations and every way of asking a human are denied.
$allowed = @(
    'Read', 'Edit', 'Write', 'Glob', 'Grep', 'NotebookEdit', 'TodoWrite', 'Skill', 'Agent',
    'Bash', 'PowerShell', 'WebFetch', 'WebSearch', 'ToolSearch'
)
$deniedCommands = @(
    'git push --force*', 'git push -f*', 'git push * --force*', 'git push * -f*', 'git push *+*',
    'git push origin main*', 'git push origin development*', 'git push * --delete*',
    'git reset --hard*', 'git rebase*', 'git commit --amend*', 'git filter-branch*',
    'git branch -D*', 'git branch -d*', 'git worktree remove*', 'git clean*',
    'gh pr merge*', 'gh pr close*', 'gh issue close*', 'gh issue delete*', 'gh repo*',
    'gh project delete*', 'gh project item-delete*', 'gh api *DELETE*', 'rm -rf /*', 'rm -rf ~*'
)
# Monitor is denied too: in a headless run, a turn that ends while it watches a background job ends
# the session, and the job is killed about ten minutes later (session qfvj, December 2026).
$disallowed = @('AskUserQuestion', 'EnterPlanMode', 'ExitPlanMode', 'EnterWorktree', 'ExitWorktree',
    'CronCreate', 'ScheduleWakeup', 'RemoteTrigger', 'PushNotification', 'Monitor') +
    ($deniedCommands | ForEach-Object { "Bash($_)"; "PowerShell($_)" })

$claudeArgs = @(
    '-p', '--output-format', 'stream-json', '--verbose',
    '--permission-mode', 'acceptEdits',
    '--max-budget-usd', "$MaxBudgetUsd",
    '--add-dir', $ScriptDir,
    '--allowedTools') + $allowed + @('--disallowedTools') + $disallowed
if ($Model) { $claudeArgs += @('--model', $Model) }

New-Item -ItemType Directory -Force $LogDir | Out-Null
$logFile = Join-Path $LogDir "session-$session.jsonl"
$log = [System.IO.StreamWriter]::new($logFile, $true, $utf8)
$log.AutoFlush = $true

$runKind = if ($Resume) { 'Resuming' } else { 'Starting' }
Write-Event SETUP "$runKind Claude (budget `$$MaxBudgetUsd, unattended). Full log: $logFile"

# Commits, pushes and lane moves are reported by the runner itself, not left to Claude: Claude
# often skips its [autocoder] lines, and subagents (which do most of the commits in long
# sessions) never see the reporting rules at all. The runner watches the branch instead.
$StatusPattern = '^\W*\[autocoder\]\W*\s*([A-Z]+)\s*(.*)$'
$RunnerEvents  = @('PUSH', 'LANE')   # sourced by the runner; Claude's own copies would be duplicates
$lastCommit    = (Invoke-Native git -C $worktree rev-parse "refs/heads/$branch").Trim()
$startCommit   = $lastCommit
$lastPushed    = $lastCommit
$claudeFinished = $false            # Claude printed its FINISH line
$gitClock      = [System.Diagnostics.Stopwatch]::StartNew()
$moveCalls     = @{}                 # tool_use id of every move-issue.ps1 call

function Show-GitProgress {
    $savedExit = $global:LASTEXITCODE
    try {
        $head = & git -C $worktree rev-parse --verify --quiet "refs/heads/$branch" 2>$null
        if ($LASTEXITCODE -eq 0 -and $head -and $head -ne $script:lastCommit) {
            foreach ($c in @(& git -C $worktree log --reverse --format='%h %s' "$($script:lastCommit)..$head" 2>$null)) {
                if ($c) { Write-Event COMMIT $c }
            }
            $script:lastCommit = $head
        }
        $pushed = & git -C $worktree rev-parse --verify --quiet "refs/remotes/origin/$branch" 2>$null
        if ($LASTEXITCODE -eq 0 -and $pushed -and $pushed -ne $script:lastPushed) {
            Write-Event PUSH "$branch @ $($pushed.Substring(0, 7))"
            $script:lastPushed = $pushed
        }
    } catch {
        # Progress reporting must never stop the session.
    } finally {
        $global:LASTEXITCODE = $savedExit
    }
}

$result = $null
Push-Location $worktree
try {
    $prompt | & claude @claudeArgs | ForEach-Object {
        $line = [string]$_
        $log.WriteLine($line)
        if ($gitClock.Elapsed.TotalSeconds -ge 10) { Show-GitProgress; $gitClock.Restart() }
        try { $msg = $line | ConvertFrom-Json -ErrorAction Stop } catch { return }

        if ($msg.type -eq 'assistant') {
            foreach ($block in @($msg.message.content)) {
                if ($block.type -eq 'text') {
                    foreach ($l in ($block.text -split "`r?`n")) {
                        if ($l -match $StatusPattern -and $Matches[1].ToUpper() -notin $RunnerEvents) {
                            # Only the main agent's FINISH counts, not a subagent's.
                            if ($Matches[1].ToUpper() -eq 'FINISH' -and -not $msg.parent_tool_use_id) { $claudeFinished = $true }
                            Write-Event $Matches[1].ToUpper() $Matches[2].Trim()
                        }
                    }
                } elseif ($block.type -eq 'tool_use') {
                    if ($block.name -in 'Agent', 'Task') {
                        Write-Event AGENT "Subagent started: $($block.input.description)"
                    } elseif ("$($block.input.command)" -like '*move-issue*') {
                        $moveCalls[$block.id] = $true
                    }
                }
                if ($ShowTools -and $block.type -eq 'tool_use') {
                    $detail = if ($block.input.command) { $block.input.command }
                              elseif ($block.input.file_path) { $block.input.file_path }
                              elseif ($block.input.skill) { $block.input.skill } else { '' }
                    $detail = ($detail -split "`n")[0]
                    if ($detail.Length -gt 140) { $detail = $detail.Substring(0, 140) + '...' }
                    Write-Host "         $($block.name) $detail" -ForegroundColor DarkGray
                }
            }
        } elseif ($msg.type -eq 'user' -and $moveCalls.Count -gt 0) {
            # move-issue.ps1 prints its own [autocoder] LANE line; show it from the tool result.
            foreach ($block in @($msg.message.content)) {
                if ($block.type -ne 'tool_result' -or -not $moveCalls.ContainsKey($block.tool_use_id)) { continue }
                $moveCalls.Remove($block.tool_use_id)
                $text = if ($block.content -is [string]) { $block.content }
                        else { (@($block.content) | ForEach-Object { $_.text }) -join "`n" }
                foreach ($l in ($text -split "`r?`n")) {
                    if ($l -match $StatusPattern) { Write-Event $Matches[1].ToUpper() $Matches[2].Trim() }
                }
            }
        } elseif ($msg.type -eq 'result') {
            $result = $msg
        }
    }
    $claudeExit = $LASTEXITCODE
    Show-GitProgress
} finally {
    Pop-Location
    $log.Dispose()
}

# --- summary -----------------------------------------------------------------------------------

if ($result) {
    $minutes = [math]::Round($result.duration_ms / 60000, 1)
    Write-Event COST ("`${0:N2} of `${1} spent, {2} turns, {3} min ({4})" -f $result.total_cost_usd, $MaxBudgetUsd, $result.num_turns, $minutes, $result.subtype)
    if ($result.subtype -like '*budget*') { Write-Event ERROR "Budget exhausted: the session stopped before it finished." }
    elseif ($result.is_error)            { Write-Event ERROR "Claude ended with an error: $($result.subtype)" }
} else {
    Write-Event ERROR "Claude exited ($claudeExit) without a result. See $logFile"
}

try {
    $pr = Invoke-Native gh pr view $prNumber --repo $Repo --json 'isDraft,state,url' | ConvertFrom-Json
    $state = if ($pr.isDraft) { 'still a draft' } else { "open for review ($($pr.state))" }
    Write-Event PR "#$prNumber is $state`: $($pr.url)"
} catch {
    Write-Event ERROR "Could not read PR #${prNumber}: $_"
}

Write-Event FINISH "Session $session ended. Worktree: $worktree"

# Success: Claude finished without an error and the PR is open for review, meaning every issue
# reached In review. A draft PR (blocked issues, budget exhausted, ...) is not a success.
$success = $result -and -not $result.is_error -and $claudeExit -eq 0 -and $pr -and -not $pr.isDraft

# --- automatic resume --------------------------------------------------------------------------

# Claude sometimes ends its turn while a subagent or test run is still going ("I'll wait for it").
# Headless, that ends the session with issues untouched. Resume it, with what is left of the budget,
# when the run ended without an error before Claude printed FINISH, the PR is still an open draft,
# the run made progress (new commits), and the resume limit is not reached.
if (-not $success) {
    $spent     = if ($result) { [decimal]$result.total_cost_usd } else { $MaxBudgetUsd }
    $remaining = [math]::Floor($MaxBudgetUsd - $spent)
    $madeProgress = $lastCommit -ne $startCommit
    $why = if (-not $result -or $result.is_error -or $claudeExit -ne 0) { 'Claude ended with an error' }
           elseif ($claudeFinished)                  { 'Claude finished the session (FINISH)' }
           elseif (-not $pr -or $pr.state -ne 'OPEN' -or -not $pr.isDraft) { 'the PR is not an open draft' }
           elseif (-not $madeProgress)               { 'the run made no new commits' }
           elseif ($remaining -lt 10)                { "only `$$remaining of the budget is left" }
           elseif ($AutoResumeCount -ge $MaxAutoResumes) { "the limit of $MaxAutoResumes automatic resume(s) is reached" }
           else { $null }

    if ($why) {
        Write-Event INFO "No automatic resume: $why."
    } else {
        $next = $AutoResumeCount + 1
        Write-Event SETUP "Claude stopped before it finished. Automatic resume $next of $MaxAutoResumes with the `$$remaining budget that is left."
        $resumeArgs = @('-NoLogo', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath,
            '-Resume', $session, '-MaxBudgetUsd', "$remaining",
            '-MaxAutoResumes', "$MaxAutoResumes", '-AutoResumeCount', "$next")
        if ($ShowTools) { $resumeArgs += '-ShowTools' }
        if ($Shutdown)  { $resumeArgs += '-Shutdown' }
        if ($Model)     { $resumeArgs += @('-Model', $Model) }
        & pwsh @resumeArgs
        exit $LASTEXITCODE
    }
}

Exit-Session $success
