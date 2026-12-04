#!/usr/bin/env bash
# Pins this repo's own config choices, so an edit that drops one fails the
# pre-push hook: D6 (coverage threshold 95), D11 (the lint configs, .gitignore
# and .editorconfig leave the files Squad writes alone) and D4 (no Sandcastle
# workflow). It also pins what phase 2 removed, so it doesn't come back.
# Usage: bash .github/ci/tests/config-pins.test.sh [--terms-only <work tree> | --releases-only <work tree>]
# Exit 0 when every pin passes and 1 when one fails; a git grep that fails (exit 2 or more; 1 is no match) fails its pin.
# With --terms-only, exit 2 when a git grep fails or the work tree can't be entered, so a caller such as
# check-blog-posts.sh can tell a run that couldn't read the files from a term hit. With --releases-only, the exit is release_pins'.
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
# --terms-only <work tree> runs only the forbidden-term pins below, against the files tracked in another git work
# tree: .github/ci/check-blog-posts.sh checks the release blog posts that way, with this list rather than a copy of it.
# --releases-only <work tree> runs only release_pins, the pins that read the files a release writes without its blocks, there:
# ReleasePostTests.PinLayouts.cs runs a release and then this pin over each layout of those files it tests (#213).
TERMS_ONLY=false
RELEASES_ONLY=false
if [[ "${1:-}" == --terms-only || "${1:-}" == --releases-only ]]; then
  ROOT="$(cd "${2:?usage: config-pins.test.sh [--terms-only <work tree> | --releases-only <work tree>]}" && pwd)" || exit 2
  if [[ $1 == --terms-only ]]; then
    TERMS_ONLY=true
  else
    RELEASES_ONLY=true
  fi
fi
PASSED=0
FAILED=0
GREP_FAILED=0
result() {
  if [[ "$2" == 0 ]]; then
    PASSED=$((PASSED + 1))
    echo "ok   - $1"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $1"
  fi
}
readonly -f result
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
# grep_failed <status> <options> <text>: true when git grep's status is 1, no match. Any other (2 or more: a git without
# PCRE exits 128 on grep -P) says on stderr which grep failed, counts it in GREP_FAILED and returns 2, so the pin fails
# and --terms-only exits 2, not 1 as for a term hit (#94). It's only called with a status that isn't 0.
grep_failed() {
  [[ $1 != 1 ]] || return 0
  echo "config-pins: git grep $2 failed (exit $1) looking for $3, so its pin can't tell what names it" >&2
  GREP_FAILED=$((GREP_FAILED + 1))
  return 2
}
# unnamed <text> <file>...: true when no tracked file but the ones given names the text.
unnamed() {
  local text="$1" hits
  shift
  hits="$(git -C "$ROOT" grep -lF -- "$text" -- . ':!.squad' ':!.claude' "${@/#/:(exclude,literal)}")" \
    || grep_failed $? -lF "$text" || return
  [[ -z "$hits" ]] || {
    echo "     named in: ${hits//$'\n'/ }"
    return 1
  }
}
# unnamed_i <text> <file>...: unnamed, without regard to case.
unnamed_i() {
  local text="$1" hits
  shift
  hits="$(git -C "$ROOT" grep -liF -- "$text" -- . ':!.squad' ':!.claude' "${@/#/:(exclude,literal)}")" \
    || grep_failed $? -liF "$text" || return
  [[ -z "$hits" ]] || {
    echo "     named in: ${hits//$'\n'/ }"
    return 1
  }
}
# unmatched <perl-regex> <file>...: true when no tracked file but the ones given matches the regex.
unmatched() {
  local regex="$1" hits
  shift
  hits="$(git -C "$ROOT" grep -lIP -- "$regex" -- . ':!.squad' ':!.claude' "${@/#/:(exclude,literal)}")" \
    || grep_failed $? -lIP "$regex" || return
  [[ -z "$hits" ]] || {
    echo "     matched in: ${hits//$'\n'/ }"
    return 1
  }
}
readonly -f unmatched
# The files a release writes from its posts besides docs/blogs (#213). ReleasePost's UpdateReadme rewrites every RELEASES_START/END block in
# README.md, a table of each release's PR title, and docs/README.md is a copy of README.md. Its UpdateIndexHtml rewrites the first
# RELEASES_HTML_START/END block in docs/index.html, those titles again, and the first BLOGS_HTML one, each post's card: its title and the
# start of its text. There a START marker starts a line, after its indent, and the block runs to the next END marker.
RELEASE_FILES=(README.md docs/README.md docs/index.html)
# released <file>: the file as ReleasePost leaves it with those blocks empty, so it finds exactly the blocks ReleasePost would, in the same
# order, and the markers stay where it writes them, between the text either side. It reads the text as ReadText does: UTF-8, with \r\n
# and a lone \r each a line break. In docs/index.html, the first RELEASES_HTML block whose START begins a line (after spaces and tabs),
# then the first BLOGS_HTML one in what that leaves (ReplaceBetween). In README.md and docs/README.md, each legacy BLOG block goes first,
# as UpdateReadme's LegacyBlog drops it, joining the text either side, and then every RELEASES block in what's left, wherever its START
# is. A dropped BLOG block isn't text the release writes, so it's printed after the rest, to be read. A file that isn't UTF-8 is printed
# as it is. Exit 3 when perl can't read it.
released() {
  perl -e '
    my ($name, $path) = @ARGV;
    open(my $in, "<", $path) or do { warn "config-pins: perl could not read $name: $!\n"; exit 3 };
    my $text = do { local $/; <$in> };
    defined $text or do { warn "config-pins: perl could not read $name\n"; exit 3 };
    # Text that is not UTF-8 is printed as it is: ReleasePost stops on it, so no release wrote its blocks and none is exempt (#218).
    # utf8::decode also takes the extended UTF-8 of Perl (a surrogate, a code point past U+10FFFF), which the .NET decoder refuses,
    # so those count as not UTF-8 too. Decoded, \s matches the spaces .NET does.
    my $raw = $text;
    (utf8::decode($text) && $text !~ /[^\x{0}-\x{D7FF}\x{E000}-\x{10FFFF}]/) or do { print $raw or exit 3; exit 0 };
    $text =~ s/\r\n?/\n/g;
    if ($name eq "docs/index.html") {
      for my $block ("RELEASES_HTML", "BLOGS_HTML") {
        $text =~ s/^([ \t]*)<!-- \Q$block\E_START -->.*?<!-- \Q$block\E_END -->/$1<!-- ${block}_START -->\n$1<!-- ${block}_END -->/ms;
      }
    } else {
      my @dropped;
      $text =~ s/((?:^## Dev Blog[^\n]*\n[\s\x1c-\x1f]*)?<!-- BLOG_START -->.*?<!-- BLOG_END -->\n?)/push @dropped, $1; ""/gmse;
      $text =~ s/<!-- RELEASES_START -->.*?<!-- RELEASES_END -->/<!-- RELEASES_START -->\n<!-- RELEASES_END -->/gs;
      $text = join "\n", $text, @dropped;
    }
    utf8::encode($text) if utf8::is_utf8($text);
    print $text or exit 3;
  ' -- "$1" "$ROOT/$1"
}
# unmatched_but_releases <perl-regex> <file>...: unmatched, for a pin that exempts docs/blogs. A release repeats its post's text in the
# blocks above, so they're exempt too: README.md, docs/README.md and docs/index.html are read as released prints them, by the same git
# grep -P, and the rest of each is still read. A git grep or ls-files, mktemp, mkdir or perl that fails fails the pin with exit 2, as unmatched does.
unmatched_but_releases() {
  local regex="$1" scratch file tracked hits status=0 code=0
  shift
  unmatched "$regex" "$@" "${RELEASE_FILES[@]}" || status=$?
  scratch="$(mktemp -d)" || {
    echo "config-pins: mktemp couldn't make the scratch folder for ${RELEASE_FILES[*]}, so its pin can't read them" >&2
    return 2
  }
  mkdir -p "$scratch/docs" || {
    echo "config-pins: mkdir couldn't make $scratch/docs, so the pin can't read ${RELEASE_FILES[*]}" >&2
    rm -rf "$scratch"
    return 2
  }
  for file in "${RELEASE_FILES[@]}"; do
    # A git ls-files that fails can't say the file is untracked, so it fails the pin, as a git grep that fails does.
    tracked="$(git -C "$ROOT" ls-files -- ":(literal)$file")" || {
      echo "config-pins: git ls-files failed (exit $?) looking for $file, so its pin can't tell whether a release wrote it" >&2
      GREP_FAILED=$((GREP_FAILED + 1))
      rm -rf "$scratch"
      return 2
    }
    [[ -n "$tracked" ]] || continue
    released "$file" > "$scratch/$file" || {
      rm -rf "$scratch"
      return 2
    }
  done
  hits="$(git -C "$scratch" grep --no-index -lIP -- "$regex")" || grep_failed $? "--no-index -lIP" "$regex" || code=$?
  rm -rf "$scratch"
  ((code == 0)) || return "$code"
  [[ -z "$hits" ]] || {
    echo "     matched in: ${hits//$'\n'/ }"
    status=$((status > 1 ? status : 1))
  }
  return "$status"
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
# A second pin without regard to case (River's A3, #10), so a sandcastle: label, a sandcastle.yml path or a slug fails
# too. It exempts the files above and the records below, which name it only in lower case; pin_sandcastle exempts
# none of the records, so the capitalised word still fails in them.
SANDCASTLE_LOWER_EXEMPT=(
  # check_gh_repo's tests (#5): a .sandcastle/ path among a fixture's files, in the C# case, its parity case's source and
  # its row in the map.
  tests/Scripts.Tests.Unit/CheckGhRepo/CheckGhRepoTests.CheckRepo.cs
  .github/scripts/parity/check_gh_repo/024-check-repo-only-walks-scripts-github-ci-and-skills/source
  docs/migration/pytest-map-check-gh-repo.tsv
  # PR #11's post, which records its removal (sandcastle.yml and the label)
  docs/blogs/2026-11-29-pr-11-chore-standardize-on-the-repo-ci-baseline-template-phases-1-2-3-and-5.md
  # The hostile-markdown parity cases' recordings of a .sandcastle/ file (SANDCASTLE_DIR_EXEMPT below).
  .github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-2-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json"
  .github/scripts/parity/release_post/08-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-7-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/release_post/08-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_7_files%3Fper_page=100.json"
)
pin_sandcastle_i() { unnamed_i Sandcastle "${SANDCASTLE_EXEMPT[@]}" "${SANDCASTLE_LOWER_EXEMPT[@]}"; }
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
  tests/Scripts.Tests.Unit/CheckGhRepo/CheckGhRepoTests.CheckRepo.cs
  .github/scripts/parity/check_gh_repo/024-check-repo-only-walks-scripts-github-ci-and-skills/source
  docs/migration/pytest-map-check-gh-repo.tsv
  .github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-2-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/backfill_blog_posts/11-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json"
  .github/scripts/parity/release_post/08-the-hostile-markdown-corpus/expected.tree/docs/blogs/2026-03-01-pr-7-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
  ".github/scripts/parity/release_post/08-the-hostile-markdown-corpus/gh/rest.repos_o_app_pulls_7_files%3Fper_page=100.json"
  docs/adr/0002-unattended-sandcastle-on-a-hosted-runner.md
  docs/adr/0013-no-sandcastle-for-now.md
  docs/plans/2026-11-28-auth0-management-integration-plan.md # D4's row in its decisions table
)
pin_sandcastle_dir() { unnamed .sandcastle/ "${SANDCASTLE_DIR_EXEMPT[@]}"; }
# No tracked file holds an email address outside GitHub's, a bot's or a reserved example domain's, so the maintainer's
# personal address, removed in phase 2, can't come back (Mal's review, #10). The allowlist names no personal domain, so
# this file doesn't publish the one it keeps out; any other provider fails the same way. The address ends at the first
# character that isn't an ASCII letter, digit or "_", not at a \b: git grep -P makes \b Unicode-aware in a UTF-8 locale,
# and .NET's always is, so an address followed by a letter such as é would go unmatched. The letters are spelled in
# both cases rather than matched caselessly: a caseless match folds the long s (U+017F) and the Kelvin sign (U+212A) into
# ASCII letters, git grep -P only in a UTF-8 locale and .NET only the Kelvin sign, so the engines and locales disagreed
# on text holding either (River's R1). Spelled this way, every class is ASCII in each of them. ReleasePost.EmailPattern
# reads this pattern too, and so do scripts/squad-state-sync.sh and scripts/squad-state-cutover.mjs, which each read
# its assignment from this file's text (#316). They depend on its shape: one line that starts with the name, an equals
# sign and a single quote, and ends at the closing quote, with no second line of that shape; each refuses unless it
# finds exactly one.
EMAIL_OUTSIDE_ALLOWLIST='[A-Za-z0-9._%+-]@(?!(?:[A-Za-z0-9-]+\.)*(?:[Gg][Ii][Tt][Hh][Uu][Bb]\.[Cc][Oo][Mm]|[Aa][Nn][Tt][Hh][Rr][Oo][Pp][Ii][Cc]\.[Cc][Oo][Mm]|[Ee][Xx][Aa][Mm][Pp][Ll][Ee]\.(?:[Cc][Oo][Mm]|[Oo][Rr][Gg]|[Nn][Ee][Tt])|[A-Za-z0-9-]+\.(?:[Tt][Ee][Ss][Tt]|[Ee][Xx][Aa][Mm][Pp][Ll][Ee]|[Ii][Nn][Vv][Aa][Ll][Ii][Dd]|[Ll][Oo][Cc][Aa][Ll][Hh][Oo][Ss][Tt]))(?![A-Za-z0-9-]|\.[A-Za-z0-9]))[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}(?![A-Za-z0-9_])'
pin_email() { unmatched "$EMAIL_OUTSIDE_ALLOWLIST" .github/ci/tests/config-pins.test.sh; }
# A /home/<name> path other than CI's runner or a placeholder: Q38's pin below, and scripts/squad-state-sync.sh and
# scripts/squad-state-cutover.mjs, which read this assignment the same way (#316: one line of the shape described above, and
# no second), so the pin, the state push and the cutover's pre-scan refuse the same paths.
HOME_PATH_PATTERN='/home/(?!(?:runner|user|username|u)(?![\w.-]))[\w.-]'
readonly HOME_PATH_PATTERN
# readonly, as result and unmatched are where they're defined: no line after these can redefine result, unmatched or
# pin_email, or change EMAIL_OUTSIDE_ALLOWLIST (printf -v, read, a second assignment), in either mode. Bash refuses a
# later definition, printing "readonly function", and the original keeps running; with no set -e, the refusal itself
# doesn't fail the run. That is all they enforce (#123). A line placed before them, or one that works around the
# functions instead of redefining them, can still turn the email pin green: a FAILED=0 or a trap 'exit 0' EXIT; a DEBUG
# trap that skips the email result; a redefined term_pins, which isn't readonly; git shadowed by a function, PATH or
# hash, or pointed elsewhere by a GIT_* export or a changed ROOT; an alias of result, unmatched or pin_email, anywhere;
# a definition made readonly above the original (with no set -e the script carries on with it); a shadowed builtin such
# as type, declare, grep or command; or an edit to a pinned function's body. Nor can they guard against the PR that
# edits this file: on a PR, PR description and markdownlint run the base's copy (#256), but Hook tests and the pre-push
# hook run the PR's, to test it. Arbitrary bash in this file can defeat any check in it;
# review is the control.
readonly EMAIL_OUTSIDE_ALLOWLIST
readonly -f pin_email

# The forbidden-term pins: what no tracked file may name, but the files each one exempts.
term_pins() {
  pin_sandcastle
  result "D4: nothing tracked but the files SANDCASTLE_EXEMPT lists names Sandcastle" $?
  pin_sandcastle_i
  result "D4: nothing tracked but those and the files SANDCASTLE_LOWER_EXEMPT lists names it in any case" $?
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
  # The variable that once switched scratch_failures off (#102) doesn't come back, in a release post or PR body either.
  # Its name is written in two parts, so this file doesn't hold it and needs no exemption.
  unnamed "CONFIG_PINS_SCRATCH""_RUN"
  result "no tracked file names the variable that switched the scratch check off" $?
  pin_email
  result "nothing tracked holds an email address outside GitHub, a bot or a reserved example domain" $?
}

# Copilot's review needs no instructions file here (Q29 a, #197; #217 lets it stand in for Claude's), so the tooling that only kept its instructions in step with a review skill
# stays gone: no workflow, pre-push step, script, test or instructions file, and nothing that runs, lists or ignores one. The
# exempt files are Squad's (it writes them), the release posts and the parity record, and the ADR and plan that record them.
# This isn't a term pin: the release post for a PR that touches one of these names it. So do the card and release tables the release writes
# from that post, so the pin reads README.md, docs/README.md and docs/index.html without them (unmatched_but_releases, #213).
COPILOT_SYNC_EXEMPT=(
  .github/ci/tests/config-pins.test.sh
  .github/agents/squad.agent.md
  .github/skills/squad-version-check/SKILL.md
  docs/blogs
  docs/migration
  docs/adr/0016-fixes-to-template-owned-files-are-tracked-for-the-port.md
  docs/plans/2026-11-28-auth0-management-integration-plan.md
)
COPILOT_SYNC_PATTERN='(?i)sync-copilot-review|copilot[- _]?review[- _]?sync|copilot[- _]?sync|copilot[- _](review[- _])?instructions'
pin_copilot_sync() { unmatched_but_releases "$COPILOT_SYNC_PATTERN" "${COPILOT_SYNC_EXEMPT[@]}"; }
# The pins that exempt docs/blogs, and so read the files a release writes without its blocks: the exit of the one that ran (#213).
release_pins() {
  local code
  pin_copilot_sync
  code=$?
  result "#197: nothing tracked but the files COPILOT_SYNC_EXEMPT lists names the Copilot review sync tooling" "$code"
  return "$code"
}

if [[ $RELEASES_ONLY == true ]]; then
  release_pins
  exit
fi

if [[ $TERMS_ONLY == true ]]; then
  term_pins
  echo
  echo "config pins (terms only): $PASSED passed, $FAILED failed"
  [[ $GREP_FAILED -eq 0 ]] || exit 2
  [[ $FAILED -eq 0 ]]
  exit
fi

[[ "$(tr -d '[:space:]' < "$ROOT/.github/ci/coverage-threshold")" == 95 ]]
result "D6: .github/ci/coverage-threshold is 95" $?
has .gitignore .squad/orchestration-log/ .squad/log/ .squad/decisions/inbox/ .squad/sessions/ .squad/.scratch/ .squad/.cache/ \
  .squad/backend/ .squad-workstream "*.local-backup"
result "D11: .gitignore keeps the Squad runtime block" $?
# The lines alone don't prove the paths are ignored: a later !rule would undo one. --no-index asks .gitignore, not the index.
for path in .squad/orchestration-log/a.md .squad/log/a.md .squad/decisions/inbox/a.md .squad/sessions/a.json \
  .squad/.scratch/a .squad/.cache/a .squad/backend/state.json .squad/backend/locks/a.lock .squad-workstream x.local-backup; do
  git -C "$ROOT" check-ignore -q --no-index -- "$path"
  result "D11: .gitignore ignores $path" $?
done
# Q37 a commits the team state Squad writes on this machine, and Q38 a writes its home paths as ~/: a /home/<name>/ path
# names the machine's user. So no tracked file, .squad/ and .claude/ included, names one but CI's runner or a placeholder.
home_path_files() {
  local hits
  hits="$(git -C "$ROOT" grep -lIP -- "$HOME_PATH_PATTERN" -- .)" \
    || grep_failed $? -lIP "a /home/<name> path" || return
  [[ -z "$hits" ]] || {
    echo "     matched in: ${hits//$'\n'/ }"
    return 1
  }
}
home_path_files
result "Q38: no tracked file names a /home/ path but /home/runner or a placeholder" $?
has .markdownlint-cli2.jsonc '    ".squad/**",' '    ".github/skills/**",' '    ".github/agents/**",' '    ".claude/agents/**",'
result "D11: markdownlint ignores the files Squad writes" $?
has .markdownlint-cli2.jsonc '    "CLAUDE.md",'
result "D11: markdownlint ignores the root CLAUDE.md, whose block Squad writes" $?
has .yamllint.yml '  .squad/' '  .github/workflows/squad-heartbeat.yml' '  .github/workflows/squad-issue-assign.yml' \
  '  .github/workflows/squad-triage.yml' '  .github/workflows/sync-squad-labels.yml'
result "D11: yamllint ignores .squad/ and the Squad workflows" $?
grep -q '^\[{\.squad/\*\*,' "$ROOT/.editorconfig"
result "D11: .editorconfig leaves the files Squad writes alone" $?
# L2 (#10): key, certificate and local-secret files are ignored wherever they are, so one left in the work tree isn't
# swept into a commit by git add -A. --no-index asks .gitignore, not the index, so a tracked file can't hide a gap.
for path in server.pem certs/tls.key id_rsa id_rsa.pub .ssh/id_rsa_work secrets.json src/UI/secrets.json \
  appsettings.Development.local.json src/UI/appsettings.Production.local.json client.p12 certs/client.p12; do
  git -C "$ROOT" check-ignore -q --no-index -- "$path"
  result ".gitignore ignores $path" $?
done
[[ ! -e "$ROOT/.github/workflows/sandcastle.yml" ]]
result "D4: there is no Sandcastle workflow" $?
gone scripts/gate.sh .github/ci/gate-checks.sh .github/ci/tests/gate-checks.test.sh
result "no scripts/gate.sh or gate-checks.sh: .github/hooks/pre-push runs the local checks" $?
gone .github/workflows/owned-files.yml .github/scripts/check_owned_files.py .github/scripts/tests/test_check_owned_files.py
result "no Owned-files check: the repo owns every file it has" $?
gone .github/workflows/copilot-review-sync.yml .github/hooks/pre-push.d/14-copilot-sync.sh scripts/sync-copilot-review.sh \
  scripts/tests/sync-copilot-review.test.sh .github/copilot-instructions.md
result "#197: no Copilot review sync workflow, pre-push step, script, test or copilot-instructions.md" $?
release_pins
# no_py_files: true when git tracks no *.py file, anywhere in the tree. The scripts and their tests are C# and xUnit (#2), so a
# tracked .py is a Python script or test coming back. A git ls-files that fails fails the pin too.
no_py_files() {
  local tracked
  tracked="$(git -C "$ROOT" ls-files -- '*.py')" || {
    echo "     git ls-files failed, so the pin can't tell which .py files are tracked"
    return 2
  }
  [[ -z "$tracked" ]] || {
    echo "     tracked: ${tracked//$'\n'/ }"
    return 1
  }
}
no_py_files
result "no tracked *.py file: git ls-files '*.py' is empty" $?
# no_stray_pnpm_files: true when git tracks the root pnpm-lock.yaml and pnpm-workspace.yaml and no other file of
# either name. pnpm runs as a workspace from the root (#214), so one below it is a stray that a pnpm install inside
# src/UI/ wrote. Needing both root files keeps them tracked, and keeps the pin from passing when its pathspecs match
# nothing. A git ls-files that fails fails the pin too.
no_stray_pnpm_files() {
  local tracked strays name
  tracked="$(git -C "$ROOT" ls-files -- ':(glob)**/pnpm-lock.yaml' ':(glob)**/pnpm-workspace.yaml')" || {
    echo "     git ls-files failed, so the pin can't tell which pnpm files are tracked"
    return 2
  }
  for name in pnpm-lock.yaml pnpm-workspace.yaml; do
    grep -qxF "$name" <<< "$tracked" || {
      echo "     the root $name isn't tracked"
      return 1
    }
  done
  strays="$(grep -vxE 'pnpm-(lock|workspace)\.yaml' <<< "$tracked")"
  [[ -z "$strays" ]] || {
    echo "     tracked: ${strays//$'\n'/ }"
    return 1
  }
}
no_stray_pnpm_files
result "#214: git tracks the root pnpm-lock.yaml and pnpm-workspace.yaml and no other copy" $?
# stray_pnpm_case <name> <expected exit> <path>...: no_stray_pnpm_files on a scratch repo where only the paths are
# tracked, each force-added past .gitignore. The scratch git reads no global or system config, has HOME in the
# scratch folder and runs no hooks, and the variables a calling hook may set (GIT_DIR and the like) are unset.
stray_pnpm_case() {
  local name="$1" expected="$2" scratch repo code
  shift 2
  scratch="$(mktemp -d)" || {
    result "#214 self-test: $name: could not make its scratch directory" 1
    return
  }
  repo="$scratch/repo"
  (
    unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_OBJECT_DIRECTORY GIT_COMMON_DIR GIT_CEILING_DIRECTORIES
    export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 HOME="$scratch"
    git init -q "$repo" && git -C "$repo" config core.hooksPath /dev/null || exit 3
    printf 'pnpm-lock.yaml\npnpm-workspace.yaml\n' > "$repo/.gitignore"
    for path in "$@"; do
      mkdir -p "$repo/$(dirname "$path")" && echo "lockfileVersion: '9.0'" > "$repo/$path" || exit 3
      git -C "$repo" add -f -- "$path" || exit 3
    done
    ROOT="$repo" no_stray_pnpm_files > /dev/null
  )
  code=$?
  rm -rf "$scratch"
  [[ $code == "$expected" ]]
  result "#214 self-test: $name (exit $expected)" $?
}
stray_pnpm_case "passes with just the root files tracked" 0 pnpm-lock.yaml pnpm-workspace.yaml
stray_pnpm_case "fails on a nested src/UI/sub/ stray" 1 pnpm-lock.yaml pnpm-workspace.yaml src/UI/sub/pnpm-lock.yaml
stray_pnpm_case "fails on a stray outside src/" 1 pnpm-lock.yaml pnpm-workspace.yaml tests/pnpm-workspace.yaml
stray_pnpm_case "fails when the root pnpm-workspace.yaml isn't tracked" 1 pnpm-lock.yaml
stray_pnpm_case "fails when the root pnpm-lock.yaml isn't tracked" 1 pnpm-workspace.yaml
stray_pnpm_case "fails when no pnpm file is tracked" 1
# #214: .gitignore ignores a stray below the root at any depth, in or out of src/, but never the root ones. --no-index
# asks .gitignore, not the index.
for path in src/UI/pnpm-lock.yaml src/UI/pnpm-workspace.yaml src/Other/pnpm-lock.yaml src/Other/pnpm-workspace.yaml \
  src/UI/sub/pnpm-lock.yaml src/UI/sub/pnpm-workspace.yaml tests/pnpm-lock.yaml tests/pnpm-workspace.yaml; do
  git -C "$ROOT" check-ignore -q --no-index -- "$path"
  result "#214: .gitignore ignores $path" $?
done
for path in pnpm-lock.yaml pnpm-workspace.yaml; do
  ! git -C "$ROOT" check-ignore -q --no-index -- "$path"
  result "#214: .gitignore doesn't ignore the root $path" $?
done
# pytest and ruff went with the last Python test (#6): no pins, hook steps, CI job, Dependabot entry or ignore rules for them.
gone .github/scripts/requirements-tests.txt .github/hooks/pre-push.d/76-ruff.sh .github/hooks/pre-push.d/78-pytest.sh \
  .github/hooks/tests/fakes/python3.sh .github/hooks/tests/fakes/venv-python.sh
result "no requirements-tests.txt, 76-ruff or 78-pytest step, or the steps' fake pythons" $?
! grep -qE '^  python-tests:' "$ROOT/.github/workflows/ci.yml"
result "ci.yml has no python-tests job" $?
! grep -qF 'package-ecosystem: "pip"' "$ROOT/.github/dependabot.yml"
result "dependabot.yml has no pip entry" $?
! grep -qE 'venv-tests|pytest_cache' "$ROOT/.gitignore" "$ROOT/.markdownlint-cli2.jsonc" "$ROOT/.yamllint.yml"
result ".gitignore, .markdownlint-cli2.jsonc and .yamllint.yml name no .venv-tests/ or .pytest_cache/" $?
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
# post_claude_review.cs, check_gh_repo.cs and claude_review_steps.cs are the entry scripts a test project compiles, where dotnet
# format reads a #! line wrong, and a workflow builds each from the base branch as one file, so none has one; the other entry
# scripts keep theirs.
for script in post_claude_review.cs check_gh_repo.cs claude_review_steps.cs; do
  ! head -n 1 "$ROOT/.github/scripts/$script" | grep -q '^#!'
  result "$script has no #! line" $?
done
# shebanged: the number of entry scripts but those three, or 1 when one doesn't open with the #! line.
shebanged() {
  local script count=0
  for script in "$ROOT"/.github/scripts/[a-z]*.cs; do
    if [[ "$script" != */post_claude_review.cs && "$script" != */check_gh_repo.cs && "$script" != */claude_review_steps.cs ]]; then
      if [[ "$(head -n 1 "$script")" != '#!/usr/bin/env dotnet' ]]; then
        echo "     no #! line: ${script#"$ROOT"/}"
        return 1
      fi
      count=$((count + 1))
    fi
  done
  [[ $count == 11 ]]
}
shebanged
result "the other 11 entry scripts open with #!/usr/bin/env dotnet" $?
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
# still_named -i <text> <path>...: the same, without regard to case, for a case-blind pin's exemptions.
still_named() {
  local text path stale=() case=()
  [[ "$1" != -i ]] || {
    case=(-i)
    shift
  }
  text="$1"
  shift
  for path in "$@"; do
    [[ -n "$(git -C "$ROOT" ls-files -- ":(literal)$path")" ]] || continue
    git -C "$ROOT" grep -qF "${case[@]}" -- "$text" -- ":(literal)$path" || stale+=("$path")
  done
  [[ ${#stale[@]} -eq 0 ]] || {
    echo "     no longer names $text: ${stale[*]}"
    return 1
  }
}
still_named Sandcastle "${SANDCASTLE_EXEMPT[@]}"
result "every file SANDCASTLE_EXEMPT lists still names Sandcastle" $?
still_named -i sandcastle "${SANDCASTLE_LOWER_EXEMPT[@]}"
result "every file SANDCASTLE_LOWER_EXEMPT lists still names sandcastle" $?
still_named .sandcastle/ "${SANDCASTLE_DIR_EXEMPT[@]}"
result "every file SANDCASTLE_DIR_EXEMPT lists still names .sandcastle/" $?
still_named check_owned_files "${CHECK_OWNED_FILES_EXEMPT[@]}"
result "every file CHECK_OWNED_FILES_EXEMPT lists still names check_owned_files" $?
still_named re-Apply "${RE_APPLY_EXEMPT[@]}"
result "every file RE_APPLY_EXEMPT lists still names re-Apply" $?

# A git grep that fails (exit 2 or more; 1 is no match) fails the pin that ran it, naming the grep on stderr, and
# --terms-only exits 2, so check-blog-posts.sh can tell it from a term hit (#94). A git built without PCRE exits 128 on grep -P.
# Each case puts a git first on PATH that exits with the given status on grep and runs the real git otherwise.
grep_failures() {
  local scratch status shim helper err code out ok fails
  scratch="$(mktemp -d)" || {
    result "grep_failures could not make its scratch directory" 1
    return 1
  }
  git init -q "$scratch/repo"
  for status in 1 2 128; do
    shim="$scratch/shim-$status"
    mkdir "$shim"
    # The shebang and the real git are resolved before the shim folder goes on PATH, so the shim can't find itself.
    # shellcheck disable=SC2016 # the shim's own $3 and $@, written as they are
    printf '#!%s\n[[ "${3:-}" == grep ]] && exit %d\nexec %q "$@"\n' "$(type -P bash)" "$status" "$(type -P git)" \
      > "$shim/git"
    chmod +x "$shim/git"
    for helper in unnamed unnamed_i unmatched unmatched_but_releases; do
      # The assignments hold only for the call, and the substitution's subshell keeps any change from this shell.
      err="$({ ROOT="$scratch/repo" PATH="$shim:$PATH" "$helper" Sandcastle > /dev/null; } 2>&1)"
      code=$? ok=0
      if [[ $status == 1 ]]; then
        [[ $code == 0 && -z "$err" ]] || ok=1
        result "$helper reads a git grep exit 1 as no hits" "$ok"
      else
        [[ $code == 2 && "$err" == *"git grep"*"failed (exit $status)"*Sandcastle* ]] || ok=1
        result "$helper fails with exit 2 and names the grep when git grep exits $status" "$ok"
      fi
    done
  done
  # unmatched_but_releases runs a second git grep, --no-index over the release files without their blocks: when only that one
  # fails, the pin fails too (#213).
  shim="$scratch/shim-no-index"
  mkdir "$shim"
  # shellcheck disable=SC2016 # the shim's own $3, $4 and $@, written as they are
  printf '#!%s\n[[ "${3:-}" == grep && "${4:-}" == --no-index ]] && exit 128\nexec %q "$@"\n' "$(type -P bash)" "$(type -P git)" \
    > "$shim/git"
  chmod +x "$shim/git"
  err="$({ ROOT="$scratch/repo" PATH="$shim:$PATH" unmatched_but_releases Sandcastle > /dev/null; } 2>&1)"
  code=$? ok=0
  [[ $code == 2 && "$err" == *"git grep --no-index"*"failed (exit 128)"*Sandcastle* ]] || ok=1
  result "unmatched_but_releases fails with exit 2 and names the grep when only its --no-index git grep exits 128" "$ok"
  # It asks git ls-files whether each release file is tracked: when that fails, the pin fails and counts it in GREP_FAILED, rather
  # than skip the file and pass.
  shim="$scratch/shim-ls-files"
  mkdir "$shim"
  # shellcheck disable=SC2016 # the shim's own $3 and $@, written as they are
  printf '#!%s\n[[ "${3:-}" == ls-files ]] && exit 128\nexec %q "$@"\n' "$(type -P bash)" "$(type -P git)" > "$shim/git"
  chmod +x "$shim/git"
  err="$({
    ROOT="$scratch/repo" PATH="$shim:$PATH" unmatched_but_releases Sandcastle > /dev/null
    echo "exit $?, GREP_FAILED $GREP_FAILED" >&2
  } 2>&1)"
  ok=0
  [[ "$err" == *"config-pins: git ls-files failed (exit 128)"*README.md*"exit 2, GREP_FAILED $((GREP_FAILED + 1))" ]] || ok=1
  result "unmatched_but_releases fails with exit 2 and counts it when git ls-files exits 128" "$ok"
  # Its own mktemp and its released call fail the pin too (#218): a mktemp first on PATH that exits 1, and a tracked README.md
  # deleted from the work tree, which released's perl can't open.
  shim="$scratch/shim-mktemp"
  mkdir "$shim"
  printf '#!%s\nexit 1\n' "$(type -P bash)" > "$shim/mktemp"
  chmod +x "$shim/mktemp"
  err="$({ ROOT="$scratch/repo" PATH="$shim:$PATH" unmatched_but_releases Sandcastle > /dev/null; } 2>&1)"
  code=$? ok=0
  [[ $code == 2 && "$err" == *"config-pins: mktemp couldn't make the scratch folder"* ]] || ok=1
  result "unmatched_but_releases fails with exit 2 and names mktemp when mktemp fails" "$ok"
  if printf 'x\n' > "$scratch/repo/README.md" && git -C "$scratch/repo" add README.md && rm "$scratch/repo/README.md"; then
    err="$({ ROOT="$scratch/repo" unmatched_but_releases Sandcastle > /dev/null; } 2>&1)"
    code=$? ok=0
    [[ $code == 2 && "$err" == *"config-pins: perl could not read README.md"* ]] || ok=1
  else
    ok=1
  fi
  result "unmatched_but_releases fails with exit 2 and names the file when released can't read it" "$ok"
  git -C "$scratch/repo" rm -q --cached README.md || result "grep_failures could not untrack README.md" 1
  out="$(PATH="$scratch/shim-128:$PATH" bash "${BASH_SOURCE[0]}" --terms-only "$scratch/repo" 2> "$scratch/err")"
  code=$? ok=0
  # Every pin that ran a grep fails and says so on stderr, and the run exits 2, not 1, the exit for a term hit.
  fails="$(grep -c '^FAIL - ' <<< "$out")"
  [[ $code == 2 && $fails -gt 0 && $fails == "$(grep -c 'git grep .*failed (exit 128)' "$scratch/err")" ]] || ok=1
  result "--terms-only exits 2 when git grep exits 128, with a FAIL and a git grep error for each pin" "$ok"
  out="$(PATH="$scratch/shim-1:$PATH" bash "${BASH_SOURCE[0]}" --terms-only "$scratch/repo" 2>&1)"
  code=$? ok=0
  [[ $code == 0 && "$out" == *", 0 failed" ]] || ok=1
  result "--terms-only passes when git grep exits 1, finding nothing" "$ok"
  rm -rf "$scratch"
}
grep_failures

# The ADR and plan exemptions, on scratch repos: each of the four pins above passes on just the files it lists, and
# still fails on any other file naming its word, a new ADR or another plan included.
# planted <scratch> <pin function> <path> <text>: the pin's exit with only <path>, holding <text>, tracked in a new
# repo under <scratch>. 1 is a hit and 2 a failed grep, so a case that expects a hit scores $? != 1, not ! $? (#94).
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
SANDCASTLE_DOCS="$ADR/0002-unattended-sandcastle-on-a-hosted-runner.md $ADR/0013-no-sandcastle-for-now.md
  $ADR/README.md $PLAN_FILE"
# Each pin, its word, and the docs/ files it exempts. pin_sandcastle's are the ADRs' and the plan's alone, so the
# capitalised word fails in the records pin_sandcastle_i exempts.
EXEMPTION_CASES=(
  "pin_sandcastle Sandcastle $SANDCASTLE_DOCS"
  # The case-blind pin: a lower-case sandcastle: label fails, and passes in its files and the ADRs and plan.
  "pin_sandcastle_i sandcastle:needs-human $SANDCASTLE_DOCS
    docs/blogs/2026-11-29-pr-11-chore-standardize-on-the-repo-ci-baseline-template-phases-1-2-3-and-5.md
    $BACKFILL_11/expected.tree/docs/blogs/2026-03-01-pr-2-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
    $BACKFILL_11/gh/rest.repos_o_app_pulls_2_files%3Fper_page=100.json
    $RELEASE_08/expected.tree/docs/blogs/2026-03-01-pr-7-fix-n-code-k-i-amp-quoted-back-pipe-site-after.md
    $RELEASE_08/gh/rest.repos_o_app_pulls_7_files%3Fper_page=100.json"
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
# listed <path> <path>...: true when the first path is one of the others, compared as literal strings.
listed() {
  local path="$1" other
  shift
  for other in "$@"; do [[ "$other" == "$path" ]] && return 0; done
  return 1
}
exemptions() {
  local scratch case pin word path fields exempt all=() others
  scratch="$(mktemp -d)" || {
    result "exemptions could not make its scratch directory" 1
    return 1
  }
  # read -a splits each case on whitespace without globbing it, so a path holding *, ? or [ is the path, not a pattern.
  for case in "${EXEMPTION_CASES[@]}"; do
    read -r -d '' -a fields <<< "$case"
    all+=("${fields[@]:2}")
  done
  for case in "${EXEMPTION_CASES[@]}"; do
    read -r -d '' -a fields <<< "$case"
    pin="${fields[0]}" word="${fields[1]}" exempt=("${fields[@]:2}")
    # Another pin's exemptions aren't this one's.
    others=()
    for path in "${all[@]}"; do
      listed "$path" "${exempt[@]}" "${others[@]}" || others+=("$path")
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
      result "$pin still fails on $path naming $word" "$(($? != 1))"
    done
    for path in "${exempt[@]}"; do
      planted "$scratch" "$pin" "$path" "We dropped $word."
      result "$pin passes on $path naming $word" $?
    done
  done
  rm -rf "$scratch"
}
exemptions

# The case-blind pin doesn't widen the case-sensitive one (Mal's review, #10): the capitalised word fails in a file
# only the case-blind pin exempts, and in the files that named it in lower case before #10 and no longer do.
widened() {
  local scratch path
  scratch="$(mktemp -d)" || {
    result "widened could not make its scratch directory" 1
    return 1
  }
  for path in "${SANDCASTLE_LOWER_EXEMPT[@]}" .github/scripts/tests/pr-automerge.test.mjs \
    .github/ci/tests/check-blog-posts.test.sh tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs; do
    planted "$scratch" pin_sandcastle "$path" "We dropped Sandcastle."
    result "pin_sandcastle still fails on $path naming Sandcastle" "$(($? != 1))"
  done
  for path in .github/scripts/tests/pr-automerge.test.mjs .github/ci/tests/check-blog-posts.test.sh \
    tests/Scripts.Tests.Unit/ReleasePost/ReleasePostTests.Sections.cs; do
    planted "$scratch" pin_sandcastle_i "$path" "It held sandcastle:needs-human PRs."
    result "pin_sandcastle_i fails on $path naming sandcastle:needs-human" "$(($? != 1))"
  done
  rm -rf "$scratch"
}
widened

# The #197 pin reads only the blocks a release writes without it (#213). Each case is a scratch repo holding one file, which names
# the instructions file in or around those blocks: pin_copilot_sync passes when ReleasePost wrote the mention and fails otherwise.
# released_case <scratch> <pass|fail> <path> <text>: one case, its text written with printf %b.
released_case() {
  local repo="$1/$2-${3//\//-}-$((++RELEASED_CASES))" code
  # A case whose file isn't written and tracked would pass on nothing, so a setup step that fails fails the case.
  if ! { mkdir -p "$repo/$(dirname "$3")" && git -C "$repo" init -q && printf '%b' "$4" > "$repo/$3" \
    && git -C "$repo" -c core.autocrlf=false add -A; }; then
    result "released_case could not set up its repo for $3: ${4//\\n/ }" 1
    return 1
  fi
  (ROOT="$repo" && pin_copilot_sync > /dev/null)
  code=$?
  # 1 is a hit and 2 a failed grep, so a case that expects a hit scores $code != 1 (#94).
  if [[ $2 == pass ]]; then
    result "pin_copilot_sync passes on $3 naming the instructions file: ${4//\\n/ }" "$code"
  else
    result "pin_copilot_sync still fails on $3 naming the instructions file: ${4//\\n/ }" "$((code != 1))"
  fi
}
RELEASED_CASES=0
released_blocks() {
  local scratch p=.github/copilot-instructions.md r='<!-- RELEASES_START -->' re='<!-- RELEASES_END -->'
  local h='        <!-- RELEASES_HTML_START -->' he='        <!-- RELEASES_HTML_END -->'
  local b='        <!-- BLOGS_HTML_START -->' be='        <!-- BLOGS_HTML_END -->'
  local l='<!-- BLOG_START -->' le='<!-- BLOG_END -->'
  scratch="$(mktemp -d)" || {
    result "released_blocks could not make its scratch directory" 1
    return 1
  }
  # What a release writes: a README table row in either of two blocks, docs/README.md's copy, and the docs/index.html table and card.
  released_case "$scratch" pass README.md "# A\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" pass README.md "# A\n$r\nx\n$re\nmid\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" pass docs/README.md "# A\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" pass docs/index.html "<main>\n$h\n<td>Remove $p</td>\n$he\n$b\n<p>Removes $p.</p>\n$be\n</main>\n"
  # The block's markers stay where the release writes them, so the text either side of one doesn't join into a name.
  released_case "$scratch" pass README.md "copilot$r\nx\n${re}-sync\n"
  released_case "$scratch" pass README.md "copilot$r\nx\n${re}sync\n"
  # UpdateReadme's ReleasesBlock has no anchor, so a README START after other text on its line starts a block, and two blocks can share
  # a line. ReadText reads \r\n and a lone \r as line breaks, so either can start a docs/index.html line, and a tab is indent there too.
  released_case "$scratch" pass README.md "Intro $r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" pass README.md "$r x $re$r | v1 | Remove $p | $re\n"
  released_case "$scratch" pass docs/index.html "<main>\r\n$b\r\n<p>Removes $p.</p>\r\n$be\r\n</main>\r\n"
  released_case "$scratch" pass docs/index.html "<p>x</p>\r$b\n<p>Removes $p.</p>\n$be\n"
  released_case "$scratch" pass docs/index.html "\t<!-- BLOGS_HTML_START -->\n<p>Removes $p.</p>\n$be\n"
  # UpdateIndexHtml replaces RELEASES_HTML first, then BLOGS_HTML in what that leaves, so a BLOGS_HTML block holding a whole
  # RELEASES_HTML block goes, and so does a legacy BLOG block before a README's RELEASES block.
  released_case "$scratch" pass docs/index.html "$b\n$h\nx\n$he\n<p>Removes $p.</p>\n$be\n"
  released_case "$scratch" pass README.md "$l\nold\n$le\n$r\n| v1 | Remove $p |\n$re\n"
  # Anything else: the text outside the blocks, between two of them, in docs/index.html's second BLOGS_HTML block, after a START
  # marker that isn't the first thing on its line, after a START with no END, in a block of the other file's name, or another file.
  released_case "$scratch" fail README.md "# A\nRemove $p\n$r\nx\n$re\n"
  released_case "$scratch" fail README.md "$r\nx\n$re\nRemove $p\n$r\nx\n$re\n"
  released_case "$scratch" fail docs/index.html "$b\nx\n$be\n$b\n<p>Removes $p.</p>\n$be\n"
  released_case "$scratch" fail docs/index.html "<p>See <!-- BLOGS_HTML_START --> $p <!-- BLOGS_HTML_END --></p>\n"
  released_case "$scratch" fail README.md "$r\n| v1 | Remove $p |\n"
  released_case "$scratch" fail docs/index.html "$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" fail README.md "$h\n<td>Remove $p</td>\n$he\n"
  released_case "$scratch" fail docs/notes.md "$r\n| v1 | Remove $p |\n$re\n"
  # A block the release replaces leaves its END marker where it was, so a START later on that line doesn't start a line (Zoe's F1), in
  # either order. A START nested in another block ends at the first END, and so does a BLOGS_HTML block whose START was inside the
  # RELEASES_HTML block the release replaced first.
  released_case "$scratch" fail docs/index.html "$h\nx\n$he $b\n<p>Removes $p.</p>\n$be\n"
  released_case "$scratch" fail docs/index.html "$b\nx\n$be $h\n<td>Remove $p</td>\n$he\n"
  released_case "$scratch" fail README.md "$r\nx\n$r\ny\n$re\nRemove $p\n$re\n"
  released_case "$scratch" fail docs/index.html "$h\n$b\nx\n$he\n<p>Removes $p.</p>\n$be\n"
  # A lone \r is a line break to ReleasePost, so its first BLOGS_HTML block is the one after it, not the second; an indent of
  # no-break spaces isn't [ \t].
  released_case "$scratch" fail docs/index.html "<p>x</p>\r$b\nx\n$be\n$b\n<p>Removes $p.</p>\n$be\n"
  released_case "$scratch" fail docs/index.html "\xc2\xa0<!-- BLOGS_HTML_START -->\n<p>Removes $p.</p>\n$be\n"
  # UpdateReadme drops each legacy BLOG block before it looks for RELEASES blocks: a START inside one starts none, the block's own
  # text is still read, as the release deletes it rather than writes it, and the text either side of it joins.
  released_case "$scratch" fail README.md "$l\n$r\n$le\nRemove $p\n$re\n"
  released_case "$scratch" fail README.md "$l\nRemove $p\n$le\n"
  released_case "$scratch" fail README.md "copilot$l\nx\n$le\n-sync\n"
  # A Dev Blog heading goes with the BLOG block under it across any whitespace .NET's \s matches, a no-break space or \x1f too, so a
  # heading inside a RELEASES block is read; text outside the blocks keeps its own bytes.
  released_case "$scratch" fail README.md "$r\n## Dev Blog $p\n\xc2\xa0$l\nx\n$le\n$re\n"
  released_case "$scratch" fail README.md "$r\n## Dev Blog $p\n\x1f$l\nx\n$le\n$re\n"
  released_case "$scratch" fail README.md "$r\nx\n$re\n\xc2\xa0Remove $p\n"
  # A file that isn't UTF-8 is one ReleasePost's ReadText stops on, so no release wrote its blocks and none is exempt (#218).
  released_case "$scratch" fail README.md "\xff\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" fail docs/index.html "\xff\n$h\n<td>Remove $p</td>\n$he\n"
  # Perl's utf8::decode takes these, .NET's strict decoder doesn't: a surrogate, a code point past U+10FFFF and a 5-byte sequence.
  released_case "$scratch" fail README.md "\xed\xa0\x80\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" fail README.md "\xf4\x90\x80\x80\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" fail README.md "\xf8\x88\x80\x80\x80\n$r\n| v1 | Remove $p |\n$re\n"
  released_case "$scratch" fail docs/index.html "\xed\xa0\x80\n$h\n<td>Remove $p</td>\n$he\n"
  # A noncharacter is valid UTF-8 to both, so its file's blocks stay exempt.
  released_case "$scratch" pass README.md "\xef\xbf\xbe\n$r\n| v1 | Remove $p |\n$re\n"
  rm -rf "$scratch"
}
released_blocks
# releases_only_case <name> <glob> [<NAME=value>...]: runs --releases-only over $scratch with those variables set, and passes when
# "<exit>:<output>" matches the glob.
releases_only_case() {
  local out
  out="$(env "${@:3}" bash "${BASH_SOURCE[0]}" --releases-only "$scratch" 2>&1)"
  out="$?:$out"
  # shellcheck disable=SC2053 # $2 is a glob
  [[ $out == $2 ]]
  result "$1" $?
}
# --releases-only runs release_pins alone over another work tree and exits with its code: 0, 1 for a hit, and 2 when a grep fails or
# the work tree can't be entered (#213).
releases_only() {
  local scratch
  scratch="$(mktemp -d)" || {
    result "releases_only could not make its scratch directory" 1
    return 1
  }
  git -C "$scratch" init -q
  releases_only_case "--releases-only passes a work tree naming nothing, with release_pins' one line" \
    "0:ok   - #197: nothing tracked but the files COPILOT_SYNC_EXEMPT lists names the Copilot review sync tooling"
  printf 'See .github/copilot-instructions.md\n' > "$scratch/notes.md"
  git -C "$scratch" add -A
  releases_only_case "--releases-only exits 1 on a hit and names the file" \
    "1:     matched in: notes.md"$'\n'"FAIL - #197: nothing tracked but*"
  mkdir "$scratch/shim"
  # shellcheck disable=SC2016 # the shim's own $3 and $@, written as they are
  printf '#!%s\n[[ "${3:-}" == grep ]] && exit 128\nexec %q "$@"\n' "$(type -P bash)" "$(type -P git)" > "$scratch/shim/git"
  chmod +x "$scratch/shim/git"
  releases_only_case "--releases-only exits 2 when its git grep fails" "2:*git grep -lIP failed (exit 128)*" "PATH=$scratch/shim:$PATH"
  bash "${BASH_SOURCE[0]}" --releases-only "$scratch/no-such-dir" > /dev/null 2>&1
  result "--releases-only exits 2 when the work tree can't be entered" "$(($? != 2))"
  rm -rf "$scratch"
}
releases_only

# listed compares paths as strings: a glob character in one is not a pattern (River's A3, #10).
listed "docs/adr/README.md" "docs/adr/*.md"
result "listed doesn't match a path against an exemption holding *" "$((! $?))"
listed "docs/a b.md" "docs/a" "b.md"
result "listed doesn't match a path holding a space against its halves" "$((! $?))"
listed "docs/adr/README.md" "docs/x.md" "docs/adr/README.md"
result "listed matches an exact path" $?

# The email pin: a personal provider's address fails, and GitHub's, a bot's and the reserved domains' pass.
emails() {
  local scratch address
  scratch="$(mktemp -d)" || {
    result "emails could not make its scratch directory" 1
    return 1
  }
  # evil.com is a registrable domain, so it's no example (#74): the hostile URL fixtures use the reserved evil.example.
  for address in someone@gmail.com a.b@outlook.com me@proton.me x@mail.example.co.uk user@evil.com x@ssh.evil.com \
    a@Qithub.com; do
    planted "$scratch/${address//[@.]/-}" pin_email docs/notes.md "Contact $address."
    result "pin_email fails on $address" "$(($? != 1))"
  done
  for address in 12345+someone@users.noreply.github.com noreply@anthropic.com dev@example.com ops@git.example.com \
    a@b.example.test user@evil.example; do
    planted "$scratch/${address//[@.+]/-}" pin_email docs/notes.md "Contact $address."
    result "pin_email passes on $address" $?
  done
  # An address that ends where a non-ASCII letter starts fails in every locale: under a UTF-8 one git grep -P turns on
  # Unicode word characters, so a \b after the domain wouldn't end it there. The letters are written as their UTF-8 bytes
  # (请, é, の), so the locale doesn't change what's planted. The ASCII endings behave as they did with \b.
  local locale ending name
  for locale in C C.UTF-8; do
    for ending in $'\xe8\xaf\xb7' $'\xc3\xa9' $'\xe3\x81\xae' -x " x"; do
      name="$locale-$(printf '%s' "$ending" | od -An -tx1 | tr -d ' \n')"
      LC_ALL="$locale" planted "$scratch/$name" pin_email docs/notes.md "Contact someone@gmail.com${ending}."
      result "pin_email fails on an address followed by \"$ending\" under LC_ALL=$locale" "$(($? != 1))"
    done
    for ending in _x 1; do
      LC_ALL="$locale" planted "$scratch/$locale-$ending" pin_email docs/notes.md "Contact someone@gmail.com${ending}."
      result "pin_email passes on an address followed by \"$ending\" under LC_ALL=$locale" $?
    done
  done
  # The long s (U+017F, ſ) and the Kelvin sign (U+212A, K) are the two characters a caseless match folds into an ASCII letter, and git
  # grep -P folds both only in a UTF-8 locale, so pin_email spells its letters in both cases instead (River's R1). Each ends an address and
  # breaks a domain the same way in every locale, as any other non-ASCII letter does.
  local text
  for locale in C C.UTF-8; do
    for text in "someone@gmail.com"$'\xc5\xbf' "someone@gmail.com"$'\xe2\x84\xaa'"1" "someone@gmail.co"$'\xc5\xbf'"_x" \
      "someone@gmail.co"$'\xe2\x84\xaa'"_x"; do
      name="$locale-$(printf '%s' "$text" | od -An -tx1 | tr -d ' \n')"
      LC_ALL="$locale" planted "$scratch/$name" pin_email docs/notes.md "Contact ${text}."
      result "pin_email fails on \"$text\" under LC_ALL=$locale" "$(($? != 1))"
    done
    for text in "dev@example.com"$'\xc5\xbf' "x@github.com"$'\xe2\x84\xaa' "x@gma"$'\xc5\xbf'"l.com" "x@gmai"$'\xe2\x84\xaa'".com" \
      "x@GitHub.COM" "x@Mail.Example.Test"; do
      name="$locale-$(printf '%s' "$text" | od -An -tx1 | tr -d ' \n')"
      LC_ALL="$locale" planted "$scratch/$name" pin_email docs/notes.md "Contact ${text}."
      result "pin_email passes on \"$text\" under LC_ALL=$locale" $?
    done
  done
  rm -rf "$scratch"
}
emails
# A pin whose git grep fails fails every planted case, the ones that expect a hit included, so a grep failure can't
# read as a hit either (#94). Each group runs again in a subshell with its own counts and a git first on PATH whose
# grep exits 128. zero_counts isn't defined yet here, so the subshell sets the counts itself.
grep_failed_groups() {
  local scratch group out ok
  scratch="$(mktemp -d)" || {
    result "grep_failed_groups could not make its scratch directory" 1
    return 1
  }
  mkdir "$scratch/shim"
  # shellcheck disable=SC2016 # the shim's own $3 and $@, written as they are
  printf '#!%s\n[[ "${3:-}" == grep ]] && exit 128\nexec %q "$@"\n' "$(type -P bash)" "$(type -P git)" > "$scratch/shim/git"
  chmod +x "$scratch/shim/git"
  for group in exemptions widened emails released_blocks; do
    out="$(
      PASSED=0 FAILED=0
      PATH="$scratch/shim:$PATH" "$group" > /dev/null 2>&1
      echo "passed=$PASSED failed=$FAILED"
    )"
    ok=0
    [[ $out =~ ^passed=0\ failed=[1-9][0-9]*$ ]] || ok=1
    result "every $group case fails when git grep exits 128 ($out)" "$ok"
  done
  rm -rf "$scratch"
}
grep_failed_groups
# The allowlist is GitHub's and Anthropic's domains and the reserved example names (RFC 2606, RFC 6761) and nothing else, so a
# registrable domain such as evil.com, which anyone can own, can't be added to it unseen (#74). The whole pattern is checked,
# not just the allowlist's group, as an edit anywhere in it changes which addresses pass: it must be EMAIL_PREFIX, the reviewed
# lower-case ALLOWED_DOMAINS with each letter spelled in both cases, and EMAIL_SUFFIX.
# An edit to EMAIL_PREFIX or EMAIL_SUFFIX changes which addresses pass as surely as one to ALLOWED_DOMAINS, so it needs the
# same security review.
ALLOWED_DOMAINS='github\.com|anthropic\.com|example\.(?:com|org|net)|[A-Za-z0-9-]+\.(?:test|example|invalid|localhost)'
EMAIL_PREFIX='[A-Za-z0-9._%+-]@(?!(?:[A-Za-z0-9-]+\.)*(?:'
EMAIL_SUFFIX=')(?![A-Za-z0-9-]|\.[A-Za-z0-9]))[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}(?![A-Za-z0-9_])'
# encase <text>: the text with each a-z letter outside a [...] bracket expression written as [Xx]. The letters are mapped
# through two fixed strings, with no case conversion, tr or sed range, so no locale changes its output (a Turkish one would
# upper-case i to the dotted İ, U+0130).
encase() {
  local LC_ALL=C text="$1" out="" char before i in_bracket=false
  local upper=ABCDEFGHIJKLMNOPQRSTUVWXYZ lower=abcdefghijklmnopqrstuvwxyz
  for ((i = 0; i < ${#text}; i++)); do
    char="${text:i:1}"
    if [[ $in_bracket == true ]]; then
      out+="$char"
      [[ "$char" != "]" ]] || in_bracket=false
    elif [[ "$char" == "[" ]]; then
      out+="$char"
      in_bracket=true
    elif [[ "$lower" == *"$char"* ]]; then
      before="${lower%%"$char"*}"
      out+="[${upper:${#before}:1}$char]"
    else
      out+="$char"
    fi
  done
  printf '%s' "$out"
}
# allowlist_case <name> <pattern> <expected status>: whether the pattern is exactly the one ALLOWED_DOMAINS makes.
allowlist_case() {
  local status=0
  [[ "$2" == "$EMAIL_PREFIX$(encase "$ALLOWED_DOMAINS")$EMAIL_SUFFIX" ]] || status=1
  [[ $status == "$3" ]]
  result "$1" $?
}
allowlist_cases() {
  allowlist_case "pin_email's allowlist names only GitHub, Anthropic and the reserved example domains" "$EMAIL_OUTSIDE_ALLOWLIST" 0
  allowlist_case "the allowlist check fails when evil.com is added back" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'[Aa][Nn]'/'[Ee][Vv][Ii][Ll]\.[Cc][Oo][Mm]|[Aa][Nn]'}" 1
  allowlist_case "the allowlist check fails when a provider's domain is added" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'[Ee][Xx][Aa][Mm][Pp][Ll][Ee]\.(?:'/'[Gg][Mm][Aa][Ii][Ll]\.[Cc][Oo][Mm]|[Ee][Xx][Aa][Mm][Pp][Ll][Ee]\.(?:'}" 1
  allowlist_case "the allowlist check fails when a reserved name is widened to any domain" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'[Ii][Nn][Vv][Aa][Ll][Ii][Dd]'/'[Ii][Nn][Vv][Aa][Ll][Ii][Dd]|[A-Za-z]+'}" 1
  allowlist_case "the allowlist check fails on a pattern it can't read" "[A-Za-z0-9._%+-]@x\.com" 1
  # Edits outside the allowlist's group change which addresses pass too, so the check reads the whole pattern.
  allowlist_case "the allowlist check fails on a second allowlist group after the first" \
    "${EMAIL_OUTSIDE_ALLOWLIST/')(?![A-Za-z0-9-]|\.[A-Za-z0-9]))'/')(?![A-Za-z0-9-]|\.[A-Za-z0-9]))(?!(?:[A-Za-z0-9-]+\.)*(?:[Gg][Mm][Aa][Ii][Ll]\.[Cc][Oo][Mm])(?![A-Za-z0-9-]|\.[A-Za-z0-9]))'}" 1
  allowlist_case "the allowlist check fails on a lookahead before the allowlist group" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'@(?!'/'@(?![Gg]mail\.com)(?!'}" 1
  allowlist_case "the allowlist check fails on a lookahead in the top-level domain" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'\.[A-Za-z]{2,}(?!'/'\.(?![Cc][Oo][Mm])[A-Za-z]{2,}(?!'}" 1
  allowlist_case "the allowlist check fails when a letter's class holds another upper-case letter ([Qg])" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'[Gg][Ii]'/'[Qg][Ii]'}" 1
  allowlist_case "the allowlist check fails when a letter's class holds another allowed letter ([Eg])" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'[Gg][Ii]'/'[Eg][Ii]'}" 1
  allowlist_case "the allowlist check fails when the end-of-domain boundary is deleted" \
    "${EMAIL_OUTSIDE_ALLOWLIST/'(?![A-Za-z0-9-]|\.[A-Za-z0-9])'/}" 1
}
allowlist_cases
# ReleasePost reads the pattern from pin_email's one-line definition and the file's one assignment of the variable it names,
# so pin_email reads EMAIL_OUTSIDE_ALLOWLIST alone and the file assigns it once, for bash and ReleasePost to read the same one.
# reads_allowlist <declare -f output>: whether the function's body is that one unmatched call.
# shellcheck disable=SC2016 # the $ is the point: the call as the function's text holds it, not an expansion
PIN_EMAIL_CALL='unmatched "$EMAIL_OUTSIDE_ALLOWLIST" .github/ci/tests/config-pins.test.sh'
reads_allowlist() {
  local lines
  mapfile -t lines <<< "$1"
  [[ ${#lines[@]} == 4 && "${lines[1]}" == "{ " && "${lines[3]}" == "}" && "${lines[2]#"${lines[2]%%[! ]*}"}" == "$PIN_EMAIL_CALL" ]]
}
# assigned_once <file>: whether the file assigns EMAIL_OUTSIDE_ALLOWLIST exactly once.
assigned_once() {
  # shellcheck disable=SC2016 # the $ is a character the name mustn't follow, not an expansion
  [[ "$(grep -cE '(^|[^$A-Za-z_])EMAIL_OUTSIDE_ALLOWLIST\+?=' "$1")" == 1 ]]
}
pin_email_definition() {
  local twice
  reads_allowlist "$(declare -f pin_email)"
  result "pin_email reads EMAIL_OUTSIDE_ALLOWLIST and exempts only this file" $?
  # A stub of pin_email as declare -f prints it, reading another variable.
  reads_allowlist "pin_email () "$'\n{ \n    unmatched "$EMAIL_OTHER" .github/ci/tests/config-pins.test.sh\n}'
  result "the pin_email definition check fails when it reads another variable" "$((! $?))"
  assigned_once "${BASH_SOURCE[0]}"
  result "config-pins.test.sh assigns EMAIL_OUTSIDE_ALLOWLIST once" $?
  # Without its scratch file, the second-assignment case fails and the readonly checks below still run.
  if twice="$(mktemp)"; then
    {
      cat "${BASH_SOURCE[0]}"
      # Written in two parts, so this line isn't an assignment the check counts in this file.
      printf '%s+=%s\n' EMAIL_OUTSIDE_ALLOWLIST "'|[Gg][Mm][Aa][Ii][Ll]'"
    } > "$twice"
    assigned_once "$twice"
    result "the assignment check fails on a second assignment" "$((! $?))"
    rm -f "$twice"
  else
    result "pin_email_definition could not make its scratch file" 1
  fi
  # Each is readonly from its definition, so no later line can redefine it or change what pin_email reads, in either mode.
  local status=0 name
  [[ "$(declare -p EMAIL_OUTSIDE_ALLOWLIST)" == "declare -r "* ]] || status=1
  result "EMAIL_OUTSIDE_ALLOWLIST is readonly" "$status"
  status=0
  for name in result unmatched pin_email; do
    grep -qxF "declare -fr $name" <<< "$(readonly -f)" || status=1
  done
  result "result, unmatched and pin_email are readonly" "$status"
  status=0
  (
    printf -v EMAIL_OUTSIDE_ALLOWLIST '%s' x 2> /dev/null
    [[ "$EMAIL_OUTSIDE_ALLOWLIST" == "$EMAIL_PREFIX$(encase "$ALLOWED_DOMAINS")$EMAIL_SUFFIX" ]]
  ) || status=1
  result "a later printf -v leaves EMAIL_OUTSIDE_ALLOWLIST the reviewed pattern" "$status"
  status=0
  (
    # shellcheck disable=SC2329 # never called: the point is that defining it fails
    pin_email() { :; }
    reads_allowlist "$(declare -f pin_email)"
  ) 2> /dev/null || status=1
  result "a second pin_email definition leaves the first in place" "$status"
}
pin_email_definition

# A group that can't make its scratch directory or file records a FAIL, so its cases can't drop out while the suite passes
# (#102). Each group is called again in a subshell, with its own counts and a TMPDIR under this file, which can't exist,
# and must count exactly one failure and name itself in it. Nothing switches this off: no variable or argument skips it, and
# --terms-only, which runs only the term pins, exits before it.
# zero_counts: set the counts to 0, in the subshell that calls it, so a group's failures are counted alone.
zero_counts() {
  PASSED=0
  FAILED=0
}
scratch_failures() {
  local group out status line check
  for group in grep_failures grep_failed_groups exemptions widened emails released_blocks releases_only pin_email_definition; do
    out="$(
      zero_counts
      TMPDIR="${BASH_SOURCE[0]}/no-such-dir" "$group" 2>&1
      echo "failed=$FAILED"
    )"
    line="FAIL - $group could not make its scratch directory"
    [[ $group != pin_email_definition ]] || line="FAIL - $group could not make its scratch file"
    status=0
    [[ "${out##*failed=}" == 1 ]] || status=1
    grep -qxF "$line" <<< "$out" || status=1
    # pin_email_definition's readonly checks don't use the file, so they still run without it.
    if [[ $group == pin_email_definition ]]; then
      for check in "EMAIL_OUTSIDE_ALLOWLIST is readonly" "result, unmatched and pin_email are readonly" \
        "a later printf -v leaves EMAIL_OUTSIDE_ALLOWLIST the reviewed pattern" \
        "a second pin_email definition leaves the first in place"; do
        grep -qxF "ok   - $check" <<< "$out" || status=1
      done
    fi
    result "$group, without its scratch directory or file, counts one failure and names itself" "$status"
    [[ $status == 0 ]] || printf '     %s\n' "${out//$'\n'/$'\n'     }"
  done
}
scratch_failures

# Without a C.UTF-8 locale, git grep falls back to C and every UTF-8 leg above passes without testing anything. CI has one,
# so there a missing one fails; a machine without one (macOS, Alpine, Git Bash) skips with a note, so the pre-push hook
# still lets it push. The listing is read whole before grep, as a pipe under pipefail can report a locale -a that grep -q
# closed early (SIGPIPE) as no locale; no locale command lists nothing.
# utf8_result <locale -a listing> <CI>: the check on that listing.
utf8_result() {
  if grep -qixE 'c\.utf-?8' <<< "$1"; then
    result "the C.UTF-8 locale the UTF-8 legs run under is installed" 0
  elif [[ -n "$2" ]]; then
    result "the C.UTF-8 locale the UTF-8 legs run under is installed, as CI's is" 1
  else
    echo "skip - C.UTF-8 is not installed, so the UTF-8 legs ran under C"
  fi
}
# utf8_case <name> <listing> <CI> <prefix> <failures>: utf8_result's line starts with <prefix> and adds <failures> to FAILED.
utf8_case() {
  local out
  out="$(
    utf8_result "$2" "$3"
    echo "failed=$FAILED"
  )"
  [[ "$out" == "$4"* && "${out##*failed=}" == "$((FAILED + $5))" ]]
  result "$1" $?
}
utf8_case "the C.UTF-8 check passes when the locale is installed" $'C\nC.utf8\nPOSIX' "" "ok   - " 0
utf8_case "the C.UTF-8 check fails in CI when the locale is missing" $'C\nPOSIX\nen_US.UTF-8' true "FAIL - " 1
utf8_case "the C.UTF-8 check skips locally when the locale is missing, and counts no failure" $'C\nPOSIX\nen_US.UTF-8' "" "skip - " 0
utf8_case "the C.UTF-8 check skips locally when there's no locale command, and counts no failure" "" "" "skip - " 0
# utf8_check: the check on this machine's locales.
utf8_check() {
  utf8_result "$(locale -a 2> /dev/null)" "${CI:-}"
}
utf8_check

echo
echo "config pins: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
