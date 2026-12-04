# How changes reach `main`

This is the process this repo follows, and the hooks, CI and GitHub settings enforce it.
`CONTRIBUTING.md` and `CLAUDE.md` link here rather than repeat it.

## One-time setup

Switch on the repository's git hooks, once per clone:

```bash
git config core.hooksPath .github/hooks
```

## Branches and worktrees

Every change is made on its own branch, in its own **worktree** beside the clone, made when you start the work, not later. The clone itself stays on `main`, and the pre-commit hook refuses a
commit made there. For an issue, one command fetches `origin`, makes the branch and worktree from `origin/main` (or reuses the branch the issue already has, even if it was renamed), names
them from the issue, and prints the path; it needs `gh` logged in, and `GITHUB_REPOSITORY` for an `origin` that is not on github.com. Then do all the work there, and make every follow-up fix
there too, until the PR merges (a branch it makes from `origin/main` has no upstream: its first push is `git push -u origin HEAD`; one it makes from an existing `origin` branch tracks it):

```bash
wt="$(scripts/work-issue.sh 42)" && cd "$wt"   # e.g. fix/42-null-children in ../<Repo>-worktrees/fix-42-null-children
```

Start a task for an issue, by hand or as an agent, with `scripts/work-issue.sh <n>` before reading or changing any code, and work only in the folder it
prints: the pre-commit hook refuses a commit in the primary checkout.

For work without an issue, make it by hand: `git worktree add --no-track -b chore/upgrade-net10 ../<Repo>-worktrees/chore-upgrade-net10 origin/main`.
The folder is the branch name with `/` turned into `-`.

**After the PR merges**, go to the clone, on `main` with no tracked changes, and run `scripts/cleanup.sh` (`--dry-run` first to see what it would do; it still fetches and prunes the remote-tracking refs).
Untracked files on `main` (`README.badges.md`, `.squad/scratch/`), ignored ones included, are left alone and don't stop it, unless the fast-forward would overwrite one:
then a real run stops there, before it removes anything. A `--dry-run` doesn't try the fast-forward, so it doesn't see that.
It fast-forwards `main` to `origin/main`, then removes every branch named to the standard whose PR merged into `main`, with its worktree (ignored files in it go too) and its `origin` branch. It
reads the PR's state from GitHub, because a squash merge leaves nothing for `git branch --merged` to see, and counts only a PR whose head repository is the one `origin` points at (a fork's PR of the
same name doesn't count). It keeps, and says why, a branch with an open PR, an open PR based on it (a stacked PR), no PR, a commit the PR never had or one made while it ran, a branch deleted while
it ran, 100 or more PRs of that name, a PR merged into another branch, a worktree with uncommitted changes (untracked files count) or one whose folder can't be reached, a branch
a worktree is rebasing or bisecting, and keeps that local branch's `origin` copy too; a branch whose PR closed unmerged goes only with `--include-closed`. It refuses to run unless every push URL
of `origin` is its fetch URL's own text or a github.com URL for the same owner/name (an https fetch with an ssh push of one github.com repository is fine; any other host needs the same text, or
`CLEANUP_PUSH_URL_OK=1` once you have checked the push URLs; it warns about each one it lets through). It needs `gh` logged in, and `GITHUB_REPOSITORY` for an `origin` that is not on github.com.
Not being on `main` in the clone, a tracked change on `main` (staged or not), a `gh` failure, a failed fetch of `origin`, or a `main` that can't fast-forward stops it; a removal git
refuses, a branch a worktree is rebasing or bisecting (a real run only; a dry run exits 0), a check of `origin` that failed, a failed closing fetch, or a commit made (or the branch
deleted) after a branch was judged is reported (exit 1) while the rest is done. A worktree whose folder was deleted by hand has git's entry for it forgotten (a locked one is kept; a
parent folder that is missing, empty, unreadable or unsearchable may be an unmounted drive, so the branch is kept: run `git worktree prune` if you deleted it for good, then `scripts/cleanup.sh` again).

| Branch | Use |
| --- | --- |
| `feature/{issue}-{slug}` | New behaviour |
| `fix/{issue}-{slug}` | A bug fix |
| `hotfix/{issue}-{slug}` | An urgent fix |
| `chore/{slug}` | Work without an issue |

`{slug}` is lowercase letters and digits in words joined by `-` (`upgrade-net10`, `oauth2-login`). A `chore/` slug
starts with a letter, so `chore/7-cleanup` is refused. The pre-push hook refuses any other name, except a shell-safe `dependabot/*` name, which it
allows so a person can push a fix to a Dependabot PR. The required **Branch name** check allows the same names, plus any
`dependabot/*` whatever its characters on a PR `dependabot[bot]` opened, and the `docs/release-notes` and `docs/backfill-blog-posts`
branches the release workflows create. It refuses everything else, so it catches a push that skipped the hook (a Claude cloud session's
`claude/...` branch, GitHub's web editor). To fix a refused name, rename the branch on GitHub, then close and reopen the PR.

## Commits and PR titles

Commits follow [git-commit-instructions.md](../.github/instructions/git-commit-instructions.md):
`<type>(<scope>): <Summary>`, imperative, with a capital and no closing period.

The **PR title follows the same format**: it becomes the squash commit's subject on `main` and the Release's name.
The required **PR title** check enforces it on every PR but Dependabot's.

## The PR description

Use the template's headings: **Why**, **What changed** and **Verification**, and `Fixes #n` when the branch names an
issue. Write it for a reader who wasn't there.

**The description is published.** It becomes the Release's notes and the release blog post, word for word. Keep it
current: after every follow-up commit, update it so it describes the final change. The squash commit's message isn't
the description: the repository's squash setting (`COMMIT_MESSAGES`) makes it the branch's commit messages.

### Review rounds

Each PR's review history goes in a **Review rounds** section of its description, so it's in one place: what each
review found and which commit fixed it. Before any review is recorded, the section says `None yet.`, holds the table
with no rows, is a bare heading with nothing under it, or is left out. After that it's a table with a row per finding, and a row for a review that found
nothing:

```markdown
## Review rounds

| Round | Reviewer | Finding | Fix commit | Re-review |
| --- | --- | --- | --- | --- |
| 1 | Mal | REJECT at eb1de39: W6 (`backfill` after a failed `summarize`) untested | 57dff49 (Simon) | Approved at 57dff49 |
| 1 | River (security) | REJECT at eb1de39: the body named the wrong `--setting-sources` | body edit (Simon) | Approved at 57dff49 |
| 2 | Kaylee | Approved at 57dff49 (decision 565ad29b) | none | n/a |
| Final | Mal | Approved at 57dff49 (decision 1943d50d) | none | n/a |
| Final | River (security) | REJECT at 57dff49: the log echoes the token | 9c0ffee (Simon) | Approved at 9c0ffee |
| Final | Mal | Approved at 9c0ffee | none | n/a |
| Claude Review | Claude | artifact uploads lack `overwrite: true` | a7bc908 | pending |
| Claude Review (2) | Claude | an expired artifact fails a later re-run | 3edf7e4 | pending |
```

- **Round** is the review's: a number from 1 for the squad's rounds, `Final` for the final review, and `Claude Review`
  for Claude Review's, with `(2)`, `(3)` and so on for its later runs. Every finding of one review shares its round.
- **Reviewer** is who reviewed, in free text: a squad agent, with their lens if it helps (`River (security)`), or
  Claude.
- **Finding** is the finding in one line, in free text. A review that found nothing gets a row too, whose Finding says
  so, as `Approved at <SHA> (decision <id>)`. Write a `|` in it as `\|`.
- **Fix commit** is the commit that fixes it, by its short SHA (7 characters) or the full one, with who made it in
  brackets if you like (`57dff49 (Simon)`); `body edit`, with or without a name, for a finding fixed by editing the
  PR's description; or `none` for a review that found nothing, or a finding the author declined.
- **Re-review** is the re-review's result: `pending` until it's re-reviewed, then `Approved at <SHA>` or
  `Rejected at <SHA>`, where `<SHA>` is the head it judged; a rejection may say why after it. It's `n/a` for a row
  with nothing to re-review. For a declined finding, it says whether the reviewer accepted the decline.

A `Final` row approves in one of the three forms the example shows, the only ones PR Auto-Merge reads (#267): a Finding
of exactly `Approved at <SHA>` or `Approved at <SHA> (decision <id>)`, with `none` and `n/a` after it, or any Finding
with `Approved at <SHA>` as its Re-review. Nothing may follow the SHA or the decision in a clean approval's Finding;
another reviewer's verdict or an advisory goes in a row of its own. Each reviewer gets their own `Final` row, and
River's Reviewer starts with `River`, as `River (security)` does: in a row whose Reviewer starts with another name,
River's approval doesn't count.

The author updates the section with every fix push: a row for each new finding or review, and the re-review once the
fix is re-reviewed. Every row for a completed review shows its result; only the row for the review being done right
now may read `pending` (decision 57d45311).

The required **PR description** check checks the section's shape on every PR that has one: a single `## Review rounds`
heading, whose first block (up to a blank line) is `None yet.` alone or the table, with that header, its delimiter row
and 5 cells a row, each in the form above. A heading with nothing under it before the next heading or the end, or with
only the description's footer (`Generated with [Claude Code](https://claude.com/claude-code)`), is an empty section,
the same as `None yet.`. It checks the form of the Round, Fix commit and Re-review cells and that the
Reviewer and Finding aren't empty. The free text is checked only in a `Final` row: a Finding
whose first word is `approved` (any case, after any `*` or `_`), or any Finding but `pending` in a row whose Re-review is `n/a`, must be an approval in one of the
forms above, and an approving row whose Reviewer names River must start with River. So a row PR Auto-Merge won't read
fails here, not as a PR that silently doesn't merge (#267). Each cell is trimmed of the same whitespace the parser trims,
non-breaking and other Unicode spaces included. A record line (the header row, the delimiter row or a row) indented 4
columns or more, a tab reaching the next stop of 4, fails, as the parser reads it as no row. Prose may follow after a blank line, as `Fixes #n` and a footer do, but
a table row may not. Its failures name the row and the cell.

PR Auto-Merge reads only a heading that is exactly `## Review rounds` (trailing spaces or tabs allowed), so any other
heading whose text starts with `review round` fails the check, and the failure names the heading (#279). Such a
heading would otherwise leave the PR waiting with nothing saying why. The section stays optional.

What counts as a heading is GitHub's to say, so the check asks GitHub (the owner's ruling of 2026-12-04, Q21 B): it
renders the description with GitHub's Markdown API (`gh api markdown`, mode `gfm`) and reads every `<h1>` to `<h6>` of
the answer. A heading at any level, in a quote or a list item, written as a setext heading (a line of `=` or `-` under
its paragraph) or in HTML is read as the page shows it, and a heading in a code fence or in indented code is code,
not a heading, so an example in a fence passes. The owner widened the rule (decision 2026-12-04T16-11-16, item 3): a
heading's text starts with `review round` when, in any case, with its tags left out, its entities decoded and every
character but printable ASCII dropped, it is: any characters that aren't ASCII letters, then `review`, then any
characters that aren't ASCII letters or digits, then `round`, then anything. So these fail: `## Review rounds:`,
`## Review  rounds`, `### Review round 2`, `## **Review rounds**`, `## Review-rounds`, `## Review: rounds`,
`## [Review rounds]`, `## 1. Review rounds`, `## "Review rounds"`, `## Review&nbsp;rounds`, `## Review\ rounds`,
`## R&#101;view rounds` and a heading with a zero-width space in it. A heading that starts with another word
(`## Notes on review rounds`), or has a letter or a digit straight between the two (`## Reviewer roundup`,
`## Review 2 rounds`), passes, and so does a line GitHub shows as no heading (`#Review rounds`). The heading is printed
with only letters, digits, spaces and `#:.,()*_-` kept, each other character as `?`, and cut after its first 80
characters; one text is named once, and with no line number, as the answer holds none.

The section's own heading is told from the others by a mark: the check sends each line that is exactly
`## Review rounds` with a random mark and its number after it, and the lines GitHub shows as a heading must be the
lines the check reads as a section. A `## Review rounds` line GitHub doesn't show as a heading (it is inside a comment,
raw HTML or code) fails, and so does one GitHub shows where the check reads a code fence.

The limits of this: the check makes a network call, one a run for a description that has any text (the PR description
workflow passes the job's token, and the call needs no permission), and it fails closed. With no answer after 3
tries, or an answer that isn't the rendered description, the check fails and says to re-run it; it never passes on no
answer. Run locally, `check-pr-description.sh` needs `gh` signed in or `GH_TOKEN` set. Letters from another alphabet
that look like `review rounds` are not ASCII letters, so a heading written with them is not named.

A line the reader doesn't see (an HTML comment, a code fence, raw HTML such as `<pre>`, or indented code) in the
record's block, or between the heading and the block, fails the check, which reads it as a record line, and PR
Auto-Merge doesn't read that record either (#279). Put a comment after a blank line under the record.

The record stays in the merged PR's description, and the release blog post in `docs/blogs/` keeps a copy from when the
PR merged. The squash commit doesn't hold it (its message is the commit messages, as above). `.squad/decisions.md`
keeps one line per merged PR that points to its Review rounds.

## Reviewing a PR

These rules bind every squad reviewer: Mal (code), River (security), Simon (tests), Zoe (CI) and Rai when the
coordinator makes Rai a gate. They come from the owner's decisions Q90 1 and Q91 1 (2026-12-02), in
`.squad/decisions.md`. A verdict is APPROVE or REJECT; any required change makes it a REJECT.

### Claims need tests

- **Every behaviour claim needs a test that fails without it (Q90 1).** Check each behaviour claim in the PR description
  ("X and Y start the same way", "a record inside a block holds", "the step fails closed") against a test that fails
  when the claim is false. Name the mutant that shows it, run by you or cited from the author's mutant table and
  spot-checked. A claim with no such test is a REJECT, never an advisory, unless you show it's untestable and the
  description says so. This applies to every code or test PR, and to security claims above all.
- **Run your own mutants (S2).** Design at least one mutant per behaviour claim in the description, and one per caller of a
  changed helper: mutate the caller to bypass the helper. For a port, list every caller and the config behind its
  inputs. The verdict lists the mutants and what each did.
- **Label every finding fail-open or fail-closed (S3).** Bot findings too. A fail-open finding is a REJECT. Each gate
  needs a test that malformed input holds, and a test that the gate failing to run holds.
- **Bound timing tests by cost, not time (S7).** A performance test prefers an operation count through a seam, then a
  scaling check (2n over n under about 3, median of k rounds), and a wall-clock bound only with a recorded ×10 margin.

### Evidence

- **Counts name their command and SHA (S5).** Each count in a description or a verdict names the command that made it
  and the SHA it ran at. Recording files and runs are counted separately. Re-run at least one count yourself.
- **Record the PR's state and head at the start and the end (G5).** The verdict gives both, as
  `start <state> <sha>; end <state> <sha>`, so a push, a merge or a close during the review shows.
- **Re-review what a merge of `main` changed (S4 d).** After `main` is merged into the PR, re-review every file `main`
  changed that the PR touches or calls.
- **A pre-existing gap needs an issue or an escape entry (G4).** A gap the verdict finds that the PR didn't make carries an
  issue number, or becomes an entry in the escape log.

### Briefs

- **The brief names the branch prefix (S8).** A brief names `feature/`, `fix/`, `hotfix/` or `chore/`. Fix commits from a
  brief the lead wrote get a reviewer row in Review rounds.

### The escape log

An escape is a flaw found after a reviewer approved the head that holds it: by an AI reviewer (Claude Review or
Copilot), a later round, a post-merge review or production. The coordinator appends an entry to `.squad/log/escapes.md`
(the `squad_state` key `log/escapes.md`; the file is local state, not committed) with the date, the PR, every approval
it got past (reviewer and SHA), earliest first, the flaw, who found it and how, and the follow-up (Q90 1, S6). The
entry also says what would have caught it (S6). Each retro reviews the log, to see whether the rules are working.

### Final rows

Record your approval in a `Final` row in one of the forms PR Auto-Merge reads, as listed in **The team's final approval
gates the merge** under [Checks, review and merging](#checks-review-and-merging). Any other wording, such as
`APPROVE at <sha>` or a note after the SHA, isn't read as an approval, so the PR waits. River's approval goes in a
`Final` row of her own, whose Reviewer cell starts with `River`; an approval of hers written into another reviewer's
row doesn't count. This was learned on #262. The **PR description** check refuses a `Final` row PR Auto-Merge won't
read (#267), as [Review rounds](#review-rounds) says.

## PR size

Claude Review cuts a PR's diff into pieces, and one review reads at most 8 of them, in at most 4 reviews: a piece past the 32nd
is never read (decision f33e9792). The **PR size** check ([`pr-size.yml`](../.github/workflows/pr-size.yml)) cuts the diff with
Claude Review's own step, so the counts can't drift apart, and lists the count and each batch's files in its job summary. Files
Copilot code review excludes (lockfiles, SVGs, `dist/` and the like) are in no piece and don't count. It runs the base branch's
copy of [`check-pr-size.sh`](../.github/ci/check-pr-size.sh) and of Claude Review's step, so a PR can't change its own limit.

- **Target: 8 pieces at most**, what one review reads. The check passes.
- **9 to 32 pieces** passes with a warning. Say in the PR description why the change can't be smaller.
- **Over 32 pieces** fails, unless the PR has the **`size:exception`** label and the repository's owner added it; a person then
  reviews the pieces Claude Review doesn't read. The check enforces who added it: the sender of the event that adds the label,
  else the latest person to add it in the PR's timeline. Anyone else's label doesn't count, and nor does one whose adder the
  check can't read, so it fails closed.
- **Agents never add `size:exception`.** The check can only see whose account added the label, and a Claude Code session posting
  with the owner's token counts as the owner. So "only the owner adds it" still rests on this rule: a session or agent that
  thinks a PR needs the exception asks the owner, who adds the label themselves.

Split a bigger change into **related PRs in the same lane**: each one a step that builds and passes on its own, opened and merged
in order, the next started from `main` once the one before it merges. Say in each description which part it is and what follows.

## Checks, review and merging

- **Before a push**, the pre-push hook refuses a push to `main` and a branch name off the standard, and a branch that is behind
  `origin/main` (it fetches main first), because the PR couldn't merge until it's up to date: bring main in with `git merge origin/main`.
  Then it runs the steps in `.github/hooks/pre-push.d/` in order, and the first that fails stops the push: the repo's own script tests,
  the central package pins check, `.github/ci/prepare.sh`, `dotnet format`, the Release
  build with warnings as errors, the test projects CI runs, the coverage check against `.github/ci/coverage-threshold`, markdownlint,
  shellcheck, `shfmt -d`, the Node tests and yamllint. [Its README](../.github/hooks/pre-push.d/README.md) lists each
  step and the tools it needs; a missing tool fails the step with an install hint.
- **The hook's switches** are git config keys or environment variables (the variable wins). `prepush.e2e` (`PREPUSH_E2E`, on by
  default) runs the E2E test projects; off skips them, and the coverage check then only warns. `prepush.actionlint` and
  `prepush.zizmor` (`PREPUSH_ACTIONLINT`, `PREPUSH_ZIZMOR`, off by default) add actionlint and zizmor, which CI runs anyway.
  `PREPUSH_ONLY=10,30` (some steps only) and `PREPUSH_FAST=1` (no tests or coverage) are for a run by hand,
  `.github/hooks/pre-push < /dev/null`; a real push with either set is refused.
- **Merge `main` rather than rebase** a pushed branch: a rebase needs `git push --force-with-lease`, and its rebased commits are new
  to Claude Review and PR Auto-Merge (each counts as a new round to review, where a merge of `main` never does).
- **Required checks:** Build Solution, Test Suite, Hook tests, Cleanup script tests, PR watcher script tests, Auto-merge tests,
  Branch name, PR title, PR description, PR size, actionlint, zizmor, shellcheck, markdownlint and yamllint. A docs-only PR
  skips the build and tests, and so does a Dependabot GitHub Actions bump; a skipped check counts as passing. Hook tests checks
  this list against main-rules' on every PR, docs-only included (its script is in `.github/scripts`, #239). It reads the list
  only from this bullet as a reader sees it. It fails when this file holds this bullet's two label words more than once: it
  drops tags, comments, images, link targets and every mark, separator, space and line break, decodes entities and escapes,
  keeps letters and digits, and counts each place the two words meet, in a table, a heading or a sentence alike, inside a
  longer word too, and hidden in a comment or a code block. It counts in eight readings (tags, and images and link targets,
  each dropped or kept, with comments and code blocks read once generously and once strictly) and needs each to find the
  words once, in this bullet, so the label is written as plain text. It reads a lone carriage return as a line break. It
  also fails on any non-ASCII letter or mark in this file, on an entity it doesn't decode, and, naming the feature and its
  line, anywhere in the file, comments and code blocks included: on a `math`, `mermaid`, `geojson`, `topojson` or `stl`
  fence anywhere on a line, with any whitespace before the word; on a fence or comment opener after an indent, a quote or a
  list marker, or after a shown line that starts, after any indent, quote or list marker, with a left angle bracket and a
  letter, a slash, a question mark or an exclamation mark (an HTML block's start, an autolink too); on a control character other than a tab or a line break, or
  an entity for any control character; on a comment end written with an exclamation mark before the closing bracket; on
  an empty comment GitHub closes at once (a comment opener followed straight by the right angle bracket, or by one hyphen
  and it), raw or as entities, since the guard would read it as hiding the text up to the next comment end; and on a
  first line that starts with three hyphens (front matter). It also fails on TeX math (any dollar sign), a footnote (a
  bracket and caret), an image (an exclamation mark and bracket, or an `img` or `image` tag), a `pre` tag with an
  attribute, a tag that isn't a plain HTML tag or autolink (or that follows a backslash, or holds a backtick or a second
  left angle bracket), and a link target with a space or a bracket in it. Only a comment or a fenced code
  block that opens at a line's start and closes hides these last ones; inline and indented code, a comment mid-line and
  anything left open count as text a reader sees.
- **The base's checker judges the PR** (#256, decision Q91 1, G6): a check main-rules requires that judges a PR's content with
  a script from the repo runs the base commit's copy of that script, taken with `git show` into `RUNNER_TEMP`, outside the
  checkout, never the PR's copy. These are **PR description**, **PR title**, **Branch name**, the blog post step of
  **markdownlint**, the central package pins check in **Build Solution**, and the Windows path check in **Hook tests**;
  **PR size** already did. So do **Detect Changes**, whose `code=false` skips Build Solution and Test Suite, and
  **Discover Test Projects**, whose matrix is what Test Suite runs (#322): a skipped or missing required run passes, so a PR
  can't rewrite either to skip its own tests. The base's C# checkers, the pins check, the Windows path check, the change
  classifier and the test discovery, are built in `RUNNER_TEMP` from the base's files alone, with the base's `global.json`.
  A lint config is a checker too (#314): markdownlint's own lint step and **yamllint** take the base's
  `.markdownlint-cli2.jsonc` and `.yamllint.yml` the same way, and markdownlint lints a copy of the PR's Markdown files alone
  beside the base's config, as markdownlint-cli2 reads any config it finds in the folders it lints. actionlint, zizmor and
  shellcheck read a config the job writes outside the checkout (an empty one, one that changes no rule, and none with
  `--norc`), so a lint config the PR adds is never read. So a PR that changes one of those checkers, or a lint config, is
  judged by `main`'s rules and config until it merges. An inline disable comment in a file the PR changes still applies:
  it's part of the content the check judges, and a reviewer reads it in the diff. Hook tests' docs guard is the exception
  and runs the PR's copy, by Mal's ruling on #313,
  as it checks the docs against a list the ruleset mirrors and calls no API, so a PR that guts it can only let its docs
  misstate the list, while the base's copy would fail every PR that changes the list. The take step
  runs before any step that runs the PR's code, and runs git by its path. A base commit that isn't a SHA, or one git can't read
  the checker from, fails the check. On a push to `main` or a dispatch from `main`, markdownlint's and yamllint's base is the
  commit checked out; a dispatch from any other branch fails. `ci.yml` runs on PRs into any branch and not again on a retarget, so its
  base-judged checks read `main`'s copy alone: the event's base commit on a PR into `main`, `main`'s tip on anything else. The take step
  names each file it reads, so a checker that starts to include a new file needs two PRs: the first adds the file, and
  the second, once the first has merged, includes it and adds it to the take step. The
  workflow that runs the checker still comes from the PR, so a PR that edits it needs River's final review, as any change under
  `.github/workflows/` does (#320). Not yet covered: a PR into another branch, whose own workflows can pass a required check by name,
  keeps that pass when it's retargeted to `main` (#323). Build Solution's build, Test Suite and the script test suites run the PR's code on purpose, as they
  test it.
- **Copilot's review stands in for Claude's** (#217, decision Q61 a): a PR whose current head Copilot code review has
  reviewed (a review by `copilot-pull-request-reviewer[bot]` of the head commit that carries Copilot's overview) gets no
  Claude review, and Claude Review is the fallback for a head Copilot hasn't reviewed. A Copilot review of an older head
  doesn't count, a clean merge from `main` onto the commit Copilot reviewed included, and a Copilot quota or failure
  note isn't a review. Once Copilot has reviewed the head, PR Auto-Merge takes `review:claude` off; a later head Copilot
  doesn't review gets it back. Below an exhausted review loop, or one whose state can't be read, Copilot's review
  doesn't stand in: the PR waits for a person, and a person's auto-merge is turned off. Nor does it on a PR that changes
  a file Claude's review would hold for a person (decision Q79 a): PR Auto-Merge classifies the changed files with
  Claude Review's classes (a file Copilot code review excludes, a binary, a submodule, a symlink or an LFS pointer, with
  a test keeping the lists equal to Claude Review's), and such a PR, or one whose files can't all be classified, never
  merges by itself: a person merges it. GitHub shows no diff for a binary, nor for a diff too big to show, a rename
  with no change or a mode change, so those wait for a person too.
  A draft gets no Claude review until it's marked ready. Copilot reviews a draft as it opens only if the repository's
  Copilot settings review drafts; otherwise it reviews the PR when it's marked ready, and Claude reviews it then only if
  Copilot hasn't reviewed the head. If Copilot's review of the head lands while Claude's is under way, Claude's isn't
  posted. Whether Copilot reviews each new push depends on its "review new pushes" setting; a push it doesn't review
  gets Claude's review. Copilot's threads are handled as Claude's findings are (decision Q62 a, which supersedes Q28 c),
  and PR Auto-Merge waits until every one is resolved. Fix a thread you agree with in the branch's worktree, push the fix, then reply
  naming the fixing commit by its short SHA (7 characters) and saying what changed (`Fixed in 1a2b3c4: <what changed>.`), so the PR
  documents its fixes. Resolve it if Claude Review or Copilot opened it; leave a person's thread for them. A Claude Review
  thread resolved without a reply is flagged in PR Auto-Merge's log, but it doesn't hold the merge. Don't resolve a thread
  before the push: PR Auto-Merge merges once the last thread is resolved, fix or not. On every other thread, whoever
  opened it (one you decline, one raising a finding someone accepted, one waiting on a person's decision), reply only
  "Left for the owner." and leave it unresolved, so the hold keeps it for the owner. The same reply on all of them
  doesn't say which thread an accepted security finding is on.
  A Claude Code session ends every reply and comment it
  posts with `<!-- claude-session -->`: it posts with the owner's token, so nothing else tells its comments from the
  owner's. When a reviewer on GitHub finds a problem the pre-push hook missed, fix it with a lesson, so the next branch
  catches it locally: add a test, or a check in `.github/ci/tests/`.
- **PR Auto-Merge squash-merges** a same-repo PR once its checks pass, Claude Review or Copilot has reviewed its latest
  commit, every thread is resolved and the team's final approval is recorded. To a ready PR whose head neither Claude's
  review covers nor Copilot reviewed it adds `review:claude` itself, which starts that review; `review:claude` starts a
  review of the head whoever adds it, unless Copilot has reviewed the head. PR Auto-Merge never asks Copilot for a
  review.
  GitHub's native auto-merge would merge without an AI review or the team's final approval, since no required check is
  either, so PR Auto-Merge turns off a person's auto-merge
  and posts one notice per head, until Claude's review covers the head or Copilot has reviewed it, the team's final
  approval is recorded, no thread is unresolved and no finding is outside the diff: a missing final approval turns it
  off too. It then merges the PR itself, so there's no need to arm auto-merge again. The run that turns auto-merge off
  does nothing else: `review:claude` goes on only at the PR's next event or the next sweep. On a PR left armed, a
  person's inline thread added after arming holds the merge in GitHub itself: `main-rules` has "Require conversation
  resolution before merging" on (decision 811bc486). The release-notes and blog-backfill
  docs PRs and Dependabot's PRs keep their auto-merge: by the owner's decision (5ba93c16) bot PRs need no Claude review.
  A round is a review of a commit of yours (a merge of `main` into the PR is never one), and it is dirty when it raised
  a thread or a finding outside the diff. Every new commit nobody reviewed gets a review, until three dirty rounds in a
  row exhaust the loop (a clean round starts the count over). Only that exhausts it.
  Then PR Auto-Merge takes `review:claude` off, posts one
  comment on the PR (once it is ready) saying what ended the loop, whether its head was reviewed, and listing every thread and finding still
  open, and merges the PR once the checks the branch requires pass and it has no conflict, if a review covers its head. The threads Claude Review
  opened and left unresolved go to one follow-up issue (labelled `squad`, `type:chore` and the PR's `squad:<member>`):
  PR Auto-Merge replies on each "Tracked in #N; resolving here so the PR can merge." and resolves it. Any other thread
  (a person's, or another bot's) is never moved and still holds the merge, and the comment says which: while one is
  open, the comment is posted at once and the PR isn't brought up to date.
  Whenever unresolved threads hold the merge, PR Auto-Merge puts `review:changes` on the PR, so the squad sees there are
  threads to fix, and takes it off once none is unresolved. A head no review covers still holds the merge at exhaustion, as at the cap: PR Auto-Merge doesn't
  call Claude in or bring the PR up to date, posts the comment at once and a notice, and the PR waits for a person. When
  a review covers the head after that, PR Auto-Merge posts a new comment saying so, with the threads open then, before
  it merges. To start a new loop on a PR that is still open, add `review:claude` again, as a login with write access to the repository, or review
  and merge it by hand; PR Auto-Merge never adds the label while that comment is the newest word.
  Claude's review cap is apart from that: once Claude Review has posted three reviews in this review loop (each paid
  review counts, clean or dirty, a re-review and a review of a merge commit included), PR Auto-Merge takes
  `review:claude` off and doesn't call Claude in again. The cap releases no merge hold: a commit no review covers, an
  open thread and a finding outside the diff still hold the PR. A head after the cap waits for a person: add
  `review:claude` as a login with write access to start a new loop and the count again, or review and merge it by hand.
  PR Auto-Merge also takes `review:claude` off as soon as Claude's review of the head comes back clean (no thread, no
  finding outside the diff; an advisory doesn't count), so a later push or ready-for-review starts no paid round by
  itself. A new commit nobody reviewed gets the label back while the loop isn't exhausted and the cap isn't reached.
- **The team's final approval gates the merge** (#217, decision Q54 a): the AI review runs alongside the team's first
  review round, so a PR can be marked ready early without merging early. PR Auto-Merge merges only once every `Final`
  row of the PR body's `## Review rounds` table approves, and the last one approves the head. A row approves when its
  Re-review reads `Approved at <sha>`, or, for a clean final review, when its Finding reads `Approved at <sha>` (with
  `(decision <id>)` after it or not), its Fix commit `none` and its Re-review `n/a`, as the example above shows.
  `<sha>` is the head's short or full SHA, or the SHA of a commit under it that only clean merges of `main` follow.
  Until then it waits, and it doesn't bring the PR up to date. It reads the body again just before the merge, so an
  approval withdrawn meanwhile holds it. Any `Final` row that isn't an approval, a malformed table or no table at all
  holds the merge. Only a record GitHub renders as Markdown counts: a heading or table in fenced or indented code, in a
  raw `<pre>`, `<script>`, `<style>` or `<textarea>` block or in an HTML comment is no record, and a row indented 4
  columns or more holds the merge. A PR that changes a file under `.github/workflows/` or `.github/ci/` (a renamed file's old path
  included) also needs River's final review (decision Q80 b): one of its approving `Final` rows has a Reviewer that
  starts with River (`River (security)` counts) and approves the head, under the same rule as the last row. River's row
  can sit anywhere among the `Final` rows, but River's approval of another commit doesn't count. Without such a row, a
  change list that can't be read holds the PR too.
  The release-notes and blog-backfill docs PRs and Dependabot's PRs need no final approval. The PR
  body is editable by anyone with write access, so this is a process gate, not a security one.
- **A ready PR is kept up to date.** When `main` moves on, PR Auto-Merge merges `main` into a PR that is otherwise ready
  (Dependabot rebases its own on request). The merge from `main` needs no new review when it is exactly what merging
  `main` gives and no file was changed on both sides, and the commit under it has Claude's review; otherwise (a conflict
  resolved, a file both sides changed, a change of its own, or a commit under it that only Copilot reviewed, since
  Copilot's review counts for the exact head only) it waits for a new review, and PR Auto-Merge adds `review:claude` for
  it unless Copilot reviews the merge first. If the label
  is already on, Claude reviews the push itself, unless a bot or app pushed it; then remove and re-add the label.
- **A draft is never merged.** Open a PR as a draft to hold it back, and mark it ready when it is.
- **Merging is squash only.** Nobody merges by hand except a fork's PR, which the maintainer merges.

## Releases

Every merged PR is released, oldest first, by `release.yml`: a GitHub Release named after the PR title, and a blog post
from its description.

- **Version:** a patch by default; label the PR `semver:minor` or `semver:major` before it merges for more.
- **`[skip-release]`** in the title merges a PR without a release (the release-blog PRs carry it).
- **Dependabot bumps** merge on their own and are folded into the next Release: no Release or blog post of their own,
  but that Release contains them and its notes list them. NuGet and SDK bumps are built and tested like any PR.
- **A home path in the description** (`/home/<name>/…`, other than CI's runner or a placeholder name) may be in no
  tracked file, and a post is one. The post writes such a path from the PR's text so that the file holds none: in
  prose, in a link, in a code block and in the AI summary. On GitHub, prose and a code block show the same text,
  though a code block that names one loses its language's highlighting. A URL shows the path's `h` as `%68`, whether it
  is written between `<` and `>` or bare: after `http://`, `https://`, `ftp://` or `www.`, up to the next space or line
  break, so through a tab and any text joined to the URL's end. That is the same URL to a server that decodes it, so a
  link GitHub makes from it still works, but the reader sees it encoded; where a bare URL isn't linked, as after
  `ftp://`, it is plain text that shows `%68`. A code span joined to a URL's end (a bare URL's, a link's or an
  autolink's) is written as `<code>`, which ends the URL there and shows the same text. A bare lower-case `xmpp:`
  address, as far as its letters, digits, `@`, `.`, `/` and `-` run, is prose, not such a URL: GitHub links it with the
  path as written, and `%68` there would leave no link. A URL that starts where the address stops (at `http://`,
  `https://` or `ftp://`, or after another character such as `_`), and an upper-case `XMPP:` address with a `www.` in
  it, are read as any URL is. Text joined to a link's end is read as part of the URL, and so is such an address there,
  straight after the `)` that ends a link or an image or the `>` that ends an autolink, or after other text joined to
  it: GitHub ends the URL at that `)` or `>` and links the address, and the post shows the address encoded and unlinked
  (#382). A PR title that names a home path is written as `PR #<n>` in the
  post (its title, heading and file name), its row in the blog index and the release tables, so keep home paths out of
  titles. A changed file whose name runs through a folder called `home` still reads as a home path in the post's file
  list (#366).
