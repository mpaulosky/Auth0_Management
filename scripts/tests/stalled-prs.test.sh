#!/usr/bin/env bash
# Tests for scripts/stalled-prs.sh, run from a throwaway git repository against a fake `gh` and a fake `date`. No network.
# Usage: scripts/tests/stalled-prs.test.sh
#
# The fake gh logs its arguments (and GH_REPO) per call but doesn't read the query: it prints a canned GraphQL answer picked by the call's
# variables, so the script must read gh's whole output with jq itself (no `gh --jq`):
#   -f cursor=<c>   $GH_DIR/page-<c>.json   (a later page, of the list of open PRs or of one PR's list)
#   -F number=<n>   $GH_DIR/pr-<n>.json     (one PR, under .data.repository.pullRequest)
#   neither         $GH_DIR/list.json       (the open PRs, under .data.repository.pullRequests), or, when the query asks for issues,
#                   $GH_DIR/issues.json     (the open in-progress issues, under .data.repository.issues)
# GH_FAKE_FAIL=<glob> fails the calls whose fixture name (list, pr-7, page-c1) matches it, and GH_FAKE_GARBAGE=<glob> answers them with
# text that is not JSON. The fake date prints $FAKE_NOW, the time now in seconds. Times in a fixture are offsets in seconds from T0.
set -uo pipefail

# Hooks that run this file set GIT_* variables that would aim git init and rev-parse at the outer repo.
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX
unset GITHUB_REPOSITORY GH_REPO GH_FAKE_FAIL GH_FAKE_GARBAGE

SCRIPT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/stalled-prs.sh"
WATCH="$(dirname "$SCRIPT")/watch-pr.sh"
# Two checked steps, and the trap only after both (#105): a failed mktemp -d or cd stops the suite before it writes anywhere.
tmp="$(mktemp -d)" || {
  echo "::error::could not make a scratch directory"
  exit 1
}
work="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "::error::could not enter the scratch directory $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'command rm -rf "$work"' EXIT
mkdir "$work/no-template"
export GIT_TEMPLATE_DIR="$work/no-template"

if ! command -v jq > /dev/null 2>&1; then
  echo "skip - jq is not installed, and stalled-prs.sh needs it"
  exit 0
fi

PASSED=0
FAILED=0
out=""
err=""
status=0

fakebin="$work/fakebin"
mkdir "$fakebin"
cat > "$fakebin/gh" << 'EOF' # gh-repo: ok
#!/usr/bin/env bash
{
  printf 'GH_REPO=%s ::' "${GH_REPO-}"
  printf ' %s' "$@"
  printf '\n'
} >> "$GH_LOG"
key=list
for arg in "$@"; do
  if [[ "$arg" == number=* ]]; then key="pr-${arg#number=}"; fi
  if [[ "$arg" == *"{issues("* ]]; then key=issues; fi
done
for arg in "$@"; do
  if [[ "$arg" == cursor=* ]]; then key="page-${arg#cursor=}"; fi
done
# shellcheck disable=SC2053 # the right side is a glob, on purpose
if [[ -n "${GH_FAKE_FAIL-}" && "$key" == $GH_FAKE_FAIL ]]; then
  echo "gh: HTTP 502" >&2 # gh-repo: ok
  exit 1
fi
# shellcheck disable=SC2053
if [[ -n "${GH_FAKE_GARBAGE-}" && "$key" == $GH_FAKE_GARBAGE ]]; then
  echo "<html>Bad gateway</html>"
  exit 0
fi
cat "$GH_DIR/$key.json" 2> /dev/null || {
  echo "gh: no fixture $key" >&2 # gh-repo: ok
  exit 1
}
EOF
chmod +x "$fakebin/gh" # gh-repo: ok
cat > "$fakebin/date" << 'EOF'
#!/usr/bin/env bash
if [[ -n "${FAKE_DATE_FAIL-}" ]]; then exit 1; fi
echo "$FAKE_NOW"
EOF
chmod +x "$fakebin/date"

# without <tool>: a PATH folder with the fakes and the tools the script may need, but not <tool>, for the missing-tool cases.
without() {
  local dir="$work/without-$1" tool path
  mkdir "$dir"
  for tool in bash env git sed grep cat mkdir mktemp dirname basename head tail tr sort uniq awk wc cut printf rm mv cp ln touch tee xargs readlink realpath id seq expr test true false jq; do
    [[ "$tool" != "$1" ]] || continue
    path="$(command -v "$tool" 2> /dev/null || true)"
    [[ -n "$path" && "$path" == /* ]] && ln -s "$path" "$dir/$tool"
  done
  for tool in gh date; do                                # gh-repo: ok
    [[ "$tool" == "$1" ]] || cp "$fakebin/$tool" "$dir/" # gh-repo: ok
  done
  echo "$dir"
}

export GH_LOG="$work/gh.log"
export GH_DIR="$work/gh"
mkdir "$GH_DIR"

# One scratch repository with a github.com origin, where every case runs unless it says otherwise.
repo="$work/repo"
git init -q -b main "$repo"
git -C "$repo" remote add origin https://github.com/acme/widgets.git

SHA="0123456789abcdef0123456789abcdef01234567"
OTHER_SHA="89abcdef0123456789abcdef0123456789abcdef"
T0=1796385600 # 2026-12-04T12:00:00Z
export FAKE_NOW=$((T0 + 3600))
# The description of a PR with nothing to report: a Review rounds record with a Final row.
BODY=$'## Why\n\nBecause.\n\n## Review rounds\n\n| Round | Reviewer | Finding | Fix commit | Re-review |\n| --- | --- | --- | --- | --- |\n| Final | Mal | Approved at 0123456 | none | n/a |\n'
CLAUDE_REVIEW="$(jq -cn --arg sha "$SHA" '{author: {__typename: "Bot", login: "github-actions"}, body: "<!-- claude-review -->\nClean.", commit: {oid: $sha}}')"

# cr <name> <status> <conclusion|null> <start|null> <end|null> [workflow] [run-id]: a check run; start and end are offsets from T0.
cr() {
  jq -cn --arg name "$1" --arg status "$2" --arg c "$3" --arg s "$4" --arg e "$5" --arg wf "${6-Build and Test Suite}" --argjson run "${7-11}" --argjson t0 "$T0" '
    def at: if . == "null" then null else ($t0 + tonumber) | todate end;
    {__typename: "CheckRun", name: $name, status: $status, conclusion: (if $c == "null" then null else $c end), startedAt: ($s | at), completedAt: ($e | at),
     checkSuite: {app: {slug: "github-actions"}, workflowRun: {databaseId: $run, event: "pull_request", workflow: {databaseId: 5, name: $wf}}}}'
}
# sc <context> <state> <created|null>: a status context.
sc() {
  jq -cn --arg context "$1" --arg state "$2" --arg t "$3" --argjson t0 "$T0" \
    '{__typename: "StatusContext", context: $context, state: $state, createdAt: (if $t == "null" then null else ($t0 + ($t | tonumber)) | todate end)}'
}
OK_CHECK="$(cr Build COMPLETED SUCCESS -60 0)"

# base <number>: an open, ready, green PR whose one check ended at T0, with a Final row, Claude's review of the head and nothing to report.
base() {
  jq -cn --argjson n "$1" --arg sha "$SHA" --arg body "$BODY" --argjson check "$OK_CHECK" --argjson review "$CLAUDE_REVIEW" '
    {number: $n, state: "OPEN", isDraft: false, headRefName: "feature/1-thing", headRefOid: $sha, mergeable: "MERGEABLE", mergeStateStatus: "CLEAN",
     reviewDecision: null, body: $body, author: {__typename: "User", login: "owner"}, autoMergeRequest: null,
     labels: {pageInfo: {hasNextPage: false, endCursor: null}, nodes: []},
     statusCheckRollup: {commit: {oid: $sha}, contexts: {pageInfo: {hasNextPage: false, endCursor: null}, nodes: [$check]}},
     reviewThreads: {pageInfo: {hasNextPage: false, endCursor: null}, nodes: []},
     reviews: {pageInfo: {hasPreviousPage: false, startCursor: null}, nodes: [$review]}}'
}
# pr <number> [over-json...]: PR <number>'s fixture is base with each object merged over it in turn (objects merge, arrays and nulls replace).
pr() {
  local n="$1" doc
  shift
  doc="$(base "$n")"
  while [[ $# -gt 0 ]]; do
    doc="$(jq -cn --argjson a "$doc" --argjson b "$1" '$a * $b')"
    shift
  done
  jq -n --argjson pr "$doc" '{data: {repository: {pullRequest: $pr}}}' > "$GH_DIR/pr-$n.json"
}
# raw_pr <number> <jq-filter>: PR <number>'s fixture is base put through the filter, for what a merge can't make (a field removed).
raw_pr() { base "$1" | jq "$2 | {data: {repository: {pullRequest: .}}}" > "$GH_DIR/pr-$1.json"; }
checks() { printf '{"statusCheckRollup":{"contexts":{"nodes":[%s]}}}' "$(
  IFS=,
  echo "$*"
)"; }
labels() { jq -cn '{labels: {nodes: [$ARGS.positional[] | {name: .}]}}' --args "$@"; }
threads() { jq -cn '{reviewThreads: {nodes: [$ARGS.positional[] | {isResolved: (. == "resolved")}]}}' --args "$@"; }
reviews() { printf '{"reviews":{"nodes":[%s]}}' "$(
  IFS=,
  echo "$*"
)"; }
# open <number...>: the list of open PRs is those numbers, one page.
open() { jq -n '{data: {repository: {pullRequests: {pageInfo: {hasNextPage: false, endCursor: null}, nodes: [$ARGS.positional[] | {number: tonumber, state: "OPEN", baseRefName: "main"}]}}}}' --args "$@" > "$GH_DIR/list.json"; }
# list_page <fixture> <next-cursor|null> <number...>: a page of the list of open PRs, with more after it unless the cursor is "null".
list_page() {
  local name="$1" next="$2"
  shift 2
  jq -n --arg next "$next" '{data: {repository: {pullRequests: {pageInfo: {hasNextPage: ($next != "null"), endCursor: (if $next == "null" then null else $next end)},
    nodes: [$ARGS.positional[] | {number: tonumber, state: "OPEN", baseRefName: "main"}]}}}}' --args "$@" > "$GH_DIR/$name.json"
}
# page <cursor> <pull-request-json>: the answer to a page query with that cursor.
page() { jq -n --argjson pr "$2" '{data: {repository: {pullRequest: $pr}}}' > "$GH_DIR/page-$1.json"; }

# issue <number> <updated> [closing-pr-state...]: an open in-progress issue last updated at that offset from T0, with a PR of each state closing it.
issue() {
  local n="$1" t="$2"
  shift 2
  jq -cn --argjson n "$n" --argjson t "$((T0 + t))" '{number: $n, state: "OPEN", updatedAt: ($t | todate),
    closedByPullRequestsReferences: {pageInfo: {hasNextPage: false}, nodes: [$ARGS.positional[] | {state: .}]}}' --args "$@"
}
# issues_page <fixture> <next-cursor|null> <issue-json...>: a page of the in-progress issues, with more after it unless the cursor is "null".
issues_page() {
  local name="$1" next="$2"
  shift 2
  jq -n --arg next "$next" '{data: {repository: {issues: {pageInfo: {hasNextPage: ($next != "null"), endCursor: (if $next == "null" then null else $next end)},
    nodes: [$ARGS.positional[]]}}}}' --jsonargs "$@" > "$GH_DIR/$name.json"
}
# issues <issue-json...>: the in-progress issues are those, one page.
issues() { issues_page issues null "$@"; }

# new_case: no fixtures, an empty log, the clock an hour after T0, one open PR, number 7, with nothing to report, and no in-progress issue.
new_case() {
  command rm -rf "$GH_DIR"
  mkdir "$GH_DIR"
  : > "$GH_LOG"
  unset GH_FAKE_FAIL GH_FAKE_GARBAGE FAKE_DATE_FAIL
  export FAKE_NOW=$((T0 + 3600))
  open 7
  pr 7
  issues
}

# run <args...>: the script from the scratch repository, standard output and error kept apart.
run() {
  out="$(cd "$repo" && PATH="$fakebin:$PATH" bash "$SCRIPT" "$@" 2> "$work/err")"
  status=$?
  err="$(< "$work/err")"
}
run_env() { # run_env <VAR=value>... -- <args...>
  local -a vars=()
  while [[ "$1" != "--" ]]; do
    vars+=("$1")
    shift
  done
  shift
  out="$(cd "$repo" && env ${vars[@]+"${vars[@]}"} PATH="$fakebin:$PATH" bash "$SCRIPT" "$@" 2> "$work/err")"
  status=$?
  err="$(< "$work/err")"
}
run_in() { # run_in <dir> <path> <args...>: from another folder, with another PATH
  local dir="$1" path="$2"
  shift 2
  out="$(cd "$dir" && PATH="$path" bash "$SCRIPT" "$@" 2> "$work/err")"
  status=$?
  err="$(< "$work/err")"
}
# calls: the gh calls about PRs. Every scan also asks once for the in-progress issues (and once more per later page of them): issue_calls.
calls() { grep '^GH_REPO=' "$GH_LOG" | grep -vc '{issues(' || true; }
issue_calls() { grep '^GH_REPO=' "$GH_LOG" | grep -c '{issues(' || true; }

check() {
  local description="$1"
  shift
  if "$@"; then
    PASSED=$((PASSED + 1))
    echo "ok   - $description"
  else
    FAILED=$((FAILED + 1))
    echo "FAIL - $description (exit $status)"
    while IFS= read -r line; do echo "       | $line"; done <<< "$out"
    while IFS= read -r line; do echo "       ! $line"; done <<< "$err"
  fi
}
status_is() { [[ $status -eq $1 ]]; }
out_is() { [[ "$out" == "$1" ]]; }
out_has() { [[ $out == *"$1"* ]]; }
out_lacks() { [[ $out != *"$1"* ]]; }
out_is_empty() { [[ -z $out ]]; }
err_is_empty() { [[ -z $err ]]; }
err_has() { [[ $err == *"$1"* ]]; }
err_lacks() { [[ $err != *"$1"* ]]; }
calls_are() { [[ $(calls) -eq $1 ]]; }
log_has() { grep -qF -- "$1" "$GH_LOG"; }
log_lacks() { ! grep -qF -- "$1" "$GH_LOG"; }

L7="stalled-prs: #7: green, not merged: "
D7="stalled-prs: #7: green draft, waiting for: "
UNKNOWN="unknown: none of the reasons this script reads applies; whether its Final row approves the head is not read here"
CONFLICT="conflict: it conflicts with main"
BEHIND="behind: main has moved on and it is behind"
NO_SECTION="no-final-row: its description has no Review rounds section"
NO_FINAL="no-final-row: its Review rounds record has no Final row"
REVIEW_CLAUDE="review-claude: review:claude is on and no Claude or Copilot review is of the head 0123456"
CLAUDE_WAIT="claude-review: waiting on Claude Review: no Claude or Copilot review is of the head 0123456 and review:claude is off (a review under clean merges of main is not read here)"
AUTO_MERGE="auto-merge: auto-merge is not armed on this bot PR, and nothing else merges it"
STALE="review-changes: review:changes is on with no unresolved thread, so PR Auto-Merge has not run since the last one was resolved; "

# The three outcomes. An error prints no line on stdout and says on stderr that it is an error.
listed() { # listed <description> <reasons>: PR 7's line, alone, with exactly those reasons
  check "$1: exit 0" status_is 0
  check "$1: the line is '$2'" out_is "$L7$2"
  check "$1: nothing on stderr" err_is_empty
}
quiet() { # quiet <description>
  check "$1: exit 1" status_is 1
  check "$1: prints nothing" out_is_empty
  check "$1: nothing on stderr" err_is_empty
}
failed() { # failed <description> <stderr text>
  check "$1: exit 2" status_is 2
  check "$1: prints no line on stdout" out_is_empty
  check "$1: stderr says '$2'" err_has "$2"
  check "$1: stderr says it is an error, not nothing stalled" err_has "(this is an error, not \"nothing stalled\")"
}
usage_error() { # usage_error <description> <stderr text>
  check "$1: exit 2" status_is 2
  check "$1: prints no line on stdout" out_is_empty
  check "$1: stderr says '$2'" err_has "$2"
  check "$1: no gh call" calls_are 0 # gh-repo: ok
}

# ---------------------------------------------------------------------------
# The three outcomes, and what a scan asks GitHub.
# ---------------------------------------------------------------------------

new_case
run
listed "a green PR an hour old with none of the reasons" "$UNKNOWN"
check "one PR is two gh calls: the list, then the PR" calls_are 2 # gh-repo: ok
check "gh is told the repository of the origin remote" log_has "GH_REPO=acme/widgets :: api graphql"
check "the queries name the owner and the repository" log_has "owner=acme -f name=widgets"
check "the list asks only for open PRs into main" log_has 'pullRequests(states:OPEN,baseRefName:"main",first:100'
check "the PR is asked for by its number" log_has "-F number=7"

new_case
open
run
quiet "no open PR"
check "no open PR: one gh call" calls_are 1 # gh-repo: ok

# ---------------------------------------------------------------------------
# The window: N minutes since the newest time on the head's checks. 10 by default.
# ---------------------------------------------------------------------------

new_case
FAKE_NOW=$((T0 + 599)) run
quiet "checks still for 9m59s, default window"
FAKE_NOW=$((T0 + 600)) run
listed "checks still for exactly 10m, default window" "$UNKNOWN"
FAKE_NOW=$((T0 + 601)) run
listed "checks still for 10m01s, default window" "$UNKNOWN"

FAKE_NOW=$((T0 + 179)) run --minutes 3
quiet "checks still for 2m59s, --minutes 3"
FAKE_NOW=$((T0 + 180)) run --minutes 3
listed "checks still for exactly 3m, --minutes 3" "$UNKNOWN"
FAKE_NOW=$((T0 + 181)) run --minutes 3
listed "checks still for 3m01s, --minutes 3" "$UNKNOWN"
FAKE_NOW=$((T0 + 179)) run --minutes=3
quiet "checks still for 2m59s, --minutes=3"
FAKE_NOW=$((T0 + 180)) run --minutes=3
listed "checks still for exactly 3m, --minutes=3" "$UNKNOWN"
FAKE_NOW=$((T0 + 1199)) run --minutes 20
quiet "checks still for 19m59s, --minutes 20 (longer than the default)"
FAKE_NOW=$((T0 + 1200)) run --minutes 20
listed "checks still for exactly 20m, --minutes 20" "$UNKNOWN"

FAKE_NOW=$T0 run --minutes 0
listed "--minutes 0 lists a PR whose check ended this second" "$UNKNOWN"
FAKE_NOW=$((T0 - 1)) run --minutes 0
quiet "a check time ahead of the clock is not still, even with --minutes 0"

# The newest time of any check counts, whichever field holds it.
new_case
pr 7 "$(checks "$OK_CHECK" "$(cr Lint COMPLETED SUCCESS 200 300)")"
FAKE_NOW=$((T0 + 899)) run
quiet "a second check ended 5m later: 9m59s after it"
FAKE_NOW=$((T0 + 900)) run
listed "a second check ended 5m later: 10m after it" "$UNKNOWN"

new_case
pr 7 "$(checks "$OK_CHECK" "$(sc ci/status SUCCESS 300)")"
FAKE_NOW=$((T0 + 899)) run
quiet "a status context created 5m later: 9m59s after it"
FAKE_NOW=$((T0 + 900)) run
listed "a status context created 5m later: 10m after it" "$UNKNOWN"

new_case
pr 7 "$(checks "$OK_CHECK" "$(cr Build COMPLETED CANCELLED 300 null)")"
FAKE_NOW=$((T0 + 899)) run
quiet "a cancelled run that started 5m later is activity: 9m59s after it"
FAKE_NOW=$((T0 + 900)) run
listed "a cancelled run that started 5m later: 10m after it" "$UNKNOWN"

new_case
pr 7 "$(checks "$(cr Build COMPLETED SUCCESS null 0)")"
FAKE_NOW=$((T0 + 600)) run
listed "a check with an end and no start is timed by its end" "$UNKNOWN"

# ---------------------------------------------------------------------------
# Not green, so not listed: a failed, running or missing check.
# ---------------------------------------------------------------------------

for conclusion in FAILURE TIMED_OUT ACTION_REQUIRED STARTUP_FAILURE; do
  new_case
  pr 7 "$(checks "$OK_CHECK" "$(cr Lint COMPLETED "$conclusion" -60 0)")"
  run
  quiet "a check that ended $conclusion"
done
for state in IN_PROGRESS QUEUED PENDING WAITING REQUESTED; do
  new_case
  pr 7 "$(checks "$OK_CHECK" "$(cr Lint "$state" null -60 null)")"
  run
  quiet "a check that is $state"
done
for state in PENDING EXPECTED FAILURE ERROR; do
  new_case
  pr 7 "$(checks "$OK_CHECK" "$(sc ci/status "$state" 0)")"
  run
  quiet "a status context that is $state"
done
for conclusion in SUCCESS SKIPPED NEUTRAL; do
  new_case
  pr 7 "$(checks "$(cr Lint COMPLETED "$conclusion" -60 0)")"
  run
  listed "a check that ended $conclusion is green" "$UNKNOWN"
done
new_case
pr 7 "$(checks "$(sc ci/status SUCCESS 0)")"
run
listed "a status context that succeeded is green" "$UNKNOWN"

new_case
pr 7 "$(checks "$(cr Lint IN_PROGRESS SUCCESS -60 0)")"
run
quiet "a check with a conclusion that is not completed"

new_case
pr 7 '{"statusCheckRollup":null}'
run
quiet "no check of the head has reported (no rollup)"
new_case
pr 7 '{"statusCheckRollup":{"contexts":{"nodes":[]}}}'
run
quiet "a rollup with no check in it"
new_case
pr 7 "{\"statusCheckRollup\":{\"commit\":{\"oid\":\"$OTHER_SHA\"}}}"
run
quiet "the checks are of another commit than the head"
new_case
pr 7 "$(checks "$OK_CHECK" "$(cr Lint COMPLETED CANCELLED -60 0)")"
run
quiet "a check whose only run was cancelled passed nothing"
new_case
pr 7 "$(checks "$OK_CHECK" "$(cr Lint COMPLETED STALE -60 0)")"
run
quiet "a check whose only run is stale passed nothing"
new_case
pr 7 "$(checks "$OK_CHECK" '{"__typename":"Mystery","name":"x","createdAt":"2026-12-04T12:00:00Z"}')"
run
quiet "a check of a kind this script doesn't know"

# The run of each check that started last decides, cancelled runs aside.
new_case
pr 7 "$(checks "$(cr Lint COMPLETED FAILURE -300 -200)" "$(cr Lint COMPLETED SUCCESS -100 0)")"
run
listed "a failure a later run of the same check replaced" "$UNKNOWN"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -300 -200)" "$(cr Lint COMPLETED FAILURE -100 0)")"
run
quiet "a pass a later failed run of the same check replaced"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -300 -200)" "$(cr Lint COMPLETED CANCELLED -100 0)")"
run
listed "a cancelled later run doesn't replace the pass" "$UNKNOWN"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -100 0)" "$(cr Lint COMPLETED FAILURE -100 0)")"
run
quiet "two runs of a check started together: the failed one decides"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -100 0)" "$(cr Lint COMPLETED FAILURE null null)")"
run
quiet "a failed run with no time is not known to be replaced"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -100 0)" "$(cr Lint COMPLETED FAILURE -100 0 "Lint Actions")" | jq -c '.statusCheckRollup.contexts.nodes[1].checkSuite.workflowRun.workflow.databaseId = 6')"
run
quiet "a pass doesn't hide a failed check of the same name in another workflow"
new_case
pr 7 "$(checks "$(cr Lint COMPLETED SUCCESS -300 -200)" "$(cr Lint COMPLETED STALE -100 0)")"
run
listed "a stale later run doesn't replace the pass" "$UNKNOWN"
# A check is its kind, app, workflow, event and name: an older failure that differs in one of them is another check, which no later pass replaces.
other_check() { # other_check <description> <jq path under the older, failed run's checkSuite> <value>
  new_case
  pr 7 "$(checks "$(cr Lint COMPLETED FAILURE -300 -200)" "$(cr Lint COMPLETED SUCCESS -100 0)" | jq -c --argjson path "$2" --argjson value "$3" \
    '.statusCheckRollup.contexts.nodes[0].checkSuite |= setpath($path; $value)')"
  run
  quiet "a later pass doesn't replace an older failure of the same name $1"
}
other_check "in another workflow" '["workflowRun","workflow","databaseId"]' 6
other_check "of another event" '["workflowRun","event"]' '"push"'
other_check "of another app" '["app","slug"]' '"other-app"'
new_case
pr 7 "$(checks "$(sc Lint FAILURE -300)" "$(cr Lint COMPLETED SUCCESS -100 0 | jq -c '.checkSuite = {app: null, workflowRun: null}')")"
run
quiet "a later check run with no app or workflow doesn't replace an older failed status context of the same name"

# ---------------------------------------------------------------------------
# Merged, closed, or into another branch: not listed.
# ---------------------------------------------------------------------------

for state in MERGED CLOSED; do
  new_case
  pr 7 "{\"state\":\"$state\"}"
  run
  quiet "a PR that was $state since the list was read"
  new_case
  jq --arg state "$state" '.data.repository.pullRequests.nodes[0].state = $state' "$GH_DIR/list.json" > "$GH_DIR/l" && mv "$GH_DIR/l" "$GH_DIR/list.json"
  run
  quiet "a $state PR in the list"
  check "a $state PR in the list is not asked for" calls_are 1
done
new_case
jq '.data.repository.pullRequests.nodes[0].baseRefName = "release"' "$GH_DIR/list.json" > "$GH_DIR/l" && mv "$GH_DIR/l" "$GH_DIR/list.json"
run
quiet "a PR into another branch"
check "a PR into another branch is not asked for" calls_are 1
new_case
base 7 | jq '{data: {repository: {pullRequest: {number, state: "MERGED"}}}}' > "$GH_DIR/pr-7.json"
run
quiet "a merged PR is told from its state alone, whatever else the answer lacks"

# ---------------------------------------------------------------------------
# Each reason: a case that prints it. The first case above is each one's absence.
# ---------------------------------------------------------------------------

new_case
pr 7 '{"mergeable":"CONFLICTING","mergeStateStatus":"DIRTY"}'
run
listed "a conflict" "$CONFLICT"
new_case
pr 7 '{"mergeable":"UNKNOWN","mergeStateStatus":"UNKNOWN"}'
run
listed "mergeable not yet known is no conflict" "$UNKNOWN"

new_case
pr 7 '{"mergeStateStatus":"BEHIND"}'
run
listed "behind main" "$BEHIND"

new_case
pr 7 '{"body":"## Why\n\nBecause.\n"}'
run
listed "a description with no Review rounds section" "$NO_SECTION"
new_case
pr 7 '{"body":""}'
run
listed "an empty description" "$NO_SECTION"
new_case
pr 7 '{"body":"## Review rounds\n\nNone yet.\n"}'
run
listed "a Review rounds section that says None yet" "$NO_FINAL"
new_case
pr 7 '{"body":"## Review rounds\n\n| Round | Reviewer | Finding | Fix commit | Re-review |\n| --- | --- | --- | --- | --- |\n| 1 | Mal | Approved at 0123456 | none | n/a |\n"}'
run
listed "a record with a numbered row and no Final row" "$NO_FINAL"
new_case
pr 7 '{"body":"| Final | Mal | Approved at 0123456 | none | n/a |\n\n## Review rounds\n\nNone yet.\n"}'
run
listed "a Final row above the section is not in the record" "$NO_FINAL"
new_case
pr 7 '{"body":"### Review rounds\n\n| Final | Mal | Approved at 0123456 | none | n/a |\n"}'
run
listed "a heading of another level is not the section" "$NO_SECTION"
new_case
pr 7 '{"body":"## Review rounds of old\n\n| Final | Mal | Approved at 0123456 | none | n/a |\n"}'
run
listed "a heading with more words is not the section" "$NO_SECTION"
new_case
pr 7 '{"body":"## Review rounds\n\n| Finally | Mal | Approved at 0123456 | none | n/a |\n"}'
run
listed "a row whose first cell only starts with Final" "$NO_FINAL"
new_case
pr 7 '{"body":"## Why\r\n\r\nx\r\n\r\n## Review rounds  \r\n\r\n|  Final\t| Mal | Approved at 0123456 | none | n/a |\r\n"}'
run
listed "a description with CRLF line endings, a padded heading and a padded Final cell has its Final row" "$UNKNOWN"
# A Final row PR Auto-Merge won't read: this script doesn't judge the row, so it reports unknown and says the row was not read.
new_case
pr 7 '{"body":"## Review rounds\n\n| Round | Reviewer | Finding | Fix commit | Re-review |\n| --- | --- | --- | --- | --- |\n| Final | Mal | REJECT at 0123456: nope | none | pending |\n"}'
run
listed "a Final row PR Auto-Merge won't read is unknown here, never judged" "$UNKNOWN"

new_case
pr 7 "$(threads open)"
run
listed "one unresolved thread" "thread: 1 unresolved review thread"
new_case
pr 7 "$(threads open resolved open)"
run
listed "two unresolved threads among three" "thread: 2 unresolved review threads"
new_case
pr 7 "$(threads resolved resolved)"
run
listed "resolved threads are no reason" "$UNKNOWN"

# review:changes left on after the last thread was resolved (the stall of PR #370): it names the run to re-run.
new_case
pr 7 "$(labels review:changes)" "$(threads resolved)" "$(checks "$OK_CHECK" "$(cr 'PR description' COMPLETED SUCCESS -60 0 'PR Description' 47397498982)")"
run
listed "review:changes with every thread resolved" "${STALE}re-run run 47397498982 (PR Description) of the head to wake it"
new_case
pr 7 "$(labels review:changes)" "$(checks "$OK_CHECK" "$(cr 'PR description' COMPLETED SUCCESS -300 -200 'PR Description' 100)" "$(cr 'PR description' COMPLETED SUCCESS -60 0 'PR Description' 200)" "$(cr 'PR title' COMPLETED SUCCESS -60 0 'PR Title' 300)")"
run
listed "review:changes with two PR Description runs names the newer one, and no other workflow's" "${STALE}re-run run 200 (PR Description) of the head to wake it"
new_case
pr 7 "$(labels review:changes)"
run
listed "review:changes with no PR Description run among the checks" "${STALE}no PR Description run of the head was found to re-run"
new_case
pr 7 "$(labels review:changes)" "$(checks "$(cr 'PR description' COMPLETED SUCCESS -60 0 'PR Description' 200 | jq -c '.checkSuite.workflowRun.databaseId = "200; rm -rf /"')")"
run
listed "a run number that is not a number is not printed" "${STALE}no PR Description run of the head was found to re-run"
new_case
pr 7 "$(labels review:changes)" "$(threads open)"
run
listed "review:changes with a thread still unresolved is the thread's reason alone" "thread: 1 unresolved review thread"
new_case
pr 7 "$(labels squad:kaylee type:feature)"
run
listed "other labels are no reason" "$UNKNOWN"

# Claude Review: a review of the head by Claude Review (github-actions[bot], its marker first) or Copilot (its overview marker first).
new_case
pr 7 "$(labels review:claude)" '{"reviews":{"nodes":[]}}'
run
listed "review:claude on and no review" "$REVIEW_CLAUDE"
new_case
pr 7 '{"reviews":{"nodes":[]}}'
run
listed "no review and review:claude off" "$CLAUDE_WAIT"
new_case
pr 7 "$(labels review:claude)"
run
listed "review:claude on with Claude's review of the head is no reason" "$UNKNOWN"
COPILOT_REVIEW="$(jq -cn --arg sha "$SHA" '{author: {__typename: "Bot", login: "copilot-pull-request-reviewer"}, body: "<!-- ccr-overview-1 -->\nOverview.", commit: {oid: $sha}}')"
new_case
pr 7 "$(reviews "$COPILOT_REVIEW")"
run
listed "Copilot's review of the head stands in" "$UNKNOWN"
not_a_review() { # not_a_review <description> <jq filter over Claude's review>
  new_case
  pr 7 "$(reviews "$(jq -c "$2" <<< "$3")")"
  run
  listed "$1" "$CLAUDE_WAIT"
}
not_a_review "Claude's review of another commit is not of the head" ".commit.oid = \"$OTHER_SHA\"" "$CLAUDE_REVIEW"
not_a_review "a review whose commit GitHub no longer has" '.commit = null' "$CLAUDE_REVIEW"
not_a_review "a github-actions review without Claude Review's marker first" '.body = "Note.\n<!-- claude-review -->"' "$CLAUDE_REVIEW"
not_a_review "a github-actions review with no body" '.body = null' "$CLAUDE_REVIEW"
not_a_review "a person named github-actions is not the bot" '.author.__typename = "User"' "$CLAUDE_REVIEW"
not_a_review "a review with no author" '.author = null' "$CLAUDE_REVIEW"
not_a_review "another bot with Claude Review's marker" '.author.login = "some-app"' "$CLAUDE_REVIEW"
not_a_review "Copilot's review of another commit" ".commit.oid = \"$OTHER_SHA\"" "$COPILOT_REVIEW"
not_a_review "a Copilot note without its overview marker (a quota note)" '.body = "Copilot ran out of quota."' "$COPILOT_REVIEW"
not_a_review "a person named like Copilot" '.author.__typename = "User"' "$COPILOT_REVIEW"
not_a_review "Claude's marker on Copilot's review" '.body = "<!-- claude-review -->"' "$COPILOT_REVIEW"

# A bot PR: auto-merge is read, and the Final row and Claude's review are not.
BOT_BLANK='{"body":"Automated.","reviews":{"nodes":[]}}'
for branch in docs/release-notes docs/backfill-blog-posts; do
  new_case
  pr 7 "$BOT_BLANK" "{\"headRefName\":\"$branch\"}"
  run
  listed "the $branch PR, not armed, with no record and no review" "$AUTO_MERGE"
  new_case
  pr 7 "$BOT_BLANK" "{\"headRefName\":\"$branch\",\"autoMergeRequest\":{\"enabledAt\":\"2026-12-04T11:00:00Z\"}}"
  run
  listed "the $branch PR, armed" "unknown: none of the reasons this script reads applies"
done
new_case
pr 7 "$BOT_BLANK" '{"author":{"__typename":"Bot","login":"dependabot"},"headRefName":"dependabot/nuget/x-1.2.3"}'
run
listed "a Dependabot PR, not armed" "$AUTO_MERGE"
new_case
pr 7 "$BOT_BLANK" '{"author":{"__typename":"Bot","login":"dependabot"},"autoMergeRequest":{"enabledAt":"2026-12-04T11:00:00Z"}}'
run
listed "a Dependabot PR, armed" "unknown: none of the reasons this script reads applies"
new_case
pr 7 "$BOT_BLANK" '{"author":{"__typename":"User","login":"dependabot"},"headRefName":"dependabot/nuget/x-1.2.3"}'
run
listed "a person named dependabot on a dependabot branch is no bot PR" "$NO_SECTION; $CLAUDE_WAIT"
new_case
pr 7 "$BOT_BLANK" '{"author":{"__typename":"Bot","login":"some-app"}}'
run
listed "another bot's PR is no bot PR" "$NO_SECTION; $CLAUDE_WAIT"
new_case
pr 7 "$BOT_BLANK" '{"author":null}'
run
listed "a PR whose author is gone is no bot PR" "$NO_SECTION; $CLAUDE_WAIT"
new_case
pr 7 "$BOT_BLANK" '{"headRefName":"docs/release-notes-2"}'
run
listed "a branch that only starts like the release-notes one is no bot PR" "$NO_SECTION; $CLAUDE_WAIT"
new_case
pr 7 '{"autoMergeRequest":{"enabledAt":"2026-12-04T11:00:00Z"}}'
run
listed "a person's PR left armed: auto-merge is not read for it" "$UNKNOWN"

# The ruleset: GitHub says BLOCKED, and the review decision says which rule when it can.
new_case
pr 7 '{"mergeStateStatus":"BLOCKED"}'
run
listed "blocked with no review decision" "ruleset: blocked by the ruleset: GitHub does not say which rule"
new_case
pr 7 '{"mergeStateStatus":"BLOCKED","reviewDecision":"REVIEW_REQUIRED"}'
run
listed "blocked, a review required" "ruleset: blocked by the ruleset: a required review is missing"
new_case
pr 7 '{"mergeStateStatus":"BLOCKED","reviewDecision":"CHANGES_REQUESTED"}'
run
listed "blocked, changes requested" "ruleset: blocked by the ruleset: a review requested changes"
new_case
pr 7 '{"mergeStateStatus":"BLOCKED","reviewDecision":"APPROVED"}'
run
listed "blocked though approved" "ruleset: blocked by the ruleset: GitHub does not say which rule"
new_case
pr 7 '{"reviewDecision":"REVIEW_REQUIRED"}'
run
listed "a review decision on a PR GitHub doesn't call blocked is no reason" "$UNKNOWN"

# Every reason that applies, on the one line, in the header's order.
new_case
pr 7 '{"mergeable":"CONFLICTING","mergeStateStatus":"BLOCKED","reviewDecision":"REVIEW_REQUIRED","body":"x"}' "$(labels review:claude review:changes)" "$(threads open open)" '{"reviews":{"nodes":[]}}'
run
listed "five reasons at once" "$CONFLICT; $NO_SECTION; thread: 2 unresolved review threads; $REVIEW_CLAUDE; ruleset: blocked by the ruleset: a required review is missing"
new_case
pr 7 '{"mergeStateStatus":"BEHIND","body":"## Review rounds\n\nNone yet.\n"}' "$(labels review:changes)" '{"reviews":{"nodes":[]}}'
run
listed "four reasons at once" "$BEHIND; $NO_FINAL; ${STALE}no PR Description run of the head was found to re-run; $CLAUDE_WAIT"
new_case
pr 7 "$BOT_BLANK" '{"headRefName":"docs/release-notes","mergeable":"CONFLICTING","mergeStateStatus":"BLOCKED"}' "$(threads open)"
run
listed "a bot PR's reasons at once" "$CONFLICT; thread: 1 unresolved review thread; $AUTO_MERGE; ruleset: blocked by the ruleset: GitHub does not say which rule"

# ---------------------------------------------------------------------------
# Drafts: printed apart, after the ready PRs, as `green draft, waiting for:`.
# ---------------------------------------------------------------------------

new_case
pr 7 '{"isDraft":true}'
run
check "a green draft with no other reason: exit 0" status_is 0
check "a green draft with no other reason: its own line" out_is "${D7}only the draft state was found, no other reason"
new_case
pr 7 '{"isDraft":true,"mergeStateStatus":"BEHIND","body":"x"}'
run
check "a green draft with reasons gives the same reasons after the colon" out_is "${D7}$BEHIND; $NO_SECTION"
check "a draft's line doesn't say not merged" out_lacks "green, not merged"
new_case
pr 7 '{"isDraft":true}'
FAKE_NOW=$((T0 + 599)) run
quiet "a green draft inside the window"
new_case
pr 7 '{"isDraft":true}' "$(checks "$(cr Lint COMPLETED FAILURE -60 0)")"
run
quiet "a draft with a failed check"

new_case
open 9 3 12 5
pr 9
pr 3 '{"isDraft":true}'
pr 12 '{"isDraft":true,"mergeStateStatus":"BEHIND"}'
pr 5 '{"mergeStateStatus":"BEHIND"}'
run
check "ready PRs first, then drafts, each in number order" out_is "stalled-prs: #5: green, not merged: $BEHIND
stalled-prs: #9: green, not merged: $UNKNOWN
stalled-prs: #3: green draft, waiting for: only the draft state was found, no other reason
stalled-prs: #12: green draft, waiting for: $BEHIND"
check "four stalled PRs: exit 0" status_is 0
check "four PRs are five gh calls" calls_are 5 # gh-repo: ok

new_case
open 3 7 9
pr 3 "$(checks "$(cr Lint COMPLETED FAILURE -60 0)")"
pr 9 "$(checks "$(cr Lint IN_PROGRESS null -60 null)")"
run
listed "one stalled PR among a failed and a running one" "$UNKNOWN"
new_case
open 7 7
run
listed "a PR the list names twice is read and printed once" "$UNKNOWN"
check "a PR named twice is asked for once" calls_are 2

# ---------------------------------------------------------------------------
# Fail closed: an error exit and a message, never "nothing stalled" and never a partial list.
# ---------------------------------------------------------------------------

new_case
GH_FAKE_FAIL=list run
failed "gh fails on the list" "gh failed reading page 1 of the open PRs"
check "gh's own message is passed on" err_has "gh: HTTP 502"
new_case
GH_FAKE_FAIL=pr-7 run
failed "gh fails on a PR" "gh failed reading PR 7"
new_case
GH_FAKE_GARBAGE=list run
failed "the list is not JSON" "page 1 of the open PRs is not GitHub's list of them"
new_case
GH_FAKE_GARBAGE=pr-7 run
failed "a PR's answer is not JSON" "the answer for PR 7 is not GitHub's pull request, or lacks a field this script reads"
new_case
: > "$GH_DIR/list.json"
run
failed "the list is empty output" "page 1 of the open PRs is not GitHub's list of them"
new_case
echo '{"data":null,"errors":[{"message":"rate limited"}]}' > "$GH_DIR/list.json"
run
failed "the list is a GraphQL error" "page 1 of the open PRs is not GitHub's list of them"
new_case
echo '{"data":{"repository":{"pullRequest":null}},"errors":[{"message":"Could not resolve"}]}' > "$GH_DIR/pr-7.json"
run
failed "a PR's answer is a GraphQL error" "the answer for PR 7 is not GitHub's pull request"

# A stalled PR read before the failure is not printed either.
new_case
open 3 7
pr 3
GH_FAKE_FAIL=pr-7 run
failed "the second PR can't be read after a stalled first one" "gh failed reading PR 7"

# The list's shape.
bad_list() { # bad_list <description> <jq filter>
  new_case
  jq "$2" "$GH_DIR/list.json" > "$GH_DIR/l" && mv "$GH_DIR/l" "$GH_DIR/list.json"
  run
  failed "$1" "page 1 of the open PRs is not GitHub's list of them"
}
bad_list "a list with no page information" 'del(.data.repository.pullRequests.pageInfo)'
bad_list "a list whose hasNextPage is text" '.data.repository.pullRequests.pageInfo.hasNextPage = "false"'
bad_list "a list whose nodes are not a list" '.data.repository.pullRequests.nodes = {}'
bad_list "a list node with no number" 'del(.data.repository.pullRequests.nodes[0].number)'
bad_list "a list node whose number is text" '.data.repository.pullRequests.nodes[0].number = "7"'
bad_list "a list node whose number is a fraction" '.data.repository.pullRequests.nodes[0].number = 7.5'
bad_list "a list node whose number is zero" '.data.repository.pullRequests.nodes[0].number = 0'
bad_list "a list node with no state" 'del(.data.repository.pullRequests.nodes[0].state)'
bad_list "a list node with no base branch" 'del(.data.repository.pullRequests.nodes[0].baseRefName)'
bad_list "a list node that is null" '.data.repository.pullRequests.nodes[0] = null'
bad_list "an answer with no pull requests" 'del(.data.repository.pullRequests)'

# A PR's shape: each field the reasons read must be there, in its type.
bad_pr() { # bad_pr <description> <jq filter>
  new_case
  raw_pr 7 "$2"
  run
  failed "$1" "the answer for PR 7 is not GitHub's pull request, or lacks a field this script reads"
}
for field in isDraft headRefName headRefOid mergeable mergeStateStatus reviewDecision body author autoMergeRequest labels statusCheckRollup reviewThreads reviews; do
  bad_pr "a PR with no $field" "del(.$field)"
done
bad_pr "a PR with no state" 'del(.state)'
bad_pr "a PR of another number" '.number = 8'
bad_pr "a PR whose isDraft is text" '.isDraft = "false"'
bad_pr "a PR whose head is not a commit id" '.headRefOid = "0123456"'
bad_pr "a PR whose head is upper-case hex" '.headRefOid |= ascii_upcase'
bad_pr "a PR whose head has a line after the commit id" '.headRefOid += "\nstalled-prs: #1: green, not merged: forged"'
bad_pr "a PR whose body is null" '.body = null'
bad_pr "a PR whose mergeable is null" '.mergeable = null'
bad_pr "a PR whose mergeStateStatus is null" '.mergeStateStatus = null'
bad_pr "a PR whose branch name is null" '.headRefName = null'
bad_pr "a PR whose review decision is a number" '.reviewDecision = 1'
bad_pr "a PR whose author is text" '.author = "owner"'
bad_pr "a PR whose autoMergeRequest is true" '.autoMergeRequest = true'
bad_pr "a PR whose labels have no page information" 'del(.labels.pageInfo)'
bad_pr "a PR with a label with no name" '.labels.nodes = [{}]'
bad_pr "a PR with a label that is null" '.labels.nodes = [null]'
bad_pr "a PR whose threads have no page information" 'del(.reviewThreads.pageInfo)'
bad_pr "a PR with a thread whose isResolved is missing" '.reviewThreads.nodes = [{}]'
bad_pr "a PR with a thread whose isResolved is text" '.reviewThreads.nodes = [{"isResolved": "false"}]'
bad_pr "a PR whose reviews have no page information" 'del(.reviews.pageInfo)'
bad_pr "a PR whose reviews are not a list" '.reviews.nodes = {}'
bad_pr "a PR with a review that is null" '.reviews.nodes = [null]'
bad_pr "a PR whose rollup has no commit" 'del(.statusCheckRollup.commit)'
bad_pr "a PR whose rollup has no page information" 'del(.statusCheckRollup.contexts.pageInfo)'
bad_pr "a PR whose checks are not a list" '.statusCheckRollup.contexts.nodes = "none"'
bad_pr "a PR with a check that is null" '.statusCheckRollup.contexts.nodes = [null]'
bad_pr "a PR whose rollup is text" '.statusCheckRollup = "SUCCESS"'

# A time that can't be read is no time: the window can't be judged, so it is an error.
bad_time() { # bad_time <description> <jq filter over the first check>
  new_case
  raw_pr 7 ".statusCheckRollup.contexts.nodes[0] |= ($2)"
  run
  failed "$1" "PR 7's checks could not be read: one has a time that is not GitHub's, or none has a time"
}
bad_time "a green check with no time at all" '.startedAt = null | .completedAt = null'
bad_time "a check whose end is not a time" '.completedAt = "yesterday"'
bad_time "a check whose start is a number" '.startedAt = 1796385600'
bad_time "a check whose end has a fraction of a second" '.completedAt = "2026-12-04T12:00:00.123Z"'

# ---------------------------------------------------------------------------
# Pagination: the list of open PRs, and each list of one PR, read to its end or not at all.
# ---------------------------------------------------------------------------

new_case
list_page list c1 7
list_page page-c1 c2 8
list_page page-c2 null 9
pr 8 '{"mergeStateStatus":"BEHIND"}'
pr 9 "$(checks "$(cr Lint COMPLETED FAILURE -60 0)")"
run
check "three pages of open PRs are read to the end" out_is "${L7}$UNKNOWN
stalled-prs: #8: green, not merged: $BEHIND"
check "three pages and three PRs are six gh calls" calls_are 6 # gh-repo: ok
check "the second page is asked for by the first's cursor" log_has "-f cursor=c1"
check "the third page is asked for by the second's cursor" log_has "-f cursor=c2"

new_case
list_page list c1 7
GH_FAKE_FAIL=page-c1 run
failed "gh fails on the list's second page" "gh failed reading page 2 of the open PRs"
new_case
list_page list c1 7
GH_FAKE_GARBAGE=page-c1 run
failed "the list's second page is not JSON" "page 2 of the open PRs is not GitHub's list of them"
new_case
jq '.data.repository.pullRequests.pageInfo = {hasNextPage: true, endCursor: null}' "$GH_DIR/list.json" > "$GH_DIR/l" && mv "$GH_DIR/l" "$GH_DIR/list.json"
run
failed "more open PRs and no cursor for them" "GitHub says there are more open PRs but gave no cursor for them"
new_case
jq '.data.repository.pullRequests.pageInfo = {hasNextPage: true, endCursor: 5}' "$GH_DIR/list.json" > "$GH_DIR/l" && mv "$GH_DIR/l" "$GH_DIR/list.json"
run
failed "more open PRs and a cursor that is not text" "GitHub says there are more open PRs but gave no cursor for them"

# The cap: 10 pages of open PRs are read; an 11th is an error.
pages_of_list() { # pages_of_list <count>: PR 7 on the first page, then empty pages, <count> in all
  local i
  new_case
  list_page list "$([[ $1 -gt 1 ]] && echo l2 || echo null)" 7
  for ((i = 2; i <= $1; i++)); do
    list_page "page-l$i" "$([[ $i -lt $1 ]] && echo "l$((i + 1))" || echo null)"
  done
}
pages_of_list 10
run
listed "ten pages of open PRs" "$UNKNOWN"
check "ten pages and a PR are eleven gh calls" calls_are 11 # gh-repo: ok
pages_of_list 11
run
failed "eleven pages of open PRs" "there are more than 10 pages of open PRs, and the rest were not read"
check "the eleventh page is not asked for" log_lacks "cursor=l11"
check "no PR is read once the list is known to be cut" log_lacks "number=7"

# One PR's lists. Each page fixture is the PR with that one list.
PAGE_HEAD="{\"number\":7,\"headRefOid\":\"$SHA\"}"
more() { # more <list-path-json> <flag> <cursor-field> <cursor>: the over-json that says the list has more pages from that cursor
  jq -cn --argjson path "$1" --arg flag "$2" --arg field "$3" --arg cursor "$4" '{} | setpath($path + ["pageInfo"]; {($flag): true, ($field): $cursor})'
}
# list_of <name> <nodes-json> <more-cursor|null>: one page of that list, under the PR.
list_of() {
  local info
  case "$1" in
    reviews) info="$(jq -cn --arg c "$3" '{hasPreviousPage: ($c != "null"), startCursor: (if $c == "null" then null else $c end)}')" ;;
    *) info="$(jq -cn --arg c "$3" '{hasNextPage: ($c != "null"), endCursor: (if $c == "null" then null else $c end)}')" ;;
  esac
  case "$1" in
    checks) jq -cn --argjson head "$PAGE_HEAD" --arg sha "$SHA" --argjson nodes "$2" --argjson info "$info" '$head + {statusCheckRollup: {commit: {oid: $sha}, contexts: {pageInfo: $info, nodes: $nodes}}}' ;;
    threads) jq -cn --argjson head "$PAGE_HEAD" --argjson nodes "$2" --argjson info "$info" '$head + {reviewThreads: {pageInfo: $info, nodes: $nodes}}' ;;
    labels) jq -cn --argjson head "$PAGE_HEAD" --argjson nodes "$2" --argjson info "$info" '$head + {labels: {pageInfo: $info, nodes: $nodes}}' ;;
    reviews) jq -cn --argjson head "$PAGE_HEAD" --argjson nodes "$2" --argjson info "$info" '$head + {reviews: {pageInfo: $info, nodes: $nodes}}' ;;
  esac
}
MORE_checks="$(more '["statusCheckRollup","contexts"]' hasNextPage endCursor k1)"
MORE_threads="$(more '["reviewThreads"]' hasNextPage endCursor t1)"
MORE_labels="$(more '["labels"]' hasNextPage endCursor b1)"
MORE_reviews="$(more '["reviews"]' hasPreviousPage startCursor r1)"

new_case
pr 7 "$MORE_checks"
page k1 "$(list_of checks "[$(cr Lint COMPLETED FAILURE -60 0)]" null)"
run
quiet "a failed check on the checks' second page"
check "the checks' second page is asked for by its cursor, for that PR" log_has "-F number=7 -f cursor=k1"
new_case
pr 7 "$MORE_checks"
page k1 "$(list_of checks "[$(cr Lint COMPLETED SUCCESS 200 300)]" null)"
FAKE_NOW=$((T0 + 899)) run
quiet "a later check time on the checks' second page"
FAKE_NOW=$((T0 + 900)) run
listed "the checks' second page read, and still for 10m" "$UNKNOWN"

new_case
pr 7 "$MORE_threads"
page t1 "$(list_of threads '[{"isResolved":false}]' t2)"
page t2 "$(list_of threads '[{"isResolved":true},{"isResolved":false}]' null)"
run
listed "unresolved threads on the threads' second and third pages" "thread: 2 unresolved review threads"

new_case
pr 7 "$MORE_labels" '{"reviews":{"nodes":[]}}'
page b1 "$(list_of labels '[{"name":"review:claude"}]' null)"
run
listed "review:claude on the labels' second page" "$REVIEW_CLAUDE"

new_case
pr 7 "$MORE_reviews" '{"reviews":{"nodes":[]}}'
page r1 "$(list_of reviews "[$CLAUDE_REVIEW]" null)"
run
listed "Claude's review of the head on the reviews' older page" "$UNKNOWN"
check "the reviews' older page is asked for by its start cursor" log_has "-F number=7 -f cursor=r1"

new_case
pr 7 "$MORE_checks" "$MORE_threads" "$MORE_labels" "$MORE_reviews" '{"reviews":{"nodes":[]}}'
page k1 "$(list_of checks "[$(cr Lint COMPLETED SUCCESS -60 0)]" null)"
page t1 "$(list_of threads '[{"isResolved":false}]' null)"
page b1 "$(list_of labels '[{"name":"review:claude"}]' null)"
page r1 "$(list_of reviews '[]' null)"
run
listed "every list of one PR with a second page" "thread: 1 unresolved review thread; $REVIEW_CLAUDE"
check "four lists with a second page are six gh calls" calls_are 6 # gh-repo: ok

# Each list fails closed the same ways.
for list in checks threads labels reviews; do
  over="MORE_$list"
  cursor="$(jq -r '.. | strings' <<< "${!over}")"
  new_case
  pr 7 "${!over}"
  GH_FAKE_FAIL="page-$cursor" run
  failed "gh fails on the $list' second page" "gh failed reading page 2 of PR 7's $list"
  new_case
  pr 7 "${!over}"
  GH_FAKE_GARBAGE="page-$cursor" run
  failed "the $list' second page is not JSON" "page 2 of PR 7's $list is not a list of them"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$PAGE_HEAD"
  run
  failed "the $list' second page has no such list" "page 2 of PR 7's $list is not a list of them"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$(list_of "$list" '[]' null | jq -c '.number = 8')"
  run
  failed "the $list' second page is of another PR" "page 2 of PR 7's $list is not a list of them"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$(list_of "$list" '[]' null | jq -c 'del(.. | objects | select(has("pageInfo")) | .pageInfo)')"
  run
  failed "the $list' second page has no page information" "page 2 of PR 7's $list is not a list of them"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$(list_of "$list" '[]' null | jq -c --arg sha "$OTHER_SHA" '.headRefOid = $sha')"
  run
  failed "the head moved before the $list' second page" "PR 7's head moved while its $list were read"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$(list_of "$list" '[]' null | jq -c 'del(.headRefOid)')"
  run
  failed "the $list' second page names no head" "PR 7's head moved while its $list were read"
  new_case
  pr 7 "$(jq -c '(.. | objects | select(has("endCursor") or has("startCursor"))) |= with_entries(if .key | test("Cursor") then .value = null else . end)' <<< "${!over}")"
  run
  failed "more $list and no cursor for them" "GitHub says PR 7's $list have more pages but gave no cursor for them"
  new_case
  pr 7 "${!over}"
  page "$cursor" "$(list_of "$list" '[null]' null)"
  run
  failed "a null item on the $list' second page" "a list of PR 7 was read only in part, or a page of it lacks a field this script reads"
done
new_case
pr 7 "$MORE_checks"
page k1 "$(list_of checks '[]' null | jq -c --arg sha "$OTHER_SHA" '.statusCheckRollup.commit.oid = $sha')"
run
failed "the checks' second page is of another commit's rollup" "PR 7's head moved while its checks were read"
new_case
pr 7 "$MORE_labels"
page b1 "$(list_of labels '[{"name":5}]' null)"
run
failed "a label on the second page whose name is a number" "a list of PR 7 was read only in part, or a page of it lacks a field this script reads"
new_case
pr 7 "$MORE_threads"
page t1 "$(list_of threads '[{}]' null)"
run
failed "a thread on the second page with no isResolved" "a list of PR 7 was read only in part, or a page of it lacks a field this script reads"

# The cap: 20 pages past the first are read of one list; one more is an error.
pages_of_threads() { # pages_of_threads <more-pages>: an unresolved thread on the last of them
  local i
  new_case
  pr 7 "$(more '["reviewThreads"]' hasNextPage endCursor p1)"
  for ((i = 1; i <= $1; i++)); do
    page "p$i" "$(list_of threads "$([[ $i -eq $1 ]] && echo '[{"isResolved":false}]' || echo '[]')" "$([[ $i -lt $1 ]] && echo "p$((i + 1))" || echo null)")"
  done
}
pages_of_threads 20
run
listed "twenty more pages of threads" "thread: 1 unresolved review thread"
check "twenty more pages are twenty-two gh calls" calls_are 22 # gh-repo: ok
pages_of_threads 21
run
failed "twenty-one more pages of threads" "PR 7 has more than 21 pages of threads, and the rest were not read"
check "the page past the cap is not asked for" log_lacks "cursor=p21"

# ---------------------------------------------------------------------------
# Read-only: every gh call is a GraphQL query, and the script writes no file.
# ---------------------------------------------------------------------------

# writes: the logged calls that could change something: anything but `api graphql`, a method other than GET, a mutation, or a call with no query.
writes() {
  grep -vE '^GH_REPO=[^ ]* :: api graphql -f query=query\(' "$1" || true
  grep -E ' (-X|--method)[ =]?|mutation|--input| -f query=[^ ]* .*-f query=' "$1" || true
}
for line in "pr merge 7 --squash" "pr edit 7 --add-label x" "pr comment 7 -b hi" "pr ready 7" "issue edit 7 --add-label x" "run rerun 5" "api repos/acme/widgets/pulls/7/update-branch -X PUT" \
  "api graphql -f query=mutation{resolveReviewThread(input:{threadId:1}){clientMutationId}}" "api graphql -X POST -f query=query(\$a:Int){x}" "api graphql --method=PATCH -f query=query(\$a:Int){x}" \
  "api graphql -f query=query(\$a:Int){x} -f query=mutation{y}" "api graphql --input body.json" "api graphql -f query=query(\$a:Int){addComment(input:{}){x}} mutation"; do
  echo "GH_REPO=acme/widgets :: $line" > "$work/one-call"
  check "the read-only check refuses: $line" test -n "$(writes "$work/one-call")"
done
# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
echo 'GH_REPO=acme/widgets :: api graphql -f query=query($owner:String!){repository{x}} -f owner=acme -f name=widgets -F number=7' > "$work/one-call"
check "the read-only check allows a GraphQL query" test -z "$(writes "$work/one-call")"

# Every path through the script in one log: the list paged, a PR with every list paged, a draft, and each reason.
new_case
: > "$work/all-calls"
list_page list c1 7
list_page page-c1 null 8 9
pr 7 "$MORE_checks" "$MORE_threads" "$MORE_labels" "$MORE_reviews" '{"mergeable":"CONFLICTING","mergeStateStatus":"BLOCKED"}'
page k1 "$(list_of checks "[$(cr 'PR description' COMPLETED SUCCESS -60 0 'PR Description' 200)]" null)"
page t1 "$(list_of threads '[{"isResolved":true}]' null)"
page b1 "$(list_of labels '[{"name":"review:changes"},{"name":"review:claude"}]' null)"
page r1 "$(list_of reviews '[]' null)"
pr 8 '{"isDraft":true,"mergeStateStatus":"BEHIND","body":"x"}'
pr 9 "$BOT_BLANK" '{"headRefName":"docs/release-notes"}'
snapshot() { (cd "$work" && find repo tmpdir home -print0 | sort -z | xargs -0 ls -ld --time-style=+ 2> /dev/null | cksum); }
mkdir "$work/tmpdir" "$work/home"
before="$(snapshot)"
run_env TMPDIR="$work/tmpdir" HOME="$work/home" --
after="$(snapshot)"
cat "$GH_LOG" >> "$work/all-calls"
check "the full scan lists all three" test "$(grep -c '^stalled-prs: #' <<< "$out")" -eq 3
check "the full scan made the list's, the PRs' and the pages' calls" calls_are 9
check "the script writes no file in the repository, the temp folder or the home folder" test "$before" == "$after"
check "the temp folder is still empty" test -z "$(ls -A "$work/tmpdir")"
GH_FAKE_FAIL=pr-9 run_env TMPDIR="$work/tmpdir" HOME="$work/home" --
cat "$GH_LOG" >> "$work/all-calls"
check "a failed scan writes no file either" test "$before" == "$(snapshot)"
check "no call of a full scan or a failed one writes" test -z "$(writes "$work/all-calls")"
check "the calls checked are there" test "$(grep -c . "$work/all-calls")" -ge 17
code="$(grep -vE '^[[:space:]]*#' "$SCRIPT")"
check "the script's code names gh twice: the tool check and one api graphql call" test "$(grep -E '(^|[^[:alnum:]_."-])gh([^[:alnum:]_]|$)' <<< "$code")" == 'for tool in jq gh date; do
graphql() { gh api graphql "$@"; }' # gh-repo: ok
check "the script's code has no mutation, method, temp file or redirect to a file" test -z "$(grep -nE 'mutation|--method|-X |--input|mktemp|tee |>>|[ 0-9]> *["$.~a-zA-Z]|> /[^d]' <<< "$code" || true)"

# ---------------------------------------------------------------------------
# Nothing a PR's author controls reaches the output.
# ---------------------------------------------------------------------------

FORGED=$'x\nstalled-prs: #1: green, not merged: unknown: forged\r\nstalled-prs: #2: green draft, waiting for: forged stalled-prs: #3\x1fdraft\x1fforged'
forged() { jq -cn --arg f "$FORGED" "$1"; }
new_case
# shellcheck disable=SC2016 # jq's $variables are not the shell's
pr 7 "$(forged '{headRefName: $f, mergeStateStatus: $f, mergeable: $f, reviewDecision: $f, author: {__typename: $f, login: $f}, autoMergeRequest: {enabledAt: $f},
  labels: {nodes: [{name: $f}, {name: ("review:claude" + $f)}]},
  reviews: {nodes: [{author: {__typename: "Bot", login: "github-actions"}, body: ("<!-- claude-review -->" + $f), commit: {oid: "0123456789abcdef0123456789abcdef01234567"}}, {author: {__typename: $f, login: $f}, body: $f, commit: {oid: $f}}]}}')" \
  "$(checks "$(cr "$FORGED" COMPLETED SUCCESS -60 0 "$FORGED")" "$(sc "$FORGED" SUCCESS 0)")"
run
listed "forged lines in the branch name, states, author, labels, reviews, check names and workflow name" "$UNKNOWN"
new_case
pr 7 "$(jq -cn --arg f "$FORGED" --arg body "$BODY" '{body: ($f + "\n" + $body + $f)}')"
run
listed "forged lines in the description, around its record" "$UNKNOWN"
new_case
# shellcheck disable=SC2016
pr 7 "$(forged '{body: $f}')" "$(labels review:changes)" "$(checks "$(cr "$FORGED" COMPLETED SUCCESS -60 0 'PR Description' 200 | jq -c --arg f "$FORGED" '.checkSuite.workflowRun.databaseId = $f')")"
run
listed "forged lines in the description and the run's number, with reasons printed" "$NO_SECTION; ${STALE}no PR Description run of the head was found to re-run"
check "the queries ask for no title" log_lacks "title"
check "the queries ask for no comment" log_lacks "comments"
check "every output line starts with the script's name and a PR number" test -z "$(grep -vE '^stalled-prs: #[0-9]+: green' <<< "$out")"

# ---------------------------------------------------------------------------
# Usage, tools and the repository.
# ---------------------------------------------------------------------------

new_case
run --help
check "--help: exit 0" status_is 0
check "--help prints the usage" err_has "Usage: scripts/stalled-prs.sh [--minutes <n>]"
check "--help makes no gh call" calls_are 0 # gh-repo: ok
run -h
check "-h: exit 0" status_is 0

for bad in --once -m 7 --minute=3 "" "--minutes 3"; do
  new_case
  run "$bad"
  usage_error "the argument '$bad'" "stalled-prs: unknown argument"
  check "the argument '$bad': the usage follows" err_has "Usage: scripts/stalled-prs.sh"
done
new_case
run $'--bad\nstalled-prs: #1: green, not merged: forged'
usage_error "an argument with a newline" "stalled-prs: unknown argument"
check "an argument with a newline is quoted on one line" test "$(grep -c '^stalled-prs: #1' <<< "$err")" -eq 0
new_case
run --minutes
usage_error "--minutes with no value" "Usage: scripts/stalled-prs.sh"
for bad in -1 1.5 abc 100000 "" 010 " 5" "5 " +5 0x10; do
  new_case
  run --minutes "$bad"
  usage_error "--minutes '$bad'" "--minutes must be a whole number of minutes, 0 to 99999"
  new_case
  run "--minutes=$bad"
  usage_error "--minutes='$bad'" "--minutes must be a whole number of minutes, 0 to 99999"
done
new_case
FAKE_NOW=$((T0 + 99999 * 60)) run --minutes 99999
listed "--minutes 99999, the most, at its boundary" "$UNKNOWN"
FAKE_NOW=$((T0 + 99999 * 60 - 1)) run --minutes 99999
quiet "--minutes 99999, a second short"
new_case
FAKE_NOW=$((T0 + 600)) run --minutes 3 --minutes 10
listed "the last --minutes wins" "$UNKNOWN"
FAKE_NOW=$((T0 + 599)) run --minutes 3 --minutes 10
quiet "the last --minutes wins, a second short"

for tool in jq gh date; do # gh-repo: ok
  new_case
  run_in "$repo" "$(without "$tool")"
  usage_error "no $tool on PATH" "stalled-prs: $tool is required and was not found on PATH"
done

new_case
FAKE_DATE_FAIL=1 run
failed "date fails" "date failed, so the time now is not known"
check "date fails: no gh call" calls_are 0 # gh-repo: ok
for bad in "" abc 0 "12 34" -5 1796385600.5; do
  new_case
  FAKE_NOW="$bad" run
  failed "date prints '$bad'" "date gave no time in seconds, so the time now is not known"
done

# The repository: GITHUB_REPOSITORY, else the upstream remote, else origin; anything else is an error before any gh call.
new_case
run_env GITHUB_REPOSITORY=other/place --
listed "GITHUB_REPOSITORY names the repository" "$UNKNOWN"
check "gh is told GITHUB_REPOSITORY's repository" log_has "GH_REPO=other/place :: api graphql"
check "the query names GITHUB_REPOSITORY's owner and name" log_has "-f owner=other -f name=place"
new_case
run_env GH_REPO=left/over --
check "a GH_REPO the caller left set is replaced by the remote's" log_has "GH_REPO=acme/widgets :: api graphql"
check "a GH_REPO the caller left set reaches no call" log_lacks "left/over"
for bad in "acme" "acme/widgets/x" "a b/c" "acme/wid;gets" $'acme/widgets\nx' "https://github.com/acme/widgets"; do
  new_case
  run_env "GITHUB_REPOSITORY=$bad" --
  usage_error "GITHUB_REPOSITORY '$(printf %q "$bad")'" "can't tell which repository to read"
done
norepo="$work/not-a-repo"
mkdir "$norepo"
new_case
run_in "$norepo" "$fakebin:$PATH"
usage_error "no git repository and no GITHUB_REPOSITORY" "can't tell which repository to read"
new_case
out="$(cd "$norepo" && GITHUB_REPOSITORY=acme/widgets PATH="$fakebin:$PATH" bash "$SCRIPT" 2> "$work/err")"
status=$?
err="$(< "$work/err")"
listed "GITHUB_REPOSITORY outside any git repository" "$UNKNOWN"
gitlab="$work/gitlab"
git init -q -b main "$gitlab"
git -C "$gitlab" remote add origin https://gitlab.com/acme/widgets.git
new_case
run_in "$gitlab" "$fakebin:$PATH"
usage_error "an origin that is not github.com" "can't tell which repository to read"
fork="$work/fork"
git init -q -b main "$fork"
git -C "$fork" remote add origin git@github.com:me/widgets.git
git -C "$fork" remote add upstream https://github.com/Acme/Widgets
new_case
run_in "$fork" "$fakebin:$PATH"
listed "a fork reads its upstream" "$UNKNOWN"
check "the upstream is preferred to origin, case kept" log_has "GH_REPO=Acme/Widgets :: api graphql"
new_case
run_env CDPATH=/tmp GIT_DIR=/nonexistent --
usage_error "a GIT_DIR left set at no repository" "can't tell which repository to read"

# slug_of and is_slug are watch-pr.sh's, whose copies work-issue.test.sh tests in each locale: the same text here.
fn_of() { awk -v name="$2" '$0 ~ "^" name "\\(\\) \\{" {p=1} p{print} p&&/^}/{exit}' "$1"; }
for fn in slug_of is_slug; do
  check "$fn is the same function as watch-pr.sh's" test -n "$(fn_of "$SCRIPT" "$fn")" -a "$(fn_of "$SCRIPT" "$fn")" == "$(fn_of "$WATCH" "$fn")"
done

# ---------------------------------------------------------------------------
# In-progress issues: an open issue labelled in-progress that no open PR closes and that hasn't changed for 240 minutes.
# Its own section, after the PRs' lines. Reported only: the label is never touched (the read-only cases above scan these calls too).
# ---------------------------------------------------------------------------

ISSUE_WINDOW=$((240 * 60))
stale_issue() { echo "stalled-prs: issue #$1: in-progress, no open PR closes it and it has not changed for 240 minutes"; }
# no_prs: a case with no open PR, so only the issues' section can print.
no_prs() {
  new_case
  open
}

no_prs
run
quiet "no in-progress issue"
check "every scan asks once for the in-progress issues" test "$(issue_calls)" -eq 1
check "the issues asked for are the open ones labelled in-progress" log_has 'issues(states:OPEN,labels:["in-progress"],first:100'

no_prs
issues "$(issue 41 0)"
FAKE_NOW=$((T0 + ISSUE_WINDOW - 1)) run
quiet "an in-progress issue unchanged for 239m59s"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
check "an in-progress issue unchanged for exactly 240m: exit 0" status_is 0
check "an in-progress issue unchanged for exactly 240m: its line" out_is "$(stale_issue 41)"
check "an in-progress issue unchanged for exactly 240m: nothing on stderr" err_is_empty
FAKE_NOW=$((T0 + ISSUE_WINDOW + 1)) run
check "an in-progress issue unchanged for 240m01s: its line" out_is "$(stale_issue 41)"
FAKE_NOW=$((T0 + ISSUE_WINDOW - 1)) run --minutes 0
quiet "--minutes is the PRs' window, not the issues': 239m59s with --minutes 0"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run --minutes 99999
check "--minutes is the PRs' window, not the issues': 240m with --minutes 99999" out_is "$(stale_issue 41)"
no_prs
issues "$(issue 41 60)"
FAKE_NOW=$T0 run
quiet "an issue updated ahead of the clock"

no_prs
issues "$(issue 41 0 OPEN)"
FAKE_NOW=$((T0 + ISSUE_WINDOW * 3)) run
quiet "a stale issue an open PR closes"
no_prs
issues "$(issue 41 0 MERGED CLOSED)"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
check "a stale issue only merged and closed PRs name is listed" out_is "$(stale_issue 41)"
no_prs
issues "$(issue 41 0 CLOSED OPEN MERGED)"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
quiet "a stale issue with an open PR among closed ones"
no_prs
issues "$(issue 41 0 | jq -c '.state = "CLOSED"')"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
quiet "an issue closed since it was listed"

new_case
open 9 7
pr 9 '{"isDraft":true}'
issues "$(issue 52 0)" "$(issue 41 -5)" "$(issue 60 $((ISSUE_WINDOW)))" "$(issue 41 -5)" "$(issue 44 0 OPEN)"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
check "the issues' section follows the PRs' lines, in number order, each issue once" out_is "${L7}$UNKNOWN
stalled-prs: #9: green draft, waiting for: only the draft state was found, no other reason
$(stale_issue 41)
$(stale_issue 52)"
check "PRs and issues stalled: exit 0" status_is 0

# Fail closed, as the PRs' reads are: no line at all, the PRs' included.
new_case
issues "$(issue 41 0)"
GH_FAKE_FAIL=issues FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
failed "gh fails on the in-progress issues, after a stalled PR was read" "gh failed reading page 1 of the in-progress issues"
new_case
GH_FAKE_GARBAGE=issues run
failed "the in-progress issues are not JSON" "page 1 of the in-progress issues is not GitHub's list of them"
NOT_ISSUES="page 1 of the in-progress issues is not GitHub's list of them"
bad_issues() { # bad_issues <description> <jq filter over the answer> [stderr text]
  new_case
  issues "$(issue 41 0)"
  jq "$2" "$GH_DIR/issues.json" > "$GH_DIR/i" && mv "$GH_DIR/i" "$GH_DIR/issues.json"
  FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
  failed "$1" "${3-$NOT_ISSUES}"
}
bad_issues "an answer with no issues" 'del(.data.repository.issues)'
bad_issues "a GraphQL error for the issues" '{data: null, errors: [{message: "rate limited"}]}'
bad_issues "issues with no page information" 'del(.data.repository.issues.pageInfo)'
bad_issues "issues whose hasNextPage is text" '.data.repository.issues.pageInfo.hasNextPage = "false"'
bad_issues "issues that are not a list" '.data.repository.issues.nodes = {}'
bad_issues "an issue that is null" '.data.repository.issues.nodes[0] = null'
bad_issues "an issue with no number" 'del(.data.repository.issues.nodes[0].number)'
bad_issues "an issue whose number is text" '.data.repository.issues.nodes[0].number = "41\nstalled-prs: #1: green, not merged: forged"'
bad_issues "an issue whose number is a fraction" '.data.repository.issues.nodes[0].number = 41.5'
bad_issues "an issue whose number is zero" '.data.repository.issues.nodes[0].number = 0'
bad_issues "an issue with no state" 'del(.data.repository.issues.nodes[0].state)'
bad_issues "an issue with no update time" 'del(.data.repository.issues.nodes[0].updatedAt)'
bad_issues "an issue whose update time is a number" '.data.repository.issues.nodes[0].updatedAt = 1796385600'
bad_issues "an issue with no closing PRs field" 'del(.data.repository.issues.nodes[0].closedByPullRequestsReferences)'
bad_issues "an issue whose closing PRs are not a list" '.data.repository.issues.nodes[0].closedByPullRequestsReferences.nodes = null'
bad_issues "an issue whose closing PRs have no page information" 'del(.data.repository.issues.nodes[0].closedByPullRequestsReferences.pageInfo)'
bad_issues "an issue with a closing PR with no state" '.data.repository.issues.nodes[0].closedByPullRequestsReferences.nodes = [{}]'
bad_issues "an issue with a closing PR that is null" '.data.repository.issues.nodes[0].closedByPullRequestsReferences.nodes = [null]'
bad_issues "an issue with more closing PRs than one page" '.data.repository.issues.nodes[0].closedByPullRequestsReferences.pageInfo.hasNextPage = true' \
  "an incomplete read: an in-progress issue has more than 100 PRs closing it, and the rest were not read"
bad_issues "an issue whose update time is not a time" '.data.repository.issues.nodes[0].updatedAt = "yesterday"' \
  "an in-progress issue's update time is not GitHub's"
bad_issues "an issue whose update time has a fraction of a second" '.data.repository.issues.nodes[0].updatedAt = "2026-12-04T12:00:00.5Z"' \
  "an in-progress issue's update time is not GitHub's"

# The issues' pages: read to the end, at most 10.
no_prs
issues_page issues i1 "$(issue 41 0)"
issues_page page-i1 i2 "$(issue 42 0 OPEN)"
issues_page page-i2 null "$(issue 43 0)"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
check "three pages of in-progress issues are read to the end" out_is "$(stale_issue 41)
$(stale_issue 43)"
check "three pages of issues are three calls" test "$(issue_calls)" -eq 3
check "the issues' second page is asked for by the first's cursor" log_has "-f cursor=i1"
no_prs
issues_page issues i1 "$(issue 41 0)"
GH_FAKE_FAIL=page-i1 FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
failed "gh fails on the issues' second page" "gh failed reading page 2 of the in-progress issues"
no_prs
issues_page issues i1 "$(issue 41 0)"
GH_FAKE_GARBAGE=page-i1 FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
failed "the issues' second page is not JSON" "page 2 of the in-progress issues is not GitHub's list of them"
no_prs
issues "$(issue 41 0)"
jq '.data.repository.issues.pageInfo = {hasNextPage: true, endCursor: null}' "$GH_DIR/issues.json" > "$GH_DIR/i" && mv "$GH_DIR/i" "$GH_DIR/issues.json"
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
failed "more in-progress issues and no cursor for them" "GitHub says there are more in-progress issues but gave no cursor for them"
pages_of_issues() { # pages_of_issues <count>: issue 41 on the first page, then empty pages, <count> in all
  local i
  no_prs
  issues_page issues "$([[ $1 -gt 1 ]] && echo j2 || echo null)" "$(issue 41 0)"
  for ((i = 2; i <= $1; i++)); do
    issues_page "page-j$i" "$([[ $i -lt $1 ]] && echo "j$((i + 1))" || echo null)"
  done
}
pages_of_issues 10
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
check "ten pages of in-progress issues" out_is "$(stale_issue 41)"
check "ten pages of issues are ten calls" test "$(issue_calls)" -eq 10
pages_of_issues 11
FAKE_NOW=$((T0 + ISSUE_WINDOW)) run
failed "eleven pages of in-progress issues" "there are more than 10 pages of in-progress issues, and the rest were not read"
check "the issues' eleventh page is not asked for" log_lacks "cursor=j11"

check "the issues' query asks for no title, body or comment" test -z "$(grep '{issues(' "$GH_LOG" | grep -E 'title|body|comments' || true)"

# ---------------------------------------------------------------------------
# The header lists the options, the reasons and the exit codes, as the code has them.
# ---------------------------------------------------------------------------

header="$(awk 'NR > 1 && !/^#/ {exit} {print}' "$SCRIPT")"
header_reasons="$(awk '/^# Every reason that applies/ {p=1; next} p && /^#   [a-z-]+ / {print $2} p && /^# A bot PR/ {exit}' <<< "$header" | sort | tr '\n' ' ')"
code_reasons="$(grep -oE 'reason\("[a-z-]+"' "$SCRIPT" | sed -E 's/reason\("//; s/"//' | sort -u | tr '\n' ' ')"
check "the header's reasons are the code's: $code_reasons" test -n "$code_reasons" -a "$header_reasons" == "$code_reasons"
check "the reasons are the ten the issue lists" test "$code_reasons" == "auto-merge behind claude-review conflict no-final-row review-changes review-claude ruleset thread unknown "
header_order="$(awk '/^# Every reason that applies/ {p=1; next} p && /^#   [a-z-]+ / {print $2} p && /^# A bot PR/ {exit}' <<< "$header" | tr '\n' ' ')"
code_order="$(grep -oE 'reason\("[a-z-]+"' "$SCRIPT" | sed -E 's/reason\("//; s/"//' | awk '!seen[$0]++' | tr '\n' ' ')"
check "the header lists the reasons in the order the code prints them" test "$header_order" == "$code_order"
header_options="$(awk '/^# Options:/ {p=1; next} p && /^#   -/ {print $2} p && /^#$/ {exit}' <<< "$header" | tr -d ',' | sort | tr '\n' ' ')"
code_options="$(awk '/^while \[\[ \$# -gt 0 \]\]/ {p=1} p && /^    -/ {print $1} p && /^done/ {exit}' "$SCRIPT" | sed -E 's/[)=*]+$//' | sort -u | tr '\n' ' ')"
check "the header's options are the code's: $code_options" test -n "$code_options" -a "$header_options" == "$code_options"
check "the header names the --minutes=<n> form" grep -qF -- '--minutes=<n> is the same' <<< "$header"
check "the header gives the default window the code has" test "$(grep -oE 'default [0-9]+;' <<< "$header" | tr -dc 0-9)" == "$(sed -nE 's/^minutes=([0-9]+)$/\1/p' "$SCRIPT")"
header_exits="$(grep -E '^# Exit codes:' <<< "$header" | grep -oE '(^# Exit codes: |; )[0-9]+ ' | tr -dc '0-9\n' | sort -u | tr '\n' ' ')"
code_exits="$(grep -oE '\bexit [0-9]+' "$SCRIPT" | sort -u | sed 's/exit //' | tr '\n' ' ')"
check "the header's exit codes are the code's: $code_exits" test "$header_exits" == "0 1 2 " -a "$code_exits" == "0 1 2 "
check "the header gives the list's page cap the code has" test "$(grep -oE '\(([0-9]+) pages of 100 open PRs' <<< "$header" | tr -dc 0-9 | sed 's/100$//')" == "$(sed -nE 's/^MAX_LIST_PAGES=([0-9]+).*/\1/p' "$SCRIPT")"
check "the header gives a PR's page cap the code has" test "$(grep -oE '; ([0-9]+) more pages of 100 of one PR' <<< "$header" | tr -dc 0-9 | sed 's/100$//')" == "$(sed -nE 's/^MAX_MORE_PAGES=([0-9]+).*/\1/p' "$SCRIPT")"
check "the header gives the issues' window the code has" test "$(grep -oE 'has not changed for [0-9]+ minutes \(ISSUE_STALE_MINUTES\)' <<< "$header" | tr -dc 0-9)" == "$(sed -nE 's/^ISSUE_STALE_MINUTES=([0-9]+).*/\1/p' "$SCRIPT")"
check "the issues' window is 240 minutes" grep -qE '^ISSUE_STALE_MINUTES=240( |$)' "$SCRIPT"
for word in "Read-only" "writes no file" "GITHUB_REPOSITORY" "docs/PROCESS.md" "stalled-prs: issue #<n>: in-progress" "never removes the label"; do
  check "the header says: $word" grep -qF -- "$word" <<< "$header"
done

echo
echo "stalled-prs tests: $PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
