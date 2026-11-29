#!/usr/bin/env bash
# Pins this repo's own config choices, so an edit that drops one fails the
# pre-push hook: D6 (coverage threshold 95), D11 (the lint configs, .gitignore
# and .editorconfig leave the files Squad writes alone) and D4 (no Sandcastle
# workflow). It also pins what phase 2 removed, so it doesn't come back.
# Usage: bash .github/ci/tests/config-pins.test.sh [--terms-only <work tree>]
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
# --terms-only <work tree> runs only the forbidden-term pins below, against the files tracked in another git work
# tree: .github/ci/check-blog-posts.sh checks the release blog posts that way, with this list rather than a copy of it.
TERMS_ONLY=false
if [[ "${1:-}" == --terms-only ]]; then
  ROOT="$(cd "${2:?usage: config-pins.test.sh [--terms-only <work tree>]}" && pwd)" || exit 2
  TERMS_ONLY=true
fi
PASSED=0
FAILED=0
result() {
  if [[ "$2" == 0 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $1"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $1"
  fi
}
# has <file> <line>...: true when the file holds each line, whole.
has() {
  local file="$ROOT/$1" line
  shift
  for line in "$@"; do grep -qxF -- "$line" "$file" || return 1; done
}
# gone <path>...: true when none of the paths exists.
gone() {
  local path
  for path in "$@"; do [[ ! -e "$ROOT/$path" ]] || return 1; done
}
# unnamed <text> <file>...: true when no tracked file but the ones given names the text.
unnamed() {
  local text="$1" hits
  shift
  hits="$(git -C "$ROOT" grep -lF -- "$text" -- . ':!.squad' ':!.claude' "${@/#/:(exclude,literal)}" || true)"
  [[ -z "$hits" ]] || {
    echo "     named in: ${hits//$'\n'/ }"
    return 1
  }
}
# unmatched <perl-regex> <file>...: true when no tracked file but the ones given matches the regex.
unmatched() {
  local regex="$1" hits
  shift
  hits="$(git -C "$ROOT" grep -lIP -- "$regex" -- . ':!.squad' ':!.claude' "${@/#/:(exclude,literal)}" || true)"
  [[ -z "$hits" ]] || {
    echo "     matched in: ${hits//$'\n'/ }"
    return 1
  }
}

# The two suites that check a Sandcastle label or marker now means nothing are the only ones left to name it.
# The ADRs and the integration plan record superseded or settled decisions by name, so this pin and the
# check_owned_files, re-Apply and .sandcastle/ ones below exempt the ones that name their word, file by file: a new
# ADR or plan that names it still fails. The other-repo and hand-back pins exempt none of them.
SANDCASTLE_EXEMPT=(
  .github/ci/tests/config-pins.test.sh
  scripts/tests/watch-pr.test.sh
  docs/adr/0002-unattended-sandcastle-on-a-hosted-runner.md  # its title
  docs/adr/0013-no-sandcastle-for-now.md                     # its title
  docs/adr/README.md                                         # the index of those two titles
  docs/plans/2026-11-28-auth0-management-integration-plan.md # D4's row in its decisions table
)
pin_sandcastle() { unnamed Sandcastle "${SANDCASTLE_EXEMPT[@]}"; }
CHECK_OWNED_FILES_EXEMPT=(
  .github/ci/tests/config-pins.test.sh
  docs/adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md # records check_owned_files.py's removal
)
pin_check_owned_files() { unnamed check_owned_files "${CHECK_OWNED_FILES_EXEMPT[@]}"; }
RE_APPLY_EXEMPT=(
  .github/ci/tests/config-pins.test.sh
  docs/adr/0012-squad-is-kept-alongside-the-baseline.md          # records that there is no re-Apply
  docs/adr/0014-auth0-management-owns-its-ci-hooks-and-checks.md # records that there is no re-Apply
)
pin_re_apply() { unnamed re-Apply "${RE_APPLY_EXEMPT[@]}"; }
# The hostile-markdown parity cases are recordings: their gh input lists a .sandcastle/ file, and their post lists it
# under "other". Only those four files are exempt, not the rest of either case.
SANDCASTLE_DIR_EXEMPT=(
  .github/ci/tests/config-pins.test.sh
  .github/scripts/tests/test_check_gh_repo.py
  .github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-2-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json"
  .github/scripts/parity/release_post/08-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-7-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/release_post/08-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_7_files%3Fper_page=100.json"
  docs/adr/0002-unattended-sandcastle-on-a-hosted-runner.md
  docs/adr/0013-no-sandcastle-for-now.md
  docs/plans/2026-11-28-auth0-management-integration-plan.md # D4's row in its decisions table
)
pin_sandcastle_dir() { unnamed .sandcastle/ "${SANDCASTLE_DIR_EXEMPT[@]}"; }

# The forbidden-term pins: what no tracked file may name, but the files each one exempts.
term_pins() {
  pin_sandcastle
  result "D4: nothing tracked but the files SANDCASTLE_EXEMPT lists names Sandcastle" $?
  # The needs-human hold is gone, so nothing describes a hand-back. pr-automerge.test.mjs's test that a
  # sandcastle:needs-human label no longer holds a PR says so in its name.
  unmatched '(?i)\bhand(ed)?[- ]?back' .github/ci/tests/config-pins.test.sh .github/scripts/tests/pr-automerge.test.mjs
  result "D4: nothing else tracked describes a Sandcastle hand-back" $?
  # Whole names, not substrings: the release blog posts list every changed file, and navigate.sh or
  # aggregate-checks.yml is no mention of the old gate scripts.
  unmatched '(?<![\w-])gate\.sh(?!\w)' .github/ci/tests/config-pins.test.sh
  result "nothing tracked names gate.sh" $?
  unmatched '(?<![\w-])gate-checks(?!\w)' .github/ci/tests/config-pins.test.sh
  result "nothing tracked names gate-checks" $?
  pin_check_owned_files
  result "nothing tracked but the files CHECK_OWNED_FILES_EXEMPT lists names check_owned_files" $?
  unnamed baseline:apply .github/ci/tests/config-pins.test.sh
  result "nothing tracked names the baseline:apply label" $?
  unnamed "Owned by the repo-ci-baseline" .github/ci/tests/config-pins.test.sh
  result "nothing tracked says it is Owned by the repo-ci-baseline Template" $?
  unnamed "overwritten on every Apply" .github/ci/tests/config-pins.test.sh
  result "nothing tracked says an Apply overwrites it" $?
  unnamed "Seed file" .github/ci/tests/config-pins.test.sh
  result "nothing tracked calls itself a Seed file" $?
  unnamed .security/ .github/ci/tests/config-pins.test.sh
  result "nothing tracked names .security/" $?
  unnamed TEMPLATE_COPY .github/ci/tests/config-pins.test.sh
  result "nothing tracked names TEMPLATE_COPY" $?
  unnamed template/owned .github/ci/tests/config-pins.test.sh
  result "nothing tracked names a template/owned/ path" $?
  unnamed "identical cop" .github/ci/tests/config-pins.test.sh
  result "Claude Review leaves out no identical copies of a Template file" $?
  pin_re_apply
  result "nothing tracked but the files RE_APPLY_EXEMPT lists names a re-Apply" $?
  unnamed reapply.sh .github/ci/tests/config-pins.test.sh
  result "nothing tracked names reapply.sh" $?
  unnamed references/tokens.md .github/ci/tests/config-pins.test.sh
  result "nothing tracked points at the skill's references/tokens.md" $?
  pin_sandcastle_dir
  result "nothing tracked but the files SANDCASTLE_DIR_EXEMPT lists names .sandcastle/" $?
  unnamed "Application Factory" .github/ci/tests/config-pins.test.sh
  result "nothing tracked names the Application Factory" $?
  unnamed Application_Factory .github/ci/tests/config-pins.test.sh
  result "nothing tracked links an mpaulosky/Application_Factory issue" $?
  unnamed mpaulosky/dotfiles .github/ci/tests/config-pins.test.sh
  result "nothing tracked names mpaulosky/dotfiles" $?
  # The repo is self-contained: no comment points at another of the owner's repos, or an issue or PR in one.
  # Third-party citations (dependabot/dependabot-core#15904 in pnpm-workspace.yaml) are fine.
  unmatched '(?i)\b(IssueTracker|IssueManager|TicketManager|atelier-store|auth0-management-app)\b' \
    .github/ci/tests/config-pins.test.sh
  result "nothing tracked names IssueTracker, IssueManager, TicketManager, atelier-store or auth0-management-app" $?
  unmatched '\b(Blazor-Server|mpaulosky/(?!Auth0_Management\b)[\w.-]+) ?#[0-9]' .github/ci/tests/config-pins.test.sh
  result "nothing tracked cites a Blazor-Server or other mpaulosky repo's issue or PR" $?
  # Left for the D10 rebrand: HomePage.razor's View on GitHub link and HomePageTests.cs's test of it. Fixture data:
  # the repository URLs CommitLabelTests.cs, FooterTests.cs and ReleaseLabelTests.cs parse.
  unmatched 'github\.com[/:]mpaulosky/(?!Auth0_Management\b)' .github/ci/tests/config-pins.test.sh \
    src/UI/Components/Features/Home/HomePage.razor tests/UI.Tests.Unit/Components/Features/Home/HomePageTests.cs \
    tests/UI.Tests.Unit/Components/Layout/CommitLabelTests.cs tests/UI.Tests.Unit/Components/Layout/FooterTests.cs \
    tests/UI.Tests.Unit/Components/Layout/ReleaseLabelTests.cs
  result "nothing tracked but the D10 HomePage link and the label fixtures links another mpaulosky repo" $?
}

if [[ $TERMS_ONLY == true ]]; then
  term_pins
  echo
  echo "config pins (terms only): $PASSED passed, $FAILED failed"
  [[ $FAILED -eq 0 ]]
  exit
fi

[[ "$(tr -d '[:space:]' < "$ROOT/.github/ci/coverage-threshold")" == 95 ]]
result "D6: .github/ci/coverage-threshold is 95" $?
has .gitignore .squad/orchestration-log/ .squad/log/ .squad/decisions/inbox/ .squad/sessions/ .squad-workstream "*.local-backup"
result "D11: .gitignore keeps the Squad runtime block" $?
has .markdownlint-cli2.jsonc '    ".squad/**",' '    ".github/skills/**",' '    ".github/agents/**",' '    ".claude/agents/**",'
result "D11: markdownlint ignores the files Squad writes" $?
has .markdownlint-cli2.jsonc '    "CLAUDE.md",'
result "D11: markdownlint ignores the root CLAUDE.md, whose block Squad writes" $?
has .yamllint.yml '  .squad/' '  .github/workflows/squad-heartbeat.yml' '  .github/workflows/squad-issue-assign.yml' \
  '  .github/workflows/squad-triage.yml' '  .github/workflows/sync-squad-labels.yml'
result "D11: yamllint ignores .squad/ and the Squad workflows" $?
grep -q '^\[{\.squad/\*\*,' "$ROOT/.editorconfig"
result "D11: .editorconfig leaves the files Squad writes alone" $?
# 78-pytest's venv holds third-party Markdown and YAML, and the hook's clean-tree guard needs it ignored.
has .gitignore .venv-tests/
result ".gitignore ignores 78-pytest's .venv-tests/" $?
has .markdownlint-cli2.jsonc '    ".venv-tests/**",'
result "markdownlint leaves 78-pytest's .venv-tests/ alone" $?
has .yamllint.yml '  .venv-tests/'
result "yamllint leaves 78-pytest's .venv-tests/ alone" $?
[[ ! -e "$ROOT/.github/workflows/sandcastle.yml" ]]
result "D4: there is no Sandcastle workflow" $?
gone scripts/gate.sh .github/ci/gate-checks.sh .github/ci/tests/gate-checks.test.sh
result "no scripts/gate.sh or gate-checks.sh: .github/hooks/pre-push runs the local checks" $?
gone .github/workflows/owned-files.yml .github/scripts/check_owned_files.py .github/scripts/tests/test_check_owned_files.py
result "no Owned-files check: the repo owns every file it has" $?
gone .github/scripts/release_queue.py .github/scripts/draft_release.py .github/scripts/release_post.py \
  .github/scripts/backfill_blog_posts.py .github/scripts/post_claude_review.py .github/scripts/tests/test_post_claude_review.py
result "no Python copies of the C# scripts" $?
gone .security
result "no .security/: the repo has no review script to keep a record of findings" $?
! grep -qF .security "$ROOT/.gitignore"
result ".gitignore has no .security/ rule" $?
! grep -q Template "$ROOT/.github/workflows/claude-review.yml" "$ROOT/.github/workflows/pr-automerge.yml" \
  "$ROOT/scripts/tests/lint-edited-file.test.sh"
result "claude-review.yml, pr-automerge.yml and lint-edited-file.test.sh name no Template" $?
term_pins
! grep -qF 'code-review` skill' "$ROOT/docs/PROCESS.md"
result "docs/PROCESS.md points at no code-review skill: the repo has none" $?
# post_claude_review.cs is the one entry script a test project compiles, where dotnet format reads its #! line wrong;
# the other entry scripts keep theirs.
! head -n 1 "$ROOT/.github/scripts/post_claude_review.cs" | grep -q '^#!'
result "post_claude_review.cs has no #! line" $?
# shebanged: the number of entry scripts but post_claude_review.cs, or 1 when one doesn't open with the #! line.
shebanged() {
  local script count=0
  for script in "$ROOT"/.github/scripts/[a-z]*.cs; do
    if [[ "$script" != */post_claude_review.cs ]]; then
      if [[ "$(head -n 1 "$script")" != '#!/usr/bin/env dotnet' ]]; then
        echo "     no #! line: ${script#"$ROOT"/}"
        return 1
      fi
      count=$((count + 1))
    fi
  done
  [[ $count == 8 ]]
}
shebanged
result "the other 8 entry scripts open with #!/usr/bin/env dotnet" $?
gone GitVersion.yml
result "no GitVersion.yml: release.yml computes the version from the semver: labels" $?
[[ -f "$ROOT/docs/.nojekyll" && -f "$ROOT/docs/blogs/README.md" ]]
result "docs/: .nojekyll and the blog index the release workflow writes to" $?
has docs/index.html '        <!-- RELEASES_HTML_START -->' '        <!-- RELEASES_HTML_END -->' \
  '        <!-- BLOGS_HTML_START -->' '        <!-- BLOGS_HTML_END -->'
result "docs/index.html has the RELEASES_HTML and BLOGS_HTML markers ReleasePost.cs fills" $?
has docs/index.html '    <main>' '    </main>'
result "docs/index.html opens and closes its <main>" $?
awk '/^\[/ { in_section = ($0 == "[docs/index.html]") } in_section && $0 == "indent_style = space" { found = 1 } END { exit !found }' \
  "$ROOT/.editorconfig"
result ".editorconfig indents docs/index.html with spaces, as ReleasePost.cs writes it" $?

# still_named <text> <path>...: true when each path that is tracked still names the text, so no exemption outlives
# its reason. Paths a later branch adds (the ADRs, the plan, the parity cases) are skipped until they're tracked.
still_named() {
  local text="$1" path stale=()
  shift
  for path in "$@"; do
    [[ -n "$(git -C "$ROOT" ls-files -- ":(literal)$path")" ]] || continue
    git -C "$ROOT" grep -qF -- "$text" -- ":(literal)$path" || stale+=("$path")
  done
  [[ ${#stale[@]} -eq 0 ]] || {
    echo "     no longer names $text: ${stale[*]}"
    return 1
  }
}
still_named Sandcastle "${SANDCASTLE_EXEMPT[@]}"
result "every file SANDCASTLE_EXEMPT lists still names Sandcastle" $?
still_named .sandcastle/ "${SANDCASTLE_DIR_EXEMPT[@]}"
result "every file SANDCASTLE_DIR_EXEMPT lists still names .sandcastle/" $?
still_named check_owned_files "${CHECK_OWNED_FILES_EXEMPT[@]}"
result "every file CHECK_OWNED_FILES_EXEMPT lists still names check_owned_files" $?
still_named re-Apply "${RE_APPLY_EXEMPT[@]}"
result "every file RE_APPLY_EXEMPT lists still names re-Apply" $?

# The ADR and plan exemptions, on scratch repos: each of the four pins above passes on just the files it lists, and
# still fails on any other file naming its word, a new ADR or another plan included.
# planted <scratch> <pin function> <path> <text>: the pin's exit with only <path>, holding <text>, tracked in a new
# repo under <scratch>.
planted() {
  local repo="$1/$2-${3//\//-}"
  mkdir -p "$repo/$(dirname "$3")"
  git -C "$repo" init -q
  echo "$4" > "$repo/$3"
  git -C "$repo" add -A
  (ROOT="$repo" && "$2" > /dev/null)
}
ADR=docs/adr
PLAN_FILE=docs/plans/2026-11-28-auth0-management-integration-plan.md
BACKFILL_11=.github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus
RELEASE_08=.github/scripts/parity/release_post/08-the-hostile-markdown-corpus
# Each pin, its word, and the docs/ files it exempts.
EXEMPTION_CASES=(
  "pin_sandcastle Sandcastle $ADR/0002-unattended-sandcastle-on-a-hosted-runner.md $ADR/0013-no-sandcastle-for-now.md
    $ADR/README.md $PLAN_FILE"
  "pin_sandcastle_dir .sandcastle/ $ADR/0002-unattended-sandcastle-on-a-hosted-runner.md
    $ADR/0013-no-sandcastle-for-now.md $PLAN_FILE
    $BACKFILL_11/expected.tree/docs/blogs/2026-03-01-pr-2-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
    $BACKFILL_11/gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json
    $RELEASE_08/expected.tree/docs/blogs/2026-03-01-pr-7-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
    $RELEASE_08/gh/rest.repos_o_app_pulls_7_files%3Fper_page=100.json"
  "pin_check_owned_files check_owned_files $ADR/0014-auth0-management-owns-its-ci-hooks-and-checks.md"
  "pin_re_apply re-Apply $ADR/0012-squad-is-kept-alongside-the-baseline.md
    $ADR/0014-auth0-management-owns-its-ci-hooks-and-checks.md"
)
exemptions() {
  local scratch case pin word path exempt all=() others
  scratch="$(mktemp -d)" || return 1
  for case in "${EXEMPTION_CASES[@]}"; do
    read -r -d '' pin word exempt <<< "$case"
    for path in $exempt; do all+=("$path"); done
  done
  for case in "${EXEMPTION_CASES[@]}"; do
    read -r -d '' pin word exempt <<< "$case"
    # Another pin's exemptions aren't this one's.
    others=()
    for path in "${all[@]}"; do
      [[ " ${exempt//$'\n'/ } " == *" $path "* || " ${others[*]} " == *" $path "* ]] || others+=("$path")
    done
    # A new file in either hostile-markdown parity case isn't exempt either, nor is one with _ for an exempt name's
    # %3F, nor the ? name it had before #21: the exemptions are literal paths, not globs.
    for path in docs/notes.md "$ADR/0099-a-new-decision.md" "$ADR/README-draft.md" \
      docs/plans/2026-12-01-another-plan.md "$BACKFILL_11/expected.tree/docs/blogs/new.md" "$RELEASE_08/gh/new.json" \
      "$BACKFILL_11/gh/rest.repos_o_app_pulls_2_files_per_page=100.json" \
      "$RELEASE_08/gh/rest.repos_o_app_pulls_7_files_per_page=100.json" \
      "$BACKFILL_11/gh/rest.repos_o_app_pulls_2_files?per_page=100.json" \
      "$RELEASE_08/gh/rest.repos_o_app_pulls_7_files?per_page=100.json" "${others[@]}"; do
      planted "$scratch" "$pin" "$path" "We dropped $word."
      result "$pin still fails on $path naming $word" "$((! $?))"
    done
    for path in $exempt; do
      planted "$scratch" "$pin" "$path" "We dropped $word."
      result "$pin passes on $path naming $word" $?
    done
  done
  rm -rf "$scratch"
}
exemptions

echo
echo "config pins: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
