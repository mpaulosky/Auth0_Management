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
- Steps run the tools they need from `PATH` (dotnet, pnpm, node, shellcheck,
  shfmt, yamllint and so on) and install none of them. A missing tool fails the
  step with an install hint.
- Nothing is downloaded at push time except locked dependencies:
  20-prepare's `pnpm install --frozen-lockfile`.

## The steps

| Step | What it runs |
| --- | --- |
| `10-repo-tests` | each `.github/ci/tests/*.test.sh`, with `bash`; CI's Hook tests job runs this same step |
| `12-central-pins` | `dotnet build .github/scripts/check_central_pins.cs`, then `dotnet run --no-build --file` it with `-- --root .`: the branch's own copy, where CI's build job runs the base's (#256) |
| `15-gh-repo` | `origin/main`'s `.github/scripts/check_gh_repo.cs`, never the branch's, built alone in a new folder under `PREPUSH_OUT` with `origin/main`'s `global.json`, then run from there as a dll with `--repo <the repo root>`, as CI's "GitHub commands told their repository" job runs the base's (#401); needs `shfmt` v3.14 or a later v3; fails when `origin/main` can't be read, skipped when it has no checker |
| `20-prepare` | `bash .github/ci/prepare.sh build`, as CI does before the build |
| `30-format` | `dotnet format <the one *.slnx> --verify-no-changes` |
| `40-build` | `dotnet build <the one *.slnx> --configuration Release -warnaserror` |
| `50-test` | each project `discover_tests.cs --list` prints, with CI's `dotnet test` switches; skipped by `PREPUSH_FAST` |
| `60-coverage` | ReportGenerator over 50-test's Cobertura files, then `.github/ci/check-coverage.sh`; skipped by `PREPUSH_FAST` |
| `70-markdownlint` | `pnpm exec markdownlint-cli2 "**/*.md"` (needs `pnpm install`) |
| `72-shellcheck` | `shellcheck` over the tracked files Lint Actions' shellcheck job picks: `*.sh`, the extensionless files directly under `scripts/`, and the git hooks |
| `74-shfmt` | `shfmt -d` over the same files but those under `.squad/`, whose style `.editorconfig` leaves to Squad |
| `77-node-tests` | `node --test` over every `.github/scripts/tests/*.test.mjs`, in name order, as CI's Auto-merge tests job runs them; skipped when there are none; needs `node` 22 or later |
| `80-yamllint` | `yamllint -c .yamllint.yml .` |
| `85-actionlint` | `actionlint`; off by default |
| `86-zizmor` | `zizmor --offline --min-severity medium .`; off by default |

70, 72, 80, 85 and 86 read the lint configs in the working tree (`.markdownlint-cli2.jsonc`, `.shellcheckrc`,
`.yamllint.yml`, `.github/actionlint.yaml`, `zizmor.yml` or `.github/zizmor.yml`), if there are any. CI reads the base's `.markdownlint-cli2.jsonc`
and `.yamllint.yml`, and no config of the PR's for the others (#314).

15-gh-repo builds the checker on every push and keeps nothing from one push to the next: the build takes a few seconds,
and a kept build would be a checker nobody rebuilt from `origin/main`. Its build files, data folder and package folder
are all in its folder under `PREPUSH_OUT`, which must be outside the repo, so no file of the branch's takes part in
the build.

30-format and 40-build fail unless the repo root has exactly one `.slnx`.

## Switches

Each is a git config key (`git config prepush.e2e false`) or an environment
variable; the variable wins when both are set. Values are `true`/`false` or
`1`/`0`.

| Setting | Variable | Default | Effect |
| --- | --- | --- | --- |
| `prepush.e2e` | `PREPUSH_E2E` | on | Off skips the test projects whose folder name has `e2e`. 60-coverage then only warns below the threshold, since the figure isn't comparable to CI's. |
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
