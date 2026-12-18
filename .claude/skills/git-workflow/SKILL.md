---
name: git-workflow
description: Mogul's git branching, worktree, commit, push and pull-request workflow. Use before any git work in this repository, and always together with the OpenSpec skills. Proposing or archiving an OpenSpec change means committing and pushing to the development branch right away; archiving also closes the change's linked GitHub issue and moves it to Done on the mogul project board. Applying a change means a worktree and branch named after the change, a commit for every completed task, and a PR into development. Also use when the user says "commit", "push", "open a PR", "create a branch" or "create a worktree", or asks which branch to work on.
---

# Mogul git workflow

## Branches

- `main` is the release branch. Nobody works on it directly.
- `development` is the integration branch. All work happens on `development` or on a branch taken from `development`.
- Feature branches are always created from `development`, and their pull requests always target `development`, never `main`.

### Make sure `development` exists

Before any other step, check that `development` exists. If it doesn't, create it from `main`:

```bash
git fetch origin
if git ls-remote --exit-code --heads origin development >/dev/null; then
  git show-ref --verify --quiet refs/heads/development || git branch --track development origin/development
else
  git branch development origin/main
  git push -u origin development
fi
```

## Worktrees

- Every worktree lives in the `worktrees/` folder at the repository root (`worktrees/<change-name>`). Create the folder if it is missing. `worktrees/` is git-ignored.
- Use one worktree per change, named after the change.
- `main` and `development` never get a worktree of their own. They are always checked out in the default repository folder (the repository root). Never run `git worktree add` for `main` or `development`.
- Each worktree has its own Unity `game/Library`. Seed it from the default repository folder when you create the worktree (see Apply, step 2); otherwise the first time Unity opens a worktree's `game/` folder, it imports the project from scratch.
- Test shards (`tools/unity/test.ps1 -Shards N`) mirror a worktree's project to `worktrees/.shards/<name>-<k>/`. These are plain folders, not git worktrees; delete them together with the worktree when the change is archived.

## OpenSpec changes

### Propose: commit and push to `development` right away

1. In the default repository folder, switch to `development` and update it with `git switch development` followed by `git pull --ff-only`. If there are uncommitted changes that belong to other work, stop and ask the user before you stash or move them.
2. Run the OpenSpec propose flow (the `openspec-propose` skill).
3. As soon as the proposal is complete, commit only that change's files and push:
   ```bash
   git add openspec/changes/<change-name>
   git commit -m "Propose <change-name>: <one-line summary>"
   git push origin development
   ```

### Apply: worktree, branch and PR

1. Update `development` in the default repository folder with `git fetch origin`, then `git switch development` and `git pull --ff-only`.
2. Create the worktree and the branch, both named after the change, from `development`:
   ```bash
   git worktree add -b <change-name> worktrees/<change-name> development
   git -C worktrees/<change-name> push -u origin <change-name>
   ```
   If the branch or worktree already exists because work is being resumed, reuse it. Don't create a second one.

   Then seed the new worktree's Unity `Library/` from the default repository folder, so Unity doesn't import the whole project from scratch (a copy takes seconds; a fresh import takes many minutes). Do this before the first Unity run in the worktree, while no Unity instance has either project open:
   ```powershell
   robocopy game\Library worktrees\<change-name>\game\Library /E /NFL /NDL /NJH /NP /MT:16
   ```
   (robocopy exit codes below 8 mean success.) Compile with `tools/unity/compile.ps1` and run tests with `tools/unity/test.ps1`, as described in `docs/engine.md` §11.
3. Do all of the implementation inside `worktrees/<change-name>`. That covers file edits, builds, tests and git commands. Use absolute paths under the worktree, or `git -C worktrees/<change-name> ...`. Never edit the change's files in the default repository folder.
4. Apply the tasks with the `openspec-apply-change` skill, committing as described under [Commits during implementation](#commits-during-implementation).
5. When all tasks are done, push and open a PR into `development`:
   ```bash
   git -C worktrees/<change-name> push
   gh pr create --repo hexmasternl/mogul --base development --head <change-name> \
     --title "<change-name>: <summary>" --body "<what changed, tasks done, how it was verified>"
   ```
   Never merge the PR yourself.

### Archive: commit and push to `development` right away

Archive only after the change's PR has been merged into `development`.

1. In the default repository folder, update `development` with `git switch development` and `git pull --ff-only`.
2. Run the OpenSpec archive flow (the `openspec-archive-change` skill).
3. Commit the archive move and the updated specs right away, then push:
   ```bash
   git add openspec
   git commit -m "Archive <change-name>"
   git push origin development
   ```
4. Close the linked GitHub issue. A change refers to its issue on the first line of `proposal.md`, as `> GitHub issue: [#N ...](https://github.com/hexmasternl/mogul/issues/N)`; look for an `issues/N` link anywhere in the proposal if it isn't on the first line. If there is a link, do this right after the push, without asking:
   ```bash
   gh issue close N --repo hexmasternl/mogul --reason completed \
     --comment "Archived to \`openspec/changes/archive/<archive-folder>\` in <commit-sha> on \`development\`."
   ```
   Skip this step if the change refers to no issue, or if the issue is already closed.
5. If the issue is on the **mogul** project board (GitHub project #6 of `hexmasternl`), set its Status to **Done**:
   ```bash
   PROJECT_ID=$(gh project view 6 --owner hexmasternl --format json --jq .id)
   STATUS=$(gh project field-list 6 --owner hexmasternl --format json --jq '.fields[] | select(.name=="Status")')
   FIELD_ID=$(jq -r .id <<<"$STATUS")
   DONE_ID=$(jq -r '.options[] | select(.name=="Done") | .id' <<<"$STATUS")
   ITEM_ID=$(gh project item-list 6 --owner hexmasternl --limit 1000 --format json \
     --jq ".items[] | select(.content.number==N) | .id")
   [ -n "$ITEM_ID" ] && gh project item-edit --id "$ITEM_ID" --project-id "$PROJECT_ID" \
     --field-id "$FIELD_ID" --single-select-option-id "$DONE_ID"
   ```
   If the issue isn't on the board, leave it off the board. When several changes are archived together, close each one's issue and move each card.
6. Clean up the merged change's worktree and branch:
   ```bash
   git worktree remove worktrees/<change-name>
   git branch -d <change-name>
   rm -rf worktrees/.shards/<change-name>-*   # test shard mirrors, if any
   ```
   `git worktree remove` refuses a worktree with untracked files; the generated `game/*.sln`/`*.csproj` and `game/Library` are ignored, so they don't block it.

## Commits during implementation

- Commit very frequently: after every coherent step that builds and leaves the tree in a working state, not just at the end.
- Make at least one commit per completed task. Tick the task in `tasks.md` within that same commit.
- Push after every commit, so the remote branch always shows the progress.
- Write commit messages in the imperative mood and end them with the task reference, for example `Add HudFormat for Taler and temperature (game-player-hud 1.2)`.
- Stage specific paths rather than running `git add -A` blindly. Never commit secrets, Unity `Library/`/`Temp/` output or `Builds/`.
- Never rewrite published history. Don't force-push, and don't amend commits that have already been pushed.

## Work outside OpenSpec

- For small fixes or chores, commit on `development` in the default repository folder, or on a short-lived branch from `development` with a PR into `development`, whichever suits the size of the change.
- For larger pieces of work that aren't OpenSpec changes, follow the same pattern as apply: one worktree and branch named after the work, and a PR into `development`.
