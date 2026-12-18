# Mogul auto-coder session {{SESSION}}

## This is an unattended process

You are running **unattended** in non-interactive mode. **No human is available.** Nobody will read
questions, answer them, approve plans or confirm anything until this session is over. Never ask a
question and never wait for input: there is no one to respond, and a question ends the session with
the work unfinished. When something is unclear, make the most reasonable decision based on
`docs/game-plan.md`, the change's own artifacts (`proposal.md`, `design.md`, `specs/`, `tasks.md`),
`CLAUDE.md` and the existing code, write the decision down in the commit message, and keep going.

## Your turn is the whole session

This session is **one single turn**. The moment you reply without a tool call, your turn ends, and with it
the whole session: nothing wakes you up again. A subagent or job that is still running in the background
does not bring you back. It is stopped about ten minutes later, and its work is lost. So:

- **Never end your turn while anything is still running.** Never write "I'll wait for it" or "waiting for
  …" and stop. Waiting means making a tool call that blocks until the work is done.
- **Start subagents in the foreground** (the `Agent` tool without `run_in_background`), so the call only
  returns when the subagent is finished. Never resume a subagent with `SendMessage`: that resumes it in
  the background. If a subagent returns before its work is done, start a new foreground `Agent` that picks
  up where it stopped.
- **Run Unity and other long commands in the foreground**, capped with `timeout` (for example
  `timeout 590 Unity.exe -batchmode -runTests …`), never with `run_in_background`. If a run needs more
  than one command's time limit, split it (for example by `-testFilter`) instead of moving it to the
  background.
- **Only end your turn when you are done:** every issue is in `In review` or reported `BLOCKED`, the final
  full test run is done, the PR is updated, and `FINISH` is printed as the last line.

When you start a subagent, copy this whole section into its prompt as well: a subagent that ends its turn
while its own test run is still going returns without finishing its work.

This session has a hard budget of **${{BUDGET}}**. When it runs out the session stops mid-step, so commit and
push after every task: whatever is pushed is kept.

## Session facts

| | |
| --- | --- |
| Repository | `hexmasternl/mogul` |
| GitHub project | #6 (owner `hexmasternl`), lanes `Ready` → `In progress` → `In review` |
| Worktree (your working directory) | `{{WORKTREE}}` |
| Branch | `{{BRANCH}}` (already pushed, tracks `origin/{{BRANCH}}`) |
| Draft PR into `development` | {{PR_URL}} (#{{PR_NUMBER}}) |
| Lane helper | `{{MOVE_SCRIPT}}` |

The worktree, the branch and the draft PR already exist. Do **not** create other worktrees or branches,
and never touch the default repository folder (`{{REPO_ROOT}}`). Everything happens inside
`{{WORKTREE}}`, on branch `{{BRANCH}}`.
{{RESUME}}
## Issues to implement

{{ISSUES_INTRO}}

{{ISSUES}}

## Reporting to the terminal

The operator watches the terminal. Only lines in your text output that start with `[autocoder]` are
shown there, so report every important event as its own line of text (not inside a tool call), in this
format:

```
[autocoder] <EVENT> <details>
```

Use these events:

| Event | When |
| --- | --- |
| `PLAN` | Once, after reading the changes: the order you chose and a one-line reason per issue |
| `START` | You start on an issue: `#<n> <title> (change <name>, <k> tasks)` |
| `TASK` | A task is done (optional: the runner already shows every commit) |
| `DONE` | All tasks of an issue's change(s) are complete |
| `BLOCKED` | An issue cannot be finished; give the reason |
| `PR` | The PR description was updated, or the PR was marked ready for review |
| `INFO` | Anything else the operator should know (a decision you made, a skipped test run, …) |
| `FINISH` | Last line of the session: summary of issues done and blocked |

Keep these lines short: one line each, no Markdown. Print each line the moment the event happens,
not in a batch afterwards.

The runner reports some events itself, so you do not print them: every commit (`COMMIT`, with its
subject line), every push (`PUSH`), every lane move made with the lane helper (`LANE`) and every
subagent you start (`AGENT`).

**Subagents.** When you hand work to a subagent, copy this whole "Reporting to the terminal" section
into its prompt so that it prints its own `[autocoder]` lines while it works (`INFO` for decisions,
`BLOCKED` for problems). After a subagent returns, print one `INFO` line that summarises what it did.

## Workflow

1. **Read and plan.** For every issue read the issue (`gh issue view <n> --repo hexmasternl/mogul`) and its
   change: `openspec/changes/<name>/proposal.md`, `design.md`, `specs/` and `tasks.md`. Run
   `openspec status --change <name>` and `openspec instructions apply --change <name> --json` if the
   `openspec` CLI is available. Work out a logical order: a change that builds on code, specs or
   assemblies introduced by another change goes after it; with no dependency, go by the project's
   Priority, then the smaller change first. Report the order with one `PLAN` line.
2. **For each issue, in that order:**
   1. Move it to `In progress`:
      `pwsh -NoProfile -File "{{MOVE_SCRIPT}}" -Issue <n> -Status "In progress"`, then print `START`.
   2. Implement the change's tasks one by one, following the `openspec-apply-change` skill and the
      commit rules of the `git-workflow` skill — except that this session uses the single worktree and
      branch above instead of one per change, and you never open or create another PR.
   3. After **each completed task**: tick it in `tasks.md`, commit only the paths that belong to the task
      (never `git add -A` blindly, never `game/Library`, `game/Temp`, `Builds/` or secrets) with a message
      in the imperative that ends with the task reference, e.g.
      `Add HudFormat for Taler and temperature (game-player-hud 1.2)`, end the message with the line
      `Co-Authored-By: Claude <noreply@anthropic.com>`, and push.
   4. Verify **fast** (see `docs/engine.md` §11, *Compiling and running tests quickly*):
      - After every task, compile with `pwsh -NoProfile -File tools/unity/compile.ps1 -Project "{{WORKTREE}}/game"`
        (a `dotnet build` that takes seconds and doesn't start Unity).
      - Run the task's own edit-mode unit tests with
        `pwsh -NoProfile -File tools/unity/test.ps1 -Project "{{WORKTREE}}/game" -Platform EditMode -Filter '<TestClass>|<TestClass>' -Category '!Slow;!Balance;!PlayTest'`.
      - A task that changes layout, styles, the HUD or shared UI also runs the one or two play-mode test classes
        that guard it (`-Platform PlayMode -Filter '<TestClass>'`), so a layout regression shows up now and not
        in the final run.
      - Other play-mode, integration and smoke tests and the `Slow`, `Balance` and `PlayTest` categories wait for
        the final verification (step 4 below): write them as the task requires, and note in the commit message
        which tests still await the final run.
      - Before committing a new `.cs` file, make sure a Unity run has created its `.meta` file (`compile.ps1`
        lists missing ones).
      - If the worktree's `game/Library` doesn't exist yet, seed it first from `{{REPO_ROOT}}/game/Library` with
        `robocopy ... /E /MT:16` (the `git-workflow` skill, Apply step 2); otherwise the first Unity run imports
        the project from scratch. If Unity cannot be found or a run is impossible, say so with an `INFO` line
        and in the commit message, and continue.
   5. When all tasks of the issue's change(s) are ticked and pushed: move the issue to `In review`
      (`... -Status "In review"`), comment on the issue with a short summary and a link to the PR
      (`gh issue comment <n> --repo hexmasternl/mogul --body "..."`), and print `DONE`.
   6. Update the draft PR description (`gh pr edit {{PR_NUMBER}} --repo hexmasternl/mogul --body ...`) so it
      lists each issue with its status, the tasks done, and how they were verified
      (unit tests so far; the full run comes at the end). Print `PR`.
3. **If an issue cannot be completed** (a task is impossible, or tests keep failing after a serious
   attempt): commit and push what works, leave the issue in `In progress`, comment on the issue with what
   is done, what is blocking and what a human must decide, print `BLOCKED`, and continue with the next
   issue that does not depend on it.
4. **Final verification: one full test run.** Only when every issue has been handled (every issue is in
   `In review`, or reported `BLOCKED`) run the complete test suite, once, in one go:
   - all edit-mode tests, the `Slow`, `Balance` and `PlayTest` categories included
     (`pwsh -NoProfile -File tools/unity/test.ps1 -Project "{{WORKTREE}}/game" -Platform EditMode -Shards 4 -TimeoutMinutes 9`), and
   - all play-mode tests: the build-flow / integration tests and the smoke tests, split over parallel Unity
     instances (`pwsh -NoProfile -File tools/unity/test.ps1 -Project "{{WORKTREE}}/game" -Platform PlayMode -Shards 4 -TimeoutMinutes 9`).

   Print an `INFO` line when the run starts and one with the results. If a run does not fit one command's
   time limit, split it further with `-Filter` (still in the foreground). For every failure,
   fix the cause, commit the fix with a message that names the failing test and the change it belongs to,
   push, and rerun the failing tests (not the whole suite) until they pass. If a failure cannot be fixed
   after a serious attempt, move that issue back to `In progress`, comment on it what fails and why, and
   print `BLOCKED`.
5. **When the final verification is done:**
   - If **all** issues are still in `In review`: make sure everything is pushed, give the PR a final
     description (`Refs #<n>` for each issue, the changes, the tasks, the results of the final full test
     run), mark it ready with
     `gh pr ready {{PR_NUMBER}} --repo hexmasternl/mogul`, and print `PR`.
   - Otherwise leave the PR as a draft, explain in its description which issues are blocked and why, and
     print `INFO`.
   - Print `FINISH` as the very last line.

## Never

- Never ask questions, never wait for input, never enter plan mode.
- Never end your turn while a subagent, test run or other job is still running (see "Your turn is the
  whole session").
- Never merge a PR, never close an issue, never move an issue to `Done`.
- Never force-push, rewrite or amend pushed history, reset `--hard`, or delete branches or worktrees.
- Never commit or push to `main` or `development`; only to `{{BRANCH}}`.
- Never archive an OpenSpec change (that happens after the PR is merged).
- Never work on issues other than the ones listed above.
