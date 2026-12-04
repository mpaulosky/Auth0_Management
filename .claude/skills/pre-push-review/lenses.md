# Review lenses

The `pre-push-review` skill gives each lens below to its own reviewer, for the changed files its **Applies to** column
matches. The first rows are the findings that keep recurring on GitHub's reviews; **Claims and mutants**, **Security
probes** and **Workflows and CI** carry what Mal and River reject on in this repository (`docs/PROCESS.md`, Reviewing a
PR: Q90 1, S2–S8, G4, G5).

A diff that changes only Markdown gets **Docs match the code** and **Repo conventions**.

| Lens | Applies to | Ask |
| --- | --- | --- |
| Edge cases | Any code | What do empty, whitespace-only, Unicode, malformed, oversized and boundary inputs do? What if a value is missing, null or duplicated? For every cap, window, truncation, dedupe and append, what falls outside it? Go through the edge-case checklist below. |
| Races and caches | Shared state, caches, async code, workflows that can run twice | What if two requests, circuits or runs interleave? Can a read already in flight put a stale entry back after a write evicts it? Does every write evict what it makes stale? |
| Error contract | Services, handlers, the Auth0 Management API client, components that show errors | Does each expected failure (an Auth0 error, a rate limit, a timeout, a missing user or role) reach the caller as the failure it is told to expect? Is anything caught too broadly, swallowed, or logged with a token or secret? |
| Blazor lifecycle | `.razor`, `.razor.cs` | Does it work prerendered and then interactive? Is UI changed from a timer, callback or background task wrapped in `InvokeAsync(StateHasChanged)`? Is everything it subscribes to disposed? Does every link and navigation reach a page? |
| Security probes | `src/`, auth and Auth0 configuration, `appsettings*.json`, workflows, scripts, hooks, `.gitignore`, package files | See **Security probes** below. |
| Claims and mutants | Any code or test change, and the PR description or brief that comes with it | See **Claims and mutants** below. |
| Tests | Any behaviour change | Does every new or changed behaviour have a test that fails without the change? Can each assertion actually fail? Are the success path and every error path covered, and every testable Done-when item? Does every constant, cap, window, regex and branch have a test at n-1, n and n+1? Is each test in the project that mirrors the code (`tests/<Project>.Tests.<Kind>/`)? |
| Workflows and CI | `.github/workflows/`, `.github/ci/`, `.github/scripts/`, `.github/hooks/`, `codecov.yml` | See **Workflows and CI** below. |
| Shell | `*.sh`, the git hooks, extensionless files in `scripts/` | Does it hold under `set -euo pipefail`, an empty variable, a path with spaces, GNU and BSD tools, a missing tool, and the `GIT_*` variables a hook sets? Does every failure exit non-zero? Does every GitHub CLI call name its repository, as `.github/scripts/check_gh_repo.cs` requires? |
| Docs match the code | Comments, `README.md`, `CLAUDE.md`, `CONTEXT.md`, `docs/`, prompts, skills, the PR description | Does every comment and doc the change touches, or that describes what it changed, still say what the code does? Is a list still complete? Does an edit leave a doc contradicting itself, or a summary dropping a rule's scope or exception? Does the PR description (published as the Release notes) say what the final code does? |
| Repo conventions | Any file | Does it keep `CLAUDE.md`, `CONTEXT.md`, the ADRs in `docs/adr/`, `.claude/rules/` and `.github/instructions/`: feature slices in the UI project, the shared kernel in Domain, central package versions, the branch and commit formats? |

## Security probes

River's audit, applied to the diff. Each is a Warning when it holds:

- **Authorization.** Every page and endpoint that reads or changes users or roles requires authorization
  (`[Authorize]` or a policy, not `<AuthorizeView>` alone). A role assignment checks who may assign it.
- **Auth0 scopes and credentials.** A new Management API call asks for no scope beyond what it needs (ADR 0003: viewing
  users and assigning roles). Client credentials and tokens come from user secrets or the environment (ADR 0010), never a
  tracked file, a log line, an exception message or a page.
- **Input to output.** No input reaches markup, a redirect, a query, a log line or a shell unchecked. A redirect target is
  local.
- **Secrets in the tree.** No secret, key or connection string is added to a tracked file, and every secret-bearing file
  the change adds is in `.gitignore`.
- **Dependencies.** A new or bumped package is pinned in `Directory.Packages.props` (or the pnpm lockfile) and is not a
  known-vulnerable version; say when you couldn't check.
- **Workflow trust.** No `pull_request_target` or `workflow_run` job checks out or runs the PR's code with a secret or a
  write token. No `${{ }}` expression of PR, issue or comment text is pasted into a `run:` script; it goes through `env:`.
  `permissions:` is the least the job needs. A fork's PR can't reach a secret.
- **Untrusted text to a model.** PR, issue and thread text given to Claude is marked as data and can't widen its tools.

## Claims and mutants

Mal's and River's evidence rules, applied before they are:

- **Every behaviour claim has a test that fails without it (Q90 1).** List each claim the PR description, the brief or a
  commit message makes ("the step fails closed", "X and Y start the same way"). Name the test that fails when it is false,
  or report the claim as Critical. A claim shown untestable is fine only when the description says so.
- **Mutants (S2).** Name at least one mutant per claim, and one per caller of a changed helper (mutate the caller to bypass
  the helper), and the test that should kill it. Report a mutant no test would kill. For a port, list every caller and the
  config behind its inputs.
- **Fail-open or fail-closed (S3).** Label each finding. A gate or check needs a test that malformed input is held and a
  test that the gate failing to run (a crash, a timeout, `|| true`, `continue-on-error`) is held.
- **Counts (S5).** Every count in the description or a comment names the command that made it and the SHA it ran at.
- **Timing (S7).** A performance test bounds an operation count, then a scaling ratio (2n over n under about 3, median of
  k rounds), and wall-clock time only with a recorded ×10 margin.
- **Pre-existing gaps (G4).** A gap you find that the diff didn't make is an Advisory finding with `needsPerson` true,
  whose fix is "file an issue".

## Workflows and CI

- **Events and actors.** Which events start it, from which actor (a person, a bot, a fork), with which token and
  permissions? What does a rerun do?
- **Merge state.** A skipped check counts as passing in this repository. Can a PR make a required check skip, or rename a
  required job (Build Solution, Test Suite, Branch name, PR title, actionlint, zizmor, shellcheck, markdownlint,
  yamllint) so the rule no longer finds it? What do a cancelled or timed-out job and a failed step do to the PR?
- **Swallowed failures.** Does `|| true`, `continue-on-error`, `if: always()` or an unchecked exit code let a failing
  check pass?
- **Judged by the base.** A check that judges a PR (PR size, gh-repo) must run the base branch's copy of its script, so
  a PR can't change its own rule.
- **Pins.** Every action is pinned to a full commit SHA no older than `main`'s pin of the same action.
- **Limits.** A string passed to a step (`env:`, `with:`) stays under the `MAX_ARG_STRLEN` guard `tests/Workflows.Tests`
  holds.
- **Local and CI agree.** A change to a CI job's command changes the matching pre-push step in `.github/hooks/pre-push.d/`
  too, and the reverse. A new job or step is pinned by a test in `tests/Workflows.Tests` or `.github/ci/tests/`.
- **Docs-only PRs** still skip the build and tests, and a code PR still runs them.

## Edge-case checklist

For every cap, window, truncation, dedupe or append the diff adds or changes, ask what falls outside it, then try each
input class on it, and run the input when the tools allow, rather than argue it from the code:

- the bound itself: n-1, n and n+1;
- empty, one item, and many; a duplicate; the same item twice in a row;
- line endings (`\n`, `\r\n`, a lone `\r`) and a missing final newline;
- Unicode: a surrogate pair cut in half, a combining mark, an astral character, a byte-order mark, a multi-byte
  character counted as bytes or as characters;
- whitespace: leading, trailing, only whitespace, a tab, a non-breaking space;
- a cut that lands inside a construct (a code fence, a tag, a quote, an escape, a table row) and leaves it open;
- a second cap or window nested in the first;
- a value that is missing, null, or longer than the place that holds it.

The fixer applies the same list to the lines its own fix wrote (the skill's step 6).
