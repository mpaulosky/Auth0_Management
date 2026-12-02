#!/usr/bin/env bash
# Checks a PR's size against what Claude Review reads (#189, decision f33e9792): one review reads at most 8 diff pieces (MAX_READ_PIECES)
# and at most 4 reviews run (MAX_BATCHES), so a piece past the 32nd is never read.
#
#   - Up to TARGET (8) pieces: passes.
#   - TARGET+1 to CAP (9 to 32): passes with a warning; the PR description must say why it's over the target.
#   - Over CAP (32): fails, unless the PR has size:exception and the repository's owner added it (excepted, below), when it warns.
#
# The pieces are Claude Review's own: this takes .github/workflows/claude-review.yml from BASE_SHA, cuts out its "Write the PR's diff"
# step (id: diff), and runs that step whole with its own RUNNER_TEMP and GITHUB_OUTPUT, and BASE_SHA and HEAD_SHA. It runs it with
# bash -e -o pipefail: the runner's default, with no shell: set, is bash -e {0}, and pipefail is deliberately stricter, so a command
# that fails inside a pipe fails the step and the check (exit 2) rather than leave an INDEX that's counted. So the count is the
# review's for the same diff: the same piece limits, read order and Copilot exclusion list, with nothing copied that could drift. It then
# reads the step's diff/INDEX: one row per piece (its name, lines and which batch reads it), each file's diff in it, and the files
# Copilot code review excludes, which are in no piece and don't count.
#
# pr-size.yml runs the base's copy of this file, never the PR's, and this file runs the base's diff step, so a PR can't change its limit.
#
# Usage, in the checkout, with BASE_SHA and HEAD_SHA in it and the event's values in the environment:
#   BASE_SHA=... HEAD_SHA=... [SIZE_LABEL=true EVENT_ACTION=... EVENT_LABEL=... SENDER=... OWNER=... REPOSITORY=o/r PR_NUMBER=n
#   GH_TOKEN=...] [GITHUB_STEP_SUMMARY=file] bash check-pr-size.sh
#   bash check-pr-size.sh --diff-step <claude-review.yml>   # prints the diff step's run: text, as the check runs it
# It prints "Claude Review cuts this PR's diff into N piece(s)", writes the count and each batch's files to GITHUB_STEP_SUMMARY, and
# exits 0 (within the cap, or excepted), 1 (over the cap) or 2 (the diff step can't be found or fails, writes no diff/INDEX or one
# this can't read, or puts no file in a piece when one isn't a file Copilot code review excludes): a count it can't trust fails.
set -euo pipefail

TARGET=8
CAP=32

# The run: | block of the one step whose id is diff, as YAML reads a literal block scalar with clip chomping: each line without the
# block's indent (its first non-blank line's), the block ending at the first non-blank line indented no deeper than the run: key, and
# trailing blank lines dropped but for the last line's newline. The step's id comes before its run:, as claude-review.yml writes it.
# Prints nothing when there's no such step, or more than one.
diff_step() {
  awk '
    function indent(line) { match(line, /^ */); return RLENGTH }
    /^ *(- )?id: diff *$/ {
      if (++steps > 1 || state != 0) next
      key = indent($0) + ($0 ~ /^ *- / ? 2 : 0)
      state = 1
      next
    }
    state == 1 {
      if ($0 ~ /[^ ]/ && indent($0) < key) { state = 0; next }
      if (indent($0) == key && $0 ~ /^ *run: \|[ ]*$/) { state = 2; found = 1; block = -1; count = 0 }
      next
    }
    state == 2 {
      if ($0 ~ /[^ ]/ && indent($0) <= key) { state = 3; next }
      if ($0 ~ /[^ ]/ && block < 0) block = indent($0)
      lines[++count] = $0
    }
    END {
      if (steps != 1 || !found || block < 0) exit 1
      while (count > 0 && lines[count] !~ /[^ ]/) count--
      for (i = 1; i <= count; i++) print (length(lines[i]) > block ? substr(lines[i], block + 1) : "")
    }
  ' "$1"
}

if [[ ${1:-} == --diff-step ]]; then
  diff_step "$2"
  exit
fi

: "${BASE_SHA:?BASE_SHA must be set}" "${HEAD_SHA:?HEAD_SHA must be set}"
summary=${GITHUB_STEP_SUMMARY:-/dev/null}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

tool_failure() {
  echo "::error::$*"
  exit 2
}

git show "${BASE_SHA}:.github/workflows/claude-review.yml" > "$work/claude-review.yml" 2> /dev/null \
  || tool_failure "can't read .github/workflows/claude-review.yml at the base, ${BASE_SHA}, so there's no diff step to count pieces with."
diff_step "$work/claude-review.yml" > "$work/diff-step.sh" \
  || tool_failure "the base's claude-review.yml has no diff step (one step with id: diff and a run: | block) to count pieces with."

mkdir "$work/runner"
: > "$work/output"
# Its log holds only counts and its own ::warning:: lines about the review, which would read as this check's, so it's shown on failure only,
# and then as no workflow command (#165's NotALogCommand and ForLog): the runner trims a line's leading blanks before it reads ::, so
# such a line gets ./ in front, and the legacy ##[ form is escaped anywhere in a line.
if ! env -u GITHUB_STEP_SUMMARY -u GH_TOKEN RUNNER_TEMP="$work/runner" GITHUB_OUTPUT="$work/output" BASE_SHA="$BASE_SHA" HEAD_SHA="$HEAD_SHA" \
  bash --noprofile --norc -e -o pipefail "$work/diff-step.sh" > "$work/step.log" 2>&1; then
  sed -e 's/##\[/#\\x23[/g' -e 's|^[[:space:]]*::|./&|' "$work/step.log"
  tool_failure "Claude Review's diff step failed, so the PR's pieces can't be counted."
fi
index="$work/runner/claude-review/diff/INDEX"
[[ -f $index ]] || tool_failure "Claude Review's diff step wrote no diff/INDEX to count pieces from."

# INDEX's piece rows ("001.diff<TAB>N lines<TAB>read in batch 2 of 3") and their file rows ("<TAB>kind<TAB>path"), after its
# header and up to the excluded and held sections, as "piece<TAB>batch<TAB>piece" and "file<TAB>batch<TAB>piece<TAB>kind<TAB>path",
# batch 0 for a piece no review reads; then "excluded<TAB>path<TAB>raw path" for each file in no piece. Paths are HTML-escaped for
# the summary's <pre> blocks. A piece it can't read would count as none, so it fails closed: no header, any other row, or a batch
# text it doesn't know, and it exits 3 with the row's number and why.
if ! awk -F '\t' '
  function html(text) { gsub(/&/, "\\&amp;", text); gsub(/</, "\\&lt;", text); gsub(/>/, "\\&gt;", text); return text }
  function bad(why) { print "row " NR ": " why > "/dev/stderr"; failed = 1; exit 3 }
  # The header is prose, but never a piece or file row: skipping one of those would drop a piece.
  NR == 1 { if ($0 !~ /^[^\t0-9]/) bad("no header row"); next }
  section == "" && /^excluded \(/ { section = "excluded"; next }
  section != "held" && /^held\t/ { section = "held"; next }
  section != "" && NF == 3 && /^\t[^\t]+\t./ { if (section == "excluded") print "excluded\t" html($3) "\t" $3; next }
  section != "" { bad("neither an excluded nor a held file row, after the " section " heading") }
  NF == 3 && /^[0-9]+\.diff\t[0-9]+ lines\t/ {
    piece = $1
    # "read" (the one batch), "read in batch N of M" (N from 1 to M), or "not read" (0).
    if ($3 == "read") batch = 1
    else if ($3 == "not read") batch = 0
    else if ($3 ~ /^read in batch [1-9][0-9]* of [1-9][0-9]*$/) {
      split($3, words, " ")
      batch = words[4] + 0
      if (batch > words[6] + 0) bad("batch " batch " of " words[6])
    } else bad("a batch text it does not know, " $3)
    print "piece\t" batch "\t" piece
    next
  }
  NF == 3 && /^\t[^\t]+\t./ {
    if (piece == "") bad("a file row before any piece")
    print "file\t" batch "\t" piece "\t" $2 "\t" html($3)
    next
  }
  { bad("neither a piece row nor a file row") }
  END { if (!failed && NR == 0) bad("empty") }
' "$index" > "$work/rows" 2> "$work/index-error"; then
  tool_failure "Claude Review's diff step wrote a diff/INDEX this check can't read ($(head -n 1 "$work/index-error")), so the PR's" \
    "pieces can't be counted."
fi

pieces=$(grep -c $'^piece\t' "$work/rows" || true)
unread=$(grep -c $'^piece\t0\t' "$work/rows" || true)
# No piece is right only when every changed file is one Copilot code review excludes: an INDEX with no piece for a file the
# review should read would pass any PR. The names are git's, quoted as the diff step's are (core.quotePath).
if ((pieces == 0)); then
  git -c core.quotePath=true diff --no-renames --name-only "${BASE_SHA}...${HEAD_SHA}" > "$work/changed" \
    || tool_failure "can't list the PR's changed files to check Claude Review's diff step's count of no pieces."
  awk -F '\t' '$1 == "excluded" { print $3 }' "$work/rows" | LC_ALL=C sort -u > "$work/excluded"
  LC_ALL=C sort -u "$work/changed" | LC_ALL=C comm -23 - "$work/excluded" > "$work/missing"
  if [[ -s $work/missing ]]; then
    tool_failure "Claude Review's diff step put none of the PR's $(wc -l < "$work/changed") changed file(s) in a piece, and" \
      "these aren't files Copilot code review excludes: $(head -n 5 "$work/missing" | paste -sd ' ')."
  fi
fi
echo "Claude Review cuts this PR's diff into ${pieces} piece(s); its reviews read $((pieces - unread)) of them."

{
  echo "## PR size: ${pieces} piece(s)"
  echo
  echo "Claude Review cuts this PR's diff into ${pieces} piece(s). The target is ${TARGET} (one review), and the cap is ${CAP}" \
    "(what its reviews read); see docs/PROCESS.md."
  while read -r batch; do
    printf '\n### Batch %s\n\n<pre>\n' "$batch"
    awk -F '\t' -v batch="$batch" '$1 == "file" && $2 == batch { print $3 "\t" $4 "\t" $5 }' "$work/rows"
    printf '</pre>\n'
  done < <(awk -F '\t' '$1 == "piece" && $2 > 0 { print $2 }' "$work/rows" | sort -nu)
  if ((unread > 0)); then
    printf '\n### Not read by Claude Review\n\n<pre>\n'
    awk -F '\t' '$1 == "file" && $2 == 0 { print $3 "\t" $4 "\t" $5 }' "$work/rows"
    printf '</pre>\n'
  fi
  if grep -q $'^excluded\t' "$work/rows"; then
    printf '\n### Left out (files Copilot code review excludes)\n\n<pre>\n'
    awk -F '\t' '$1 == "excluded" { print $2 }' "$work/rows"
    printf '</pre>\n'
  fi
} >> "$summary"

# Whether the PR has size:exception and the repository's owner added it: anyone who can label the PR could add it, so the label
# alone isn't the owner's OK. On the labeled event that adds it, the event's sender added it; on any other event, the actor of the
# PR timeline's latest labeled event for it, read with the job's read-only token. Who added it that can't be told (the API fails,
# or no such event) is no owner, so it fails closed. A session posting with the owner's token counts as the owner (docs/PROCESS.md).
excepted() {
  [[ ${SIZE_LABEL:-false} == true ]] || return 1
  local actor
  if [[ ${EVENT_ACTION:-} == labeled && ${EVENT_LABEL:-} == size:exception ]]; then
    actor=${SENDER:-}
  elif ! actor=$(GH_REPO="${REPOSITORY:?}" gh api --paginate "repos/${REPOSITORY:?}/issues/${PR_NUMBER:?}/timeline" \
    --jq '.[] | select(.event == "labeled" and .label.name == "size:exception") | .actor.login' | tail -n 1); then
    actor=""
  fi
  if [[ -z $actor ]]; then
    echo "::warning::This PR has size:exception, but this check can't tell who added size:exception, so it doesn't count."
    return 1
  fi
  if [[ $actor != "${OWNER:?}" ]]; then
    echo "::warning::size:exception was added by ${actor}, not by ${OWNER}, the repository's owner, so it doesn't count."
    return 1
  fi
}

split="split it into related PRs in the same lane, merged in order, each green on its own (docs/PROCESS.md)"
# What the reviews read, from INDEX: a batch also stops at MAX_READ_BYTES, so it can be fewer than CAP.
read_note="Claude Review reads $((pieces - unread)) of them, so a person reviews the other ${unread}."
if ((pieces <= TARGET)); then
  echo "Within the target of ${TARGET} pieces."
elif ((pieces <= CAP)); then
  echo "::warning::This PR's diff is ${pieces} Claude Review pieces, over the target of ${TARGET} (cap ${CAP}): say why in the PR" \
    "description, or ${split}.$( ((unread == 0)) || echo " ${read_note}")"
elif excepted; then
  echo "::warning::This PR's diff is ${pieces} Claude Review pieces, over the cap of ${CAP}; the size:exception label allows it." \
    "${read_note}"
else
  echo "::error::This PR's diff is ${pieces} Claude Review pieces, over the cap of ${CAP}, past what Claude Review reads: ${split}." \
    "${read_note} Only the owner's size:exception label lets it through."
  exit 1
fi
