# Auto-coder

`claude.cmd` has Claude Code implement, **unattended**, every OpenSpec change that is linked to an issue in the
**Ready** lane of GitHub project #6.

```
auto-coder\claude.cmd            run a session
auto-coder\claude.cmd -DryRun    only list the Ready issues and the changes they refer to
auto-coder\claude.cmd -ShowTools also print every tool call
auto-coder\claude.cmd -Model opus
auto-coder\claude.cmd --resume session-quyh   continue an earlier session that did not finish
```

Requires `git`, `gh` (logged in, with the `project` scope), `claude` and PowerShell 7 (`pwsh`).

## What a session does

1. Looks up the issues in the **Ready** lane. An issue counts when its title or body names a change folder in
   `openspec/changes/` on `development`. Other issues are skipped and stay where they are.
2. If no issue qualifies, it stops. Otherwise it creates the worktree `worktrees/autocoder/session-xxxx` and the
   branch `autocoder/session-xxxx` from `origin/development`, pushes an empty start commit and opens a **draft PR**
   into `development`.
3. Claude runs headless in that worktree with `prompt.md`. It:
   - decides the order of the changes,
   - moves each issue to **In progress** when it starts on it (`move-issue.ps1`),
   - commits and pushes after every task in `tasks.md`, verifying it with the fast edit-mode unit tests only
     (compile + every test outside the `Slow`, `Balance` and `PlayTest` categories),
   - moves the issue to **In review** when the change is complete, then starts on the next issue,
   - once every issue is in **In review** (or blocked), runs the whole suite in one go: all edit-mode tests and all
     play-mode tests (build flows, integration, smoke). It fixes failures, and moves an issue it cannot fix back to
     **In progress**,
   - marks the PR **ready for review** once every issue is in **In review**. If an issue is blocked, the PR stays
     a draft and the issue gets a comment that explains the problem.
4. Lines starting with `[autocoder]` are shown in the terminal: plan, start, PR updates, blocked issues, and at the
   end the cost. Commits, pushes, lane moves and subagent starts are reported by the runner itself: it watches the
   branch (every 10 seconds while Claude streams) and the lane helper's output, so these show up even when the work
   runs in a subagent or Claude forgets to report it. The full stream is saved in
   `auto-coder/logs/session-xxxx.jsonl`.

## `--resume`

`--resume session-xxxx` (or just `xxxx`) continues a session that stopped before every issue reached **In review**,
for example because its budget ran out. It:

1. Finds the session's branch on origin and its **open** PR. A merged or closed PR can't be resumed.
2. Takes the issues listed in the session's start commit (the PR's `Refs #n` lines if that fails) and keeps
   those that are not yet in **In review** or **Done**. If none are left, it stops.
3. Reuses the worktree `worktrees/autocoder/session-xxxx`, or recreates it from the branch if it was removed.
   It fast-forwards a worktree that is behind origin and pushes commits that were never pushed. It stops if the
   two have diverged or the worktree is on another branch.
4. Starts a **new** Claude run with a fresh budget. It does not reload the old conversation, which would be
   large and expensive. The prompt gets the extra section in `resume.md`: start at the first unticked task, read
   the issue comments and PR description for what was partly done or blocked, and leave Unity's import noise out
   of the commits. The log is appended to the same `logs/session-xxxx.jsonl`.

`-DryRun --resume session-xxxx` shows which issues would be resumed without changing anything.

## Automatic resume

A headless run is a single turn: if Claude replies without a tool call ("I'll wait for the subagent"), the session
ends, and any subagent or test run still going in the background is stopped about ten minutes later. `prompt.md`
forbids this (foreground subagents and Unity runs only, never end the turn while something runs), and `Monitor` is
denied. As a safety net, the runner resumes the session by itself when a run:

- ended without an error and without Claude's `FINISH` line,
- left the PR an open draft,
- made new commits (so a run that gets nowhere is not repeated),
- and left at least $10 of the budget.

The resumed run gets what is left of the budget, so the whole chain stays within `-MaxBudgetUsd`. At most
`-MaxAutoResumes` (default 3) automatic resumes follow one another; `-MaxAutoResumes 0` turns this off. A session that
finished with blocked issues is not resumed automatically: use `--resume` after looking at the blocker.

## Limits

- Budget: **$150** per run, shared with its automatic resumes (`--max-budget-usd`, `-MaxBudgetUsd` to change it). A run that runs out stops
  partway through a step. Everything that was pushed is kept, and `--resume` continues from there.
- Permissions: Claude may edit files, run any shell command, and use skills, subagents and web lookups. It can't
  ask questions, force-push, reset, rebase, amend, delete branches or worktrees, merge or close PRs, close issues,
  or push to `main` or `development`. These are deny rules matched against the command text. They are a safety
  net, not a sandbox.
- The worktree is left in place after the session so it can be reviewed. Remove it after the PR is merged
  (see the git-workflow skill).

## `--shutdown`

With `--shutdown` the runner runs `shutdown -s -t 60` when the session **succeeds**. A session succeeds when
Claude finished without an error and the PR was marked ready for review, so every issue reached **In review**.
A run that finds nothing to do also counts as a success. A failed or blocked session, an exhausted budget,
a draft PR, or a crash of the runner leaves the computer on. A dry run never shuts it down. To cancel the
shutdown within the 60 seconds, run `shutdown -a`.
