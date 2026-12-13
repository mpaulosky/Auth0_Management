#!/usr/bin/env bash
# Reports the open PRs into main that are green and have not merged, each with every reason this script can read for it, and the
# open issues labelled in-progress that no open PR closes and that have gone quiet (#395).
# Read-only: it makes `gh api graphql` queries, changes nothing on GitHub (no merge of main, no label, no comment, no re-run) and
# writes no file. The coordinator runs it in every Ralph scan and routes each line to the PR's owner (docs/PROCESS.md).
#   scripts/stalled-prs.sh [--minutes <n>]
#
# Options:
#   --minutes <n>   how long a green PR's checks must have been still before it is listed, in whole minutes (default 10; 0 lists
#                   every green PR). --minutes=<n> is the same.
#   -h, --help      prints the usage, exit 0
#
# A PR is stalled when it is open, into main, every check of its head is green and none has moved for <n> minutes:
# - Green: of each check, the run that started last (watch-pr.sh's rule: a check is its kind, app, workflow, event and name; cancelled
#   and stale runs aside) is a completed check run that succeeded, was skipped or is neutral, or a status context that succeeded. A PR
#   with a failed check (watch-pr.sh reports it), a running or queued one (it is still moving), a check whose every run was cancelled,
#   or no check of its head at all is not listed.
# - Still: the newest time on any of the head's checks (a start, an end, or a status context's creation) is <n> minutes old or older.
#   GitHub gives no time for a push, but a push starts the head's checks, so their times cover it. A comment, a label or an edit of
#   the description is not activity.
#
# It prints one line per stalled PR, the ready ones first and the drafts after them, in PR number order:
#   stalled-prs: #<n>: green, not merged: <reason>; <reason>
#   stalled-prs: #<n>: green draft, waiting for: <reason>; <reason>
# Every reason that applies is printed, as `<code>: <text>`. The reasons, in order:
#   conflict         the PR conflicts with main
#   behind           main has moved on and the PR is behind it
#   no-final-row     the description has no `## Review rounds` section, or the section has no row whose first cell is `Final`. This
#                    is a plain read of the description's lines; whether a Final row approves the head is PR Auto-Merge's to read
#                    (finalApproval in pr-automerge.yml), and this script doesn't judge it
#   thread           the count of unresolved review threads
#   review-changes   `review:changes` is on with no unresolved thread: resolving a thread starts no workflow, so PR Auto-Merge has
#                    not run since the last one was resolved. It names the head's PR Description run to re-run, which wakes it
#   review-claude    `review:claude` is on and no Claude or Copilot review is of the head
#   claude-review    waiting on Claude Review: no Claude or Copilot review is of the head and `review:claude` is off. A review of a
#                    commit that only clean merges of main follow still covers the head; that is PR Auto-Merge's to read, not read here
#   auto-merge       auto-merge is not armed on a bot PR, which nothing else merges
#   ruleset          GitHub says the PR is blocked: the ruleset still wants a review or a check
#   unknown          none of the reasons above applies (printed alone). Nothing is guessed
# A bot PR is one on the docs/release-notes or docs/backfill-blog-posts branch, or one Dependabot opened. Its own auto-merge
# merges it and it needs no final approval and no Claude review, so auto-merge is read for it and no-final-row, review-claude and
# claude-review are not; PR Auto-Merge merges every other PR itself, so auto-merge is not read for those.
# A draft's line gives the same reasons; with none, it says only the draft state was found.
#
# After the PRs' lines it prints one line per stale in-progress issue, in issue number order:
#   stalled-prs: issue #<n>: in-progress, no open PR closes it and it has not changed for <m> minutes
# An issue is stale when it is open, carries the `in-progress` label (the coordinator adds it when work starts and removes it on merge
# or when the work is parked), no open PR closes it (GitHub's own list of the PRs that close it; a merged or closed one doesn't count)
# and it has not changed for 240 minutes (ISSUE_STALE_MINUTES): GitHub's update time of the issue, which a comment, a label or an
# edit moves. The window is this script's own choice and --minutes doesn't change it: a member pushes once, after the work, a
# pre-push review and a 15-minute gate, so an issue is quiet with no PR for a few hours of ordinary work, far longer than a green
# PR sits still. It reports only: it never removes the label.
#
# Nothing a PR's author controls is printed: a line holds the PR's number, counts, seven hex characters of a commit id, a run's
# number and this script's own words, never a title, a description, a branch name, a label or a comment.
#
# Exit codes: 0 at least one PR is stalled or one issue is stale (the lines are on stdout); 1 neither (nothing is printed); 2 an error: a usage
# error, a missing tool (jq, gh, date), no repository it can tell, or a read that failed. A gh call that fails, an answer that isn't
# GitHub's or lacks a field this script reads, a check with no time to read, a head that moved while its lists were read, or a list
# with more pages than are read (10 pages of 100 open PRs; 20 more pages of 100 of one PR's checks, threads, labels or reviews; 10
# pages of 100 in-progress issues; 100 PRs closing one issue) is an error that says so on stderr and prints no line, never "nothing
# stalled".
# What a scan costs: one GraphQL point per 100 open PRs, about four per PR, and one per 100 in-progress issues.
# Environment: GITHUB_REPOSITORY (an owner/name of [A-Za-z0-9._-] only; else the upstream, then the origin remote, which must be a
# github.com URL: any other GITHUB_REPOSITORY, or no github.com remote without one, exits 2 before any gh call).
set -euo pipefail

usage() {
  echo "Usage: scripts/stalled-prs.sh [--minutes <n>]" >&2
}

minutes=10
MAX_LIST_PAGES=10  # pages of 100 open PRs
MAX_MORE_PAGES=20  # pages of 100 past the first, of one list of one PR
MAX_ISSUE_PAGES=10 # pages of 100 open in-progress issues
# How long an in-progress issue with no open PR closing it must have gone unchanged before it is listed, in whole minutes. Not ruled
# by the owner: four hours, because a member pushes once (work, a pre-push review, then a 15-minute gate), so no PR for an hour or
# two is ordinary, and a label left behind is still found within the same working day.
ISSUE_STALE_MINUTES=240

while [[ $# -gt 0 ]]; do
  case "$1" in
    --minutes)
      if [[ $# -lt 2 ]]; then
        usage
        exit 2
      fi
      minutes="$2"
      shift
      ;;
    --minutes=*) minutes="${1#*=}" ;;
    -h | --help)
      usage
      exit 0
      ;;
    *)
      echo "stalled-prs: unknown argument $(printf '%q' "$1")" >&2
      usage
      exit 2
      ;;
  esac
  shift
done

if [[ ! "$minutes" =~ ^(0|[1-9][0-9]{0,4})$ ]]; then
  echo "stalled-prs: --minutes must be a whole number of minutes, 0 to 99999" >&2
  exit 2
fi

for tool in jq gh date; do
  if ! command -v "$tool" > /dev/null 2>&1; then
    echo "stalled-prs: $tool is required and was not found on PATH" >&2
    exit 2
  fi
done

# slug_of <url>, the same function as watch-pr.sh's (stalled-prs.test.sh checks they match, and work-issue.test.sh tests watch-pr.sh's), -> owner/name of a github.com URL, else nothing. Forms: https://, http://, ssh://, git:// (userinfo, a numeric port, .git and a trailing / allowed) and
# git@github.com:o/r; the host may be github.com, ssh.github.com or www.github.com, and scheme and host may be in any case (the owner/name keeps its case). Owner and name are
# [A-Za-z0-9._-] only; the userinfo has no # ? / [ ] or space, and in the scp-style form no : either (git reads everything before that : as the host); a scp-style URL has no scheme.
# It runs in the C locale (LC_ALL=C is local for the regex, and set on tr, a separate process), so [A-Za-z] means ASCII only. So a lookalike (https://evil.example#@github.com/o/r, evil.example:x@github.com:o/r, github.com:/o/r, a deeper path, file://, an IPv6 host) gives nothing.
slug_of() {
  local LC_ALL=C u="${1%/}" l out="" ui_url="[A-Za-z0-9._~%!\$&'()*+,;=:-]+@" ui_scp="[A-Za-z0-9._~%!\$&'()*+,;=-]+@" nm="[A-Za-z0-9._-]+" host="(ssh\.|www\.)?github\.com"
  u="${u%.git}"
  u="${u%/}"
  l="$(printf '%s' "$u" | LC_ALL=C tr '[:upper:]' '[:lower:]')" # the match is on an ASCII-lowercase copy (LC_ALL=C on tr, which is another process and doesn't see the local one: no non-ASCII letter folds into an ASCII one), so it needs neither nocasematch nor bash 4
  if [[ "$l" =~ ^(ssh|https?|git)://(${ui_url})?${host}(:[0-9]+)?/(${nm}/${nm})$ ]]; then
    out="${BASH_REMATCH[5]}"
  elif [[ "$l" =~ ^(${ui_scp})?${host}:(${nm}/${nm})$ ]]; then
    out="${BASH_REMATCH[3]}"
  fi
  if [[ -n "$out" ]]; then printf '%s' "${u: -${#out}}"; fi # the owner/name ends the URL: take it from the original, case kept
}
# is_slug <text>: whether <text> is an owner/name as slug_of gives one ([A-Za-z0-9._-] only, in the C locale), so GITHUB_REPOSITORY is held to the
# same shape as a remote's owner/name before gh is pointed at it.
is_slug() {
  local LC_ALL=C
  [[ "$1" =~ ^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$ ]]
}
repo="${GITHUB_REPOSITORY:-}"
if [[ -z "$repo" ]]; then
  url="$(git remote get-url upstream 2> /dev/null || git remote get-url origin 2> /dev/null || true)"
  repo="$(slug_of "$url")"
fi
if ! is_slug "$repo"; then
  echo "stalled-prs: can't tell which repository to read: set GITHUB_REPOSITORY to an owner/name, or add a github.com upstream or origin remote" >&2
  exit 2
fi
export GH_REPO="${repo:?}"

# fail <what>: the error exit. Nothing has been printed on stdout by then: the lines are printed only after every PR and issue was read.
fail() {
  echo "stalled-prs: $1" >&2
  echo "stalled-prs: can't read the open PRs and in-progress issues of $repo, so nothing is known about them (this is an error, not \"nothing stalled\")" >&2
  exit 2
}

now="$(date -u +%s 2> /dev/null)" || fail "date failed, so the time now is not known"
if [[ ! "$now" =~ ^[1-9][0-9]*$ ]]; then fail "date gave no time in seconds, so the time now is not known"; fi

# gh's own message goes straight to stderr: capturing it would take a file, and this script writes none.
graphql() { gh api graphql "$@"; }

# --- The open PRs into main: their numbers, a page of 100 at a time ---------------------------------------------------------------
# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
LIST_QUERY='query($owner:String!,$name:String!,$cursor:String){repository(owner:$owner,name:$name){pullRequests(states:OPEN,baseRefName:"main",first:100,after:$cursor,orderBy:{field:CREATED_AT,direction:ASC}){pageInfo{hasNextPage endCursor} nodes{number state baseRefName}}}}'
LIST_SHAPE_JQ='
  .data.repository.pullRequests
  | type == "object" and (.nodes | type == "array") and (.pageInfo.hasNextPage | type == "boolean")
    and (.nodes | all(type == "object" and (.number | type == "number" and . >= 1 and . == floor)
                      and (.state | type == "string") and (.baseRefName | type == "string")))
'

numbers=""
cursor=""
pages=0
while true; do
  pages=$((pages + 1))
  if [[ -z "$cursor" ]]; then
    page="$(graphql -f query="$LIST_QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}")" || fail "gh failed reading page $pages of the open PRs"
  else
    page="$(graphql -f query="$LIST_QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}" -f cursor="$cursor")" || fail "gh failed reading page $pages of the open PRs"
  fi
  if ! printf '%s' "$page" | jq -e "$LIST_SHAPE_JQ" > /dev/null 2>&1; then
    fail "page $pages of the open PRs is not GitHub's list of them"
  fi
  found="$(printf '%s' "$page" | jq -r '.data.repository.pullRequests.nodes[] | select(.state == "OPEN" and .baseRefName == "main") | .number')" \
    || fail "page $pages of the open PRs could not be read"
  numbers+="$found"$'\n'
  if [[ "$(printf '%s' "$page" | jq -r '.data.repository.pullRequests.pageInfo.hasNextPage')" != true ]]; then break; fi
  if ((pages >= MAX_LIST_PAGES)); then
    fail "an incomplete read: there are more than $MAX_LIST_PAGES pages of open PRs, and the rest were not read"
  fi
  cursor="$(printf '%s' "$page" | jq -r '.data.repository.pullRequests.pageInfo.endCursor // "" | strings')"
  if [[ -z "$cursor" ]]; then
    fail "an incomplete read: GitHub says there are more open PRs but gave no cursor for them"
  fi
done
numbers="$(printf '%s' "$numbers" | sort -n -u)"

# --- One PR: everything the reasons read ------------------------------------------------------------------------------------------
CHECK_NODES='nodes{__typename ... on CheckRun{name status conclusion startedAt completedAt checkSuite{app{slug} workflowRun{databaseId event workflow{databaseId name}}}} ... on StatusContext{context state createdAt}}'
REVIEW_NODES='nodes{author{__typename login} body commit{oid}}'
# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
PR_QUERY='query($owner:String!,$name:String!,$number:Int!){repository(owner:$owner,name:$name){pullRequest(number:$number){number state isDraft headRefName headRefOid mergeable mergeStateStatus reviewDecision body author{__typename login} autoMergeRequest{enabledAt} labels(first:100){pageInfo{hasNextPage endCursor} nodes{name}} statusCheckRollup{commit{oid} contexts(first:100){pageInfo{hasNextPage endCursor} '"$CHECK_NODES"'}} reviewThreads(first:100){pageInfo{hasNextPage endCursor} nodes{isResolved}} reviews(last:100){pageInfo{hasPreviousPage startCursor} '"$REVIEW_NODES"'}}}}'
# A list with more than 100 is read on from its cursor: checks, threads and labels forward, reviews back (the first query took the newest 100).
# shellcheck disable=SC2016
PAGE_PR='query($owner:String!,$name:String!,$number:Int!,$cursor:String!){repository(owner:$owner,name:$name){pullRequest(number:$number){number headRefOid '
# shellcheck disable=SC2016
PAGE_QUERY_checks="$PAGE_PR"'statusCheckRollup{commit{oid} contexts(first:100,after:$cursor){pageInfo{hasNextPage endCursor} '"$CHECK_NODES"'}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_threads="$PAGE_PR"'reviewThreads(first:100,after:$cursor){pageInfo{hasNextPage endCursor} nodes{isResolved}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_labels="$PAGE_PR"'labels(first:100,after:$cursor){pageInfo{hasNextPage endCursor} nodes{name}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_reviews="$PAGE_PR"'reviews(last:100,before:$cursor){pageInfo{hasPreviousPage startCursor} '"$REVIEW_NODES"'}}}}'

# The answer must be GitHub's pull request of that number. An open one must hold every field the reasons read, in its type, with each
# list present; with $whole, each list must also be read to its end. A PR that is no longer open is told from its state alone.
# shellcheck disable=SC2016 # jq's $variables are not the shell's
PR_SHAPE_JQ='
  def list($flag): type == "object" and (.nodes | type == "array") and (.pageInfo[$flag] | if $whole then . == false else type == "boolean" end);
  def commit_id: type == "string" and test("\\A(?:[0-9a-f]{40}|[0-9a-f]{64})\\z");
  .data.repository.pullRequest
  | type == "object" and .number == $number and (.state | type == "string")
    and (.state != "OPEN" or (
      . as $pr
      | (["isDraft", "headRefName", "headRefOid", "mergeable", "mergeStateStatus", "reviewDecision", "body", "author", "autoMergeRequest", "labels",
          "statusCheckRollup", "reviewThreads", "reviews"] | all(. as $key | $pr | has($key)))
        and (.isDraft | type == "boolean") and (.headRefOid | commit_id)
        and ([.headRefName, .mergeable, .mergeStateStatus, .body] | all(type == "string"))
        and (.reviewDecision | type == "null" or type == "string")
        and (.author | type == "null" or type == "object")
        and (.autoMergeRequest | type == "null" or type == "object")
        and (.labels | list("hasNextPage")) and (.labels.nodes | all(type == "object" and (.name | type == "string")))
        and (.reviewThreads | list("hasNextPage")) and (.reviewThreads.nodes | all(type == "object" and (.isResolved | type == "boolean")))
        and (.reviews | list("hasPreviousPage")) and (.reviews.nodes | all(type == "object"))
        and (.statusCheckRollup == null
             or (.statusCheckRollup | type == "object" and (.commit.oid | type == "string") and (.contexts | list("hasNextPage"))
                 and (.contexts.nodes | all(type == "object"))))))
'

# read_rest <number>: reads each list of the open PR in $resp that has more pages to its end, at most MAX_MORE_PAGES pages each, and
# puts the pages into $resp. Returns 1 with $reason set when a list can't be read whole: gh fails, GitHub gives no cursor, the page
# isn't that PR's list, the PR's head moved since the first answer, or the list is longer than the pages read.
read_rest() {
  local number="$1" list field flag cur_field query more info cursor page head
  head="$(printf '%s' "$resp" | jq -r '.data.repository.pullRequest.headRefOid')"
  for list in checks threads labels reviews; do
    case "$list" in
      checks) field='["statusCheckRollup","contexts"]' flag=hasNextPage cur_field=endCursor query="$PAGE_QUERY_checks" ;;
      threads) field='["reviewThreads"]' flag=hasNextPage cur_field=endCursor query="$PAGE_QUERY_threads" ;;
      labels) field='["labels"]' flag=hasNextPage cur_field=endCursor query="$PAGE_QUERY_labels" ;;
      reviews) field='["reviews"]' flag=hasPreviousPage cur_field=startCursor query="$PAGE_QUERY_reviews" ;;
    esac
    more=0
    while true; do
      info="$(printf '%s' "$resp" | jq -c --argjson field "$field" '.data.repository.pullRequest | getpath($field) | .pageInfo // {}')" || {
        reason="the $list of PR $number could not be read"
        return 1
      }
      if [[ "$(printf '%s' "$info" | jq -r --arg flag "$flag" '.[$flag] == true')" != true ]]; then break; fi
      if ((more >= MAX_MORE_PAGES)); then
        reason="an incomplete read: PR $number has more than $((MAX_MORE_PAGES + 1)) pages of $list, and the rest were not read"
        return 1
      fi
      more=$((more + 1))
      cursor="$(printf '%s' "$info" | jq -r --arg f "$cur_field" '.[$f] // "" | strings')"
      if [[ -z "$cursor" ]]; then
        reason="an incomplete read: GitHub says PR $number's $list have more pages but gave no cursor for them"
        return 1
      fi
      if ! page="$(graphql -f query="$query" -f owner="${repo%%/*}" -f name="${repo#*/}" -F number="$number" -f cursor="$cursor")"; then
        reason="gh failed reading page $((more + 1)) of PR $number's $list"
        return 1
      fi
      if ! printf '%s' "$page" | jq -e --argjson number "$number" --argjson field "$field" --arg flag "$flag" '
          .data.repository.pullRequest
          | type == "object" and .number == $number
            and (getpath($field) | type == "object" and (.nodes | type == "array") and (.pageInfo[$flag] | type == "boolean"))' > /dev/null 2>&1; then
        reason="an incomplete read: page $((more + 1)) of PR $number's $list is not a list of them"
        return 1
      fi
      if ! printf '%s' "$page" | jq -e --arg head "$head" --arg list "$list" '
          .data.repository.pullRequest
          | .headRefOid == $head and ($list != "checks" or .statusCheckRollup.commit.oid == $head)' > /dev/null 2>&1; then
        reason="an incomplete read: PR $number's head moved while its $list were read"
        return 1
      fi
      # The first answer and the page reach jq on its standard input, one after the other: no file, and no argument too long.
      # The order of a list's entries decides nothing here, so each page is added after the ones before it, the reviews' too.
      if ! resp="$(printf '%s\n%s\n' "$resp" "$page" | jq -c -s --argjson field "$field" '
          (["data", "repository", "pullRequest"] + $field) as $path
          | (.[1] | getpath($path)) as $next
          | .[0] | setpath($path; getpath($path)
              | .pageInfo = $next.pageInfo
              | .nodes += $next.nodes)')"; then
        reason="the $list of PR $number could not be put together"
        return 1
      fi
    done
  done
}

# One line for a stalled PR: its kind (ready or draft), the unit separator, and its reasons; nothing for a PR that is not stalled.
# shellcheck disable=SC2016 # jq's $variables are not the shell's
STALLED_JQ='
  def reason($code; $text): "\($code): \($text)";
  def cancelled: .conclusion as $c | ["CANCELLED", "STALE"] | index($c) != null;
  def green:
    if .__typename == "CheckRun" then .status == "COMPLETED" and (.conclusion as $c | ["SUCCESS", "NEUTRAL", "SKIPPED"] | index($c) != null)
    elif .__typename == "StatusContext" then .state == "SUCCESS"
    else false end;
  def started: .startedAt // .completedAt // .createdAt // "";
  .data.repository.pullRequest as $pr
  | $pr.headRefOid as $head
  | $pr.statusCheckRollup as $roll
  | if $roll == null or $roll.commit.oid != $head or ($roll.contexts.nodes | length) == 0 then empty
    else
      $roll.contexts.nodes as $nodes
      # The run of each check that started last, cancelled and stale runs aside; a check left with no run has none that passed.
      | ($nodes
         | group_by([.__typename, .checkSuite.app.slug, .checkSuite.workflowRun.workflow.databaseId, .checkSuite.workflowRun.event, (.name // .context)])
         | map(map(select(cancelled | not))
               | if length == 0 then null else max_by(started as $t | [($t == "" and (green | not)), $t, (green | not)]) end)) as $newest
      | if ($newest | all(. != null and green)) | not then empty
        else
          # With no time on any check $last is null, and the subtraction below is an error in jq: the caller reports it, and nothing is listed.
          ([$nodes[] | .startedAt, .completedAt, .createdAt | select(. != null) | fromdateiso8601] | max) as $last
          | if ($now - $last) < $window then empty
            else
              ([$pr.labels.nodes[].name]) as $labels
              | ([$pr.reviewThreads.nodes[] | select(.isResolved == false)] | length) as $open
              | (["docs/release-notes", "docs/backfill-blog-posts"] | index($pr.headRefName) != null) as $docs
              | ($pr.author != null and $pr.author.__typename == "Bot" and $pr.author.login == "dependabot") as $dependabot
              | ($docs or $dependabot) as $bot
              | ($pr.body | split("\n") | map(sub("\r\\z"; ""))) as $lines
              | ($lines | map(test("\\A## Review rounds[ \t]*\\z")) | index(true)) as $section
              | ($section != null and ($lines[$section + 1:] | any(test("\\A\\|[ \t]*Final[ \t]*\\|")))) as $final
              | ($pr.reviews.nodes | any(
                  .commit != null and .commit.oid == $head and .author != null and .author.__typename == "Bot"
                  and ((.author.login == "github-actions" and ((.body // "") | startswith("<!-- claude-review -->")))
                       or (.author.login == "copilot-pull-request-reviewer" and ((.body // "") | startswith("<!-- ccr-overview-")))))) as $reviewed
              | ([$nodes[] | select(.__typename == "CheckRun") | .checkSuite.workflowRun
                  | select(type == "object" and (.workflow | type == "object") and .workflow.name == "PR Description" and (.databaseId | type == "number"))
                  | .databaseId] | max) as $run
              | [
                  (if $pr.mergeable == "CONFLICTING" then reason("conflict"; "it conflicts with main") else empty end),
                  (if $pr.mergeStateStatus == "BEHIND" then reason("behind"; "main has moved on and it is behind") else empty end),
                  (if $bot then empty
                   elif $section == null then reason("no-final-row"; "its description has no Review rounds section")
                   elif $final | not then reason("no-final-row"; "its Review rounds record has no Final row")
                   else empty end),
                  (if $open > 0 then reason("thread"; "\($open) unresolved review thread\(if $open == 1 then "" else "s" end)") else empty end),
                  (if $open == 0 and ($labels | index("review:changes") != null)
                   then reason("review-changes"; "review:changes is on with no unresolved thread, so PR Auto-Merge has not run since the last one was resolved; "
                     + (if $run != null then "re-run run \($run | floor) (PR Description) of the head to wake it"
                        else "no PR Description run of the head was found to re-run" end))
                   else empty end),
                  (if $bot or $reviewed then empty
                   elif $labels | index("review:claude") != null
                   then reason("review-claude"; "review:claude is on and no Claude or Copilot review is of the head \($head[0:7])")
                   else reason("claude-review"; "waiting on Claude Review: no Claude or Copilot review is of the head \($head[0:7]) and review:claude is off (a review under clean merges of main is not read here)")
                   end),
                  (if $bot and $pr.autoMergeRequest == null then reason("auto-merge"; "auto-merge is not armed on this bot PR, and nothing else merges it") else empty end),
                  (if $pr.mergeStateStatus == "BLOCKED"
                   then reason("ruleset"; "blocked by the ruleset: "
                     + (if $pr.reviewDecision == "REVIEW_REQUIRED" then "a required review is missing"
                        elif $pr.reviewDecision == "CHANGES_REQUESTED" then "a review requested changes"
                        else "GitHub does not say which rule" end))
                   else empty end)
                ] as $reasons
              | [(if $pr.isDraft then "draft" else "ready" end),
                 (if ($reasons | length) > 0 then $reasons | join("; ")
                  elif $pr.isDraft then "only the draft state was found, no other reason"
                  else reason("unknown"; "none of the reasons this script reads applies"
                    + (if $final then "; whether its Final row approves the head is not read here" else "" end)) end)]
              | join("\u001f")
            end
        end
    end
'

ready=""
drafts=""
for number in $numbers; do
  resp="$(graphql -f query="$PR_QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}" -F number="$number")" || fail "gh failed reading PR $number"
  if ! printf '%s' "$resp" | jq -e --argjson number "$number" --argjson whole false "$PR_SHAPE_JQ" > /dev/null 2>&1; then
    fail "the answer for PR $number is not GitHub's pull request, or lacks a field this script reads"
  fi
  if [[ "$(printf '%s' "$resp" | jq -r '.data.repository.pullRequest.state')" != OPEN ]]; then continue; fi
  reason=""
  read_rest "$number" || fail "$reason"
  if ! printf '%s' "$resp" | jq -e --argjson number "$number" --argjson whole true "$PR_SHAPE_JQ" > /dev/null 2>&1; then
    fail "an incomplete read: a list of PR $number was read only in part, or a page of it lacks a field this script reads"
  fi
  line="$(printf '%s' "$resp" | jq -r --argjson now "$now" --argjson window "$((minutes * 60))" "$STALLED_JQ" 2> /dev/null)" \
    || fail "PR $number's checks could not be read: one has a time that is not GitHub's, or none has a time"
  if [[ -z "$line" ]]; then continue; fi
  case "${line%%$'\x1f'*}" in
    ready) ready+="stalled-prs: #$number: green, not merged: ${line#*$'\x1f'}"$'\n' ;;
    draft) drafts+="stalled-prs: #$number: green draft, waiting for: ${line#*$'\x1f'}"$'\n' ;;
    *) fail "PR $number could not be read" ;;
  esac
done

# --- The open in-progress issues that no open PR closes and that have gone quiet ---------------------------------------------------
# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
ISSUES_QUERY='query($owner:String!,$name:String!,$cursor:String){repository(owner:$owner,name:$name){issues(states:OPEN,labels:["in-progress"],first:100,after:$cursor,orderBy:{field:CREATED_AT,direction:ASC}){pageInfo{hasNextPage endCursor} nodes{number state updatedAt closedByPullRequestsReferences(first:100,includeClosedPrs:true){pageInfo{hasNextPage} nodes{state}}}}}}'
ISSUES_SHAPE_JQ='
  .data.repository.issues
  | type == "object" and (.nodes | type == "array") and (.pageInfo.hasNextPage | type == "boolean")
    and (.nodes | all(type == "object" and (.number | type == "number" and . >= 1 and . == floor)
                      and (.state | type == "string") and (.updatedAt | type == "string")
                      and (.closedByPullRequestsReferences
                           | type == "object" and (.pageInfo.hasNextPage | type == "boolean") and (.nodes | type == "array")
                             and (.nodes | all(type == "object" and (.state | type == "string"))))))
'
# One number per line: the open issues of this page with no open PR closing them, last updated a window ago or longer.
# shellcheck disable=SC2016 # jq's $variables are not the shell's
STALE_ISSUES_JQ='
  .data.repository.issues.nodes[]
  | select(.state == "OPEN" and (.closedByPullRequestsReferences.nodes | all(.state != "OPEN")))
  | select($now - (.updatedAt | strptime("%Y-%m-%dT%H:%M:%SZ") | mktime) >= $window)
  | .number
'

stale=""
cursor=""
pages=0
while true; do
  pages=$((pages + 1))
  if [[ -z "$cursor" ]]; then
    page="$(graphql -f query="$ISSUES_QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}")" || fail "gh failed reading page $pages of the in-progress issues"
  else
    page="$(graphql -f query="$ISSUES_QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}" -f cursor="$cursor")" || fail "gh failed reading page $pages of the in-progress issues"
  fi
  if ! printf '%s' "$page" | jq -e "$ISSUES_SHAPE_JQ" > /dev/null 2>&1; then
    fail "page $pages of the in-progress issues is not GitHub's list of them"
  fi
  if printf '%s' "$page" | jq -e 'any(.data.repository.issues.nodes[]; .closedByPullRequestsReferences.pageInfo.hasNextPage)' > /dev/null 2>&1; then
    fail "an incomplete read: an in-progress issue has more than 100 PRs closing it, and the rest were not read"
  fi
  found="$(printf '%s' "$page" | jq -r --argjson now "$now" --argjson window "$((ISSUE_STALE_MINUTES * 60))" "$STALE_ISSUES_JQ" 2> /dev/null)" \
    || fail "an in-progress issue's update time is not GitHub's"
  stale+="$found"$'\n'
  if [[ "$(printf '%s' "$page" | jq -r '.data.repository.issues.pageInfo.hasNextPage')" != true ]]; then break; fi
  if ((pages >= MAX_ISSUE_PAGES)); then
    fail "an incomplete read: there are more than $MAX_ISSUE_PAGES pages of in-progress issues, and the rest were not read"
  fi
  cursor="$(printf '%s' "$page" | jq -r '.data.repository.issues.pageInfo.endCursor // empty')"
  if [[ -z "$cursor" ]]; then fail "GitHub says there are more in-progress issues but gave no cursor for them"; fi
done
issues=""
for number in $(printf '%s' "$stale" | sort -un); do
  issues+="stalled-prs: issue #$number: in-progress, no open PR closes it and it has not changed for $ISSUE_STALE_MINUTES minutes"$'\n'
done

if [[ -z "$ready$drafts$issues" ]]; then exit 1; fi
printf '%s%s%s' "$ready" "$drafts" "$issues"
exit 0
