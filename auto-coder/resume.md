
## This session resumes earlier work

Session {{SESSION}} ran before and stopped before it finished: it ran out of budget, an issue was blocked,
or the run was interrupted. You are a new run of the same session with a fresh budget. Everything the
earlier run pushed is on `{{BRANCH}}` and in PR #{{PR_NUMBER}}. Continue where it stopped; do not start over.

Before you plan:

- **Look at the worktree.** Run `git status` and `git log --oneline origin/development..HEAD`. Uncommitted
  changes may be left over from the interrupted run. Finish and commit those that belong to a task. Files that
  Unity rewrote on import (`.meta` files, project settings) without a task behind them are not your work:
  leave them out of your commits. Never use `git reset --hard`, `git clean` or `git checkout .`.
- **Find out what was done.** Ticked tasks in each change's `tasks.md` are done: do not redo them. Read the
  issue comments (`gh issue view <n> --repo hexmasternl/mogul --comments`) and the PR description
  (`gh pr view {{PR_NUMBER}} --repo hexmasternl/mogul`): the earlier run wrote down there what it finished, what is
  partly done (a task marked "partial" or with a note in `tasks.md`), what blocked it and which simplifications
  it made. Start each change at its first unticked task, and finish partly done tasks first.
- **Blocked issues.** An issue the earlier run reported as blocked because the budget ran out is simply
  unfinished: carry on with it. If it was blocked for another reason, try again with that reason in mind; if
  the same blocker still stands, report `BLOCKED` again and explain it on the issue.
- **Lanes.** Issues already in `In progress` stay there; you do not need to move them again. Issues the
  earlier run already moved to `In review` are not listed below and are done: do not change them.
- **The PR description** already lists every issue of the session. Update it as you go, and keep the entries
  of the issues that were finished earlier.
- **Tests.** Run unit tests only while you implement. The final full test run (workflow step 4) runs once,
  after every issue below is in `In review` or reported `BLOCKED`, even if the earlier run had started it.
- **Plan** only the issues listed below, in a sensible order (partly done issues first, unless another issue
  must come before them), and report it with one `PLAN` line.

