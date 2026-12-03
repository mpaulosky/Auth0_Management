# Repo skills

Claude Code loads each folder here as a skill for this repo: `<name>/SKILL.md`, with `name` and `description` front
matter.

Put a skill here only when it's about this repo: its architecture, its review standards, its release quirks. Skills that
apply to every repo, such as `repo-ci-baseline`, live in the personal `~/.claude/skills/` instead, so there's one copy
to keep current.

`pre-push-review` is this repo's own adaptation of the Baseline's review skill, with no ledger, gate or Sandcastle
(decisions 3df25820 and Q96 3). Edit it here.

A `gh` command in a skill must be told its repository on its own line, and the gate's `check_gh_repo.cs` checks it. The
line must be copy-pasteable, so a placeholder such as `--repo <owner>/<repo>` is refused: write the real `owner/repo`.
