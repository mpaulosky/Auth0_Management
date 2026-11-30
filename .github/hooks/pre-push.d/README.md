# Pre-push steps

`.github/hooks/pre-push` runs its guards, then each `NN-name.sh` here in name
order, with `bash`, from the repo root, each in its own process. `lib.sh` holds
the helpers the steps source; it isn't a step.

- Exit 0 to pass, 78 to skip (print the reason first), anything else to fail.
  The first failure stops the push and the hook names the step.
- With no `NN-*.sh` step at all the hook fails closed: nothing would be checked.
- `PREPUSH_OUT` is a temp folder shared by the run's steps. The hook removes it
  when it ends.
- `PREPUSH_FAST=1` asks for a fast variant. Each step decides what that means.
  It is honoured only on a run by hand.
- Steps run the tools they need from `PATH` (dotnet, pnpm, node, python3,
  shellcheck, shfmt, ruff, yamllint and so on) and install none of them. A
  missing tool fails the step with an install hint.
- Nothing is downloaded at push time except locked dependencies:
  20-prepare's `pnpm install --frozen-lockfile` and 78-pytest's
  `pip install --require-hashes` into `.venv-tests/`.

## The steps

| Step | What it runs |
| --- | --- |
| `10-repo-tests` | each `.github/ci/tests/*.test.sh`, with `bash`; CI's Hook tests job runs this same step |
| `12-central-pins` | `dotnet build .github/scripts/check_central_pins.cs`, then `dotnet run --no-build --file` it with `-- --root .`, as CI's build job does |
| `14-copilot-sync` | `bash scripts/sync-copilot-review.sh --check`, as the Copilot Review Sync workflow does |
| `20-prepare` | `bash .github/ci/prepare.sh build`, as CI does before the build |
| `30-format` | `dotnet format <the one *.slnx> --verify-no-changes` |
| `40-build` | `dotnet build <the one *.slnx> --configuration Release -warnaserror` |
| `50-test` | each project `discover_tests.cs --list` prints, with CI's `dotnet test` switches; skipped by `PREPUSH_FAST` |
| `60-coverage` | ReportGenerator over 50-test's Cobertura files, then `.github/ci/check-coverage.sh`; skipped by `PREPUSH_FAST` |
| `70-markdownlint` | `pnpm exec markdownlint-cli2 "**/*.md"` (needs `pnpm install`) |
| `72-shellcheck` | `shellcheck` over the tracked files Lint Actions' shellcheck job picks: `*.sh`, the extensionless files directly under `scripts/`, and the git hooks |
| `74-shfmt` | `shfmt -d` over the same files but those under `.squad/`, whose style `.editorconfig` leaves to Squad |
| `76-ruff` | `ruff check --isolated --no-cache --select F,B --target-version py312 -- .github/scripts`, as the python-tests job runs it |
| `77-node-tests` | `node --test` over every `.github/scripts/tests/*.test.mjs`, in name order, as CI's Auto-merge tests job runs them; skipped when there are none; needs `node` 22 or later |
| `78-pytest` | `.venv-tests/bin/python -m pytest .github/scripts/tests -q -p no:cacheprovider`, as the python-tests job runs it, in a git-ignored venv built with the job's `pip install --require-hashes --no-deps --only-binary=:all: -r .github/scripts/requirements-tests.txt` and rebuilt only when that file's sha256 changes; skipped unless the branch's changes since its merge-base with `origin/main` touch `.github/scripts/`, `.github/workflows/` or `.github/ci/` (with no merge-base it runs); needs `python3` with `venv` (Debian and Ubuntu: `python3-venv`) |
| `80-yamllint` | `yamllint -c .yamllint.yml .` |
| `85-actionlint` | `actionlint`; off by default |
| `86-zizmor` | `zizmor --offline --min-severity medium .`; off by default |

30-format and 40-build fail unless the repo root has exactly one `.slnx`.

## Switches

Each is a git config key (`git config prepush.e2e false`) or an environment
variable; the variable wins when both are set. Values are `true`/`false` or
`1`/`0`.

| Setting | Variable | Default | Effect |
| --- | --- | --- | --- |
| `prepush.e2e` | `PREPUSH_E2E` | on | Off skips the test projects whose folder name has `e2e`. 60-coverage then only warns below the threshold, since the figure isn't comparable to CI's. |
| `prepush.pytest` | `PREPUSH_PYTEST` | on | Off skips 78-pytest. |
| `prepush.actionlint` | `PREPUSH_ACTIONLINT` | off | On runs 85-actionlint. |
| `prepush.zizmor` | `PREPUSH_ZIZMOR` | off | On runs 86-zizmor. |

These switches are allowed on a real push. `PREPUSH_ONLY` and `PREPUSH_FAST`
are not.

## Running by hand

`.github/hooks/pre-push < /dev/null`, or
`PREPUSH_ONLY=10,30 .github/hooks/pre-push < /dev/null` for some steps only.
`PREPUSH_ONLY` must name steps that exist.

The steps are tested by `.github/hooks/tests/pre-push.d.test.sh`, and the
runner by `.github/hooks/tests/pre-push.test.sh`.
