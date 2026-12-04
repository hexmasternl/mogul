# Auto-coder

`claude.cmd` has Claude Code implement, **unattended**, every OpenSpec change that is linked to an issue in the
**Ready** lane of GitHub project #6.

```
auto-coder\claude.cmd            run a session
auto-coder\claude.cmd -DryRun    only list the Ready issues and the changes they refer to
auto-coder\claude.cmd -ShowTools also print every tool call
auto-coder\claude.cmd -Model opus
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
   - commits and pushes after every task in `tasks.md`,
   - moves the issue to **In review** when the change is complete, then starts on the next issue,
   - marks the PR **ready for review** once every issue is in **In review**. If an issue is blocked, the PR stays
     a draft and the issue gets a comment that explains the problem.
4. Lines starting with `[autocoder]` are shown in the terminal: plan, start, PR updates, blocked issues, and at the
   end the cost. Commits, pushes, lane moves and subagent starts are reported by the runner itself: it watches the
   branch (every 10 seconds while Claude streams) and the lane helper's output, so these show up even when the work
   runs in a subagent or Claude forgets to report it. The full stream is saved in
   `auto-coder/logs/session-xxxx.jsonl`.

## Limits

- Budget: **$100** per session (`--max-budget-usd`). A session that runs out stops partway through a step.
  Everything that was pushed is kept.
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
