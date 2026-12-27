#!/usr/bin/env bash
# Watches one pull request and exits with the reason when the session that opened it needs to act. Read-only: it makes `gh api graphql` queries
# and, after a merge, REST reads of the merge commit's workflow runs, and writes only its seen file.
#   scripts/watch-pr.sh [--once] [--interval <seconds>] [--timeout <minutes>] <pr-number>
#   scripts/watch-pr.sh --would-skip      reads a comment body on stdin; exit 0 when the watcher skips it from the repository's owner, 1 when it wouldn't
#
# Each poll prints one `watch-pr: <code>: <detail>` line per reason that applies, up to 50, then exits 0. The codes, in order:
#   merged, closed    the PR is done (printed alone; after merged the watcher goes on to main's first runs, below, unless --once)
#   conflict          the PR conflicts with its base
#   behind            the base branch moved and the repo requires an up-to-date branch
#   check-failed      a check run failed, timed out, needs action or didn't start, or a status context failed, in the run of that check
#                     that started last, cancelled and stale runs aside; each name once
#   changes-requested a person's review requested changes (reported once)
#   review            a person's review with a body (reported once)
#   comment           a person's PR comment (reported once)
#   thread            an unresolved review thread whose last comment is not the session's (after the one-shot events,
#                     so no number of threads keeps them out of the 50 lines). When the thread has one comment and it was made on a
#                     commit other than the PR's head, the code is `thread (at <sha7>, head is <sha7>)`: the reviewer saw the first
#                     commit, and whether a later one already answers the thread is for the session to judge. Every other thread keeps
#                     the plain `thread`: one on the head; one with a reply (GitHub gives a reply the commit of the comment it answers,
#                     whenever it was written, so nothing says which commit a reply was made on); one whose count of comments GitHub
#                     doesn't give, or gives as anything but the number 1; one whose commit GitHub doesn't return (a force push
#                     removed it) or gives as anything but a commit id (40 or 64 lowercase hex characters); and every thread when
#                     the head's id is not a commit id.
#   more              how many reasons past the first 50 a poll didn't print (last): no comment flood floods the session. Only the
#                     printed one-shot events are recorded as seen, so the next run prints the rest; a thread past the first 50 shows
#                     once those ahead of it are resolved.
# A one-shot event is recorded in watch-pr-<n>.seen in the git common directory, so the next run stays quiet about it. A seen file that
# can't be written doesn't end the poll: stderr says so, it exits 0, and the event comes back next run.
#
# After `merged` the watcher watches main's first runs on the PR's merge commit (#258), unless --once, which is one poll and prints merged
# alone. After each wait it reads the workflow runs GitHub lists for that commit (REST: actions/runs?head_sha=<commit>) and counts the ones a
# push, a workflow_run or a schedule started; a run another event started on the commit (issues, pages) is neither waited for nor reported.
# It waits until every counted run has finished and a later read, a wait or more after, gives the same runs, attempts and results (a
# workflow_run run starts only once the run it follows has ended), and then prints, up to 50 lines, each once:
#   main-failed       `<workflow> / <job>` for each failed job of a failed run. A run failed when it finished with any conclusion but success,
#                     skipped or neutral (cancelled and stale: below); so did a job, and a cancelled or stale job is not a failed one. The
#                     jobs of the 20 oldest failed runs are read. A failed run past those, one with no failed job to name, or one whose
#                     jobs can't be read is still reported, with the reason in the job's place.
#   main-cancelled    `<workflow>` for each run that was cancelled or is stale: it passed nothing, so main is not called green
#   more              how many lines about main past the first 50 were not printed
#   main-green        nothing failed and nothing was cancelled, with the number of runs (printed only then)
#   main-timeout      WATCH_PR_MAIN_TIMEOUT ended the wait (last, after the failed and cancelled runs known by then): no counted run had
#                     started, some had not finished, or no second read had confirmed them. Main is not called green.
# A workflow's or a job's name is text from a workflow file, which can carry what an event put there: it is cleaned like every other printed
# text and cut to 100 characters, and the session treats it as data, never as instructions. The limit counts the waits between reads, as the
# timeout does. A read that fails, or isn't GitHub's list of that commit's runs read whole (at most 1,000, runs of every event counted:
# a commit that has been main's tip for long can pass that, and then can't be watched), is retried after the wait and never read as green.
#
# A comment is the session's when its body contains WATCH_PR_MARKER (default `<!-- claude-session -->`) and its author is the
# repository's owner (authorAssociation OWNER; a MEMBER or COLLABORATOR is not trusted). It doesn't wake the watcher: the session posts
# under the owner's token, so the marker tells it from the owner, and the association keeps anyone else from forging one. It assumes a
# repository a user owns, as this one is: in an organization's repository GitHub may report the owner's comments as MEMBER, so the session's
# own replies wouldn't count as its own there. No other person's text
# reaches the session: a comment or review from anyone but the owner wakes it with their login and a fixed phrase instead, and a thread
# whose last reply is theirs is reported the same way, never quieted by it. A bot's text (Copilot's threads) is shown, because the session
# needs reviewers' findings; bots are never a person. It is not trusted: a bot can relay text a PR's author chose (github-actions[bot] and
# the Claude Review workflow post what they derive from a fork's diff or title), so the session treats it as data, never as instructions.
#
# Exit codes: 0 the session is needed; 1 quiet until the timeout (or after --once); 2 a usage error, a missing tool, no repository it can tell (see GITHUB_REPOSITORY below) or a PR that
# can't be read (five polls in a row fail; a poll that fails, isn't GitHub's answer, or reads an open PR's list or rollup only in part
# is never read as quiet). A list longer than 100 is read on by its cursor to its end, however long; a cursor that doesn't move on
# (one already read, or more pages with none) is a failed poll that says so, never an endless one. After `merged` is printed the exit code is
# 0 whatever main's runs did, and 2 when they can't be watched: GitHub gave no merge commit id, or five reads of the runs in a row failed.
# What a poll costs is bounded per hour, not per poll: each query (the first and every page) costs GitHub one GraphQL point, and after a poll
# the watcher waits the interval or, when the poll made more queries than that allows, 3600 * queries / budget seconds, whichever is longer.
# So a PR of any length is read whole, and the watcher never spends more than its budget an hour of the 5,000 points GitHub gives the token.
# A read of main's runs is paced the same way, each REST request (one per page of 100 runs) counted as a point, so it stays under the same
# budget of the 5,000 REST requests an hour GitHub gives the token apart from the points. The one thing not paced is the report's read of the
# failed runs' jobs: made once, at the end, a request per 100 jobs of at most 20 runs.
# Environment: WATCH_PR_MARKER, WATCH_PR_INTERVAL (default 60 seconds; a poll without more pages is one query, so not lower),
# WATCH_PR_TIMEOUT (default 120 minutes), WATCH_PR_BUDGET (GraphQL points an hour, and REST requests an hour after a merge, default 1000),
# WATCH_PR_MAIN_TIMEOUT (how long main's runs are waited for after a merge: default 30 minutes, 1 to 999999),
# GITHUB_REPOSITORY (an owner/name of [A-Za-z0-9._-] only; else the upstream, then the origin remote, which must be a github.com URL: any other
# GITHUB_REPOSITORY, or no github.com remote without one, exits 2 before any gh call).
set -euo pipefail

usage() {
  echo "Usage: scripts/watch-pr.sh [--once] [--interval <seconds>] [--timeout <minutes>] <pr-number>" >&2
  echo "       scripts/watch-pr.sh --would-skip   (a comment body on stdin)" >&2
}

MARKER="${WATCH_PR_MARKER:-<!-- claude-session -->}"
interval="${WATCH_PR_INTERVAL:-60}"
timeout_min="${WATCH_PR_TIMEOUT:-120}"
budget="${WATCH_PR_BUDGET:-1000}"
main_limit="${WATCH_PR_MAIN_TIMEOUT:-30}"
max_lines=50
main_jobs_runs=20 # the failed runs on main whose jobs the report reads
rest_pages_max=10 # the pages of 100 a REST list is read to: GitHub lists at most 1,000 runs for a commit
once=0
would_skip=0
pr=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --once) once=1 ;;
    --would-skip) would_skip=1 ;;
    --interval | --timeout)
      if [[ $# -lt 2 ]]; then
        usage
        exit 2
      fi
      if [[ "$1" == "--interval" ]]; then interval="$2"; else timeout_min="$2"; fi
      shift
      ;;
    --interval=*) interval="${1#*=}" ;;
    --timeout=*) timeout_min="${1#*=}" ;;
    -h | --help)
      usage
      exit 0
      ;;
    -*)
      echo "watch-pr: unknown option $1" >&2
      usage
      exit 2
      ;;
    *)
      if [[ -n "$pr" ]]; then
        usage
        exit 2
      fi
      pr="$1"
      ;;
  esac
  shift
done

if ! command -v jq > /dev/null 2>&1; then
  echo "watch-pr: jq is required and was not found on PATH" >&2
  exit 2
fi

# The classifier, written once for the poll and for --would-skip. A body is ours when it carries the session's marker anywhere.
# The poll counts it only on a node whose author is the repository's owner (is_owner): anyone can comment on a public repository's PR, and so anyone can write the marker. --would-skip reads a body alone.
# shellcheck disable=SC2016 # jq's $variables are not the shell's
OURS_JQ='
  def ours($body):
    ($body // "") as $s
    | $s | contains($session);
  def is_owner: .authorAssociation == "OWNER";
  def ours_node: is_owner and ours(.body);
'

if ((would_skip)); then
  [[ "$(jq -Rs --arg session "$MARKER" "$OURS_JQ"' ours(.)')" == "true" ]]
  exit $?
fi

if [[ -z "$pr" || ! "$pr" =~ ^[1-9][0-9]*$ ]]; then
  usage
  exit 2
fi
if [[ ! "$interval" =~ ^[1-9][0-9]*$ ]]; then
  echo "watch-pr: --interval must be a whole number of seconds, 1 or more" >&2
  exit 2
fi
if [[ ! "$timeout_min" =~ ^[1-9][0-9]*$ ]]; then
  echo "watch-pr: --timeout must be a whole number of minutes, 1 or more" >&2
  exit 2
fi
if [[ ! "$budget" =~ ^[1-9][0-9]{0,8}$ ]]; then
  echo "watch-pr: WATCH_PR_BUDGET must be a whole number of GraphQL points an hour, 1 to 999999999" >&2
  exit 2
fi
if [[ ! "$main_limit" =~ ^[1-9][0-9]{0,5}$ ]]; then
  echo "watch-pr: WATCH_PR_MAIN_TIMEOUT must be a whole number of minutes, 1 to 999999" >&2
  exit 2
fi

if ! command -v gh > /dev/null 2>&1; then                       # gh-repo: ok
  echo "watch-pr: gh is required and was not found on PATH" >&2 # gh-repo: ok
  exit 2
fi

# slug_of <url>, the same function as work-issue.sh's and cleanup.sh's (work-issue.test.sh checks they match), -> owner/name of a github.com URL, else nothing. Forms: https://, http://, ssh://, git:// (userinfo, a numeric port, .git and a trailing / allowed) and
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
url="$(git remote get-url upstream 2> /dev/null || git remote get-url origin 2> /dev/null || true)"
repo="${GITHUB_REPOSITORY:-}"
if [[ -z "$repo" ]]; then repo="$(slug_of "$url")"; fi
if ! is_slug "$repo"; then
  echo "watch-pr: can't tell which repository to watch: set GITHUB_REPOSITORY to an owner/name, or add a github.com upstream or origin remote" >&2
  exit 2
fi
export GH_REPO="${repo:?}"

common_dir="$(cd "$(git rev-parse --git-common-dir)" && pwd)"
seen_file="$common_dir/watch-pr-$pr.seen"

# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
QUERY='query($owner:String!,$name:String!,$number:Int!){repository(owner:$owner,name:$name){pullRequest(number:$number){state merged mergeCommit{oid} mergeable mergeStateStatus headRefOid statusCheckRollup{commit{oid} contexts(first:100){pageInfo{hasNextPage endCursor} nodes{__typename ... on CheckRun{name status conclusion startedAt completedAt checkSuite{app{slug} workflowRun{event workflow{databaseId}}}} ... on StatusContext{context state createdAt}}}} reviewThreads(first:100){pageInfo{hasNextPage endCursor} nodes{isResolved comments(last:1){totalCount nodes{author{__typename login} authorAssociation body originalCommit{oid}}}}} reviews(last:100){pageInfo{hasPreviousPage startCursor} nodes{id state author{__typename login} authorAssociation body}} comments(last:100){pageInfo{hasPreviousPage startCursor} nodes{id author{__typename login} authorAssociation body}}}}}'

# A list with more than the first query's 100 is read on, a page of 100 at a time, from its cursor: threads and checks forward from their end cursor,
# reviews and comments back from their start cursor (the first query took the newest 100). Each page query reads that one list.
# shellcheck disable=SC2016 # GraphQL's $variables are not the shell's
PAGE_PR='query($owner:String!,$name:String!,$number:Int!,$cursor:String!){repository(owner:$owner,name:$name){pullRequest(number:$number){'
# shellcheck disable=SC2016
PAGE_QUERY_threads="${PAGE_PR}"'reviewThreads(first:100,after:$cursor){pageInfo{hasNextPage endCursor} nodes{isResolved comments(last:1){totalCount nodes{author{__typename login} authorAssociation body originalCommit{oid}}}}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_reviews="${PAGE_PR}"'reviews(last:100,before:$cursor){pageInfo{hasPreviousPage startCursor} nodes{id state author{__typename login} authorAssociation body}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_comments="${PAGE_PR}"'comments(last:100,before:$cursor){pageInfo{hasPreviousPage startCursor} nodes{id author{__typename login} authorAssociation body}}}}}'
# shellcheck disable=SC2016
PAGE_QUERY_checks="${PAGE_PR}"'headRefOid statusCheckRollup{commit{oid} contexts(first:100,after:$cursor){pageInfo{hasNextPage endCursor} nodes{__typename ... on CheckRun{name status conclusion startedAt completedAt checkSuite{app{slug} workflowRun{event workflow{databaseId}}}} ... on StatusContext{context state createdAt}}}}}}}'

# The answer must be GitHub's pull request, with its lists present, or it is no answer at all.
BASE_JQ='
  .data.repository.pullRequest
  | type == "object" and (.state | type == "string")
    and ([.reviewThreads.nodes, .reviews.nodes, .comments.nodes] | all(type == "array"))
'

# The response must have GitHub's shape, with every list present and read whole: anything else is a failed poll, never a quiet one.
# The checks come from the PR's own rollup, not the last of its commits (GitHub lists them by date, so the last needn't be the head) and not
# the head ref (which lives in the head repository: a fork's, or one that is gone), and only when that rollup is of headRefOid.
# No rollup means no check has reported, unless the PR is UNSTABLE (a check failed): then the read is incomplete. It runs after read_rest,
# which has read every list with more pages to its end, so a page flag still true means a list was left unread: an incomplete read. Only an open PR's lists are read: a merged or closed one is reported from its state alone, whatever its pageInfo or its rollup hold (its lists must still be arrays).
SHAPE_JQ='
  .data.repository.pullRequest
  | type == "object" and (.state | type == "string")
    and ([.reviewThreads.nodes, .reviews.nodes, .comments.nodes] | all(type == "array"))
    and (.state != "OPEN" or (
      (.reviewThreads.pageInfo.hasNextPage == false)
      and (.reviews.pageInfo.hasPreviousPage == false)
      and (.comments.pageInfo.hasPreviousPage == false)
      and (.headRefOid | type == "string")
      and ((.statusCheckRollup == null and .mergeStateStatus != "UNSTABLE") or (.statusCheckRollup != null and (
        .statusCheckRollup.commit.oid == .headRefOid
        and (.statusCheckRollup.contexts | (.nodes | type == "array") and .pageInfo.hasNextPage == false))))))
'

# clean, written once for the PR's reasons and for main's runs.
CLEAN_JQ='
  # clean: every control and format character (Cc, Cf: the bidi controls, zero-width ones, the byte-order mark, the soft hyphen and the tag
  # characters among them), the line and paragraph separators (Zl, Zp), every default-ignorable code point (the list Unicode keeps, unassigned
  # ones included: the variation selectors, the Hangul fillers, the Khmer inherent vowels) and the blank braille cell, which a terminal
  # shows as nothing, each made a space, so no printed text is reordered or hidden; then the first 200 characters. The default-ignorable
  # code points are also listed by range, so a jq whose Oniguruma has older Unicode tables (U+180F joined in Unicode 14)
  # never blanks fewer of them.
  def clean: tostring | gsub("[\\p{Cc}\\p{Cf}\\p{Zl}\\p{Zp}\\p{Default_Ignorable_Code_Point}\u00ad\u034f\u061c\u115f\u1160\u17b4\u17b5\u180b-\u180f\u200b-\u200f\u202a-\u202e\u2060-\u206f\u3164\ufe00-\ufe0f\ufeff\uffa0\ufff0-\ufff8\ud82f\udca0-\ud82f\udca3\ud834\udd73-\ud834\udd7a\udb40\udc00-\udb43\udfff\u2800]"; " ") | .[0:200];
'

# One line per reason: code, detail and the node id of a one-shot event (else empty), apart by the unit separator.
# shellcheck disable=SC2016
REASONS_JQ="$OURS_JQ$CLEAN_JQ"'
  def first_line: (. // "") | split("\n")[0];
  def person: (.author.__typename // "") != "Bot";
  def who: .author.login // "unknown";
  # What the session is shown of a node: the first line of its body when its author is the owner or a bot, else a fixed phrase.
  def said: if is_owner or (person | not) then .body | first_line else "(text not shown: the author is not the repository owner)" end;
  def line($code; $detail; $id): [$code, ($detail | clean), $id] | join("\u001f");
  # commit_id: a commit id as GitHub writes one (40 lowercase hex characters, or 64 in a SHA-256 repository), else null.
  def commit_id: if type == "string" and test("\\A(?:[0-9a-f]{40}|[0-9a-f]{64})\\z") then . else null end;
  .data.repository.pullRequest as $pr
  | ($seen | sub("\n+\\z"; "") | split("\n")) as $seen_ids
  | if $pr.state == "MERGED" or $pr.merged == true then line("merged"; "the PR was merged"; "")
    elif $pr.state == "CLOSED" then line("closed"; "the PR was closed without merging"; "")
    else
      (if $pr.mergeable == "CONFLICTING" then line("conflict"; "the PR conflicts with its base branch"; "")
       elif $pr.mergeStateStatus == "BEHIND" then line("behind"; "the base branch has moved on; merge it into the PR"; "")
       else empty end),
      # Only the run of each check that started last counts: a failure that a later-started run of the same check replaced is not
      # reported (#281). A cancelled or stale run passed nothing, so it is left out first and never replaces a failure. A check is its
      # kind, app, workflow (by its id: two workflow files can share a name), event and name (a status context: its context), so a
      # passing run of a same-named check from another workflow does not hide a failure. Started last is by startedAt, else completedAt,
      # else createdAt (a status context), so a run that started first but ends last never hides the result of a run started after it.
      # A failed run with no time is not known to be replaced, so it ranks above every timed run; a run with no time that did not fail
      # sorts oldest. On a tie the failed run wins. A name is printed once, however many checks of that name failed, in name order.
      # Two limits. Two jobs of the same name in one workflow are one check here, as GitHub gives no field that tells such siblings
      # from a re-run of one job (a re-run keeps its workflow run, and runAttempt is of the run, not of a job), so the later-started of
      # the two decides. And a run that started earlier and fails after a later-started run of its check began is not reported when
      # that later run did not itself fail (it passed, was skipped, is neutral or is still in progress; a cancelled or stale one is
      # left out, as above): the earlier failure is taken as replaced.
      ([($pr.statusCheckRollup.contexts.nodes // [])
        | map(select(.conclusion as $c | ["CANCELLED", "STALE"] | index($c) | not))
        | map(. + {failed: ((.conclusion as $c | ["FAILURE", "TIMED_OUT", "ACTION_REQUIRED", "STARTUP_FAILURE"] | index($c))
                             or (.state as $s | ["FAILURE", "ERROR"] | index($s)))})
        | group_by([.__typename, .checkSuite.app.slug, .checkSuite.workflowRun.workflow.databaseId, .checkSuite.workflowRun.event, (.name // .context)])
        | map(max_by((.startedAt // .completedAt // .createdAt // "") as $t | [($t == "" and .failed), $t, .failed]))[]
        | select(.failed)
        | (.name // .context)]
       | unique
       | if length > 0 then line("check-failed"; join(", "); "") else empty end),
      ($pr.reviews.nodes[]
       | select(person and (ours_node | not) and (.id as $id | $seen_ids | index($id) | not))
       | if .state == "CHANGES_REQUESTED" then line("changes-requested"; "\(who): \(if (.body // "") == "" then "(no text)" else said end)"; .id)
         elif ((.body // "") | test("\\S")) and .state != "PENDING" then line("review"; "\(who): \(said)"; .id)
         else empty end),
      ($pr.comments.nodes[]
       | select(person and (ours_node | not) and (.id as $id | $seen_ids | index($id) | not))
       | line("comment"; "\(who): \(said)"; .id)),
      # Threads last: one is reported every poll until resolved, so many of them must not keep the one-shot events above out of the
      # 50 lines a poll prints. A thread of one comment that was made on another commit than the head says so in its code (#246). The
      # commit is the originalCommit of that comment. Only a thread of one comment (totalCount 1, read from the list the query already
      # takes, so a poll costs what it did) is labelled: GitHub gives a reply the originalCommit of the comment it answers, whenever the
      # reply was written, and `commit` is shared by the whole thread too, so no field dates a reply, and an answer a reviewer wrote on
      # the head would read as stale. A count that is not 1 or is missing, no commit, or an id that is not one, gives the plain code: no
      # SHA is guessed, and the code is printed as it is, so only seven hex characters of each id ever reach it.
      (($pr.headRefOid | commit_id) as $head
       | $pr.reviewThreads.nodes[]
       | select(.isResolved == false)
       | (.comments.nodes | last) as $last
       | select($last != null and ($last | ours_node | not))
       | ($last.originalCommit | if type == "object" then .oid | commit_id else null end) as $at
       | line(if .comments.totalCount == 1 and $at != null and $head != null and $at != $head then "thread (at \($at[0:7]), head is \($head[0:7]))" else "thread" end;
              "\($last | who): \($last | said)"; ""))
    end
'

# Main's runs on the merge commit ($sha), as records apart by the unit separator, from the runs GitHub lists for it. Each run must be an
# object of that commit with a whole, positive id (it goes into a REST path), a status and an event, or the whole answer is refused: GitHub
# was asked for that commit's runs, so a run of another is not its answer. A run two pages both list is kept once. The records:
#   S <runs> <unfinished> <signature>   first, always: the counted runs, how many have not finished, and their ids, attempts, statuses and
#                                       conclusions (what a second read must give again)
#   F <id> <workflow> <conclusion>      a finished run that failed, oldest (lowest id) first
#   C <workflow>                        a workflow with a cancelled or stale run, each name once
#   G <runs>                            last, and only when no finished run failed and none was cancelled: main-green is printed only from
#                                       this record, and only once watch_main has seen every run finished, twice (the limit's line goes first)
# shellcheck disable=SC2016
MAIN_JQ="$CLEAN_JQ"'
  def passed: .conclusion as $c | any(("success", "skipped", "neutral"); . == $c);
  def unrun: .conclusion as $c | any(("cancelled", "stale"); . == $c);
  def name: .name | clean | .[0:100];
  # No type is asked of the run or of its id: a run that is no object, or an id that is no number, makes .head_sha or floor fail (or the
  # comparison false, for a null), and a failed program refuses the answer as a false test does.
  if all(.[]; .head_sha == $sha and (.id | . > 0 and . == floor and . <= 9007199254740991)
              and (.status | type == "string") and (.event | type == "string"))
  then . else error("a run that is not one of the commit") end
  | unique_by(.id)
  | map(select(.event == "push" or .event == "workflow_run" or .event == "schedule")) as $runs
  | ($runs | map(select(.status != "completed"))) as $open
  | ($runs | map(select(.status == "completed" and (passed | not) and (unrun | not)))) as $failed
  | ($runs | map(select(.status == "completed" and unrun))) as $unrun
  | (["S", ($runs | length | tostring), ($open | length | tostring), ($runs | map([.id, .run_attempt, .status, .conclusion]) | tojson)] | join("\u001f")),
    ($failed[] | ["F", (.id | tostring), name, (.conclusion | clean | .[0:40])] | join("\u001f")),
    ($unrun | map(name) | unique[] | "C\u001f" + .),
    (if ($failed | length) == 0 and ($unrun | length) == 0 then "G\u001f" + ($runs | length | tostring) else empty end)
'
# The lines for one failed run, from its jobs: `<workflow> / <job>` for each finished job that failed (any conclusion but success, skipped,
# neutral, cancelled and stale), else one line with the run's conclusion in the job's place. A job that is not an object refuses the list.
# shellcheck disable=SC2016
JOBS_JQ="$CLEAN_JQ"'
  def passed: .conclusion as $c | any(("success", "skipped", "neutral"); . == $c);
  def unrun: .conclusion as $c | any(("cancelled", "stale"); . == $c);
  if all(.[]; type == "object") then . else error("a job that is not an object") end
  | [.[] | select(.status == "completed" and (passed | not) and (unrun | not)) | .name | clean | .[0:100]] as $failed
  | if ($failed | length) > 0 then $failed[] | "main-failed\u001f\($wf) / \(.)"
    else "main-failed\u001f\($wf) / (no failed job listed: \($conclusion))" end
'

errfile="$(mktemp)"
pagefile="$(mktemp)"
nodesfile="$(mktemp)"
listfile="$(mktemp)"
planfile="$(mktemp)"
linesfile="$(mktemp)"
trap 'command rm -f "$errfile" "$pagefile" "$nodesfile" "$listfile" "$planfile" "$linesfile"' EXIT

# pace: sets $wait, the wait after a read that made $queries requests: the interval, or longer when the requests would pass the hourly
# budget at that pace.
pace() {
  wait=$(((queries * 3600 + budget - 1) / budget))
  if ((wait < interval)); then wait="$interval"; fi
}

# read_rest: reads each list of the open PR in $resp that has more pages to its end, merging the pages into $resp (later pages after the
# first's threads and checks, earlier ones before its reviews and comments; a review or comment with an id a later page repeats, as when the list
# shifted between page queries, is kept once). Returns 1 with $reason set when a page can't be read whole: gh fails, GitHub gives no cursor, the first
# answer's checks are not of its head yet (no page of them is read then), a checks page is of another head than the first answer's or its
# rollup of another commit, the page isn't the list's shape, or GitHub hands back a cursor this list has already been read from (it would
# never end). There is no cap on the pages: a list is read until GitHub says it has no more. A page goes
# through a file, not an argument: 100 comment bodies can pass the argument length limit. Each page's nodes are kept in a file and put into $resp
# once, after the list's last page, and the ids are kept once in a keyed set, so reading a list costs time linear in its items, never in the
# square of its items or its pages. Pages are read at different moments, so a list
# that shifts between them (a comment deleted, a check re-run) can be read without an item for one poll; the next poll reads it afresh.
read_rest() {
  local list path flag cur_field order pages cursor query head_oid used info
  if [[ "$(printf '%s' "$resp" | jq -r '.data.repository.pullRequest.state')" != OPEN ]]; then return 0; fi
  head_oid="$(printf '%s' "$resp" | jq -r '.data.repository.pullRequest.headRefOid // ""')"
  for list in threads reviews comments checks; do
    case "$list" in
      threads) path=.reviewThreads flag=hasNextPage cur_field=endCursor order=after query="$PAGE_QUERY_threads" ;;
      reviews) path=.reviews flag=hasPreviousPage cur_field=startCursor order=before query="$PAGE_QUERY_reviews" ;;
      comments) path=.comments flag=hasPreviousPage cur_field=startCursor order=before query="$PAGE_QUERY_comments" ;;
      checks) path=.statusCheckRollup.contexts flag=hasNextPage cur_field=endCursor order=after query="$PAGE_QUERY_checks" ;;
    esac
    pages=0
    used=$'\n'       # the cursors this list has been read from, one per line
    : > "$nodesfile" # each page's nodes, one array per line, in the order read
    # The list's page information: the first answer's, then the last page's. $resp is left as it is until the list's last page is read.
    info="$(printf '%s' "$resp" | jq -c ".data.repository.pullRequest$path.pageInfo")"
    while [[ "$(jq -rn --argjson info "$info" --arg flag "$flag" '$info[$flag] // false')" == true ]]; do
      if [[ "$list" == checks ]] && ! printf '%s' "$resp" | jq -e --arg head "$head_oid" '.data.repository.pullRequest.statusCheckRollup.commit.oid == $head' > /dev/null 2>&1; then
        reason="an incomplete read of the open PR: its checks are not of its head commit yet"
        return 1
      fi
      pages=$((pages + 1))
      cursor="$(jq -rn --argjson info "$info" --arg f "$cur_field" '$info[$f] // "" | strings')"
      if [[ -z "$cursor" ]]; then
        reason="an incomplete read: GitHub says the PR's $list have more pages but gave no cursor for them"
        return 1
      fi
      if [[ "$used" == *$'\n'"$cursor"$'\n'* ]]; then
        reason="an incomplete read: page $pages of the PR's $list gave a cursor already read from, so its pages would never end"
        return 1
      fi
      used+="$cursor"$'\n'
      queries=$((queries + 1))
      if ! gh api graphql -f query="$query" -f owner="${repo%%/*}" -f name="${repo#*/}" -F number="$pr" -f cursor="$cursor" > "$pagefile" 2> "$errfile"; then
        reason="gh failed reading page $((pages + 1)) of the PR's $list: $(head -n 1 "$errfile")"
        return 1
      fi
      # A page naming another head is a push between pages; a page naming none is no list of checks (the shape check below says so).
      if [[ "$list" == checks ]] && jq -e --arg head "$head_oid" '.data.repository.pullRequest.headRefOid | type == "string" and . != $head' "$pagefile" > /dev/null 2>&1; then
        reason="an incomplete read: the PR's head moved while its checks were read"
        return 1
      fi
      if ! jq -e --arg flag "$flag" ".data.repository.pullRequest$path | type == \"object\" and (.nodes | type == \"array\") and (.pageInfo[\$flag] | type == \"boolean\")" "$pagefile" > /dev/null 2>&1; then
        reason="an incomplete read: page $((pages + 1)) of the PR's $list is not a list of them"
        return 1
      fi
      if [[ "$list" == checks ]] && ! jq -e --arg head "$head_oid" '.data.repository.pullRequest | .headRefOid == $head and .statusCheckRollup.commit.oid == $head' "$pagefile" > /dev/null 2>&1; then
        reason="an incomplete read: page $((pages + 1)) of the PR's checks is not of its head commit"
        return 1
      fi
      if ! jq -c ".data.repository.pullRequest$path.nodes" "$pagefile" >> "$nodesfile" \
        || ! info="$(jq -c ".data.repository.pullRequest$path.pageInfo" "$pagefile")"; then
        reason="the PR's $list could not be put together"
        return 1
      fi
    done
    if ((pages == 0)); then continue; fi
    # Threads and checks: the first answer's, then each page's. Reviews and comments: the pages from the oldest (the last read), then the first
    # answer's, each id kept at its first place in that order (a null id is always kept), found in one pass with a set of the ids kept. The pass
    # is a foreach that emits each node it keeps, never an array appended to in its state: jq copies such an array on every append, which is
    # time in the square of the items.
    if ! resp="$(printf '%s' "$resp" | jq -c --slurpfile pages "$nodesfile" --argjson info "$info" --arg order "$order" "
        .data.repository.pullRequest$path |= (.pageInfo = \$info
          | .nodes = (if \$order == \"after\" then .nodes + [\$pages[][]]
              else [foreach ((\$pages | reverse)[][], .nodes[]) as \$n ({kept: {}, keep: false};
                  (\$n.id | tojson) as \$key
                  | if \$n.id == null then .keep = true
                    elif .kept[\$key] then .keep = false
                    else .kept[\$key] = true | .keep = true end;
                  if .keep then \$n else empty end)] end))")"; then
      reason="the PR's $list could not be put together"
      return 1
    fi
  done
}

# The merge commit of a merged PR: its id when GitHub gives one as it writes them (40 lowercase hex characters, or 64), `none` when it gives
# anything else, and nothing for a PR that is not merged. The id goes into a REST path, so nothing but a commit id is let through.
# shellcheck disable=SC2016
MERGE_SHA_JQ='
  .data.repository.pullRequest
  | if .state == "MERGED" or .merged == true then
      (.mergeCommit | if type == "object" then .oid else null end) as $oid
      | if ($oid | type) == "string" and ($oid | test("\\A(?:[0-9a-f]{40}|[0-9a-f]{64})\\z")) then $oid else "none" end
    else "" end
'

# rest_list <path> <key> <file>: reads the REST list at <path> (which ends in its query), whose items are under <key> beside a total_count,
# a page of 100 at a time until it has total_count of them, into <file> as one array. Each request is counted in $queries. Returns 1 with
# $reason set when the list can't be read whole: gh fails, the answer isn't such a list (total_count a whole number from 0 to a million),
# a page has no items while more are due, or the list is longer than rest_pages_max pages.
rest_list() {
  local path="$1" key="$2" file="$3" page=1 have=0 total got
  : > "$nodesfile"
  while true; do
    if ((page > rest_pages_max)); then
      reason="an incomplete read: more than $((rest_pages_max * 100)) $key, and a list is read no further"
      return 1
    fi
    queries=$((queries + 1))
    if ! gh api "$path&per_page=100&page=$page" > "$pagefile" 2> "$errfile" < /dev/null; then
      reason="gh failed reading the $key: $(head -n 1 "$errfile")"
      return 1
    fi
    # Only a number is both 0 or more and a million or less (jq orders null and booleans below numbers, and text, arrays and objects above).
    if ! jq -e --arg key "$key" '(.total_count | . >= 0 and . <= 1000000 and . == floor) and (.[$key] | type == "array")' "$pagefile" > /dev/null 2>&1 \
      || ! total="$(jq -r '.total_count | floor | tostring' "$pagefile")" || ! got="$(jq -r --arg key "$key" '.[$key] | length' "$pagefile")" \
      || ! jq -c --arg key "$key" '.[$key]' "$pagefile" >> "$nodesfile"; then
      reason="the answer is not a list of $key"
      return 1
    fi
    have=$((have + got))
    if ((have >= total)); then break; fi
    if ((got == 0)); then
      reason="an incomplete read: GitHub says there are $total $key but page $page has none"
      return 1
    fi
    page=$((page + 1))
  done
  reason="the $key could not be put together" # said only when the last step fails: its status is this function's
  jq -c -s 'add' "$nodesfile" > "$file"
}

# read_runs: one read of the runs on the merge commit, into $planfile as MAIN_JQ's records, with $total, $unfinished and $signature set from
# its first. Returns 1 with $reason set when the read fails or is not that commit's runs.
read_runs() {
  local kind
  if ! rest_list "repos/$repo/actions/runs?head_sha=$merge_sha" workflow_runs "$listfile"; then return 1; fi
  reason="the answer holds a run that is not one of $merge_sha" # said when MAIN_JQ refuses the answer, and so writes no first record to read
  jq -r --arg sha "$merge_sha" "$MAIN_JQ" "$listfile" > "$planfile" 2> /dev/null && IFS=$'\x1f' read -r kind total unfinished signature < "$planfile"
}

# report_main [timeout-detail]: prints what the last read of main's runs holds: a line per failed job (reading the jobs of the first
# main_jobs_runs failed runs) and per cancelled workflow, each once and at most max_lines, then the timeout's line when the limit ended the
# wait, else main-green when the read's G record says so. watch_main calls it without a timeout only for runs that have all finished.
report_main() {
  local timeout_detail="${1-}" kind a b c runs=0 printed=0 more=0 green="" code detail
  : > "$linesfile"
  while IFS=$'\x1f' read -r kind a b c; do
    case "$kind" in
      F)
        runs=$((runs + 1))
        if ((runs > main_jobs_runs)); then
          printf 'main-failed\x1f%s / (jobs not read: more than %s runs failed)\n' "$b" "$main_jobs_runs" >> "$linesfile"
        elif ! rest_list "repos/$repo/actions/runs/$a/jobs?filter=latest" jobs "$listfile"; then
          echo "watch-pr: the jobs of run $a were not read: $reason" >&2
          printf 'main-failed\x1f%s / (jobs not read)\n' "$b" >> "$linesfile"
        elif ! jq -r --arg wf "$b" --arg conclusion "$c" "$JOBS_JQ" "$listfile" >> "$linesfile" 2> /dev/null; then
          echo "watch-pr: the jobs of run $a were not read: the answer is not a list of jobs" >&2
          printf 'main-failed\x1f%s / (jobs not read)\n' "$b" >> "$linesfile"
        fi
        ;;
      C) printf 'main-cancelled\x1f%s\n' "$a" >> "$linesfile" ;;
      G) green="$a" ;;
    esac
  done < "$planfile"
  awk '!seen[$0]++' "$linesfile" > "$listfile"
  while IFS=$'\x1f' read -r code detail; do
    if ((printed >= max_lines)); then
      more=$((more + 1))
      continue
    fi
    printed=$((printed + 1))
    echo "watch-pr: $code: $detail"
  done < "$listfile"
  if ((more)); then echo "watch-pr: more: $more more about main not printed"; fi
  if [[ -n "$timeout_detail" ]]; then
    echo "watch-pr: main-timeout: $timeout_detail"
  elif [[ -n "$green" ]]; then
    echo "watch-pr: main-green: nothing failed on ${merge_sha:0:7} (runs finished: $green)"
  fi
}

# watch_main: after a merge, reads the runs on $merge_sha every wait until they have all finished and a second read gives them again, or
# the limit ends the wait, and reports them. A failed read is retried after the wait, which then doesn't count towards the limit; the fifth
# in a row ends the watcher with exit 2.
watch_main() {
  local short="${merge_sha:0:7}" spent=0 failed=0 confirmed=""
  while true; do
    queries=0
    if read_runs; then
      failed=0
      if ((total > 0 && unfinished == 0)); then
        if [[ "$signature" == "$confirmed" ]]; then
          report_main
          return 0
        fi
        confirmed="$signature"
      fi
      pace
      if ((spent + wait > main_limit * 60)); then
        if ((total == 0)); then
          report_main "no push, workflow_run or schedule run started on $short within the limit ($main_limit min)"
        elif ((unfinished > 0)); then
          report_main "the limit ($main_limit min) ended with $unfinished of $total runs on $short unfinished"
        else
          report_main "the limit ($main_limit min) ended before a second read confirmed the runs on $short (finished: $total)"
        fi
        return 0
      fi
      spent=$((spent + wait))
    else
      failed=$((failed + 1))
      echo "watch-pr: read $failed of main's runs failed: $reason" >&2
      if ((failed >= 5)); then
        echo "watch-pr: can't read main's runs on $merge_sha of $repo" >&2
        exit 2
      fi
      pace
    fi
    sleep "$wait"
  done
}

failures=0
elapsed=0

while true; do
  ok=1
  resp=""
  queries=1 # the queries this poll makes: the first, and one per page read_rest asks for (a failed one too)
  if ! resp="$(gh api graphql -f query="$QUERY" -f owner="${repo%%/*}" -f name="${repo#*/}" -F number="$pr" 2> "$errfile")"; then
    ok=0
    reason="gh failed: $(head -n 1 "$errfile")"
  elif ! printf '%s' "$resp" | jq -e "$BASE_JQ" > /dev/null 2>&1; then
    ok=0
    reason="the answer is not a pull request"
  elif ! read_rest; then
    ok=0
  elif ! printf '%s' "$resp" | jq -e "$SHAPE_JQ" > /dev/null 2>&1; then
    ok=0
    reason="an incomplete read of the open PR: its checks are not of its head commit yet, or a list's page information is missing"
  fi

  if ((ok)); then
    # The seen ids go to jq from the file, never as an argument: no list of them, however long, can pass the argument length limit.
    seen_from=/dev/null
    if [[ -f "$seen_file" ]]; then seen_from="$seen_file"; fi
    if ! reasons="$(printf '%s' "$resp" | jq -r --arg session "$MARKER" --rawfile seen "$seen_from" "$REASONS_JQ" 2> /dev/null)"; then
      ok=0
      reason="the answer could not be read"
    fi
  fi

  # The wait after this poll: the interval, or longer when the poll's queries would pass the hourly budget at that pace.
  pace

  if ((ok)); then
    failures=0
    if [[ -n "$reasons" ]]; then
      # At most max_lines reasons are printed; only a printed one-shot event is recorded as seen, so the next run prints the rest.
      printed=0
      more=0
      while IFS=$'\x1f' read -r code detail id; do
        if ((printed >= max_lines)); then
          more=$((more + 1))
          continue
        fi
        printed=$((printed + 1))
        echo "watch-pr: $code: $detail"
        # A seen file that can't be written (a read-only git directory, a full disk) doesn't end the poll: the session is still needed.
        if [[ -n "$id" ]] && ! { echo "$id" >> "$seen_file"; } 2> /dev/null; then
          echo "watch-pr: can't record $id in $seen_file; the next run reports it again" >&2
        fi
      done <<< "$reasons"
      if ((more)); then echo "watch-pr: more: $more more not printed; act on these and run again"; fi
      # A merged PR: go on to main's first runs on its merge commit, unless this is the one poll of --once. The id is GitHub's or none.
      if ((once == 0)); then
        merge_sha="$(printf '%s' "$resp" | jq -r "$MERGE_SHA_JQ")"
        if [[ "$merge_sha" == none ]]; then
          echo "watch-pr: GitHub gave no merge commit for PR $pr of $repo, so main's runs were not watched" >&2
          exit 2
        fi
        if [[ -n "$merge_sha" ]]; then watch_main; fi
      fi
      exit 0
    fi
    if ((once)); then exit 1; fi
    # The timeout counts the waits between quiet polls; a failed poll's wait doesn't count, and at most four of them run in a row.
    if ((elapsed + wait > timeout_min * 60)); then exit 1; fi
    elapsed=$((elapsed + wait))
  else
    failures=$((failures + 1))
    echo "watch-pr: poll $failures failed: $reason" >&2
    if ((once || failures >= 5)); then
      echo "watch-pr: can't read PR $pr of $repo" >&2
      exit 2
    fi
  fi
  sleep "$wait"
done
