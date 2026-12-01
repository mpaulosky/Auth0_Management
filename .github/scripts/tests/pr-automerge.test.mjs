// Tests for the inline github-script in .github/workflows/pr-automerge.yml.
// The script is read out of the workflow file and run against a fake GitHub
// client, so these tests cover exactly the code the workflow runs.
// Usage: node --test .github/scripts/tests/pr-automerge.test.mjs
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { chmodSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { mock, test } from "node:test";

const WORKFLOW = new URL("../../workflows/pr-automerge.yml", import.meta.url);
const OWNER = "octo";
const HEAD = "abc123";
const PR_NODE_ID = "PR_kwDOdemo7";

// Returns the body of the `script: |` block scalar with its indentation removed.
// The first job's step holds it under an anchor (`script: &name |`); the other
// job's step runs the same text through an alias (PrAutomergeJobsTests in
// tests/Workflows.Tests checks both jobs run one script).
function inlineScript() {
  const lines = readFileSync(WORKFLOW, "utf8").split("\n");
  const start = lines.findIndex((line) => /^\s*script: (?:&[\w-]+ )?\|\s*$/.test(line));
  assert.notEqual(start, -1, "pr-automerge.yml has no `script: |` block");
  const keyIndent = lines[start].search(/\S/);
  const body = [];
  for (const line of lines.slice(start + 1)) {
    if (line.trim() !== "" && line.search(/\S/) <= keyIndent) {
      break;
    }
    body.push(line);
  }
  const indent = Math.min(...body.filter((line) => line.trim() !== "").map((line) => line.search(/\S/)));
  return body.map((line) => line.slice(indent)).join("\n");
}

const AsyncFunction = Object.getPrototypeOf(async () => {}).constructor;
const run = new AsyncFunction("github", "context", "core", "getOctokit", inlineScript());

// A same-repo PR into main that is ready to merge unless a test changes it.
// Claude's reviews count as backup for Copilot's quota note on the same
// commit (or, for the head, where Copilot can't review it: PR Auto-Merge asked
// once, and the request didn't register), so each
// Claude review given here comes with that note, unless { quotaNotes: false }
// says Copilot never posted one, or the test's own copilotReviews already
// hold the notes it wants.
function readyPr({ quotaNotes = true, ...overrides } = {}) {
  if (quotaNotes && overrides.claudeReviews) {
    const reviewed = overrides.copilotReviews?.nodes ?? [{ commit: { oid: HEAD } }];
    const notes = overrides.claudeReviews.nodes
      .filter((review) => !reviewed.some((other) => other.commit?.oid === review.commit.oid && COPILOT_NO_REVIEW_TEST.test(other.body ?? "")))
      .map((review) => ({ body: COPILOT_QUOTA_NOTE, commit: { oid: review.commit.oid, parents: review.commit.parents } }));
    overrides = { ...overrides, copilotReviews: { nodes: [...reviewed, ...notes] } };
  }
  return {
    state: "OPEN",
    isDraft: false,
    isCrossRepository: false,
    baseRefName: "main",
    id: PR_NODE_ID,
    headRefOid: HEAD,
    mergeable: "MERGEABLE",
    mergeStateStatus: "CLEAN",
    author: { login: "octo" },
    autoMergeRequest: null,
    headRef: checksOn(HEAD, requiredCheck("Build Solution")),
    copilotReviews: { nodes: [{ commit: { oid: HEAD } }] },
    reviewRequests: { totalCount: 0, nodes: [] },
    comments: { totalCount: 0, nodes: [] },
    claudeReviews: { nodes: [] },
    reviewThreads: { totalCount: 0, nodes: [] },
    labels: { totalCount: 0, nodes: [] },
    ...overrides
  };
}

// The head's checks as the query reports them: headRef's target, at oid.
function checksOn(oid, ...contexts) {
  return { target: { oid, statusCheckRollup: { contexts: { totalCount: contexts.length, nodes: contexts } } } };
}

// A check run; required and passed unless the overrides say otherwise.
function requiredCheck(name, overrides = {}) {
  return {
    __typename: "CheckRun",
    name,
    status: "COMPLETED",
    conclusion: "SUCCESS",
    databaseId: 1,
    isRequired: true,
    ...overrides
  };
}

// What Copilot posts, as a review of the head, when the account's Copilot
// code review quota is used up: it reviewed nothing.
const COPILOT_NO_REVIEW_TEST = /^[ \t\r\n]*Copilot was unable to review/;
const COPILOT_QUOTA_NOTE =
  "Copilot was unable to review this pull request because the user who requested the review has reached their quota limit.";

// Copilot reviews of each given commit, oldest first. A { oid, merge: true }
// entry is a merge commit, such as a merge from main; { oid, note: true } is
// Copilot's quota note rather than a review; { oid, threads: n } raised n
// inline threads (comments.totalCount), which makes the round dirty,
// and { oid, at } was submitted at that time. A review
// with neither has no submittedAt and no comments count, as the older fakes had.
function copilotReviewsOf(...commits) {
  return {
    nodes: commits.map((commit) => {
      const { oid, merge, note, threads, at } = typeof commit === "string" ? { oid: commit, merge: false, note: false } : commit;
      return {
        body: note ? COPILOT_QUOTA_NOTE : "",
        ...(at === undefined ? {} : { submittedAt: at }),
        ...(threads === undefined ? {} : { comments: { totalCount: threads } }),
        commit: { oid, parents: { totalCount: merge ? 2 : 1 } }
      };
    })
  };
}

// Claude Review's reviews (github-actions[bot] with the marker) of each given
// commit, oldest first, with ids claude-1, claude-2, ... A { oid, merge: true }
// entry is a merge commit; { oid, marked: false } is a github-actions[bot]
// review without the marker; { oid, offDiff: true } has findings outside the diff;
// { oid, at } was submitted at that time (default: the Nth minute of 2026-01-02).
// { oid, findings: [bullet, ...] } is an off-diff review whose "Findings outside
// the diff" section holds those bullets (as post_claude_review.cs writes them),
// { oid, body } is a review with that body, and { oid, threads: n } raised n inline threads (comments.totalCount), which
// makes the round dirty. { oid, clean: true } is a clean review as post_claude_review.cs writes it (the marker, then
// CLAUDE_CLEAN_HEADING), and { oid, clean: true, advisory: true } adds its advisory section.
function claudeReviewsOf(...commits) {
  return {
    nodes: commits.map((commit, index) => {
      const { oid, merge, marked, offDiff, at, threads, findings, clean, advisory, body: given } = typeof commit === "string" ? { oid: commit } : commit;
      const body = given !== undefined
        ? given
        : clean
          ? CLAUDE_MARKER + "\n" + CLAUDE_CLEAN_HEADING + "\n\n<details><summary><b>What changed in this PR</b></summary>\n\nLooked at the diff.\n\n</details>" +
            (advisory ? "\n\n**Advisory (not blocking)**\n\n- A comment could say why." : "") + "\n\n<sub>Claude Review</sub>"
        : marked === false
          ? "Some other workflow's review."
          : findings
            ? CLAUDE_MARKER + "\n" + OFF_DIFF_MARKER + "\n**Claude Review**\n\nSummary.\n\n" +
              "Findings outside the diff (no thread to resolve, so they hold the merge until the next push gets a fresh review):\n\n" +
              findings.join("\n")
            : offDiff
              ? CLAUDE_MARKER + "\n" + OFF_DIFF_MARKER + "\n**Claude Review**"
              : CLAUDE_MARKER + "\nNo findings.";
      const submittedAt = at ?? `2026-01-02T00:${String(index).padStart(2, "0")}:00Z`;
      return {
        id: `claude-${index + 1}`,
        body,
        submittedAt,
        ...(threads === undefined ? {} : { comments: { totalCount: threads } }),
        commit: { oid, parents: { totalCount: merge ? 2 : 1 } }
      };
    })
  };
}

// Review threads, each opened by the given login, all unresolved unless marked.
// { login, review } opens the thread in the review with that id; { reviewBody }
// gives that review's body (Claude Review's starts with its marker). { path, line,
// url } place the opening comment, { replies: [login, ...] } add later comments,
// { kind } is the opener's GraphQL type (default: a Bot for Copilot and
// github-actions, else a User) and { total } is comments.totalCount. { body }
// is the opening comment's text; { path: null } and { line: null } leave the
// place out (originalLine follows line unless given).
function threadsBy(...authors) {
  const nodes = authors.map((author) => {
    // An author given as a bare login string has no options.
    const has = (key) => typeof author === "object" && author !== null && key in author;
    const login = author.login === null ? null : (author.login ?? author);
    const kind = author.kind ?? (login === COPILOT || login === ACTIONS ? "Bot" : "User");
    const review = author.review || author.reviewBody !== undefined
      ? { id: author.review, body: author.reviewBody ?? "" }
      : null;
    const comments = [
      {
        url: author.url ?? "https://github.com/octo/repo/pull/7#discussion_r1",
        ...(author.body === undefined ? {} : { body: author.body }),
        author: login === null ? null : { login, __typename: kind },
        pullRequestReview: review
      },
      ...(author.replies ?? []).map((reply) => ({
        url: "https://github.com/octo/repo/pull/7#discussion_r2",
        author: { login: reply, __typename: "User" },
        pullRequestReview: null
      }))
    ];
    return {
      isResolved: author.resolved ?? false,
      path: has("path") ? author.path : "src/a.py",
      line: has("line") ? author.line : 12,
      originalLine: has("originalLine") ? author.originalLine : has("line") ? author.line : 12,
      comments: { totalCount: author.total ?? comments.length, nodes: comments }
    };
  });
  return { totalCount: nodes.length, nodes };
}

const COPILOT = "copilot-pull-request-reviewer";
// GraphQL reports github-actions[bot] without the "[bot]" suffix.
const ACTIONS = "github-actions";
const CLAUDE_MARKER = "<!-- claude-review -->";
const OFF_DIFF_MARKER = "<!-- claude-review:off-diff -->";
// The headline of a Claude review with no findings (post_claude_review.cs's NoChangesRecommended), on the line after the marker.
const CLAUDE_CLEAN_HEADING = "### 🟢 No changes recommended";
// The comment PR Auto-Merge posts once a PR's review loop is exhausted
// ends with this marker and the head it names.
const EXHAUSTED_MARKER = "<!-- pr-automerge:review-loop-exhausted";
const exhaustedMarker = (head) => `${EXHAUSTED_MARKER} ${head} -->`;
// That comment carries this marker too when no review covered the head it names.
const UNREVIEWED_MARKER = "<!-- pr-automerge:exhausted-unreviewed -->";
// The comment PR Auto-Merge posts, once per PR, on a Dependabot PR whose
// auto-merge isn't armed: a person reviews and merges that one.
const DEPENDABOT_HOLD_MARKER = "<!-- pr-automerge:dependabot-hold -->";
// When a comment this run posts is shown as created: after every default review time.
const POSTED_AT = "2026-06-01T00:00:00Z";

function labelled(...names) {
  return { totalCount: names.length, nodes: names.map((name) => ({ name })) };
}

function unlabeledEvent(label, login) {
  return { event: "unlabeled", label: { name: label }, actor: { login } };
}

function labeledEvent(label, login) {
  return { event: "labeled", label: { name: label }, actor: { login } };
}

// ── The review loop ────────────────────────────────
// A round is a review of a non-merge commit; it is dirty when it raised a
// thread or an off-diff finding. The loop is exhausted after MAX_CLAUDE_ROUNDS
// (3) dirty rounds in a row, counted back from the newest reviewed commit.

// A Copilot (or Claude) review entry of a commit that raised a thread.
const dirty = (oid, extra = {}) => ({ oid, threads: 1, ...extra });

// A label event at a given time, by a given login (the owner by default).
function labelEventAt(event, label, at, login = OWNER) {
  return { event, label: { name: label }, created_at: at, actor: { login } };
}

// One review entry per token of the pattern, a minute apart from 2026-01-02T00:00,
// oldest first: "d" a dirty round, "c" a clean round, "m" a clean merge of main,
// "n" a dirty merge of main (never a round).
function roundEntries(pattern) {
  return pattern.split(/\s+/).filter(Boolean).map((token, index) => {
    const merge = /[mn]/.test(token);
    return {
      oid: `${merge ? "m" : "r"}${index + 1}`,
      merge,
      threads: /[dn]/.test(token) ? 1 : 0,
      at: `2026-01-02T00:${String(index).padStart(2, "0")}:00Z`
    };
  });
}
const copilotRounds = (pattern) => copilotReviewsOf(...roundEntries(pattern));
const claudeRounds = (pattern) => claudeReviewsOf(...roundEntries(pattern));

// Three dirty Copilot rounds of earlier commits, the head unreviewed.
const exhaustedCopilot = () => copilotRounds("d d d");
// Three dirty Claude rounds of earlier commits with review:claude on, the head
// unreviewed; Copilot's quota notes (readyPr) are why Claude's reviews count.
const exhaustedClaude = (overrides = {}) =>
  readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds("d d d"), labels: labelled(CLAUDE_LABEL), ...overrides });
// The same loops exhausted on a dirty review of the head itself, so a review covers it and the PR can merge (#125).
const exhaustedReviewed = () => copilotReviewsOf(dirty("one"), dirty("two"), dirty(HEAD));
const exhaustedClaudeReviewed = (overrides = {}) => exhaustedClaude({ claudeReviews: claudeReviewsOf(dirty("r1"), dirty("r2"), dirty(HEAD)), ...overrides });

// The comment PR Auto-Merge posted when the loop was exhausted, as the comments query reports it.
function exhaustionComment(at, { head = HEAD, login = ACTIONS, text = "**PR Auto-Merge: the review loop is exhausted.**\n\nNothing is left open." } = {}) {
  return { databaseId: 500, author: { login }, body: `${text}\n\n${exhaustedMarker(head)}`, createdAt: at };
}

// A commit graph for the merge-from-main checks: each commit's parents and
// files (path -> blob). onMain lists the commits on main.
//
//   base0 - main1 - main2      (main)
//      \       \      \
//       rev --- merge1 - merge2 (the PR: rev reviewed, then main merged in twice)
function graph(overrides = {}) {
  return {
    base0: { parents: [], files: { app: "app0", lib: "lib0" } },
    main1: { parents: ["base0"], files: { app: "app0", lib: "lib1" } },
    main2: { parents: ["main1"], files: { app: "app0", lib: "lib2", docs: "docs2" } },
    rev: { parents: ["base0"], files: { app: "app1", lib: "lib0" } },
    merge1: { parents: ["rev", "main1"], files: { app: "app1", lib: "lib1" } },
    merge2: { parents: ["merge1", "main2"], files: { app: "app1", lib: "lib2", docs: "docs2" } },
    // readyPr()'s head: an ordinary commit, never a merge from main.
    [HEAD]: { parents: ["rev"], files: { app: "app2", lib: "lib0" } },
    ...overrides
  };
}
const ON_MAIN = ["base0", "main1", "main2"];

function ancestors(commits, sha) {
  const seen = new Set();
  const stack = [sha];
  while (stack.length > 0) {
    const next = stack.pop();
    if (!seen.has(next) && commits[next]) {
      seen.add(next);
      stack.push(...commits[next].parents);
    }
  }
  return seen;
}

// Runs the script for PR #7 and returns what it did. Unless an option names
// another event, the run is the PAT's job (merge-when-ready) on Build and Test
// Suite's completed run of PR #7's head, the event that job evaluates a single
// PR on since #83 took pull_request_target from it.
// options: commits and onMain (the graph the merge checks read), prCommits
// (the PR's commits as REST lists them), comments (the PR's comments),
// updateError (thrown by update-branch), pat (false: no RELEASE_PR_PAT),
// push (a push to main, which sweeps the open PRs), prEvent (a
// pull_request_target event for PR #7, which the job with no PAT and no
// environment runs: PAT_TOKEN and HAS_RELEASE_PR_PAT are unset there, and
// getOctokit throws), requiredChecks (the check
// names main's rulesets require; rulesError makes reading them throw) and
// poster (the login the PAT posts comments as), and workflowRun (a
// workflow_run event: { name, head_sha }) with associated (the PRs GitHub
// associates with its commit).
const POSTER = "release-bot";
const PAT_TOKEN = "pat-token";
// The id of the job that runs the script for an event (#83): judge-pr-event on a PR event, merge-when-ready on any
// other. "runs each event as the job its if: picks" checks this against the jobs' if: expressions.
function jobFor(prEvent) {
  return prEvent ? "judge-pr-event" : "merge-when-ready";
}
async function evaluate(pr, events = [], options = {}) {
  const {
    commits = graph(),
    onMain = ON_MAIN,
    prCommits = [],
    comments = [],
    updateError,
    pat = true,
    push = false,
    requiredChecks = ["Build Solution"],
    rulesError,
    poster = POSTER,
    workflowRun: givenRun,
    associated: givenAssociated = [],
    prEvent = false,
    removeLabelError,
    addLabelError,
    eventsError,
    // Which label-events read eventsError fails, counting from 1.
    eventsErrorAt = 1,
    // Claude Review's workflow runs for the head, and an error reading them.
    claudeRuns = [],
    claudeRunsTotal,
    claudeRunsError,
    // Dependabot Auto-Merge's runs for the asked head ({ status, conclusion }), and an error reading them. Unset,
    // one completed run: the arming run for the head has finished.
    dependabotRuns,
    dependabotRunsError,
    // Every workflow run for the head, whatever its workflow, as
    // actions.listWorkflowRunsForRepo reads them ({ status, ... }), filtered by
    // the request's head_sha and status.
    headRuns = [],
    // An error reading them.
    headRunsError,
    // The open PRs a sweep lists, oldest first.
    openPrs = [7],
    // Snapshots per PR number ({ 7: [...], 8: [...] }), each read in turn
    // and the last repeated; overrides pr for the numbers it names. An
    // Error in place of a snapshot is thrown by that read.
    byNumber = {},
    // PR numbers whose read throws.
    readErrors = [],
    // What happens to PR Auto-Merge's one Copilot request:
    // "drops" (GitHub accepts the call and registers nothing, as it does
    // without Copilot code review budget), "registers" (Copilot shows as
    // requested on every later read), "quota-note" (Copilot answers with its
    // quota note on the head) or an Error the PAT's call throws.
    copilotRequest = "drops",
    // With "registers": the request only shows from this many reads after it.
    registersAfterReads = 0,
    // An error thrown by the comment that records the ask.
    askCommentError,
    // How long the comment that records the ask takes to persist, in ms.
    askCommentDelayMs = 0,
    // The read-back window and its poll interval, in ms (the workflow's
    // COPILOT_ASK_WAIT_MS and COPILOT_ASK_POLL_MS).
    askWaitMs = 0,
    askPollMs = 0,
    // A second run's record of the same ask: it shows
    // on every read after this run posted its own, by rivalLogin, with a
    // createdAt rivalOffsetMs after this run's (negative: before it). Only its
    // createdAt follows the offset; where it is listed follows rivalFirst. The
    // first read, before this run posted, never shows it: that's the race,
    // both runs read "none".
    rivalOffsetMs,
    rivalLogin = ACTIONS,
    // The re-reads after this run's record that don't show it yet (GraphQL
    // lagging behind the REST write), and the ones that throw.
    ownRecordHiddenReads = 0,
    reReadErrors = 0,
    // What those throw: a plain server error, or one carrying a status (a 401
    // or 429 ends a run).
    reReadError = new Error("Server error on the re-read"),
    // The reads after the request that throw (the read-back), and what they throw.
    readBackErrors = 0,
    readBackError = new Error("Server error on the read-back"),
    // When set, the reads after the request find no PR (pullRequest: null).
    readBackMissing = false,
    // When set, the reads after the request show the PR at this head (a push
    // landed while the read-back ran), with its checks passing; the commit has
    // to be in commits (graph()).
    readBackHeadRefOid,
    // Whether the rival's record is listed before this run's own, whatever its
    // createdAt: GitHub lists comments oldest first, and the first record
    // listed is the one that decides. Unset, the rival is listed first when its
    // offset is negative, as it would be if its createdAt were true to the order.
    rivalFirst,
    // The pause between the re-reads, in ms (the workflow's COPILOT_ASK_REREAD_MS).
    askRereadMs = 0,
    // The exhaustion comment: an error thrown by posting it,
    // by deleting a duplicate of it, and a rival run's comment of the same
    // exhaustion, which shows listed before this run's own once this run posted it
    // (the first read, before this run posted, never shows it); "unreviewed" makes
    // it a record of a head no review covered, as the hold posts it.
    exhaustionCommentError,
    deleteCommentError,
    exhaustionRival = false,
    // The collaborator permission each login has ("admin", "write", "read", "none"; an Error is thrown by the
    // lookup). The owner has admin; a login not named has none.
    permissions = {},
    // All of the PR's comments as REST lists them (the full read of an exhausted loop whose marker may have scrolled
    // off the last 100), and an error that read throws. Unset, the full read is `comments`.
    allComments,
    allCommentsError
  } = options;
  const rulesRequests = [];
  const permissionRequests = [];
  const commentRequests = [];
  const updates = [];
  const posted = [];
  const merges = [];
  const logs = [];
  const eventRequests = [];
  const runRequests = [];
  const headRunRequests = [];
  const queries = [];
  // Every client call as { client: "token" | "pat", call }, in order, and the
  // tokens getOctokit was given.
  const calls = [];
  const patTokens = [];
  const clientCall = (client, call) => calls.push({ client, call });
  // A GITHUB_TOKEN method, and the name a paginate call reports it under.
  const methodNames = new Map();
  const viaToken = (call, method) => {
    const wrapped = async (...args) => {
      clientCall("token", call);
      return method(...args);
    };
    methodNames.set(wrapped, call);
    return wrapped;
  };
  // A call that must go through the PAT: GITHUB_TOKEN's client records it and throws.
  const refusedByToken = (call) => {
    return async () => {
      clientCall("token", call);
      throw new Error(`${call} goes through the PAT client`);
    };
  };
  const removedLabels = [];
  const addedLabels = [];
  // When each label was added (the PAT's call).
  const addedLabelAt = [];
  const listRequests = [];
  let graphqlRequests = 0;
  const pullRequests = Array.isArray(pr) ? [...pr] : [pr];
  // The default event (see above): Build and Test Suite's run of the head PR
  // #7's first snapshot shows, which GitHub associates with PR #7 alone.
  const firstSnapshot = [...(byNumber[7] ?? []), ...pullRequests]
    .find((snapshot) => snapshot && typeof snapshot === "object" && !(snapshot instanceof Error) && snapshot.headRefOid);
  const defaultRun = !givenRun && !push && !prEvent;
  const workflowRun = defaultRun ? { name: "Build and Test Suite", head_sha: firstSnapshot?.headRefOid ?? HEAD } : givenRun;
  const associated = defaultRun ? [{ number: 7, state: "open", head: { sha: workflowRun.head_sha } }] : givenAssociated;
  const reads = {};
  const eventSets = Array.isArray(events[0]) ? [...events] : [events];
  // The Copilot ask: the record comments GITHUB_TOKEN
  // posted, the PAT's review requests, and every ask-related step in order.
  const asked = [];
  // When each record in asked was written.
  const askedAt = [];
  const requests = [];
  const order = [];
  // The exhaustion comments GITHUB_TOKEN posted, and the ones it deleted.
  const exhaustionPosts = [];
  // The Dependabot hold comments GITHUB_TOKEN posted.
  const holdPosts = [];
  const deletedComments = [];
  let readsSinceRequest = 0;
  let requested = false;
  let reReads = 0;
  // What a read shows once this run has acted: its own record comment, and
  // Copilot's request if it registered.
  const withRunsOwnWrites = (snapshot) => {
    if (!snapshot || typeof snapshot !== "object" || snapshot instanceof Error) {
      return snapshot;
    }
    let shown = snapshot;
    if (asked.length > 0 && snapshot.comments) {
      const own = reReads <= ownRecordHiddenReads && !requested ? [] : asked.map((comment, index) => ({ author: { login: ACTIONS }, body: comment.body, createdAt: new Date(askedAt[index]).toISOString() }));
      const rival = rivalOffsetMs === undefined ? [] : [{
        author: { login: rivalLogin },
        body: "PR Auto-Merge asked Copilot to review this PR.\n\n<!-- pr-automerge:copilot-asked -->",
        createdAt: new Date(askedAt[0] + rivalOffsetMs).toISOString()
      }];
      const rivalListedFirst = rivalFirst ?? (rivalOffsetMs !== undefined && rivalOffsetMs < 0);
      const nodes = rivalListedFirst
        ? [...snapshot.comments.nodes, ...rival, ...own]
        : [...snapshot.comments.nodes, ...own, ...rival];
      shown = { ...shown, comments: { totalCount: snapshot.comments.totalCount + own.length + rival.length, nodes } };
    }
    if (exhaustionPosts.length > 0 && snapshot.comments) {
      const own = exhaustionPosts
        .map((params, index) => params.deleted ? null : {
          databaseId: 9000 + index,
          author: { login: ACTIONS },
          body: params.body,
          createdAt: POSTED_AT
        })
        .filter(Boolean);
      const rival = exhaustionRival
        ? [{
          databaseId: 8000,
          author: { login: ACTIONS },
          body: "**PR Auto-Merge: the review loop is exhausted.**\n\nNothing is left open.\n\n" +
            (exhaustionRival === "unreviewed" ? `${UNREVIEWED_MARKER}\n` : "") + exhaustedMarker(shown.headRefOid),
          createdAt: POSTED_AT
        }]
        : [];
      const present = shown.comments;
      shown = {
        ...shown,
        comments: { totalCount: present.totalCount + own.length + rival.length, nodes: [...present.nodes, ...rival, ...own] }
      };
    }
    if (requested && copilotRequest === "registers" && readsSinceRequest > registersAfterReads) {
      const present = shown.reviewRequests ?? { totalCount: 0, nodes: [] };
      shown = { ...shown, reviewRequests: { totalCount: present.totalCount + 1, nodes: [...present.nodes, ...COPILOT_PENDING.nodes] } };
    }
    if (requested && copilotRequest === "quota-note" && readsSinceRequest > registersAfterReads) {
      const note = { body: COPILOT_QUOTA_NOTE, commit: { oid: shown.headRefOid, parents: { totalCount: 1 } } };
      shown = { ...shown, copilotReviews: { nodes: [...shown.copilotReviews.nodes, note] } };
    }
    return shown;
  };
  const rest = {
    pulls: {
      merge: refusedByToken("pulls.merge"),
      updateBranch: refusedByToken("pulls.updateBranch"),
      list: viaToken("pulls.list", async () => {
        throw new Error("pulls.list is only called through paginate");
      }),
      listCommits: viaToken("pulls.listCommits", async () => {
        throw new Error("pulls.listCommits is only called through paginate");
      })
    },
    issues: {
      listEvents: viaToken("issues.listEvents", async () => {
        throw new Error("issues.listEvents is only called through paginate");
      }),
      listComments: viaToken("issues.listComments", async () => {
        throw new Error("issues.listComments is only called through paginate");
      }),
      // GITHUB_TOKEN: the record that Copilot was asked.
      createComment: viaToken("issues.createComment", async (params) => {
        // Nor is the comment that holds a Dependabot PR for a person.
        if ((params.body ?? "").includes(DEPENDABOT_HOLD_MARKER)) {
          order.push("hold");
          holdPosts.push(params);
          return { data: { id: 7000 + holdPosts.length - 1 } };
        }
        // The exhaustion comment is not the ask's record.
        if ((params.body ?? "").includes(EXHAUSTED_MARKER)) {
          order.push("exhaustion-record");
          if (exhaustionCommentError) {
            throw exhaustionCommentError;
          }
          exhaustionPosts.push(params);
          return { data: { id: 9000 + exhaustionPosts.length - 1 } };
        }
        order.push("record");
        if (askCommentDelayMs) {
          await new Promise((resolve) => setTimeout(resolve, askCommentDelayMs));
        }
        if (askCommentError) {
          throw askCommentError;
        }
        asked.push(params);
        askedAt.push(Date.now());
      }),
      // GITHUB_TOKEN: a run that finds another run's exhaustion comment ahead of its own deletes its own.
      deleteComment: viaToken("issues.deleteComment", async (params) => {
        order.push("exhaustion-delete");
        if (deleteCommentError) {
          throw deleteCommentError;
        }
        deletedComments.push(params);
        const index = params.comment_id - 9000;
        if (exhaustionPosts[index]) {
          exhaustionPosts[index] = { ...exhaustionPosts[index], deleted: true };
        }
      }),
      // GITHUB_TOKEN: a removal that starts no workflow is what's wanted.
      removeLabel: viaToken("issues.removeLabel", async (params) => {
        removedLabels.push(params);
        if (removeLabelError) {
          throw removeLabelError;
        }
      }),
      // With the PAT: a label added with GITHUB_TOKEN starts no workflow.
      addLabels: refusedByToken("issues.addLabels")
    },
    users: {
      getAuthenticated: refusedByToken("users.getAuthenticated")
    },
    git: {
      getCommit: viaToken("git.getCommit", async ({ commit_sha: sha }) => {
        if (!commits[sha]) {
          throw Object.assign(new Error(`No commit ${sha}`), { status: 404 });
        }
        return { data: { sha, parents: commits[sha].parents.map((parent) => ({ sha: parent })), tree: { sha: `tree:${sha}` } } };
      }),
      getTree: viaToken("git.getTree", async ({ tree_sha: treeSha, recursive }) => {
        assert.equal(recursive, "true");
        const commit = commits[treeSha.slice("tree:".length)];
        // A file is a blob sha, or { sha, mode } for another mode (an executable, a symlink).
        const files = Object.entries(commit.files).map(([path, file]) => {
          const { sha, mode = "100644" } = typeof file === "string" ? { sha: file } : file;
          return { path, mode, type: "blob", sha };
        });
        // A directory entry, which the comparison has to leave out.
        return { data: { truncated: commit.truncated ?? false, tree: [{ path: "src", mode: "040000", type: "tree", sha: "t" }, ...files] } };
      })
    },
    repos: {
      getCollaboratorPermissionLevel: viaToken("repos.getCollaboratorPermissionLevel", async ({ owner: ownerName, repo: repoName, username }) => {
        permissionRequests.push(username);
        assert.equal(ownerName, OWNER);
        assert.equal(repoName, "demo");
        const answer = { [OWNER]: "admin", ...permissions }[username] ?? "none";
        if (answer instanceof Error) {
          throw answer;
        }
        return { data: { permission: answer, user: { login: username } } };
      }),
      listPullRequestsAssociatedWithCommit: viaToken("repos.listPullRequestsAssociatedWithCommit", async ({ commit_sha: sha }) => {
        assert.equal(sha, workflowRun.head_sha);
        return { data: associated };
      }),
      getBranchRules: viaToken("repos.getBranchRules", async () => {
        throw new Error("repos.getBranchRules is only called through paginate");
      }),
      compareCommitsWithBasehead: viaToken("repos.compareCommitsWithBasehead", async ({ basehead }) => {
        const [base, head] = basehead.split("...");
        if (head === "main") {
          return { data: { status: onMain.includes(base) ? (base === onMain.at(-1) ? "identical" : "ahead") : "diverged" } };
        }
        // The merge base: the first of head's ancestors, nearest first, that base also has.
        const baseAncestors = ancestors(commits, base);
        const queue = [head];
        while (queue.length > 0) {
          const next = queue.shift();
          if (baseAncestors.has(next)) {
            return { data: { status: "diverged", merge_base_commit: { sha: next } } };
          }
          queue.push(...(commits[next]?.parents ?? []));
        }
        return { data: { status: "diverged", merge_base_commit: null } };
      })
    }
  };
  const seenAfterRequest = (pr) => (requested && readBackHeadRefOid
    ? { ...pr, headRefOid: readBackHeadRefOid, headRef: checksOn(readBackHeadRefOid, requiredCheck("Build Solution")) }
    : pr);
  const github = {
    rest,
    graphql: async (query, variables = {}) => {
      clientCall("token", "graphql");
      queries.push(query);
      if (requested) {
        readsSinceRequest++;
        order.push("read-back");
        if (readsSinceRequest <= readBackErrors) {
          throw readBackError;
        }
        if (readBackMissing) {
          return { repository: { pullRequest: null } };
        }
      } else if (asked.length > 0) {
        // A read of the PR after the record was posted and before the request.
        order.push("re-read");
        reReads++;
        if (reReads <= reReadErrors) {
          throw reReadError;
        }
      }
      const number = variables.number;
      if (readErrors.includes(number)) {
        graphqlRequests++;
        throw new Error(`Server error reading PR #${number}`);
      }
      if (byNumber[number]) {
        graphqlRequests++;
        const snapshots = byNumber[number];
        reads[number] = (reads[number] ?? 0) + 1;
        const snapshot = snapshots[Math.min(reads[number] - 1, snapshots.length - 1)];
        if (snapshot instanceof Error) {
          throw snapshot;
        }
        return { repository: { pullRequest: withRunsOwnWrites(seenAfterRequest(snapshot)) } };
      }
      return { repository: { pullRequest: withRunsOwnWrites(seenAfterRequest(pullRequests[Math.min(graphqlRequests++, pullRequests.length - 1)])) } };
    },
    paginate: async (method, params) => {
      clientCall("token", methodNames.get(method) ?? "unknown paginate method");
      if (method === rest.pulls.listCommits) {
        assert.equal(params.pull_number, 7);
        return prCommits;
      }
      if (method === rest.pulls.list) {
        listRequests.push(params);
        return openPrs.map((number) => ({ number }));
      }
      if (method === rest.repos.getBranchRules) {
        rulesRequests.push(params);
        if (rulesError) {
          throw rulesError;
        }
        // An unrelated rule, and the required checks.
        return [
          { type: "pull_request", parameters: {} },
          { type: "required_status_checks", parameters: { required_status_checks: requiredChecks.map((context) => ({ context })) } }
        ];
      }
      if (method === rest.issues.listEvents) {
        eventRequests.push(params);
        // Only one read fails (the first, unless eventsErrorAt says), so a later one still works.
        if (eventsError && eventRequests.length === eventsErrorAt) {
          throw eventsError;
        }
        return eventSets[Math.min(eventRequests.length - 1, eventSets.length - 1)];
      }
      if (method === rest.issues.listComments) {
        commentRequests.push(params);
        if (allCommentsError) {
          throw allCommentsError;
        }
        return allComments ?? comments;
      }
      if (method === rest.actions.listWorkflowRunsForRepo) {
        headRunRequests.push(params);
        if (headRunsError) {
          throw headRunsError;
        }
        return headRunsFor(params);
      }
      throw new Error("unexpected paginate call");
    }
  };
  // The head's runs, filtered as GitHub filters them by head_sha and status.
  const headRunsFor = (params) => {
    return headRuns.filter((run) => {
      return (params.head_sha === undefined || run.head_sha === params.head_sha) &&
        (params.status === undefined || run.status === params.status);
    });
  };
  rest.actions = {
    listWorkflowRuns: viaToken("actions.listWorkflowRuns", async (params) => {
      runRequests.push(params);
      if (params.workflow_id === "dependabot-auto-merge.yml") {
        if (dependabotRunsError) {
          throw dependabotRunsError;
        }
        const runs = (dependabotRuns ?? [{ status: "completed", conclusion: "success" }])
          .map((run, i) => ({ id: 500 + i, head_sha: params.head_sha, path: ".github/workflows/dependabot-auto-merge.yml", ...run }));
        return { data: { total_count: runs.length, workflow_runs: runs } };
      }
      if (claudeRunsError) {
        throw claudeRunsError;
      }
      return { data: { total_count: claudeRunsTotal ?? claudeRuns.length, workflow_runs: claudeRuns } };
    }),
    listWorkflowRunsForRepo: viaToken("actions.listWorkflowRunsForRepo", async (params) => {
      headRunRequests.push(params);
      if (headRunsError) {
        throw headRunsError;
      }
      const runs = headRunsFor(params);
      return { data: { total_count: runs.length, workflow_runs: runs } };
    })
  };
  // The PAT client has only the calls GitHub must treat as a person's. Any
  // other property is a read or write that belongs to GITHUB_TOKEN.
  const patOnly = (path, target) => {
    return new Proxy(target, {
      get(object, property) {
        if (property in object || typeof property === "symbol" || property === "then") {
          return object[property];
        }
        clientCall("pat", `${path}.${property}`);
        throw new Error(`${path}.${property} goes through GITHUB_TOKEN, not the PAT`);
      }
    });
  };
  // A PAT method, recorded as the PAT's call.
  const viaPat = (call, method) => {
    return async (...args) => {
      clientCall("pat", call);
      return method(...args);
    };
  };
  const patClient = patOnly("patClient", {
    // The one Copilot review request: GitHub treats a
    // request from a person's token differently from an Actions token's.
    graphql: viaPat("graphql", async (query, variables) => {
      order.push("request");
      requests.push({ query, variables });
      requested = true;
      if (copilotRequest instanceof Error) {
        throw copilotRequest;
      }
      return { requestReviewsByLogin: { clientMutationId: null } };
    }),
    rest: patOnly("patClient.rest", {
      pulls: patOnly("patClient.rest.pulls", {
        merge: viaPat("pulls.merge", async (params) => {
          order.push("merge");
          merges.push(params);
        }),
        updateBranch: viaPat("pulls.updateBranch", async (params) => {
          updates.push(params);
          if (updateError) {
            throw updateError;
          }
        })
      }),
      issues: patOnly("patClient.rest.issues", {
        createComment: viaPat("issues.createComment", async (params) => {
          posted.push(params);
        }),
        // A label added with GITHUB_TOKEN starts no workflow.
        addLabels: viaPat("issues.addLabels", async (params) => {
          addedLabels.push(params);
          addedLabelAt.push(Date.now());
          if (addLabelError) {
            throw addLabelError;
          }
        })
      }),
      users: patOnly("patClient.rest.users", {
        getAuthenticated: viaPat("users.getAuthenticated", async () => ({ data: { login: poster } }))
      })
    })
  });
  const getOctokit = (token) => {
    patTokens.push(token);
    // The pull_request_target job holds no PAT (#83): a client made there
    // would have no token, or one that came from somewhere it shouldn't.
    assert.ok(!prEvent, "getOctokit is never called on a pull_request_target event");
    assert.equal(token, PAT_TOKEN, "getOctokit authenticates with the PAT");
    return patClient;
  };
  const core = {
    info: (message) => logs.push(message),
    notice: (message) => logs.push("notice: " + message),
    warning: (message) => logs.push("warning: " + message),
    setFailed: (message) => logs.push("failed: " + message)
  };
  // The job that runs the script (#83): judge-pr-event takes pull_request_target, and merge-when-ready every other
  // event. The run carries that job's id, as Actions gives it (GITHUB_JOB, context.job), so a script that branched
  // on which job runs it would be tested as the job that really runs each event.
  const job = jobFor(prEvent);
  const eventName = prEvent ? "pull_request_target" : workflowRun ? "workflow_run" : "push";
  const context = {
    repo: { owner: OWNER, repo: "demo" },
    eventName,
    job,
    payload: prEvent ? { pull_request: { number: 7 } } : workflowRun ? { workflow_run: workflowRun } : { ref: "refs/heads/main" }
  };
  process.env.GITHUB_JOB = job;
  process.env.GITHUB_EVENT_NAME = eventName;

  // The pull_request_target job's step has no env: (see pr-automerge.yml).
  if (prEvent) {
    delete process.env.HAS_RELEASE_PR_PAT;
    delete process.env.PAT_TOKEN;
  } else {
    process.env.HAS_RELEASE_PR_PAT = pat ? "true" : "false";
    process.env.PAT_TOKEN = PAT_TOKEN;
  }
  process.env.MERGE_STATE_RETRY_MS = "0";
  process.env.COPILOT_ASK_WAIT_MS = String(askWaitMs);
  process.env.COPILOT_ASK_POLL_MS = String(askPollMs);
  process.env.COPILOT_ASK_REREAD_MS = String(askRereadMs);
  process.env.EXHAUSTION_REREAD_MS = "0";
  try {
    await run(github, context, core, getOctokit);
  } catch (error) {
    // What the run did before it threw, for tests of a run that ends early.
    error.observed = { updates, reads, logs, order, requests };
    throw error;
  }
  return {
    merges, updates, posted, logs, eventRequests, queries, patTokens, calls, graphqlRequests, rulesRequests, removedLabels,
    addedLabels, listRequests, runRequests, headRunRequests, asked, requests, order, exhaustionPosts, deletedComments,
    permissionRequests, commentRequests, askedAt, addedLabelAt, holdPosts, context
  };
}

test("merges a ready PR at the head it checked", async () => {
  const { merges } = await evaluate(readyPr());

  assert.deepEqual(merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }]);
});

// The removed D4 workflow's needs-human label, split in two so config-pins'
// case-blind pin doesn't find the word in this file.
const OLD_HOLD_LABEL = "sand" + "castle:needs-human";

test("merges a ready PR with the old D4 needs-human label: the repo has no hand-back label", async () => {
  const { merges } = await evaluate(readyPr({ labels: labelled("enhancement", OLD_HOLD_LABEL) }));

  assert.equal(merges.length, 1);
});

test("reads no label events to merge a ready PR", async () => {
  const { merges, eventRequests } = await evaluate(readyPr());

  assert.equal(merges.length, 1);
  assert.deepEqual(eventRequests, []);
});

test("skips a PR with more labels than one page", async () => {
  const labels = { totalCount: 101, nodes: labelled("enhancement").nodes };
  const { merges, logs } = await evaluate(readyPr({ labels }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("PR #7") && line.includes("more labels than one page")), logs.join("\n"));
});

test("reads label events with GITHUB_TOKEN, and makes one PAT client a run", async () => {
  // An exhausted loop reads review:claude's label events.
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }));
  const { eventRequests, patTokens, calls } = result;

  heldUnreviewed(result);
  assert.ok(eventRequests.length > 0);
  assert.deepEqual(patTokens, [PAT_TOKEN]);
  assert.ok(calls.some((call) => call.client === "token" && call.call === "issues.listEvents"), JSON.stringify(calls));
});

test("judges the rest of readiness on the snapshot taken after the label re-check", async () => {
  const latestPr = readyPr({ reviewThreads: threadsBy("reviewer") });
  const { merges, logs } = await evaluate([readyPr(), latestPr]);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread")), logs.join("\n"));
});

test("merges at the head of the snapshot taken after the label re-check", async () => {
  const latestPr = readyPr({ headRefOid: "def456", copilotReviews: copilotReviewsOf("def456") });
  const { merges } = await evaluate([readyPr(), latestPr]);

  assert.equal(merges.length, 1);
  assert.equal(merges[0].sha, "def456");
});

test("waits for a Copilot review of the head below the review cap", async () => {
  const { merges, logs } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf("one", "two") }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("waits on an unresolved Copilot thread below the review cap", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf("one", HEAD), reviewThreads: threadsBy(COPILOT) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("holds a head no review covers once Copilot's last three rounds each raised threads (#125)", async () => {
  heldUnreviewed(await evaluate(readyPr({ copilotReviews: exhaustedCopilot() })));
});

// #125, the owner's option A (decision f053cc75): an exhausted loop still holds a head no review covers, as the cap does.
const EXHAUSTED_NOTICE = "notice: PR #7: its review loop is exhausted (3 dirty rounds in a row)";
const EXHAUSTED_PENDING = `notice: PR #7: its review loop is exhausted, and Copilot's review of ${HEAD} is pending`;

// An exhausted loop holding a head no review covers: no merge, no Claude called in, and the notice, or with
// Copilot's request pending for the head ({ pending: true }), a wait for that review instead.
function heldUnreviewed({ merges, addedLabels = [], logs }, { pending = false, why = logs.join("\n") } = {}) {
  assert.deepEqual(merges, [], why);
  assert.deepEqual(addedLabels, [], why);
  assert.ok(logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)) === !pending, why);
  assert.ok(logs.some((line) => line.includes(EXHAUSTED_PENDING)) === pending, why);
}

test("holds an unreviewed head at an exhausted loop (d d d): documents the loop, posts a notice, calls in no Claude and doesn't merge", async () => {
  for (const pr of [exhaustedClaude(), exhaustedClaude(COPILOT_GONE()), readyPr({ copilotReviews: exhaustedCopilot() })]) {
    const result = await evaluate(pr);
    const why = result.logs.join("\n");

    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.addedLabels, [], why);
    assert.equal(result.exhaustionPosts.length, 1, why);
    assert.ok(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE) && line.includes(`without a review of ${HEAD}`) &&
      line.includes("merge it by hand")), why);
    assert.ok(!result.logs.some((line) => line.includes("without a review of " + HEAD) && line.includes("merging")), why);
  }
});

test("the exhausted loop's notice advises adding review:claude only where Copilot can't review the head, and says why it can", async () => {
  const gone = await evaluate(exhaustedClaude(COPILOT_GONE()));
  // Asked a few seconds ago, nothing pending yet: Copilot may still review the head.
  const available = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 5)) }));
  const notice = (result) => result.logs.find((line) => line.startsWith(EXHAUSTED_NOTICE)) ?? result.logs.join("\n");

  assert.ok(notice(gone).includes(`add ${CLAUDE_LABEL} as a login with write access`), notice(gone));
  assert.ok(!notice(available).includes(`add ${CLAUDE_LABEL} as`), notice(available));
  assert.ok(notice(available).includes("Copilot was asked less than 30 seconds ago"), notice(available));
  assert.deepEqual(available.requests, [], "asked already: no second request");
});

// Mal's W1 on #142: with no record of an ask and nothing pending, no review of the head would ever come.
test("an exhausted loop asks Copilot once for an unreviewed head it never asked about, then holds it", async () => {
  const dropped = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }));
  const registers = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [], { copilotRequest: "registers" });

  for (const result of [dropped, registers]) {
    assert.equal(result.asked.length, 1, result.logs.join("\n"));
    assert.equal(result.requests.length, 1, result.logs.join("\n"));
  }
  // Dropped: Copilot can't review the head now, so the notice sends the PR to a person, with the label as a way out.
  heldUnreviewed(dropped);
  assert.ok(dropped.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE) && line.includes(`add ${CLAUDE_LABEL} as`)), dropped.logs.join("\n"));
  // Registered: its review is on the way, so the run waits for it.
  heldUnreviewed(registers, { pending: true });
  assert.deepEqual(registers.exhaustionPosts, []);
});

// Mal's W2 on #142: a request that still shows while Copilot's quota note is on the head brings no review.
test("an exhausted loop doesn't wait on a pending request when Copilot's quota note is on the unreviewed head", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(...roundEntries("d d d"), { oid: HEAD, note: true }), reviewRequests: COPILOT_PENDING });
  const result = await evaluate(pr);

  heldUnreviewed(result);
  assert.equal(result.exhaustionPosts.length, 1, result.logs.join("\n"));
});

test("holds an unreviewed head at an exhausted loop whatever else is ready: no update of a BEHIND PR, no merge once threads are resolved", async () => {
  const behind = await evaluate(readyPr({ mergeStateStatus: "BEHIND", copilotReviews: exhaustedCopilot() }));
  const resolved = await evaluate(readyPr({
    copilotReviews: exhaustedCopilot(),
    reviewThreads: threadsBy({ login: COPILOT, resolved: true }, { login: ACTIONS, review: "claude-1", resolved: true })
  }));

  const failing = await evaluate(readyPr({
    copilotReviews: exhaustedCopilot(), mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" }))
  }));

  assert.deepEqual(behind.updates, []);
  for (const result of [behind, resolved, failing]) {
    heldUnreviewed(result);
    // Not ready, so nothing waits on readiness: the exhaustion is documented at once.
    assert.equal(result.exhaustionPosts.length, 1, result.logs.join("\n"));
  }
});

test("an exhausted loop waits, documenting nothing, while Copilot's request for the unreviewed head is pending", async () => {
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), reviewRequests: COPILOT_PENDING }));

  heldUnreviewed(result, { pending: true });
  assert.deepEqual(result.exhaustionPosts, []);
});

test("merges a reviewed head at an exhausted loop (d d d) with the bots' threads still open", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)),
    reviewThreads: threadsBy(COPILOT, { login: ACTIONS, review: "claude-1", reviewBody: CLAUDE_MARKER })
  });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(!logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), logs.join("\n"));
  assert.ok(logs.some((line) => line.includes("Review loop exhausted on PR #7: merging with 2 unresolved thread(s)")), logs.join("\n"));
});

test("waits for a review of the head after three clean Copilot rounds: only dirty rounds exhaust the loop", async () => {
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ copilotReviews: copilotRounds("c c c") }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("waits when Copilot's only review of the head is its quota note", async () => {
  const { merges, logs } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf("one", { oid: HEAD, note: true }) }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

// Calling in Claude: Copilot's quota note on the head means no review of it is coming.
const DECLINED = copilotReviewsOf("one", { oid: HEAD, note: true });

test("calls in Claude with the PAT when Copilot's quota note is the head's only review and its checks passed", async () => {
  const { merges, addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED }));

  assert.deepEqual(merges, []);
  assert.deepEqual(addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }]);
  assert.ok(logs.some((line) => line.includes(`added ${CLAUDE_LABEL} to PR #7`)), logs.join("\n"));
});

test("calls in Claude past Claude Review's own failed checks and this job's own", async () => {
  const pr = readyPr({
    copilotReviews: DECLINED,
    headRef: checksOn(
      HEAD,
      requiredCheck("Build Solution"),
      requiredCheck("Review with Claude", { isRequired: false, conclusion: "FAILURE" }),
      requiredCheck("Merge same-repo PRs when ready", { isRequired: false, conclusion: "FAILURE" })
    )
  });
  const { addedLabels } = await evaluate(pr);

  assert.equal(addedLabels.length, 1);
});

test("calls in Claude while a check that isn't required still runs, whose completion may never start this workflow", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("CodeQL", { isRequired: false, status: "IN_PROGRESS", conclusion: null }));
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }));

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude while a required check runs, after one failed, or before CI reports", async () => {
  const cases = {
    failed: checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Lint", { isRequired: false, conclusion: "FAILURE" })),
    "required not passed": checksOn(HEAD, requiredCheck("Build Solution", { status: "QUEUED", conclusion: null })),
    "no checks yet": checksOn(HEAD)
  };
  for (const [name, headRef] of Object.entries(cases)) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }));
    assert.deepEqual(addedLabels, [], name);
    assert.ok(logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), `${name}: ${logs.join("\n")}`);
  }
});

test("calls in Claude, with a notice, when no check is required and the head's checks have all settled", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), requiredCheck("Docs", { isRequired: false }));
  const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });

  assert.deepEqual(addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }]);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("no required check")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), logs.join("\n"));
});

test("calls in Claude with no required check when the settled head's only failure is Claude Review's own", async () => {
  const headRef = checksOn(
    HEAD,
    requiredCheck("Lint", { isRequired: false }),
    requiredCheck("Review with Claude", { isRequired: false, conclusion: "FAILURE" })
  );
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude with no required check while a check is still running or one failed", async () => {
  const cases = {
    "a check running": checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), requiredCheck("Detect Changes", { isRequired: false, status: "IN_PROGRESS", conclusion: null })),
    "a status pending": checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), { __typename: "StatusContext", context: "ci/legacy", state: "PENDING", createdAt: "2026-01-01T00:00:00Z" }),
    "a failed check": checksOn(HEAD, requiredCheck("Lint", { isRequired: false, conclusion: "FAILURE" }))
  };
  for (const [name, headRef] of Object.entries(cases)) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });
    assert.deepEqual(addedLabels, [], name);
    assert.ok(logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), `${name}: ${logs.join("\n")}`);
  }
});

// The notice for a head with no CI check tells the owner to review and merge by hand, and no longer to add the label,
// since Claude's review of such a head never counts.
const NO_CI_ADVICE_TEXT = /review and merge it by hand/;
const NO_CI_ADVICE = {
  test: (line) => NO_CI_ADVICE_TEXT.test(line) && !line.includes(CLAUDE_LABEL) && line.includes("Claude isn't called in")
};

// A head whose only checks are Claude Review's, or this job's own, says nothing of CI.
test("doesn't call in Claude with no required check when the head has only Claude Review's SKIPPED checks", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const cases = {
    "Claude Review's skipped checks": checksOn(HEAD, skipped("Check for a merge from main"), skipped("Review with Claude"), skipped("Post Claude's review")),
    "this job's own check": checksOn(HEAD, requiredCheck("Merge same-repo PRs when ready", { isRequired: false })),
    "Claude Review's checks and this job's own": checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false })),
    "no checks at all": checksOn(HEAD)
  };
  for (const [name, headRef] of Object.entries(cases)) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });
    assert.deepEqual(addedLabels, [], name);
    // Every one is a quiet head CI never reported on, which tells the owner.
    assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check")), `${name}: ${logs.join("\n")}`);
    assert.ok(!logs.some((line) => line.includes("no required check") && line.startsWith("notice: ")), `${name}: ${logs.join("\n")}`);
  }
});

// Nothing will start the workflow again for a head CI skips, so the owner is told what to do.
test("tells the owner when a quiet head has no CI check and no workflow run is active, and waits when CI is still running", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const headRef = checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
  const pr = readyPr({ copilotReviews: DECLINED, headRef });
  const options = { push: true, requiredChecks: [] };

  const quiet = await evaluate(pr, [], options);
  assert.deepEqual(quiet.addedLabels, []);
  assert.ok(
    quiet.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check") && NO_CI_ADVICE.test(line)),
    quiet.logs.join("\n")
  );

  // A run still queued may yet create CI's checks: no notice, and still no Claude.
  const running = await evaluate(pr, [], { ...options, headRuns: [{ id: 1, head_sha: HEAD, status: "queued" }] });
  assert.deepEqual(running.addedLabels, []);
  assert.ok(!running.logs.some((line) => line.startsWith("notice: PR #7")), running.logs.join("\n"));
  assert.ok(running.logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), running.logs.join("\n"));
});

// A held run has created no checks yet, so a head with one isn't settled.
const heldCiRun = (shape, overrides = {}) => ({
  id: 3,
  head_sha: HEAD,
  name: "Build and Test Suite",
  path: ".github/workflows/ci.yml",
  ...(shape === "status" ? { status: "action_required", conclusion: null } : { status: "completed", conclusion: "action_required" }),
  ...overrides
});

// A held run gets the notice that asks the owner to approve the PR's workflow runs; the quiet
// "Not calling in Claude yet" info line isn't enough.
function asksForApproval(logs) {
  return logs.some((line) => line.startsWith("notice: PR #7") && /approve the PR's workflow runs/i.test(line));
}

test("doesn't call in Claude with no required check while a CI run for the head is held for approval", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  for (const shape of ["status", "conclusion"]) {
    const headRuns = [{ id: 1, head_sha: HEAD, status: "completed", conclusion: "success" }, heldCiRun(shape)];
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [], headRuns });
    assert.deepEqual(addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(logs), `held by ${shape}: ${logs.join("\n")}`);
    assert.ok(!logs.some((line) => line.startsWith("notice: ") && line.includes("no required check")), `held by ${shape}: ${logs.join("\n")}`);
  }
});

test("doesn't tell the owner there is no CI while a CI run for the head is held for approval", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const headRef = checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
  for (const shape of ["status", "conclusion"]) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], {
      push: true,
      requiredChecks: [],
      headRuns: [heldCiRun(shape)]
    });
    assert.deepEqual(addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(logs), `held by ${shape}: ${logs.join("\n")}`);
    assert.ok(!logs.some((line) => line.includes("no CI check")), `held by ${shape}: ${logs.join("\n")}`);
  }
});

test("doesn't hold the PR for a held run that a later run of the same workflow and event has replaced", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const ci = { path: ".github/workflows/ci.yml", event: "push" };
  const completedRun = (id, overrides = {}) => ({ id, head_sha: HEAD, ...ci, status: "completed", conclusion: "success", ...overrides });
  const evaluateHeadRuns = (headRuns) => evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [], headRuns });
  for (const shape of ["status", "conclusion"]) {
    // A held run followed by a completed run of the same workflow: the PR isn't held, and Claude is called in.
    const replaced = await evaluateHeadRuns([heldCiRun(shape, { id: 3, ...ci }), completedRun(8)]);
    assert.equal(replaced.addedLabels.length, 1, `held by ${shape}: ${replaced.logs.join("\n")}`);
    assert.ok(!asksForApproval(replaced.logs), `held by ${shape}: ${replaced.logs.join("\n")}`);

    // The order of the runs in the response doesn't matter, only their ids.
    const reversed = await evaluateHeadRuns([completedRun(8), heldCiRun(shape, { id: 3, ...ci })]);
    assert.equal(reversed.addedLabels.length, 1, `held by ${shape}: ${reversed.logs.join("\n")}`);

    // A held run that is the newest of its workflow and event still holds the PR.
    const newest = await evaluateHeadRuns([completedRun(2), heldCiRun(shape, { id: 3, ...ci })]);
    assert.deepEqual(newest.addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(newest.logs), `held by ${shape}: ${newest.logs.join("\n")}`);

    // A later run of another workflow doesn't replace it.
    const otherPath = await evaluateHeadRuns([heldCiRun(shape, { id: 3, ...ci }), completedRun(8, { path: ".github/workflows/lint.yml" })]);
    assert.deepEqual(otherPath.addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(otherPath.logs), `held by ${shape}: ${otherPath.logs.join("\n")}`);

    // Nor does a later run of the same workflow for another event.
    const otherEvent = await evaluateHeadRuns([heldCiRun(shape, { id: 3, ...ci }), completedRun(8, { event: "pull_request" })]);
    assert.deepEqual(otherEvent.addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(otherEvent.logs), `held by ${shape}: ${otherEvent.logs.join("\n")}`);

    // A later run that never ran CI doesn't replace it: the PR stays held and the owner is asked to approve.
    for (const conclusion of ["skipped", "cancelled", "startup_failure"]) {
      const neverRan = await evaluateHeadRuns([heldCiRun(shape, { id: 3, ...ci }), completedRun(8, { conclusion })]);
      assert.deepEqual(neverRan.addedLabels, [], `held by ${shape}, later run ${conclusion}`);
      assert.ok(asksForApproval(neverRan.logs), `held by ${shape}, later run ${conclusion}: ${neverRan.logs.join("\n")}`);
    }

    // A replacing run that is itself held still holds the PR.
    const stillHeld = await evaluateHeadRuns([heldCiRun(shape, { id: 3, ...ci }), heldCiRun(shape, { id: 8, ...ci })]);
    assert.deepEqual(stillHeld.addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(stillHeld.logs), `held by ${shape}: ${stillHeld.logs.join("\n")}`);
  }
});

test("doesn't count PR Review Submitted's, Claude Review's or this job's own held runs as held CI", async () => {
  const ownRuns = (shape) => [
    heldCiRun(shape, { id: 4, name: "PR Review Submitted", path: ".github/workflows/pr-review-submitted.yml" }),
    heldCiRun(shape, { id: 5, name: "Claude Review", path: ".github/workflows/claude-review.yml" }),
    heldCiRun(shape, { id: 6, name: "PR Auto-Merge", path: ".github/workflows/pr-automerge.yml" })
  ];
  const settled = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const quiet = checksOn(HEAD, requiredCheck("Review with Claude", { isRequired: false, conclusion: "SKIPPED" }));
  for (const shape of ["status", "conclusion"]) {
    // CI has reported: the held runs of those workflows don't hold Claude back.
    const called = await evaluate(readyPr({ copilotReviews: DECLINED, headRef: settled }), [], {
      push: true,
      requiredChecks: [],
      headRuns: ownRuns(shape)
    });
    assert.equal(called.addedLabels.length, 1, `held by ${shape}: ${called.logs.join("\n")}`);

    // CI has not: the owner is still told there is no CI.
    const told = await evaluate(readyPr({ copilotReviews: DECLINED, headRef: quiet }), [], {
      push: true,
      requiredChecks: [],
      headRuns: ownRuns(shape)
    });
    assert.deepEqual(told.addedLabels, [], `held by ${shape}`);
    assert.ok(told.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check")), `held by ${shape}: ${told.logs.join("\n")}`);
  }
});

// GraphQL returns a null statusCheckRollup for a head no check has reported on, as for one pushed with GITHUB_TOKEN.
test("tells the owner when a head has no status check rollup and no workflow run is active, outside a PR event", async () => {
  const noRollup = { target: { oid: HEAD, statusCheckRollup: null } };
  const pr = readyPr({ copilotReviews: DECLINED, headRef: noRollup });
  const options = { push: true, requiredChecks: [] };

  const quiet = await evaluate(pr, [], options);
  assert.deepEqual(quiet.addedLabels, []);
  assert.ok(
    quiet.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check") && NO_CI_ADVICE.test(line)),
    quiet.logs.join("\n")
  );
  assert.ok(quiet.headRunRequests.length > 0 && quiet.headRunRequests.every((params) => params.head_sha === HEAD), "the runs check");

  // Completed runs are not active runs.
  const done = await evaluate(pr, [], { ...options, headRuns: [{ id: 1, head_sha: HEAD, status: "completed", conclusion: "skipped" }] });
  assert.ok(done.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check")), done.logs.join("\n"));

  // A run still active may yet create checks: no notice, and no Claude.
  const running = await evaluate(pr, [], { ...options, headRuns: [{ id: 1, head_sha: HEAD, status: "queued" }] });
  assert.deepEqual(running.addedLabels, []);
  assert.ok(!running.logs.some((line) => line.startsWith("notice: PR #7")), running.logs.join("\n"));

  // A held run is waiting for approval, not absent.
  for (const shape of ["status", "conclusion"]) {
    const held = await evaluate(pr, [], { ...options, headRuns: [heldCiRun(shape)] });
    assert.deepEqual(held.addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(held.logs), `held by ${shape}: ${held.logs.join("\n")}`);
    assert.ok(!held.logs.some((line) => line.includes("no CI check")), `held by ${shape}: ${held.logs.join("\n")}`);
  }

  // On a PR event CI may not have started yet: no notice.
  const onPr = await evaluate(pr, [], { prEvent: true, requiredChecks: [] });
  assert.deepEqual(onPr.addedLabels, []);
  assert.ok(!onPr.logs.some((line) => line.includes("no CI check")), onPr.logs.join("\n"));
});

test("calls in Claude with no required check once a check outside Claude Review's and this job's own has finished", async () => {
  const headRef = checksOn(
    HEAD,
    requiredCheck("Review with Claude", { isRequired: false, conclusion: "SKIPPED" }),
    requiredCheck("Merge same-repo PRs when ready", { isRequired: false }),
    requiredCheck("Lint", { isRequired: false, conclusion: "SKIPPED" })
  );
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude with no required check while a workflow run for the head is queued, waiting or in progress", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  for (const status of ["requested", "queued", "pending", "waiting", "in_progress"]) {
    const headRuns = [{ id: 1, head_sha: HEAD, status: "completed", conclusion: "success" }, { id: 2, head_sha: HEAD, status }];
    const { addedLabels, logs, headRunRequests } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], {
      push: true,
      requiredChecks: [],
      headRuns
    });
    assert.deepEqual(addedLabels, [], status);
    assert.ok(logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), `${status}: ${logs.join("\n")}`);
    assert.ok(headRunRequests.length > 0 && headRunRequests.every((params) => params.head_sha === HEAD), status);
  }
});

test("calls in Claude with no required check when the head's workflow runs have all completed, or a run is for another head", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const headRuns = [
    { id: 1, head_sha: HEAD, status: "completed", conclusion: "success" },
    { id: 2, head_sha: HEAD, status: "completed", conclusion: "skipped" },
    { id: 3, head_sha: "older", status: "in_progress" }
  ];
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [], headRuns });

  assert.equal(addedLabels.length, 1);
});

// A run's checks can land between the snapshot and the runs read.
test("doesn't call in Claude with no required check when the head's checks changed while its workflow runs were read", async () => {
  const lint = (overrides) => requiredCheck("Lint", { isRequired: false, ...overrides });
  const before = readyPr({ copilotReviews: DECLINED, headRef: checksOn(HEAD, lint({ databaseId: 1 })) });
  // The run finished, failing, after the first snapshot: its check run is new.
  const after = readyPr({
    copilotReviews: DECLINED,
    headRef: checksOn(HEAD, lint({ databaseId: 1 }), requiredCheck("Test", { isRequired: false, conclusion: "FAILURE", databaseId: 2 }))
  });
  const options = { push: true, requiredChecks: [] };

  // Control: the same snapshot every time settles.
  const steady = await evaluate([before], [], options);
  assert.equal(steady.addedLabels.length, 1, steady.logs.join("\n"));

  // The third read, made after the runs, sees the new check: the head isn't settled, so the label stays off.
  const changed = await evaluate([before, before, after], [], options);
  assert.deepEqual(changed.addedLabels, [], changed.logs.join("\n"));
});

// The runs read fails: not settled.
test("doesn't call in Claude with no required check when the head's workflow runs can't be read", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const pr = readyPr({ copilotReviews: DECLINED, headRef });
  const headRunsError = Object.assign(new Error("Server Error"), { status: 500 });

  const { addedLabels, logs } = await evaluate(pr, [], { push: true, requiredChecks: [], headRunsError });
  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith(`warning: Couldn't read the workflow runs for ${HEAD} on PR #7: Server Error`)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed: ")), logs.join("\n"));

  // On a workflow_run event too: a warning, not a failed run.
  const onRun = await evaluate(pr, [], { workflowRun: { head_sha: HEAD, pull_requests: [{ number: 7 }] }, requiredChecks: [], headRunsError });
  assert.deepEqual(onRun.addedLabels, []);
  assert.ok(!onRun.logs.some((line) => line.startsWith("failed: ")), onRun.logs.join("\n"));
});

test("a sweep stops when reading the head's workflow runs hits a rate limit", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const pr = readyPr({ copilotReviews: DECLINED, headRef });
  const headRunsError = Object.assign(new Error("Too many requests"), { status: 429 });
  const thrown = await evaluate(pr, [], { push: true, openPrs: [7], requiredChecks: [], headRunsError }).then(() => null, (e) => e);

  assert.equal(thrown, headRunsError);
});

// The notice follows the decision: it says Claude is called in, so it comes after addLabels succeeds.
test("logs the no-required-check notice only once review:claude is added", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const pr = readyPr({ copilotReviews: DECLINED, headRef });
  const noticed = (logs) => logs.some((line) => line.startsWith("notice: ") && line.includes("no required check"));
  const options = { push: true, requiredChecks: [] };

  const added = await evaluate(pr, [], options);
  assert.equal(added.addedLabels.length, 1);
  assert.ok(noticed(added.logs), added.logs.join("\n"));

  // addLabels fails.
  const failed = await evaluate(pr, [], { ...options, addLabelError: Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 }) });
  assert.ok(failed.logs.some((line) => line.startsWith(`warning: Couldn't add ${CLAUDE_LABEL} to PR #7`)), failed.logs.join("\n"));
  assert.ok(!noticed(failed.logs), failed.logs.join("\n"));

  // No PAT, so nothing is added.
  const noPat = await evaluate(pr, [], { ...options, pat: false });
  assert.deepEqual(noPat.addedLabels, []);
  assert.ok(!noticed(noPat.logs), noPat.logs.join("\n"));
});

test("with no required check, doesn't log the notice when a person took review:claude off", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const pr = readyPr({ copilotReviews: DECLINED, headRef });
  const events = [labeledEvent(CLAUDE_LABEL, "octo"), unlabeledEvent(CLAUDE_LABEL, "octo")];
  const { addedLabels, logs } = await evaluate(pr, events, { push: true, requiredChecks: [] });

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes(`@octo took ${CLAUDE_LABEL} off`)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("no required check")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("called in")), logs.join("\n"));
});

test("doesn't call in Claude for a head with a merge conflict, which blocks the merge", async () => {
  for (const conflict of [{ mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" }, { mergeable: "UNKNOWN", mergeStateStatus: "DIRTY" }]) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, ...conflict }));
    assert.deepEqual(addedLabels, []);
    assert.ok(logs.some((line) => line.includes("it has a merge conflict with main")), logs.join("\n"));
  }
});

test("doesn't call in Claude while Copilot's request for the head is pending, whatever it reviewed or noted before", async () => {
  for (const copilotReviews of [copilotReviewsOf("one"), copilotReviewsOf({ oid: "one", note: true })]) {
    const { addedLabels } = await evaluate(readyPr({ copilotReviews, reviewRequests: COPILOT_PENDING }));
    assert.deepEqual(addedLabels, []);
  }
});

test("doesn't add review:claude when it's already on", async () => {
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, labels: labelled(CLAUDE_LABEL) }));

  assert.deepEqual(addedLabels, []);
});

test("says so when review:claude is on but Claude Review won't review the head", async () => {
  const labelledAt = "2026-10-18T10:00:00Z";
  const events = [{ ...labeledEvent(CLAUDE_LABEL, "octo"), created_at: labelledAt }];
  const run = (login, conclusion, createdAt = "2026-10-18T11:00:00Z", status = "completed", rerunBy = login) => ({
    status, conclusion, created_at: createdAt, actor: { login }, triggering_actor: { login: rerunBy }
  });
  const pr = readyPr({ copilotReviews: DECLINED, labels: labelled(CLAUDE_LABEL) });
  const notices = (logs) => logs.filter((line) => line.startsWith("notice: PR #7") && line.includes("Claude Review won't"));
  const check = async (why, claudeRuns, expected, options = {}) => {
    const { addedLabels, logs, runRequests } = await evaluate(options.pr ?? pr, options.events ?? events, { claudeRuns, ...options });
    assert.deepEqual(addedLabels, [], why);
    assert.equal(notices(logs).length, expected ? 1 : 0, `${why}\n${logs.join("\n")}`);
    return { logs, runRequests };
  };

  // No review is coming: a Copilot push held for approval, or a skip of a push by a bot or Copilot, since the label.
  const held = await check("a Copilot push held for approval", [run("Copilot", "action_required")], true);
  assert.deepEqual(held.runRequests.map(({ workflow_id, head_sha }) => ({ workflow_id, head_sha })),
    [{ workflow_id: "claude-review.yml", head_sha: HEAD }]);
  await check("a held run reported by its status", [run("Copilot", null, undefined, "action_required")], true);
  await check("an app's push skipped", [run("renovate[bot]", "skipped"), run("octo", "skipped", "2026-10-18T09:00:00Z")], true);
  await check("Copilot's push skipped", [run("Copilot", "skipped")], true);
  // A person's re-run of a bot's skipped run skips again: Claude Review goes by the original actor.
  await check("a person's re-run of a bot's skip", [run("renovate[bot]", "skipped", undefined, "completed", "octo")], true);
  // A bot adding the label starts a run in the same second as the label event.
  await check("a bot's skip in the label's second", [run("renovate[bot]", "skipped", labelledAt)], true);
  // With no labeled event read, every skip counts; with several, the last one does.
  await check("no labeled event", [run("renovate[bot]", "skipped", "2026-10-18T09:00:00Z")], true, { events: [] });
  await check("relabelled after the bot's push", [run("renovate[bot]", "skipped")], false, {
    events: [
      { ...labeledEvent(CLAUDE_LABEL, "octo"), created_at: "2026-10-18T08:00:00Z" },
      { ...unlabeledEvent(CLAUDE_LABEL, "octo"), created_at: "2026-10-18T09:00:00Z" },
      { ...labeledEvent(CLAUDE_LABEL, "octo"), created_at: "2026-10-18T12:00:00Z" }
    ]
  });

  // A review may still come.
  await check("a person's skip (another label, a draft)", [run("octo", "skipped")], false);
  await check("a bot's skip from before the label", [run("renovate[bot]", "skipped", "2026-10-18T09:00:00Z")], false);
  await check("one run still going", [run("renovate[bot]", "skipped"), run("octo", null, undefined, "in_progress")], false);
  await check("one run done", [run("renovate[bot]", "skipped"), run("octo", "success")], false);
  await check("no run yet, or a GITHUB_TOKEN push", [], false);
  await check("more runs than one page", [run("renovate[bot]", "skipped")], false, { claudeRunsTotal: 101 });

  // A failed read is a warning on a PR event, never a failed check.
  // This one's label-events read is the PR's first.
  const ownWarning = (logs) => logs.some((line) => line.startsWith("warning: Couldn't tell whether Claude Review will review"));
  for (const [why, claudeRuns, options] of [
    ["a failed runs read", [], { claudeRunsError: Object.assign(new Error("Server Error"), { status: 500 }) }],
    ["a failed events read", [run("renovate[bot]", "skipped")], { eventsError: Object.assign(new Error("Server Error"), { status: 500 }) }]
  ]) {
    const { logs, runRequests } = await check(why, claudeRuns, false, options);
    assert.equal(runRequests.length, 1, why);
    assert.ok(ownWarning(logs), `${why}\n${logs.join("\n")}`);
    assert.ok(!logs.some((line) => line.startsWith("failed: ")), `${why}\n${logs.join("\n")}`);
  }

  // Dependabot's PR gets the by-hand notice, and its runs aren't read: Claude Review skips it whoever pushes.
  const dependabot = await check("Dependabot's PR", [run("dependabot[bot]", "skipped")], false, {
    pr: readyPr({ copilotReviews: DECLINED, labels: labelled(CLAUDE_LABEL), author: { login: "dependabot[bot]" } })
  });
  // Only Dependabot Auto-Merge's runs are read, for the hold.
  assert.deepEqual(dependabot.runRequests.filter((request) => request.workflow_id === "claude-review.yml"), []);
  assert.ok(dependabot.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), dependabot.logs.join("\n"));
});

test("a sweep stops when reading Claude Review's runs hits a rate limit", async () => {
  const pr = readyPr({ copilotReviews: DECLINED, labels: labelled(CLAUDE_LABEL) });
  const claudeRunsError = Object.assign(new Error("Too many requests"), { status: 429 });
  const thrown = await evaluate(pr, [], { push: true, openPrs: [7], claudeRunsError }).then(() => null, (e) => e);

  assert.equal(thrown, claudeRunsError);
});

test("calls Claude in for the next head after fewer than MAX_CLAUDE_ROUNDS dirty rounds, a merge of main Claude reviewed included", async () => {
  // Two commits Claude reviewed, one of them a merge of main, which is never a round.
  const merges = [{ oid: "m1", merge: true, threads: 1 }, { oid: "m2", merge: true, threads: 1 }];
  const pr = readyPr({ copilotReviews: DECLINED, claudeReviews: claudeReviewsOf(dirty("one"), merges[0]) });
  const { addedLabels, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }]);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(!logs.some((line) => line.includes("the owner decides")), logs.join("\n"));

  // A third paid review, of the second merge, is no round but reaches Claude's review cap (#100).
  const capped = await evaluate(readyPr({ copilotReviews: DECLINED, claudeReviews: claudeReviewsOf(dirty("one"), ...merges) }));
  assert.deepEqual(capped.addedLabels, []);
  assert.deepEqual(capped.exhaustionPosts, []);
  assert.ok(capped.logs.some((line) => line.startsWith("notice: PR #7: Claude's review cap is reached")), capped.logs.join("\n"));
});

test("doesn't put review:claude back after a person took it off, but does after the cap removal", async () => {
  const pr = readyPr({ copilotReviews: DECLINED });
  const byPerson = await evaluate(pr, [labeledEvent(CLAUDE_LABEL, "octo"), unlabeledEvent(CLAUDE_LABEL, "octo")]);
  assert.deepEqual(byPerson.addedLabels, []);
  // A notice, so the stalled PR shows on the run, not only in its log.
  assert.ok(
    byPerson.logs.some((line) => {
      return line.startsWith("notice: PR #7") && line.includes("Copilot couldn't review") &&
        line.includes(`@octo took ${CLAUDE_LABEL} off`) && line.includes("by hand");
    }),
    byPerson.logs.join("\n")
  );

  const byWorkflow = await evaluate(pr, [unlabeledEvent(CLAUDE_LABEL, "github-actions[bot]")]);
  assert.equal(byWorkflow.addedLabels.length, 1);
  assert.ok(!byWorkflow.logs.some((line) => line.includes("took")), byWorkflow.logs.join("\n"));
  // Added again by a person since: the latest change counts.
  const readded = await evaluate(pr, [unlabeledEvent(CLAUDE_LABEL, "octo"), labeledEvent(CLAUDE_LABEL, "octo")]);
  assert.equal(readded.addedLabels.length, 1);
});

test("without the PAT, says to add review:claude by hand instead of adding it with GITHUB_TOKEN", async () => {
  const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED }), [], { pat: false });

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), logs.join("\n"));
});

test("a failure to add review:claude is a warning on a PR event, never a failed check", async () => {
  const { logs } = await evaluate(readyPr({ copilotReviews: DECLINED }), [], {
    addLabelError: Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 })
  });

  assert.ok(logs.some((line) => line.startsWith(`warning: Couldn't add ${CLAUDE_LABEL} to PR #7`)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed:")), logs.join("\n"));
});

test("doesn't call in Claude for a draft or a PR whose review loop is exhausted", async () => {
  const draft = await evaluate(readyPr({ copilotReviews: DECLINED, isDraft: true }));
  assert.deepEqual(draft.addedLabels, []);
  const exhausted = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty("three"), { oid: HEAD, note: true }) }));
  assert.deepEqual(exhausted.addedLabels, []);
});

test("doesn't call in Claude for Dependabot's PR, which Claude Review never reviews", async () => {
  for (const login of ["dependabot", "dependabot[bot]"]) {
    const { addedLabels, logs } = await evaluate(readyPr({ copilotReviews: DECLINED, author: { login } }));
    assert.deepEqual(addedLabels, [], login);
    // A notice: no review of this head is coming, so the owner reviews and merges it.
    assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), logs.join("\n"));
  }
});

test("doesn't count Copilot's quota notes toward the review cap", async () => {
  const reviews = copilotReviewsOf("one", { oid: "two", note: true }, { oid: "three", note: true });
  const { merges } = await evaluate(readyPr({ copilotReviews: reviews }));

  assert.deepEqual(merges, []);
});

test("merges on Claude's review of the head when Copilot only posted its quota note", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf({ oid: HEAD, note: true }),
    claudeReviews: claudeReviewsOf(HEAD),
    labels: labelled(CLAUDE_LABEL)
  });
  const { merges } = await evaluate(pr);

  assert.equal(merges.length, 1);
});

// ── Ask Copilot once per PR, then fall back to Claude ──
// PR Auto-Merge asks for Copilot's review of a PR's first reviewable head once,
// records the ask in a PR comment, and reads back whether the request registered.
// A request that fails or doesn't register, or is answered with the quota note,
// brings review:claude in at once; a record 30 seconds old with nothing pending
// does the same. Copilot isn't asked again for the PR.
const COPILOT_PENDING = {
  totalCount: 1,
  nodes: [{ requestedReviewer: { __typename: "Bot", login: "copilot-pull-request-reviewer" } }]
};
const COPILOT_ASKED_MARKER = "<!-- pr-automerge:copilot-asked -->";
const LABEL_FOR_CLAUDE = [{ owner: OWNER, repo: "demo", issue_number: 7, labels: ["review:claude"] }];

// The record that Copilot was asked, as the comments query reports it: posted by login, ageSeconds ago.
function askedBy(login, ageSeconds, body = "PR Auto-Merge asked Copilot to review this PR.\n\n" + COPILOT_ASKED_MARKER) {
  return { author: login === null ? null : { login }, body, createdAt: new Date(Date.now() - ageSeconds * 1000).toISOString() };
}

function commentsOf(...nodes) {
  return { totalCount: nodes.length, nodes };
}

// Copilot can't review the PR: it was asked long ago and nothing is pending (copilotGone), so review:claude stands
// and Claude's reviews count. Spread into a readyPr() that needs the label to stay.
const COPILOT_GONE = () => ({ comments: commentsOf(askedBy(ACTIONS, 3600)) });

// A head Copilot hasn't reviewed (it reviewed an earlier commit only), whose checks passed.
const unreviewed = { copilotReviews: copilotReviewsOf("one") };
// Claude's review of the head, with review:claude on and no quota note from Copilot.
const claudeOnly = () => ({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(HEAD), labels: labelled(CLAUDE_LABEL), quotaNotes: false });
const noAsk = ({ asked, requests }, scenario) => {
  assert.deepEqual(asked, [], `${scenario}: no record comment`);
  assert.deepEqual(requests, [], `${scenario}: no Copilot request`);
};

test("asks Copilot once for an unreviewed head: a record comment from GITHUB_TOKEN, then one request from the PAT, then a read-back", async () => {
  const result = await evaluate(readyPr(unreviewed));

  assert.equal(result.asked.length, 1);
  assert.equal(result.asked[0].owner, OWNER);
  assert.equal(result.asked[0].repo, "demo");
  assert.equal(result.asked[0].issue_number, 7);
  assert.ok(result.asked[0].body.includes(COPILOT_ASKED_MARKER), result.asked[0].body);
  assert.equal(result.requests.length, 1);
  assert.match(result.requests[0].query, /requestReviewsByLogin/);
  assert.match(result.requests[0].query, /copilot-pull-request-reviewer\[bot\]/);
  assert.match(result.requests[0].query, /union:\s*true/);
  assert.equal(result.requests[0].variables.pullRequestId, PR_NODE_ID);
  assert.ok(result.calls.some(({ client, call }) => client === "token" && call === "issues.createComment"), JSON.stringify(result.calls));
  assert.ok(result.calls.some(({ client, call }) => client === "pat" && call === "graphql"), JSON.stringify(result.calls));
  // The record is written before the request, so a crash between them can't make a second ask; the read-back follows.
  const record = result.order.indexOf("record");
  const request = result.order.indexOf("request");
  assert.ok(record !== -1 && record < request, result.order.join(","));
  assert.ok(result.order.indexOf("read-back") > request, result.order.join(","));
});

test("adds review:claude in the same run when the request reads back as dropped, without waiting 30 seconds", async () => {
  const { merges, addedLabels, logs, requests } = await evaluate(readyPr(unreviewed));

  assert.equal(requests.length, 1);
  assert.deepEqual(merges, []);
  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.ok(logs.some((line) => line.includes("didn't register")), logs.join("\n"));
  assert.ok(logs.some((line) => line.includes(`added ${CLAUDE_LABEL} to PR #7`) && line.includes("a request that didn't register")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("no review and no request pending")), "the old wording is gone");
});

test("keeps waiting when the request registers: no label, no merge, no second request", async () => {
  const { merges, addedLabels, requests, asked, logs } = await evaluate(readyPr(unreviewed), [], { copilotRequest: "registers" });

  assert.deepEqual(addedLabels, []);
  assert.deepEqual(merges, []);
  assert.equal(requests.length, 1);
  assert.equal(asked.length, 1);
  assert.ok(logs.some((line) => line.includes("registered")), logs.join("\n"));
});

test("adds review:claude when Copilot answers the request with its quota note", async () => {
  const { addedLabels, requests, merges } = await evaluate(readyPr(unreviewed), [], { copilotRequest: "quota-note" });

  assert.equal(requests.length, 1);
  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.deepEqual(merges, []);
});

test("reads the request back until it registers, within the window", async () => {
  const { addedLabels, merges, requests, order } = await evaluate(readyPr(unreviewed), [], {
    copilotRequest: "registers",
    registersAfterReads: 2,
    askWaitMs: 2000,
    askPollMs: 5
  });

  assert.deepEqual(addedLabels, []);
  assert.deepEqual(merges, []);
  assert.equal(requests.length, 1);
  assert.ok(order.filter((step) => step === "read-back").length >= 3, order.join(","));
});

test("reads a dropped request back for the whole window before calling in Claude", async () => {
  const started = Date.now();
  const { addedLabels, order } = await evaluate(readyPr(unreviewed), [], { askWaitMs: 80, askPollMs: 10 });

  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.ok(Date.now() - started >= 60, `the run took ${Date.now() - started} ms`);
  assert.ok(order.filter((step) => step === "read-back").length >= 2, order.join(","));
});

test("adds review:claude only after the rest of the settle window when the request fails", async () => {
  const started = Date.now();
  const { addedLabels, requests, logs } = await evaluate(readyPr(unreviewed), [], {
    copilotRequest: Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 }),
    askWaitMs: 300,
    askPollMs: 100
  });

  assert.equal(requests.length, 1);
  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("Resource not accessible")), logs.join("\n"));
  assert.ok(Date.now() - started >= 250, `the run took ${Date.now() - started} ms`);
  // The cap: the wait is COPILOT_ASK_WAIT_MS, not the 30-second window, so a run without the cap would take 30 s.
  assert.ok(Date.now() - started < 5000, `the run took ${Date.now() - started} ms`);
});

// The other two ways askCopilotOnce returns true without a registered request: the read-back errors, or the head moved
// under it. Each leaves the record at least COPILOT_ASK_SETTLE_MS old before review:claude is added, as the failed
// request does, or Claude Review would skip a record younger than that and PR Auto-Merge would strip the label.
for (const [name, options] of [
  ["the read-back errors", { readBackErrors: 1 }],
  // "moved" is an ordinary commit on top of the head, so the caller's merge checks accept it.
  ["the head moved under the read-back", { readBackHeadRefOid: "moved", commits: graph({ moved: { parents: [HEAD], files: { app: "app3", lib: "lib0" } } }) }]
]) {
  test(`adds review:claude only once the record has settled when ${name}`, async () => {
    mock.timers.enable({ apis: ["Date", "setTimeout"], now: Date.parse("2026-01-02T00:00:00Z") });
    let result;
    let finishedAt;
    try {
      result = await underClock(evaluate(readyPr(unreviewed), [], { askWaitMs: 30 * 1000, askPollMs: 5000, ...options }));
      finishedAt = Date.now();
    } finally {
      mock.timers.reset();
    }
    assert.equal(result.requests.length, 1);
    assert.equal(result.askedAt.length, 1);
    // Claude is called in (a moved head that failed the merge checks would add nothing, and the loop below would check nothing).
    assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE, result.logs.join("\n"));
    assert.equal(result.addedLabelAt.length, 1);
    // askCopilotOnce held the run until the record was 30 seconds old.
    assert.ok(finishedAt - result.askedAt[0] >= 30 * 1000, `the run ended ${(finishedAt - result.askedAt[0]) / 1000} s after the record`);
    // And no longer: the wait is what is left of the window, not a flat 30 s on top of the time already spent (a second of slack). The bound
    // holds on this mocked clock, where every read takes no time; it catches a flat extra 30 s, and is no real-time guarantee.
    assert.ok(finishedAt - result.askedAt[0] <= 30 * 1000 + 1000, `the run ended ${(finishedAt - result.askedAt[0]) / 1000} s after the record`);
    for (const labelAt of result.addedLabelAt) {
      assert.ok(labelAt - result.askedAt[0] >= 30 * 1000, `review:claude was added ${(labelAt - result.askedAt[0]) / 1000} s after the record`);
    }
  });
}

// A read-back that finds no PR counts as a head that moved: the record still settles, but the caller reads the PR again, finds
// it gone and adds nothing. This pins that guard (`!seen`), not a state GitHub is known to return: a lookup of a deleted PR
// normally throws, which takes the read-back-error path above.
test("holds a read-back that finds no PR until the record has settled, and calls in no Claude", async () => {
  mock.timers.enable({ apis: ["Date", "setTimeout"], now: Date.parse("2026-01-02T00:00:00Z") });
  let result;
  let finishedAt;
  try {
    result = await underClock(evaluate(readyPr(unreviewed), [], { readBackMissing: true, askWaitMs: 30 * 1000, askPollMs: 5000 }));
    finishedAt = Date.now();
  } finally {
    mock.timers.reset();
  }
  assert.equal(result.requests.length, 1);
  assert.deepEqual(result.addedLabels, [], result.logs.join("\n"));
  // The null took the head-moved path (nothing registered), not the catch: a TypeError on it would log the warning instead.
  assert.ok(result.logs.some((line) => line.includes("didn't register")), result.logs.join("\n"));
  assert.ok(!result.logs.some((line) => line.includes("back after requesting Copilot's review")), result.logs.join("\n"));
  // And the caller, reading the PR again, found it gone.
  assert.ok(result.logs.some((line) => line.includes("not an open, non-draft, same-repo PR into main")), result.logs.join("\n"));
  assert.ok(finishedAt - result.askedAt[0] >= 30 * 1000, `the run ended ${(finishedAt - result.askedAt[0]) / 1000} s after the record`);
  assert.ok(finishedAt - result.askedAt[0] <= 30 * 1000 + 1000, `the run ended ${(finishedAt - result.askedAt[0]) / 1000} s after the record`);
});

test("a registered request needs no settle wait: the run ends as soon as the read-back sees it", async () => {
  mock.timers.enable({ apis: ["Date", "setTimeout"], now: Date.parse("2026-01-02T00:00:00Z") });
  let result;
  let finishedAt;
  try {
    result = await underClock(evaluate(readyPr(unreviewed), [], { copilotRequest: "registers", askWaitMs: 30 * 1000, askPollMs: 5000 }));
    finishedAt = Date.now();
  } finally {
    mock.timers.reset();
  }
  assert.equal(result.requests.length, 1);
  assert.ok(finishedAt - result.askedAt[0] < 30 * 1000, `the run ended ${(finishedAt - result.askedAt[0]) / 1000} s after the record`);
});

// Claude Review's gate (the Python in claude-review.yml's "Skip while Copilot can
// review" step), run against a stub `gh` that serves one PR whose only comment is
// the ask record, written `ageSeconds` ago. Returns the step's can_review output.
function claudeReviewGate(ageSeconds) {
  const lines = readFileSync(new URL("../../workflows/claude-review.yml", import.meta.url), "utf8").split("\n");
  const open = lines.findIndex((line) => line.includes("python3 -I - <<'PY'"));
  assert.notEqual(open, -1, "claude-review.yml has no gate heredoc");
  const close = lines.findIndex((line, index) => index > open && line.trim() === "PY");
  const body = lines.slice(open + 1, close);
  const indent = Math.min(...body.filter((line) => line.trim() !== "").map((line) => line.search(/\S/)));
  const script = body.map((line) => line.slice(indent)).join("\n");

  const dir = mkdtempSync(join(tmpdir(), "claude-gate-"));
  try {
    const created = new Date(Date.now() - ageSeconds * 1000).toISOString();
    const comment = JSON.stringify({ body: COPILOT_ASKED_MARKER, user: { login: "github-actions[bot]" }, created_at: created });
    writeFileSync(join(dir, "gh"), [
      "#!/bin/sh",
      'case "$2" in',
      '  */pulls/7) echo \'{"head":{"sha":"abc123"}}\' ;;',
      "  */pulls/7/reviews) echo '[[]]' ;;",
      '  */pulls/7/requested_reviewers) echo \'{"users":[]}\' ;;',
      `  */issues/7/comments) echo '[[${comment}]]' ;;`,
      "  *) echo \"unexpected $2\" >&2; exit 1 ;;",
      "esac"
    ].join("\n"));
    chmodSync(join(dir, "gh"), 0o755);
    const output = join(dir, "output");
    writeFileSync(output, "");
    const done = spawnSync("python3", ["-I", "-"], {
      input: script,
      encoding: "utf8",
      env: { PATH: `${dir}:${process.env.PATH}`, REPOSITORY: `${OWNER}/demo`, PR_NUMBER: "7", HEAD_SHA: HEAD, GITHUB_OUTPUT: output }
    });
    assert.equal(done.status, 0, done.stderr);
    return readFileSync(output, "utf8").trim();
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

// Runs a promise under mock timers, ticking one second at a time once the run is waiting.
async function underClock(promise) {
  let finished = false;
  let failure;
  let value;
  promise.then((result) => { finished = true; value = result; }, (error) => { finished = true; failure = error; });
  for (let seconds = 0; !finished && seconds < 300; seconds++) {
    await new Promise((resolve) => setImmediate(resolve));
    if (!finished) {
      mock.timers.tick(1000);
    }
  }
  assert.ok(finished, "the run never finished within 300 simulated seconds");
  if (failure) {
    throw failure;
  }
  return value;
}

test("a failed request after a slow record write holds review:claude until the persisted record has settled for every workflow", async () => {
  mock.timers.enable({ apis: ["Date", "setTimeout"], now: Date.parse("2026-01-02T00:00:00Z") });
  let result;
  let recordAgeAtLabel;
  let freshRun;
  try {
    // The real 30-second settle window, and a record that takes 5 seconds to persist.
    result = await underClock(evaluate(readyPr(unreviewed), [], {
      copilotRequest: Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 }),
      askCommentDelayMs: 5000,
      askWaitMs: 30 * 1000,
      askPollMs: 5000
    }));
    assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE);
    assert.equal(result.askedAt.length, 1);

    // The label lands only once the record workflows read is 30 seconds old.
    recordAgeAtLabel = (result.addedLabelAt[0] - result.askedAt[0]) / 1000;
    assert.ok(recordAgeAtLabel >= 30, `the record was ${recordAgeAtLabel} seconds old when review:claude was added`);

    // A fresh PR Auto-Merge run (no copilotAskedHere flag) reads the persisted
    // record at the moment the label was added, and keeps the label.
    mock.timers.setTime(result.addedLabelAt[0]);
    freshRun = await underClock(evaluate(
      readyPr({ ...unreviewed, labels: labelled(CLAUDE_LABEL), comments: commentsOf(askedBy(ACTIONS, recordAgeAtLabel)) })
    ));
  } finally {
    mock.timers.reset();
  }
  assert.deepEqual(freshRun.removedLabels, [], "PR Auto-Merge took review:claude off");
  assert.deepEqual(freshRun.asked, [], "a fresh run asked again");

  // Claude Review's gate reads the same record at the same age and lets Claude review.
  assert.equal(claudeReviewGate(recordAgeAtLabel), "can_review=false");
  // The same gate holds Claude back for a record 25 seconds old (what the old code allowed here).
  assert.equal(claudeReviewGate(25), "can_review=true");
});

test("makes no request and adds no label when the record comment can't be posted", async () => {
  const { addedLabels, requests, merges, logs } = await evaluate(readyPr(unreviewed), [], {
    askCommentError: Object.assign(new Error("Resource not accessible by integration"), { status: 403 })
  });

  assert.deepEqual(requests, []);
  assert.deepEqual(addedLabels, []);
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("Resource not accessible")), logs.join("\n"));
});

test("a record 31 seconds old with nothing pending adds review:claude with no ask, and one 29 seconds old waits", async () => {
  const settled = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(ACTIONS, 31)) }));
  noAsk(settled, "a settled record");
  assert.deepEqual(settled.addedLabels, LABEL_FOR_CLAUDE);

  const fresh = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(ACTIONS, 29)) }));
  noAsk(fresh, "a record 29 seconds old");
  assert.deepEqual(fresh.addedLabels, []);
  assert.ok(fresh.logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), fresh.logs.join("\n"));
});

test("a record with Copilot's request pending keeps waiting however old it is", async () => {
  const result = await evaluate(readyPr({ ...unreviewed, reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) }));

  noAsk(result, "a pending request");
  assert.deepEqual(result.addedLabels, []);
  assert.deepEqual(result.merges, []);
});

test("the settle time is 30 seconds, and the 5-minute grace and its timeline query are gone", () => {
  const source = readFileSync(WORKFLOW, "utf8");

  assert.match(source, /const COPILOT_ASK_SETTLE_MS = 30 \* 1000;/);
  assert.match(source, /const COPILOT_ASKED_MARKER = "<!-- pr-automerge:copilot-asked -->";/);
  assert.ok(!/COPILOT_GRACE_MS/.test(source), "COPILOT_GRACE_MS is gone");
  assert.ok(!/\bgraceState\b/.test(source), "graceState is gone");
  assert.ok(!/reviewableEvents|READY_FOR_REVIEW_EVENT/.test(source), "the reviewable-events query is gone");
  assert.ok(!/5-minute grace/.test(source), "the 5-minute grace wording is gone");
});

// Many events start a run for one PR within seconds, and the workflow has no
// concurrency group, so two runs can both read "no record", both post one and
// both request. Each run re-reads the comments after posting its record and
// only the run whose record is listed first makes the request.
test("doesn't request Copilot's review when a second run's record is earlier than its own", async () => {
  const { asked, requests, addedLabels, merges, order } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: -50 });

  assert.equal(asked.length, 1, "it still posts its record: the read before it showed none");
  assert.deepEqual(requests, [], "the earlier run makes the request");
  assert.deepEqual(addedLabels, [], "the earlier run reads the request back and calls in Claude");
  assert.deepEqual(merges, []);
  assert.ok(!order.includes("request"), order.join(","));
});

test("requests Copilot's review once when a second run's record is later than its own", async () => {
  const { asked, requests, addedLabels } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: 50 });

  assert.equal(asked.length, 1);
  assert.equal(requests.length, 1);
  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
});

test("re-reads the PR after posting its record and before it requests", async () => {
  const { order } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: 50 });
  const record = order.indexOf("record");
  const request = order.indexOf("request");
  const reRead = order.indexOf("re-read");

  assert.ok(record !== -1 && request !== -1, order.join(","));
  assert.ok(reRead > record && reRead < request, order.join(","));
});

test("an earlier record from someone else doesn't make the run stand down: only github-actions' and the owner's records count", async () => {
  const { asked, requests } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: -50, rivalLogin: "stranger" });

  assert.equal(asked.length, 1);
  assert.equal(requests.length, 1);
});

test("an earlier record from the owner makes the run stand down too", async () => {
  const { requests, addedLabels } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: -50, rivalLogin: OWNER });

  assert.deepEqual(requests, []);
  assert.deepEqual(addedLabels, []);
});

test("the losing run in a sweep asks nothing more of Copilot and its second pass over the PR adds no request", async () => {
  const { asked, requests } = await evaluate(readyPr(unreviewed), [], { push: true, openPrs: [7, 7], rivalOffsetMs: -50 });

  assert.equal(asked.length, 1);
  assert.deepEqual(requests, []);
});

test("retries the re-read when its own record doesn't show yet and requests once it does", async () => {
  const { requests, order } = await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 1 });

  assert.equal(requests.length, 1);
  assert.equal(order.filter((step) => step === "re-read").length, 2, order.join(","));
});

test("retries the re-read when it throws and requests once a read works", async () => {
  const { requests, order } = await evaluate(readyPr(unreviewed), [], { reReadErrors: 1 });

  assert.equal(requests.length, 1);
  assert.equal(order.filter((step) => step === "re-read").length, 2, order.join(","));
});

// A record that never shows doesn't leave the request unmade. A repeat
// request with union: true is idempotent, so the worst case is a second request, never a second review.
test("requests anyway when its own record never shows in the re-reads, and warns that it does", async () => {
  const { asked, requests, order, logs } = await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 3 });

  assert.equal(asked.length, 1, "the record stays");
  assert.equal(requests.length, 1, "one request, made anyway");
  assert.equal(order.filter((step) => step === "re-read").length, 3, order.join(","));
  assert.ok(
    logs.some((line) => line.startsWith("warning: ") && /Couldn't find this run's record of the ask/.test(line) && /anyway/.test(line)),
    logs.join("\n")
  );
  assert.ok(!logs.some((line) => /so it wasn't made/.test(line)), logs.join("\n"));
});

test("requests anyway when every re-read throws a plain error, and warns that it does", async () => {
  const { asked, requests, order, logs } = await evaluate(readyPr(unreviewed), [], { reReadErrors: 3 });

  assert.equal(asked.length, 1, "the record stays");
  assert.equal(requests.length, 1, "one request, made anyway");
  assert.equal(order.filter((step) => step === "re-read").length, 3, order.join(","));
  assert.ok(
    logs.some((line) => line.startsWith("warning: ") && /Couldn't re-read PR #7 after recording the ask/.test(line) && /anyway/.test(line)),
    logs.join("\n")
  );
  assert.ok(!logs.some((line) => /so it wasn't made/.test(line)), logs.join("\n"));
});

test("a read-back that throws after the request doesn't fail the run: the request is taken as made and Claude is called in", async () => {
  const { requests, addedLabels, logs, order } = await evaluate(readyPr(unreviewed), [], { reReadErrors: 3, readBackErrors: 1 });

  assert.equal(requests.length, 1);
  assert.equal(order.filter((step) => step === "re-read").length, 3, order.join(","));
  assert.ok(order.includes("read-back"), order.join(","));
  assert.ok(logs.some((line) => line.startsWith("warning: ") && /back after requesting Copilot's review/.test(line)), logs.join("\n"));
  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
});

test("a sweep whose read-back fails with an error that ends the run rethrows it", async () => {
  await assert.rejects(
    () => evaluate(readyPr(unreviewed), [], { push: true, readBackErrors: 1, readBackError: Object.assign(new Error("Rate limited"), { status: 429 }) }),
    (error) => {
      assert.equal(error.status, 429);
      assert.equal(error.observed.requests.length, 1);
      return true;
    }
  );
});

test("a run that requests anyway makes the request after its last re-read", async () => {
  const { requests, order } = await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 3 });

  assert.equal(requests.length, 1);
  assert.ok(order.indexOf("request") > order.lastIndexOf("re-read"), order.join(","));
});

test("a sweep requests anyway when its own record never shows in the re-reads", async () => {
  const { requests } = await evaluate(readyPr(unreviewed), [], { push: true, ownRecordHiddenReads: 3 });

  assert.equal(requests.length, 1);
});

// An error that ends a run: a 429 (rate limit) or a 401 (bad token).
const endsRunWith = (status) => Object.assign(new Error(status === 429 ? "Rate limited" : "Bad credentials"), { status });

for (const status of [429, 401]) {
  test(`a sweep whose re-read fails with a ${status} ends the run at once: no retry and no request`, async () => {
    await assert.rejects(
      () => evaluate(readyPr(unreviewed), [], { push: true, reReadErrors: 3, reReadError: endsRunWith(status) }),
      (error) => {
        assert.equal(error.status, status);
        assert.deepEqual(error.observed.requests, []);
        assert.equal(error.observed.order.filter((step) => step === "re-read").length, 1, error.observed.order.join(","));
        return true;
      }
    );
  });

  test(`a PR event whose re-read fails with a ${status} doesn't retry it, makes no request and warns`, async () => {
    const { asked, requests, order, logs } = await evaluate(readyPr(unreviewed), [], { reReadErrors: 3, reReadError: endsRunWith(status) });

    assert.equal(asked.length, 1, "the record stays");
    assert.deepEqual(requests, []);
    assert.equal(order.filter((step) => step === "re-read").length, 1, order.join(","));
    assert.ok(logs.some((line) => /Couldn't re-read PR #7 after recording the ask/.test(line)), logs.join("\n"));
  });
}

test("finds its own record by its id: another run's visible record doesn't stand in for a hidden one, so it requests anyway", async () => {
  const hidden = await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 3, rivalOffsetMs: 50 });

  assert.equal(hidden.requests.length, 1);
  assert.equal(hidden.order.filter((step) => step === "re-read").length, 3, hidden.order.join(","));
  assert.ok(hidden.logs.some((line) => /Couldn't find this run's record of the ask/.test(line) && /anyway/.test(line)), hidden.logs.join("\n"));

  const lagging = await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 1, rivalOffsetMs: 50 });

  assert.equal(lagging.requests.length, 1, "its own record shows on the second read and is listed first");
  assert.ok(!lagging.logs.some((line) => /anyway/.test(line)), "no warning when the record shows");
});

test("a run whose own record shows listed after another run's still stands down, with no request and no warning", async () => {
  const { requests, logs } = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: -50 });

  assert.deepEqual(requests, []);
  assert.ok(!logs.some((line) => /anyway/.test(line)), logs.join("\n"));
});

test("the record listed first wins whatever the createdAt says, and a tie goes to the one listed first", async () => {
  const tieRivalFirst = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: 0, rivalFirst: true });
  const tieOwnFirst = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: 0, rivalFirst: false });
  const rivalListedFirstButStamped = await evaluate(readyPr(unreviewed), [], { rivalOffsetMs: 50, rivalFirst: true });

  assert.deepEqual(tieRivalFirst.requests, []);
  assert.equal(tieOwnFirst.requests.length, 1);
  assert.deepEqual(rivalListedFirstButStamped.requests, [], "listed first, stamped later: GitHub's order decides, as it does for every run");
});

test("pauses between the re-reads", async () => {
  const started = Date.now();
  await evaluate(readyPr(unreviewed), [], { ownRecordHiddenReads: 3, askRereadMs: 40 });

  assert.ok(Date.now() - started >= 70, "two pauses of 40 ms");
});

test("asks for the PR's last 100 comments with their author, body and time, and not the reviewable events", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.length > 0);
  assert.ok(
    queries.every((query) => /\bcomments\(last: 100\)\s*\{\s*totalCount\s+nodes\s*\{[^}]*author\s*\{\s*login\s*\}[^}]*\bbody\b[^}]*\bcreatedAt\b/.test(query)),
    queries.join("\n")
  );
  assert.ok(queries.every((query) => !/reviewableEvents|READY_FOR_REVIEW_EVENT/.test(query)), queries.join("\n"));
});

// A head Copilot answered, or that Claude must call in, never gets a second ask.
test("doesn't ask when Copilot's quota note is on the head, and adds review:claude", async () => {
  const result = await evaluate(readyPr({ copilotReviews: DECLINED }));

  noAsk(result, "a quota note");
  assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE);
});

test("doesn't ask when Copilot has really reviewed the head", async () => {
  const result = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(HEAD) }));

  noAsk(result, "a Copilot review of the head");
  assert.equal(result.merges.length, 1);
});

test("doesn't ask when Copilot's request is already pending (the ruleset's own), and waits", async () => {
  const result = await evaluate(readyPr({ ...unreviewed, reviewRequests: COPILOT_PENDING }));

  noAsk(result, "a pending request");
  assert.deepEqual(result.addedLabels, []);
});

test("doesn't ask Copilot again for a later head: it goes to review:claude with no comment or request", async () => {
  // The record is two hours old, written for an earlier head; this head has no Copilot review and no request.
  const result = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(ACTIONS, 7200)) }));

  noAsk(result, "a later head");
  assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE);
});

test("doesn't ask for a later head either when Claude already reviewed an earlier one", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one"),
    claudeReviews: claudeReviewsOf("one"),
    labels: labelled(CLAUDE_LABEL),
    comments: commentsOf(askedBy(ACTIONS, 7200)),
    quotaNotes: false
  });
  const result = await evaluate(pr);

  noAsk(result, "a later head with the label on");
  assert.deepEqual(result.addedLabels, []);
  assert.deepEqual(result.merges, []);
});

test("waits for a later head's pending request, and still doesn't ask", async () => {
  const result = await evaluate(readyPr({ ...unreviewed, reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 7200)) }));

  noAsk(result, "a later head with a request pending");
  assert.deepEqual(result.addedLabels, []);
});

test("a second sweep over the same PR asks nothing more, whether the first request registered or was dropped", async () => {
  for (const copilotRequest of ["registers", "drops"]) {
    const { asked, requests, addedLabels } = await evaluate(readyPr(unreviewed), [], { push: true, openPrs: [7, 7], copilotRequest });

    assert.equal(asked.length, 1, copilotRequest);
    assert.equal(requests.length, 1, copilotRequest);
    assert.ok(addedLabels.length <= 1, copilotRequest);
  }
});

// An exhausted loop with an unreviewed head asks (#125, Mal's W1 on #142); one whose head a review covers doesn't.
test("doesn't ask for a draft, a cross-repository PR, one with auto-merge armed, a reviewed head at an exhausted loop or one a clean merge covers", async () => {
  const cases = {
    draft: readyPr({ ...unreviewed, isDraft: true }),
    "cross-repository": readyPr({ ...unreviewed, isCrossRepository: true }),
    "auto-merge armed": readyPr({ ...unreviewed, autoMergeRequest: { enabledAt: "2026-01-01T00:00:00Z" } }),
    "a reviewed head at an exhausted review loop": readyPr({ copilotReviews: exhaustedReviewed() }),
    "covered by a clean merge": mergedPr("merge1")
  };
  for (const [name, pr] of Object.entries(cases)) {
    noAsk(await evaluate(pr), name);
  }
});

// Claude's review counts at the gate once Copilot can't review the head.
test("counts Claude's review of the head under a record 31 seconds old with nothing pending, and merges", async () => {
  const result = await evaluate(readyPr({ ...claudeOnly(), comments: commentsOf(askedBy(ACTIONS, 31)) }));

  noAsk(result, "a settled record");
  assert.equal(result.merges.length, 1);
});

test("counts Claude's review of the head in the run that asked, when the request reads back as dropped", async () => {
  const result = await evaluate(readyPr(claudeOnly()));

  assert.equal(result.requests.length, 1);
  assert.equal(result.merges.length, 1);
});

test("doesn't count Claude's review of the head when the request the run just made registered", async () => {
  const result = await evaluate(readyPr(claudeOnly()), [], { copilotRequest: "registers" });

  assert.equal(result.requests.length, 1);
  assert.deepEqual(result.merges, []);
});

test("doesn't count Claude's review of the head under a record 29 seconds old, a pending request or an unread record", async () => {
  const manyComments = { totalCount: 150, nodes: Array.from({ length: 100 }, () => askedBy("someone", 3600, "Looks good.")) };
  const cases = {
    "a record 29 seconds old": { comments: commentsOf(askedBy(ACTIONS, 29)) },
    "a pending request": { comments: commentsOf(askedBy(ACTIONS, 3600)), reviewRequests: COPILOT_PENDING },
    "comments that weren't read": { comments: undefined },
    "more comments than one page, the record not among them": { comments: manyComments }
  };
  for (const [name, overrides] of Object.entries(cases)) {
    const result = await evaluate(readyPr({ ...claudeOnly(), ...overrides }));

    assert.deepEqual(result.merges, [], name);
    noAsk(result, name);
  }
});

test("neither asks nor adds review:claude when the record can't be read, and never infers a dropped request", async () => {
  const manyComments = { totalCount: 150, nodes: Array.from({ length: 100 }, () => askedBy("someone", 3600, "Looks good.")) };
  for (const comments of [undefined, null, manyComments]) {
    const result = await evaluate(readyPr({ ...unreviewed, comments }));

    noAsk(result, JSON.stringify(comments)?.slice(0, 40));
    assert.deepEqual(result.addedLabels, []);
    assert.deepEqual(result.merges, []);
  }
});

test("finds the record among more comments than one page when it is in the last 100", async () => {
  const nodes = [...Array.from({ length: 99 }, () => askedBy("someone", 3600, "Looks good.")), askedBy(ACTIONS, 3600)];
  const result = await evaluate(readyPr({ ...unreviewed, comments: { totalCount: 150, nodes } }));

  noAsk(result, "a record on the page");
  assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE);
});

test("trusts a record only from github-actions or the repository owner, and asks when a stranger left the marker", async () => {
  for (const login of [ACTIONS, OWNER]) {
    const result = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(login, 3600)) }));

    noAsk(result, login);
    assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE, login);
  }
  for (const author of ["stranger", "copilot-pull-request-reviewer", null]) {
    const result = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(author, 3600)) }), [], { copilotRequest: "registers" });

    assert.equal(result.requests.length, 1, String(author));
    assert.equal(result.asked.length, 1, String(author));
    assert.deepEqual(result.addedLabels, [], String(author));
  }
});

test("ignores a comment by github-actions that lacks the marker", async () => {
  const result = await evaluate(readyPr({ ...unreviewed, comments: commentsOf(askedBy(ACTIONS, 3600, "PR Auto-Merge asked Copilot.")) }), [], { copilotRequest: "registers" });

  assert.equal(result.requests.length, 1);
});

test("a labelled head with no CI check and a settled record merges on Claude's review", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const headRef = checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
  const result = await evaluate(readyPr({ ...claudeOnly(), headRef, comments: commentsOf(askedBy(ACTIONS, 31)) }), [], { push: true, requiredChecks: [] });

  assert.equal(result.merges.length, 1);
  assert.ok(!result.logs.some((line) => line.includes("no CI check")), result.logs.join("\n"));
});

// The rest of the Claude flow is unchanged after the ask.
test("doesn't take Claude's review of an earlier commit for a review of the head", async () => {
  const result = await evaluate(readyPr({ ...claudeOnly(), claudeReviews: claudeReviewsOf("older"), comments: commentsOf(askedBy(ACTIONS, 31)) }));

  assert.deepEqual(result.merges, []);
  assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of")), result.logs.join("\n"));
});

test("exhausts the loop on Claude's dirty reviews of earlier commits once Copilot is gone, quota notes or not", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("d d d"), comments: commentsOf(askedBy(ACTIONS, 31)) });
  const result = await evaluate(pr);

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("doesn't exhaust the loop on Claude's clean reviews of earlier commits; the third reaches its cap, which holds the merge (#100)", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("c c"), comments: commentsOf(askedBy(ACTIONS, 31)) });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);

  const third = await evaluate(readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("c c c"), comments: commentsOf(askedBy(ACTIONS, 31)) }));
  assert.deepEqual(third.exhaustionPosts, []);
  assert.deepEqual(third.merges, []);
  assert.deepEqual(third.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
});

test("doesn't count Claude's reviews of earlier commits while Copilot's request is pending and they carry no quota note", async () => {
  const pr = readyPr({
    ...claudeOnly(),
    claudeReviews: claudeRounds("d d d"),
    reviewRequests: COPILOT_PENDING,
    comments: commentsOf(askedBy(ACTIONS, 3600))
  });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("counts Claude's dirty reviews of earlier commits that carry Copilot's quota note even while a request is pending", async () => {
  // Three dirty rounds exhaust the loop, which holds the head no review covers for Copilot's pending review (#125):
  // only if the notes' commits count; otherwise the head waits as any unreviewed head does.
  const notes = ["one", "two", "three"].map((oid) => ({ oid, note: true }));
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(...notes),
    reviewRequests: COPILOT_PENDING,
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty("three")),
    labels: labelled(CLAUDE_LABEL),
    quotaNotes: false
  });
  heldUnreviewed(await evaluate(pr), { pending: true });
});

test("fails closed when Copilot's pending request can't be seen: too many requests, or one without a reviewer", async () => {
  const manyRequests = { totalCount: 21, nodes: [] };
  const nullReviewer = { totalCount: 1, nodes: [{ requestedReviewer: null }] };
  for (const reviewRequests of [manyRequests, nullReviewer, undefined]) {
    const counted = await evaluate(readyPr({ ...claudeOnly(), reviewRequests, comments: commentsOf(askedBy(ACTIONS, 3600)) }));
    assert.deepEqual(counted.merges, [], "Claude's review of the head doesn't count");
    const called = await evaluate(readyPr({ ...unreviewed, reviewRequests, comments: commentsOf(askedBy(ACTIONS, 3600)) }));
    assert.deepEqual(called.addedLabels, [], "Claude isn't called in");
    noAsk(called, "an unreadable request list");
  }
});

test("only the Copilot bot's exact identity is Copilot's pending request, not a copilot-x user, bot or team", async () => {
  const pendingBy = (requestedReviewer) => ({ totalCount: 1, nodes: [{ requestedReviewer }] });
  const others = [
    { __typename: "User", login: "copilot-x" },
    { __typename: "User", login: "Copilot" },
    { __typename: "Bot", login: "copilot-x" },
    { __typename: "Bot", login: "copilot-x[bot]" },
    { __typename: "Bot", login: "my-copilot" },
    { __typename: "Team", slug: "copilot-team" }
  ];
  for (const other of others) {
    const called = await evaluate(readyPr({ ...unreviewed, reviewRequests: pendingBy(other), comments: commentsOf(askedBy(ACTIONS, 3600)) }));
    assert.equal(called.addedLabels.length, 1, `${JSON.stringify(other)} isn't Copilot: Claude is called in`);
  }
  // The "[bot]" suffix and the case are ignored (isCopilotBot).
  for (const login of ["copilot-pull-request-reviewer", "Copilot", "Copilot[bot]", "COPILOT"]) {
    const called = await evaluate(readyPr({ ...unreviewed, reviewRequests: pendingBy({ __typename: "Bot", login }), comments: commentsOf(askedBy(ACTIONS, 3600)) }));
    assert.deepEqual(called.addedLabels, [], `${login} is Copilot: Claude isn't called in`);
  }
});

test("asks for Copilot's pending requests with their total", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.every((query) => /reviewRequests\(first: \d+\)\s*\{\s*totalCount\s+nodes\s*\{\s*requestedReviewer\s*\{[^}]*\.\.\. on Bot \{ login \}/.test(query)), queries.join("\n"));
});

test("calls in Claude past a still-pending Copilot request when its quota note is on the head", async () => {
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: DECLINED, reviewRequests: COPILOT_PENDING }));

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude for a dropped request while a required check is still running", async () => {
  const pr = readyPr({
    ...unreviewed,
    comments: commentsOf(askedBy(ACTIONS, 3600)),
    headRef: checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Test Suite", { status: "IN_PROGRESS", conclusion: null }))
  });
  const { addedLabels, logs } = await evaluate(pr);

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), logs.join("\n"));
});

test("tells the owner about a head with no CI check even though Copilot was asked", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const headRef = checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
  const { addedLabels, logs } = await evaluate(readyPr({ ...unreviewed, headRef }), [], { push: true, requiredChecks: [] });

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("no CI check")), logs.join("\n"));
});

// A head with no check besides Claude Review's and the job's own: the unlabelled head's notice says to review and merge by hand.
const noCiHead = () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  return checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
};
const noCiNotice = (logs) => logs.find((line) => line.startsWith("notice: PR #7") && line.includes("no CI check"));

test("tells the owner to review and merge by hand for an unlabelled no-CI head whether or not Copilot left a note", async () => {
  for (const copilotReviews of [copilotReviewsOf(), copilotReviewsOf("one"), copilotReviewsOf({ oid: HEAD, note: true })]) {
    const { merges, addedLabels, logs } = await evaluate(readyPr({ copilotReviews, headRef: noCiHead() }), [], { push: true, requiredChecks: [] });

    const notice = noCiNotice(logs);
    assert.ok(notice, logs.join("\n"));
    assert.ok(NO_CI_ADVICE.test(notice), notice);
    assert.deepEqual(addedLabels, []);
    assert.deepEqual(merges, []);
  }
});

// A bot-pushed clean merge H2 (the head) needs a Claude review of its own: a review of H1 with no Copilot note covers nothing.
test("merges on Claude's review of the head when an earlier Claude review of the previous head has no Copilot note", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeReviewsOf("older", HEAD), comments: commentsOf(askedBy(ACTIONS, 31)) });
  const { merges } = await evaluate(pr);

  assert.equal(merges.length, 1);
});

test("doesn't merge a bot-pushed clean merge on Claude's review of the previous head alone when there is no Copilot note", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeReviewsOf("older"), comments: commentsOf(askedBy(ACTIONS, 31)) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of")), logs.join("\n"));
});

test("doesn't count Claude's review of the head when the quota note is on an earlier head and Copilot's request is pending", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf({ oid: "older", note: true }),
    reviewRequests: COPILOT_PENDING,
    claudeReviews: claudeReviewsOf(HEAD),
    labels: labelled(CLAUDE_LABEL),
    comments: commentsOf(askedBy(ACTIONS, 3600)),
    quotaNotes: false
  });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("still counts Copilot's own review of the head without a quota note", async () => {
  const { merges } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(HEAD) }));

  assert.equal(merges.length, 1);
});

test("counts dirty commits, not reviews, toward the exhausted state", async () => {
  const reviews = copilotReviewsOf(dirty("one"), dirty("one"), dirty("two"));
  const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: reviews }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("still waits on unresolved Copilot threads while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy(COPILOT, COPILOT, { login: OWNER, resolved: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("2 unresolved review thread(s)")), logs.join("\n"));
});

test("still waits on a person's unresolved thread while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy(OWNER)
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("treats a thread with no known author as a person's while the review loop isn't exhausted", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf("one", "two", HEAD), reviewThreads: threadsBy({ login: null }) });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("still needs green checks once the review loop is exhausted", async () => {
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), mergeStateStatus: "BLOCKED" });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("doesn't count Copilot reviews of merge commits toward the exhausted state, dirty or not", async () => {
  const reviews = copilotReviewsOf(dirty("one"), dirty("merge-main-1", { merge: true }), dirty("merge-main-2", { merge: true }));
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ copilotReviews: reviews }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("accepts a Copilot review of a merge commit at the head below the cap", async () => {
  const { merges } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf({ oid: HEAD, merge: true }) }));

  assert.equal(merges.length, 1);
});

test("exhausts the loop on three dirty non-merge commits among merges from main", async () => {
  const reviews = copilotReviewsOf(dirty("one"), { oid: "merge-main", merge: true }, dirty("two"), dirty("three"));
  heldUnreviewed(await evaluate(readyPr({ copilotReviews: reviews })));
});

test("keeps the loop exhausted through many re-reviews of one commit", async () => {
  const reviews = copilotReviewsOf(dirty("one"), dirty("two"), dirty("three"), ...Array(30).fill(dirty("three")));
  const result = await evaluate(readyPr({ copilotReviews: reviews }));
  const { queries } = result;

  heldUnreviewed(result);
  assert.ok(queries.every((query) => query.includes("reviews(last: 100,")), "Copilot reviews are fetched 100 at a time");
});

test("doesn't log an exhausted loop when it didn't change the outcome", async () => {
  const { merges, logs } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf("one", "two", HEAD) }));

  assert.equal(merges.length, 1);
  assert.ok(!logs.some((line) => line.includes("Review loop exhausted") || line.includes("Review cap")), logs.join("\n"));
});

test("merges a reviewed head once the loop is exhausted and every thread is resolved, and logs no exhaustion it didn't act on", async () => {
  const pr = readyPr({
    copilotReviews: exhaustedReviewed(),
    reviewThreads: threadsBy({ login: COPILOT, resolved: true }, { login: ACTIONS, review: "claude-1", resolved: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.ok(!logs.some((line) => line.includes("Review loop exhausted on PR #7: merging")), logs.join("\n"));
});

const CLAUDE_LABEL = "review:claude";

test("takes review:claude off a PR whose review loop is exhausted, and merges a reviewed head with the thread still open", async () => {
  const pr = exhaustedClaudeReviewed({ reviewThreads: threadsBy({ login: ACTIONS, review: "claude-3", reviewBody: CLAUDE_MARKER }) });
  const { merges, removedLabels, logs } = await evaluate(pr);

  assert.deepEqual(removedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }]);
  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.includes("removed review:claude")), logs.join("\n"));
});

test("takes review:claude off once Copilot has really reviewed the head, so it has budget", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(HEAD), labels: labelled(CLAUDE_LABEL) });
  const { removedLabels, logs } = await evaluate(pr);

  assert.deepEqual(removedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }]);
  assert.ok(logs.some((line) => line.includes("Copilot has reviewed the head")), logs.join("\n"));
});

test("leaves review:claude on when Copilot's quota note, or an earlier head's review once Copilot is gone, is all it has", async () => {
  for (const [copilotReviews, gone] of [[copilotReviewsOf({ oid: HEAD, note: true }), {}], [copilotReviewsOf("older"), COPILOT_GONE()]]) {
    const pr = readyPr({ copilotReviews, labels: labelled(CLAUDE_LABEL), quotaNotes: false, ...gone });
    const { removedLabels } = await evaluate(pr);

    assert.deepEqual(removedLabels, []);
  }
});

test("leaves review:claude on below the review cap and MAX_CLAUDE_ROUNDS", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf("one"), claudeReviews: claudeReviewsOf(HEAD), labels: labelled(CLAUDE_LABEL) });
  const { removedLabels } = await evaluate(pr);

  assert.deepEqual(removedLabels, []);
});

test("keeps review:claude on after a second round with findings, so the fix is reviewed too", async () => {
  // Claude reviewed two commits; the second left a thread, and a fix was pushed.
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf("one", "two"), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
  const { removedLabels, merges, logs } = await evaluate(pr, [claudeLabelled("2026-01-01T00:00:00Z")]);

  assert.deepEqual(removedLabels, []);
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("merges on a clean review of the head after rounds with findings: that's when reviewing is done", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf("one", HEAD), labels: labelled(CLAUDE_LABEL) });
  const { merges } = await evaluate(pr, [claudeLabelled("2026-01-01T00:00:00Z")]);

  assert.equal(merges.length, 1);
});

test("takes review:claude off once Claude's last MAX_CLAUDE_ROUNDS rounds were dirty, whoever added it; merges of main aren't rounds", async () => {
  const label = [claudeLabelled("2026-01-01T00:00:00Z")];
  const exhausted = await evaluate(exhaustedClaude(), label);

  assert.deepEqual(exhausted.removedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }]);
  assert.ok(exhausted.logs.some((line) => line.includes("removed review:claude")), exhausted.logs.join("\n"));
  // Three commits Claude reviewed, one of them a merge of main: two rounds, so not exhausted, but three paid reviews,
  // so Claude's review cap takes the label off (#100), with no exhaustion comment and no merge.
  const withMerge = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds("d n d"), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() }), label);
  assert.deepEqual(withMerge.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  assert.ok(withMerge.logs.some((line) => line.includes("Claude's review cap reached")), withMerge.logs.join("\n"));
  assert.deepEqual(withMerge.exhaustionPosts, []);
  assert.deepEqual(withMerge.merges, []);
  // Two of them: neither.
  const two = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds("d n"), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
  assert.deepEqual((await evaluate(two, label)).removedLabels, []);
});

test("takes review:claude off at an exhausted loop of Copilot's rounds alone", async () => {
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), labels: labelled(CLAUDE_LABEL) });
  const { removedLabels } = await evaluate(pr);

  assert.deepEqual(removedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }]);
});

// A label event: review:claude added at the given time.
function claudeLabelled(at) {
  return { event: "labeled", label: { name: CLAUDE_LABEL }, created_at: at, actor: { login: OWNER } };
}

test("asks for when each Claude review was submitted", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.some((query) => /claudeReviews:[\s\S]*\bsubmittedAt\b/.test(query)), queries.join("\n"));
});

for (const [scenario, overrides] of [
  ["a fork", { isCrossRepository: true }],
  ["a PR into another branch", { baseRefName: "release" }],
  ["a merged PR", { state: "MERGED" }],
  ["a closed PR", { state: "CLOSED" }]
]) {
  test(`leaves review:claude on ${scenario} with an exhausted review loop`, async () => {
    const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)), labels: labelled(CLAUDE_LABEL), ...overrides });
    const { removedLabels } = await evaluate(pr);

    assert.deepEqual(removedLabels, []);
  });
}

test("removes nothing from an exhausted loop when the PR doesn't carry review:claude", async () => {
  const { removedLabels } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)) }));

  assert.deepEqual(removedLabels, []);
});

test("still merges an exhausted loop when taking review:claude off fails, warning about it", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claudeReviewsOf(dirty(HEAD)), labels: labelled(CLAUDE_LABEL) });
  const { merges, logs } = await evaluate(pr, [], { removeLabelError: Object.assign(new Error("Resource not accessible"), { status: 403 }) });

  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.startsWith("warning: Couldn't remove review:claude")), logs.join("\n"));
});

for (const [scenario, overrides] of [
  ["a draft", { isDraft: true }],
  ["red on CI", { mergeStateStatus: "UNSTABLE" }]
]) {
  test(`takes review:claude off a PR with an exhausted review loop that's ${scenario}`, async () => {
    const pr = readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claudeReviewsOf(dirty("three")), labels: labelled(CLAUDE_LABEL), ...overrides });
    const { merges, removedLabels } = await evaluate(pr);

    assert.deepEqual(merges, []);
    assert.deepEqual(removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  });
}

test("says nothing about review:claude at an exhausted loop when it is already gone (404)", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claudeReviewsOf(dirty(HEAD)), labels: labelled(CLAUDE_LABEL) });
  const { merges, logs } = await evaluate(pr, [], { removeLabelError: Object.assign(new Error("Label does not exist"), { status: 404 }) });

  assert.equal(merges.length, 1);
  assert.ok(!logs.some((line) => line.startsWith("warning:") || line.includes("removed review:claude")), logs.join("\n"));
});

test("merges on a Claude review of the head with no threads", async () => {
  const { merges } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(HEAD) }));

  assert.equal(merges.length, 1);
});

test("waits on an unresolved Claude thread", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf(HEAD),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("waits on a Claude review of an older head", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf("older") });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("ignores a github-actions[bot] review without the marker", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf({ oid: HEAD, marked: false }) });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("doesn't count unmarked github-actions[bot] reviews toward the cap", async () => {
  const claude = claudeReviewsOf({ oid: "two", marked: false }, { oid: "three", marked: false });
  const { merges } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf("one"), claudeReviews: claude }));

  assert.deepEqual(merges, []);
});

test("counts mixed Copilot and Claude dirty rounds toward the exhausted state", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(dirty("one", { at: "2026-01-02T00:00:00Z" }), dirty("two", { at: "2026-01-02T00:01:00Z" })),
    claudeReviews: claudeReviewsOf(dirty("three", { at: "2026-01-02T00:02:00Z" }))
  });
  heldUnreviewed(await evaluate(pr));
});

test("counts a commit both reviewers reviewed as one round", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claudeReviewsOf(dirty("two")) });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("doesn't count Claude reviews of merge commits toward the exhausted state", async () => {
  const claude = claudeReviewsOf({ oid: "merge-main", merge: true, threads: 1 });
  const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claude }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("still waits on unresolved Copilot and Claude threads while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one", "two"),
    claudeReviews: claudeReviewsOf(HEAD),
    reviewThreads: threadsBy(COPILOT, { login: ACTIONS, review: "claude-1" }, { login: ACTIONS, review: "claude-1" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("3 unresolved review thread(s)")), logs.join("\n"));
});

test("still waits on an unresolved Claude thread while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one", "two"),
    claudeReviews: claudeReviewsOf(HEAD),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1" })
  });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("still waits on a github-actions thread outside a Claude review while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf("one", "two", HEAD),
    claudeReviews: claudeReviewsOf({ oid: "two", marked: false }),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("follows Claude Review's runs", () => {
  const workflow = readFileSync(WORKFLOW, "utf8");

  // The list is a block sequence, one name a line, under workflow_run's workflows:.
  assert.match(workflow, /\n  workflow_run:\n    workflows:\n(?:      - "[^"\n]+"\n)*      - "Claude Review"\n/);
});

test("waits on a Claude review of the head with findings outside the diff", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(HEAD), claudeReviews: claudeReviewsOf({ oid: HEAD, offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("findings outside the diff")), logs.join("\n"));
});

test("judges off-diff findings by the latest Claude review of the head", async () => {
  const blocked = claudeReviewsOf(HEAD, { oid: HEAD, offDiff: true });
  const cleared = claudeReviewsOf({ oid: HEAD, offDiff: true }, HEAD);

  assert.equal((await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: blocked }))).merges.length, 0);
  assert.equal((await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: cleared }))).merges.length, 1);
});

test("ignores off-diff findings on an older head", async () => {
  const claude = claudeReviewsOf({ oid: "older", offDiff: true });
  const { merges } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(HEAD), claudeReviews: claude }));

  assert.equal(merges.length, 1);
});

test("still waits on off-diff findings while the review loop isn't exhausted", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf("one", "two"), claudeReviews: claudeReviewsOf({ oid: HEAD, offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("findings outside the diff")), logs.join("\n"));
});

test("still waits on off-diff findings of the commit a merge from main covers while the review loop isn't exhausted", async () => {
  const pr = mergedPr("merge1", {
    copilotReviews: copilotReviewsOf("one", "two"),
    claudeReviews: claudeReviewsOf({ oid: "rev", offDiff: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("Claude's review of rev has findings outside the diff")), logs.join("\n"));
});

test("ignores off-diff findings on an older head once the loop is exhausted: they are a dirty round, and only the unreviewed head holds the merge", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two")), claudeReviews: claudeReviewsOf({ oid: "older", offDiff: true }) });
  const result = await evaluate(pr);

  heldUnreviewed(result);
  assert.ok(!result.logs.some((line) => line.includes("findings outside the diff")), result.logs.join("\n"));
});

// ── The review loop: dirty rounds in a row, merges of main never rounds ──
// Copilot first, Claude Review when Copilot can't review. A round is a review of
// a non-merge commit, dirty when it raised a thread or an off-diff finding. The
// loop is exhausted after MAX_CLAUDE_ROUNDS dirty rounds in a row, counted back
// from the newest reviewed commit; a clean round ends the count.

// What a run did, for comparing two runs.
const outcomeOf = ({ merges, exhaustionPosts, removedLabels, addedLabels }) => ({
  merged: merges.length,
  documented: exhaustionPosts.length,
  removed: removedLabels.length,
  added: addedLabels.length
});

const exhaustionBody = (result) => {
  assert.equal(result.exhaustionPosts.length, 1, result.logs.join("\n"));
  return result.exhaustionPosts[0].body;
};
const bulletsOf = (body) => body.split("\n").filter((line) => line.startsWith("- "));

test("the review loop's constants: COPILOT_REVIEW_CAP stays under its old name and equals MAX_CLAUDE_ROUNDS, 3", () => {
  const code = scriptCode();

  assert.match(code, /const COPILOT_REVIEW_CAP = 3;/);
  assert.match(code, /const MAX_CLAUDE_ROUNDS = 3;/);
  assert.match(code, /const EXHAUSTED_MARKER = "<!-- pr-automerge:review-loop-exhausted";/);
});

test("asks for what the review loop counts: each review's submission time and thread count, a thread's first comment, a comment's id", async () => {
  const { queries } = await evaluate(readyPr());
  const query = queries[0];
  const between = (from, to) => query.slice(query.indexOf(from), query.indexOf(to));

  assert.match(between("copilotReviews:", "claudeReviews:"), /\bsubmittedAt\b/);
  assert.match(between("copilotReviews:", "claudeReviews:"), /comments\s*\{\s*totalCount\s*\}/);
  assert.match(between("claudeReviews:", "reviewThreads("), /comments\s*\{\s*totalCount\s*\}/);
  // The opening comment's text, apart from the review's body that is already read.
  assert.match(between("reviewThreads(", "labels(").replace(/pullRequestReview\s*\{[^}]*\}/, ""), /\bbody\b/);
  assert.match(between("comments(last: 100)", "reviewRequests("), /\bdatabaseId\b/);
});

// Criterion 1: a merge of main is never a round, for either reviewer.
test("a reviewed merge of main is no round: the loop ends the same with and without it, Copilot's rounds", async () => {
  for (const [without, withMerge, documented] of [
    ["d d", "d d m", 0],
    ["d d", "d m d", 0],
    ["d d", "d d n", 0],
    ["d d d", "d d d m", 1],
    ["d d d", "d m d m d", 1],
    ["d d c", "d d m c", 0]
  ]) {
    const plain = outcomeOf(await evaluate(readyPr({ copilotReviews: copilotRounds(without) })));
    const merged = outcomeOf(await evaluate(readyPr({ copilotReviews: copilotRounds(withMerge) })));

    assert.deepEqual(merged, plain, `${without} against ${withMerge}`);
    assert.equal(merged.documented, documented, withMerge);
  }
});

test("a reviewed merge of main is no round: the loop ends the same with and without it, Claude's rounds", async () => {
  for (const [without, withMerge, exhausted] of [
    ["d d", "d d m", false],
    ["d d", "d n d", false],
    ["d d d", "d d d m", true],
    ["d d d", "d m d m d", true]
  ]) {
    const claude = (pattern) => readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
    // What merges (an unreviewed head never does, #125) and what is documented ignore the merge; Claude's review of it is paid, though, and counts
    // toward Claude's review cap (#100), which takes the label off at the third review.
    const { removed: plainRemoved, ...plain } = outcomeOf(await evaluate(claude(without)));
    const { removed, ...merged } = outcomeOf(await evaluate(claude(withMerge)));

    assert.deepEqual(merged, plain, `${without} against ${withMerge}`);
    assert.deepEqual(merged, { merged: 0, documented: exhausted ? 1 : 0, added: 0 }, withMerge);
    assert.equal(plainRemoved, exhausted || reviewCount(without) >= 3 ? 1 : 0, without);
    assert.equal(removed, exhausted || reviewCount(withMerge) >= 3 ? 1 : 0, withMerge);
  }
});

test("PR Auto-Merge's own update-branch merge, once reviewed, covers the head and counts as no round", async () => {
  const head = (reviews) => ({ headRefOid: "um", headRef: checksOn("um", requiredCheck("Build Solution")), ...reviews });
  const update = { oid: "um", merge: true, at: "2026-01-02T00:09:00Z" };

  // Two dirty rounds and a clean review of the merge head: not exhausted, so it merges on that review.
  const copilot = await evaluate(readyPr(head({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), update) })));
  assert.equal(copilot.merges.length, 1);
  assert.deepEqual(copilot.exhaustionPosts, []);

  // The same, reviewed by Claude: it is no third round, so the loop isn't exhausted and the PR merges on that review.
  // It is Claude's third paid review, though, so its review cap takes the label off (#100).
  const claudePr = readyPr(head({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), update),
    labels: labelled(CLAUDE_LABEL)
  }));
  const claude = await evaluate(claudePr);
  assert.equal(claude.merges.length, 1);
  assert.deepEqual(claude.exhaustionPosts, []);
  assert.deepEqual(claude.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);

  // Three dirty rounds under it: exhausted with or without it.
  const third = await evaluate(readyPr(head({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty("three"), update) })));
  assert.equal(third.exhaustionPosts.length, 1);
  assert.equal(third.merges.length, 1);
});

// Criterion 3: exhausted is MAX_CLAUDE_ROUNDS dirty rounds in a row.
const LOOP_CASES = [
  ["d d c d", false, "a clean round in between"],
  ["d d d", true, "three dirty rounds"],
  ["d d m d", true, "a merge of main between the rounds"],
  ["d m d m d", true, "merges of main between every round"],
  ["d d d c", false, "a clean newest round ends the count"],
  ["d d m c", false, "a clean round after a merge of main"],
  ["c d d", false, "only two dirty rounds"],
  ["d d n", false, "a dirty merge of main is no round"],
  ["c d d d", true, "an older clean round doesn't matter"],
  ["d d d d", true, "four dirty rounds"],
  ["d c d d", false, "a clean round two back"]
];

test("exhausts Copilot's loop after MAX_CLAUDE_ROUNDS dirty rounds in a row, and no sooner", async () => {
  for (const [pattern, exhausted, why] of LOOP_CASES) {
    const result = await evaluate(readyPr({ copilotReviews: copilotRounds(pattern) }));

    assert.equal(result.exhaustionPosts.length, exhausted ? 1 : 0, `${pattern}: ${why}`);
    assert.deepEqual(result.merges, [], `${pattern}: ${why}`);
    assert.equal(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), exhausted, `${pattern}: ${result.logs.join("\n")}`);
    if (!exhausted) {
      // The head still gets a review before it merges.
      assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), `${pattern}: ${result.logs.join("\n")}`);
    }
  }
});

// The number of Claude's paid reviews in a roundEntries pattern: every token, merges of main included (#100).
const reviewCount = (pattern) => pattern.split(/\s+/).filter(Boolean).length;

test("exhausts Claude's loop the same way, and takes review:claude off then or at its review cap, which merges nothing", async () => {
  for (const [pattern, exhausted, why] of LOOP_CASES) {
    // #100: the label also comes off at Claude's third paid review in the loop; neither merges the unreviewed head (#125).
    const removed = exhausted || reviewCount(pattern) >= 3;
    const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
    const result = await evaluate(pr);

    assert.equal(result.exhaustionPosts.length, exhausted ? 1 : 0, `${pattern}: ${why}`);
    assert.deepEqual(result.merges, [], `${pattern}: ${why}`);
    assert.equal(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), exhausted, `${pattern}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.removedLabels.map((params) => params.name), removed ? [CLAUDE_LABEL] : [], `${pattern}: ${why}`);
  }
});

test("a Claude review with findings outside the diff is a dirty round, and a Copilot review with inline threads is too", async () => {
  const claude = claudeReviewsOf(
    dirty("one"),
    { oid: "two", offDiff: true, at: "2026-01-02T00:01:00Z" },
    { oid: "three", findings: ["- `src/x.py:9`: A finding"], at: "2026-01-02T00:02:00Z" }
  );
  const offDiff = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claude, labels: labelled(CLAUDE_LABEL) }));
  assert.equal(offDiff.exhaustionPosts.length, 1);

  const inline = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one", { threads: 4 }), dirty("two"), dirty("three")) }));
  assert.equal(inline.exhaustionPosts.length, 1);
  // A review with no thread and no off-diff finding is clean.
  const clean = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), { oid: "three", threads: 0 }) }));
  assert.equal(clean.exhaustionPosts.length, 0);
});

test("two reviews of one commit are one round, dirty when either raised a thread", async () => {
  const reviews = copilotReviewsOf(
    { oid: "one", threads: 0, at: "2026-01-02T00:00:00Z" },
    { oid: "one", threads: 2, at: "2026-01-02T00:01:00Z" },
    dirty("two", { at: "2026-01-02T00:02:00Z" }),
    dirty("three", { at: "2026-01-02T00:03:00Z" })
  );
  const three = await evaluate(readyPr({ copilotReviews: reviews }));
  assert.equal(three.exhaustionPosts.length, 1);

  // Two reviews of one dirty commit don't make two rounds.
  const two = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("one"), dirty("two")) }));
  assert.equal(two.exhaustionPosts.length, 0);
});

test("a clean review of the head after dirty rounds merges: that is when reviewing is done", async () => {
  const reviews = copilotReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 });
  const { merges, exhaustionPosts, removedLabels } = await evaluate(readyPr({ copilotReviews: reviews, labels: labelled(CLAUDE_LABEL) }));

  assert.equal(merges.length, 1);
  assert.deepEqual(exhaustionPosts, []);
  // Copilot really reviewed the head, so Claude's label comes off for that reason, not for exhaustion.
  assert.equal(removedLabels.length, 1);
});

test("counts a Claude review of an earlier commit as a round once Copilot is gone, and doesn't while it isn't", async () => {
  const claude = claudeRounds("d d d");
  const base = { copilotReviews: copilotReviewsOf(), claudeReviews: claude, labels: labelled(CLAUDE_LABEL), quotaNotes: false };
  // Asked and settled, nothing pending: gone, so every Claude review counts, whatever its commit.
  const gone = await evaluate(readyPr({ ...base, comments: commentsOf(askedBy(ACTIONS, 3600)) }));
  assert.equal(gone.exhaustionPosts.length, 1);
  // A request still pending, or an ask not yet settled: Copilot may still review, so Claude's reviews aren't rounds.
  for (const extra of [{ reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) }, { comments: commentsOf(askedBy(ACTIONS, 5)) }]) {
    const result = await evaluate(readyPr({ ...base, ...extra }));
    assert.deepEqual(result.exhaustionPosts, []);
    assert.deepEqual(result.merges, []);
  }
});

// Criterion 4: a new non-merge head nobody reviewed gets review:claude while the loop isn't exhausted.
// #371's shape: a real commit reviewed with threads, two merges of main PR
// Auto-Merge made, then a fix commit as the head; Copilot has no budget. Claude reviewed the real commit and the first
// merge: two paid reviews, under its review cap (#100); a review of the second merge too would reach it.
function stalledPr(overrides = {}) {
  return readyPr({
    copilotReviews: copilotReviewsOf({ oid: "real", note: true }, { oid: "um1", merge: true, note: true }, { oid: "um2", merge: true, note: true }, { oid: HEAD, note: true }),
    claudeReviews: claudeReviewsOf(dirty("real"), { oid: "um1", merge: true }),
    ...overrides
  });
}
// The label went on, then PR Auto-Merge took it off when the old rule's rounds were used.
const LABEL_REMOVED_BY_WORKFLOW = [
  labelEventAt("labeled", CLAUDE_LABEL, "2026-01-01T00:00:00Z"),
  labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T01:00:00Z", "github-actions[bot]")
];

test("queues the fix commit for review after a real commit with threads and two merges of main, even though an earlier cap removed the label", async () => {
  const { addedLabels, exhaustionPosts, merges, calls, logs } = await evaluate(stalledPr(), LABEL_REMOVED_BY_WORKFLOW);

  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.deepEqual(exhaustionPosts, []);
  assert.deepEqual(merges, []);
  assert.ok(calls.some(({ client, call }) => client === "pat" && call === "issues.addLabels"), JSON.stringify(calls));
  assert.ok(!logs.some((line) => line.includes("the owner decides")), logs.join("\n"));
});

test("queues the fix commit whether Claude reviewed a merge of main or not, but not once its third paid review reached the cap", async () => {
  for (const claudeReviews of [claudeReviewsOf(dirty("real")), claudeReviewsOf(dirty("real"), { oid: "um1", merge: true })]) {
    const { addedLabels } = await evaluate(stalledPr({ claudeReviews }), LABEL_REMOVED_BY_WORKFLOW);

    assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  }
  // #100: the review of the second merge is Claude's third paid review in the loop.
  const third = claudeReviewsOf(dirty("real"), { oid: "um1", merge: true }, { oid: "um2", merge: true, threads: 1 });
  const capped = await evaluate(stalledPr({ claudeReviews: third }), LABEL_REMOVED_BY_WORKFLOW);
  assert.deepEqual(capped.addedLabels, []);
  assert.deepEqual(capped.merges, []);
  assert.ok(capped.logs.some((line) => line.startsWith("notice: PR #7: Claude's review cap is reached")), capped.logs.join("\n"));
});

test("queues a new head after dirty, clean, and not after dirty ×3 or Claude's third review (#100)", async () => {
  const headNoted = (pattern) => readyPr({
    copilotReviews: copilotReviewsOf(...roundEntries(pattern), { oid: HEAD, note: true }),
    claudeReviews: claudeRounds(pattern),
    quotaNotes: true
  });
  const notExhausted = await evaluate(headNoted("d c"), LABEL_REMOVED_BY_WORKFLOW);
  assert.deepEqual(notExhausted.addedLabels, LABEL_FOR_CLAUDE);

  for (const pattern of ["d d d", "d c d", "d d c d"]) {
    const exhausted = await evaluate(headNoted(pattern), LABEL_REMOVED_BY_WORKFLOW);
    assert.deepEqual(exhausted.addedLabels, [], pattern);
  }
});

test("doesn't queue the fix commit when review:claude is already on, or when a person took it off", async () => {
  const on = await evaluate(stalledPr({ labels: labelled(CLAUDE_LABEL) }), [labelEventAt("labeled", CLAUDE_LABEL, "2026-01-01T00:00:00Z")]);
  assert.deepEqual(on.addedLabels, []);
  assert.deepEqual(on.removedLabels, []);

  const byPerson = await evaluate(stalledPr(), [labelEventAt("labeled", CLAUDE_LABEL, "2026-01-01T00:00:00Z"), labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T01:00:00Z", "octo")]);
  assert.deepEqual(byPerson.addedLabels, []);
  assert.ok(byPerson.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("took")), byPerson.logs.join("\n"));
});

// Criterion 5: on exhaustion, the label comes off, one comment, then the merge.
test("documents an exhausted loop in one comment on the PR with GITHUB_TOKEN, takes review:claude off, then merges a reviewed head", async () => {
  const result = await evaluate(exhaustedClaudeReviewed());

  assert.equal(result.exhaustionPosts.length, 1);
  assert.equal(result.exhaustionPosts[0].owner, OWNER);
  assert.equal(result.exhaustionPosts[0].repo, "demo");
  assert.equal(result.exhaustionPosts[0].issue_number, 7);
  assert.deepEqual(result.removedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }]);
  assert.equal(result.merges.length, 1);
  assert.equal(result.merges[0].sha, HEAD);
  assert.ok(result.calls.some(({ client, call }) => client === "token" && call === "issues.createComment"), JSON.stringify(result.calls));
  // The record exists on the merged PR: posted before the merge call.
  const post = result.order.indexOf("exhaustion-record");
  const merge = result.order.indexOf("merge");
  assert.ok(post !== -1 && merge !== -1 && post < merge, result.order.join(","));
  // It is not the record that Copilot was asked.
  assert.deepEqual(result.asked, []);
});

test("merges an exhausted loop with the unresolved threads Copilot and Claude opened still open, and says how many", async () => {
  const pr = readyPr({
    copilotReviews: exhaustedReviewed(),
    reviewThreads: threadsBy(COPILOT, COPILOT, { login: ACTIONS, reviewBody: CLAUDE_MARKER }, { login: COPILOT, resolved: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.includes("Review loop exhausted") && line.includes("3 unresolved")), logs.join("\n"));
});

test("merges an exhausted loop with a Claude finding outside the diff unanswered on the head", async () => {
  const claude = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, findings: ["- `src/x.py:9`: Leaks the handle"] });
  const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claude, labels: labelled(CLAUDE_LABEL) }));

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
});

test("merges an exhausted loop whose head a clean merge from main covers, with threads still open", async () => {
  const pr = mergedPr("merge1", {
    copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty("rev")),
    reviewThreads: threadsBy(COPILOT)
  });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
});

test("still holds an exhausted loop's merge for a failing or running required check, a conflict and BEHIND", async () => {
  const threads = { reviewThreads: threadsBy(COPILOT) };
  const cases = {
    "a failed required check": { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) },
    "a running required check": { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { status: "IN_PROGRESS", conclusion: null })) },
    "a conflict": { mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" },
    "an unknown mergeability": { mergeable: "UNKNOWN", mergeStateStatus: "UNKNOWN" },
    "a draft": { isDraft: true },
    "auto-merge armed": { autoMergeRequest: { enabledAt: "2026-01-01T00:00:00Z" } }
  };
  for (const [name, overrides] of Object.entries(cases)) {
    const { merges } = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), ...threads, ...overrides }));

    assert.deepEqual(merges, [], name);
  }
  // BEHIND is brought up to date first, and merged once CI passes on the new head.
  const behind = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), ...threads, mergeStateStatus: "BEHIND" }));
  assert.deepEqual(behind.merges, []);
  assert.equal(behind.updates.length, 1);
});

test("still holds a merge below exhaustion for an unresolved thread", async () => {
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 }),
    reviewThreads: threadsBy(COPILOT)
  });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("a second run over an exhausted, documented PR posts nothing new and merges", async () => {
  const pr = readyPr({ copilotReviews: exhaustedReviewed(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")), reviewThreads: threadsBy(COPILOT) });
  const { exhaustionPosts, merges } = await evaluate(pr);

  assert.deepEqual(exhaustionPosts, []);
  assert.equal(merges.length, 1);
});

test("a second run over a documented PR whose head changed since posts nothing either", async () => {
  // PR Auto-Merge's own update-branch moved the head after the comment named an earlier one.
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z", { head: "olderhead" })) });
  const { exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(exhaustionPosts, []);
});

test("a comment with the marker from anyone but github-actions doesn't count as the record", async () => {
  for (const login of ["mallory", OWNER]) {
    const pr = readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z", { login })) });
    const { exhaustionPosts } = await evaluate(pr);

    assert.equal(exhaustionPosts.length, 1, login);
  }
});

test("one run posts the comment once, though it evaluates the PR twice", async () => {
  const { exhaustionPosts } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [], { push: true, openPrs: [7, 7] });

  assert.equal(exhaustionPosts.length, 1);
});

test("posts a new comment for a dirty round that lands after the comment", async () => {
  const reviews = copilotReviewsOf(
    dirty("one", { at: "2026-01-02T00:00:00Z" }),
    dirty("two", { at: "2026-01-02T00:01:00Z" }),
    dirty("three", { at: "2026-01-02T00:02:00Z" }),
    dirty(HEAD, { at: "2026-01-04T00:00:00Z" })
  );
  const { exhaustionPosts, merges } = await evaluate(readyPr({ copilotReviews: reviews, comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")) }));

  assert.equal(exhaustionPosts.length, 1);
  assert.equal(merges.length, 1);
});

// Mal's rejection on #142 (decision 49f31d87): a review of a merge commit is no round, so the hold's record of an
// unreviewed head stayed "documented" once Copilot reviewed that head, and the PR merged under a record that said
// it wasn't reviewed and missed the review's threads.
test("posts a new comment when a review now covers the merge-commit head the hold's comment said wasn't reviewed, then merges", async () => {
  const rounds = [
    dirty("one", { at: "2026-01-02T00:00:00Z" }),
    dirty("two", { at: "2026-01-02T00:01:00Z" }),
    dirty("three", { at: "2026-01-02T00:02:00Z" })
  ];
  // The hold: the merge-commit head is unreviewed, so the comment says so and the PR waits.
  const held = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(...rounds) }));
  assert.equal(held.exhaustionPosts.length, 1, held.logs.join("\n"));
  assert.deepEqual(held.merges, []);
  const holdRecord = { ...exhaustionComment("2026-01-03T00:00:00Z"), body: held.exhaustionPosts[0].body };
  assert.ok(holdRecord.body.includes("was not reviewed"), holdRecord.body);

  // Copilot then reviews the merge-commit head, dirty, opening a thread the hold's comment never listed.
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(...rounds, dirty(HEAD, { merge: true, at: "2026-01-04T00:00:00Z" })),
    comments: commentsOf(holdRecord),
    reviewThreads: threadsBy({ login: COPILOT, path: "src/merged.py", line: 7, body: "A finding on the merge commit" })
  });
  const { exhaustionPosts, merges, deletedComments, order, logs } = await evaluate(pr);
  const why = logs.join("\n");

  assert.equal(exhaustionPosts.length, 1, why);
  const body = exhaustionPosts[0].body;
  assert.ok(body.includes(`The head \`${HEAD.slice(0, 7)}\` was reviewed.`), body);
  assert.ok(!body.includes("isn't merged without a review of its head"), body);
  assert.ok(body.includes("`src/merged.py:7` A finding on the merge commit"), body);
  // The hold's comment is no rival of the new one: the new one stays.
  assert.deepEqual(deletedComments, [], why);
  assert.equal(merges.length, 1, why);
  assert.ok(order.indexOf("exhaustion-record") < order.indexOf("merge"), order.join(","));

  // And once the reviewed head's comment is on record, a later run posts nothing more.
  const again = await evaluate(readyPr({
    copilotReviews: copilotReviewsOf(...rounds, dirty(HEAD, { merge: true, at: "2026-01-04T00:00:00Z" })),
    comments: commentsOf(holdRecord, { ...exhaustionComment("2026-01-05T00:00:00Z"), body }),
    reviewThreads: pr.reviewThreads
  }));
  assert.deepEqual(again.exhaustionPosts, [], again.logs.join("\n"));
  assert.equal(again.merges.length, 1, again.logs.join("\n"));
});

test("posts no comment while the loop isn't exhausted", async () => {
  for (const overrides of [{ copilotReviews: copilotRounds("d d") }, { copilotReviews: copilotRounds("d d c") }]) {
    assert.deepEqual((await evaluate(readyPr(overrides))).exhaustionPosts, []);
  }
});

test("the exhaustion comment lists every unresolved thread: path and line, the first line of its first comment, and a link", async () => {
  const urls = ["https://github.com/octo/repo/pull/7#discussion_r11", "https://github.com/octo/repo/pull/7#discussion_r12", "https://github.com/octo/repo/pull/7#discussion_r13"];
  const pr = readyPr({
    copilotReviews: exhaustedCopilot(),
    reviewThreads: threadsBy(
      { login: COPILOT, path: "src/a.py", line: 12, body: "Use a context manager here.\nIt also leaks the handle on error.", url: urls[0] },
      { login: OWNER, path: "docs/guide.md", line: 3, body: "Typo in the heading", url: urls[1], replies: ["octo"] },
      { login: COPILOT, path: "src/done.py", line: 1, body: "Already fixed", url: urls[2], resolved: true }
    )
  });
  const body = exhaustionBody(await evaluate(pr));
  const bullets = bulletsOf(body);

  assert.equal(bullets.length, 2, body);
  assert.ok(bullets[0].includes("src/a.py:12") && bullets[0].includes("Use a context manager here.") && bullets[0].includes(urls[0]), bullets[0]);
  assert.ok(bullets[1].includes("docs/guide.md:3") && bullets[1].includes("Typo in the heading") && bullets[1].includes(urls[1]), bullets[1]);
  // Only the first line, and only unresolved threads.
  assert.ok(!body.includes("leaks the handle"), body);
  assert.ok(!body.includes("Already fixed") && !body.includes("src/done.py") && !body.includes(urls[2]), body);
});

test("the exhaustion comment names a thread without a line by its original line, or by its path alone, or without a path", async () => {
  const pr = readyPr({
    copilotReviews: exhaustedCopilot(),
    reviewThreads: threadsBy(
      { login: COPILOT, path: "src/b.py", line: null, originalLine: 7, body: "Outdated place" },
      { login: COPILOT, path: "src/c.py", line: null, originalLine: null, body: "No place at all" },
      { login: COPILOT, path: null, line: null, originalLine: null, body: "No path either" }
    )
  });
  const bullets = bulletsOf(exhaustionBody(await evaluate(pr)));

  assert.equal(bullets.length, 3, bullets.join("\n"));
  assert.ok(bullets[0].includes("src/b.py:7") && bullets[0].includes("Outdated place"), bullets[0]);
  assert.ok(bullets[1].includes("src/c.py") && !bullets[1].includes("src/c.py:") && bullets[1].includes("No place at all"), bullets[1]);
  assert.ok(bullets[2].includes("No path either"), bullets[2]);
  for (const bullet of bullets) {
    assert.ok(!/\b(null|undefined)\b/.test(bullet), bullet);
  }
});

test("the exhaustion comment lists the off-diff findings of Claude's review of the head, each by its first line", async () => {
  const claude = claudeReviewsOf(
    { oid: "one", findings: ["- `old/file.py:1`: A finding on an older commit"] },
    dirty("two"),
    { oid: HEAD, findings: ["- `src/x.py:9`: Leaks the handle\n  A second line of the finding.", "- `src/y.py:2`: Wrong default"] }
  );
  const pr = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claude,
    labels: labelled(CLAUDE_LABEL),
    reviewThreads: threadsBy({ login: COPILOT, path: "src/a.py", line: 4, body: "A thread too" })
  });
  const body = exhaustionBody(await evaluate(pr));
  const bullets = bulletsOf(body);

  assert.ok(bullets.includes("- `src/x.py:9`: Leaks the handle"), bullets.join("\n"));
  assert.ok(bullets.includes("- `src/y.py:2`: Wrong default"), bullets.join("\n"));
  assert.ok(bullets.some((bullet) => bullet.includes("src/a.py:4") && bullet.includes("A thread too")), bullets.join("\n"));
  assert.equal(bullets.length, 3, bullets.join("\n"));
  assert.ok(!body.includes("second line of the finding") && !body.includes("old/file.py"), body);
});

// A body in post_claude_review.cs's layout, every section in it, for an answer with an overview, changes, a file, an advisory,
// a not-reviewed note, one finding on the diff (src/a.py:1, high) and two outside it (src/x.py:9, low, with a second line that
// looks like a bullet, and src/y.py:2, with no severity). Written out, since the test can't run the C# script.
const POSTED_BODY = [
  "<!-- claude-review -->",
  "<!-- claude-review:off-diff -->",
  "### 🟡 Changes recommended",
  "",
  "On the diff",
  "",
  "<details open><summary><b>1 open issue</b></summary>",
  "",
  "- ![High](https://img.shields.io/badge/High-d1242f?style=flat-square) On the diff",
  "",
  "</details>",
  "",
  "<details><summary><b>What changed in this PR</b></summary>",
  "",
  "Adds a cache.",
  "",
  "**Changes:**",
  "",
  "- Adds the cache.",
  "- - Starts like a bullet.",
  "",
  "| File | Description |",
  "| --- | --- |",
  "| `src/a.py` | The cache. |",
  "",
  "</details>",
  "",
  "**Advisory (not blocking)**",
  "",
  "- A stale comment.",
  "",
  "**Not reviewed**",
  "",
  "- The vendored code.",
  "",
  "Findings outside the diff (no thread to resolve, so they hold the merge until the next push gets a fresh review):",
  "",
  "- `src/x.py:9`: Leaks the handle",
  "  - A second line that looks like a bullet.",
  "- `src/y.py:2`: Wrong default",
  "",
  "<sub>Claude Review · Review effort: high (a model), 1 batch</sub>",
].join("\n");

test("offDiffFindings reads exactly the off-diff bullets of a body in post_claude_review.cs's layout", async () => {
  const body = POSTED_BODY;
  assert.ok(body.startsWith(CLAUDE_MARKER + "\n" + OFF_DIFF_MARKER + "\n"), body);
  assert.ok(body.includes("open issue") && body.includes("What changed in this PR") && body.includes("<sub>"), body);

  const claude = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, body });
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claude, labels: labelled(CLAUDE_LABEL) });
  const bullets = bulletsOf(exhaustionBody(await evaluate(pr)));

  assert.deepEqual(bullets, ["- `src/x.py:9`: Leaks the handle", "- `src/y.py:2`: Wrong default"]);
});

test("the exhaustion comment has no bullets when nothing is left open, and ends with the marker naming the head", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot() })));

  assert.deepEqual(bulletsOf(body), []);
  assert.match(body, /exhaust/i);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
  assert.equal(body.split(EXHAUSTED_MARKER).length - 1, 1, "the marker appears once");
});

test("the exhaustion comment ends with the marker when threads and findings are listed too", async () => {
  const claude = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, findings: ["- `src/x.py:9`: Leaks the handle"] });
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claude, labels: labelled(CLAUDE_LABEL), reviewThreads: threadsBy(COPILOT) });
  const body = exhaustionBody(await evaluate(pr));

  assert.equal(bulletsOf(body).length, 2, body);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
});

test("the exhaustion comment quotes PR-controlled text safely: no ping, tag, link, forged marker or control character", async () => {
  const hostile = `Ping @octocat <b>bold</b> [x](http://evil.example) ${COPILOT_ASKED_MARKER} ${exhaustedMarker("forged")} ‮evil​ end`;
  const pr = readyPr({
    copilotReviews: exhaustedCopilot(),
    reviewThreads: threadsBy({ login: OWNER, path: "src/<img>.py", line: 3, body: hostile })
  });
  const body = exhaustionBody(await evaluate(pr));

  assert.equal(bulletsOf(body).length, 1, body);
  // Quoting the Copilot ask record would switch Claude on for a head Copilot may still review.
  assert.ok(!body.includes(COPILOT_ASKED_MARKER), body);
  assert.equal(body.split(EXHAUSTED_MARKER).length - 1, 1, body);
  assert.ok(!body.includes("@octocat") && !body.includes("<b>") && !body.includes("<img>") && !body.includes("[x](http"), body);
  assert.ok(!/[‮​]/.test(body), body);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
});

test("the exhaustion comment cuts a long first line and names at most 50 bullets, counting the rest", async () => {
  const long = threadsBy({ login: COPILOT, body: "a".repeat(400) });
  const longBody = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), reviewThreads: long })));
  assert.ok(!longBody.includes("a".repeat(201)), longBody);

  const many = threadsBy(...Array.from({ length: 60 }, (_, index) => ({ login: COPILOT, path: `src/f${index}.py`, line: index + 1, body: `Finding ${index}` })));
  const manyBody = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), reviewThreads: many })));
  const bullets = bulletsOf(manyBody);
  assert.ok(bullets.length >= 50 && bullets.length <= 51, String(bullets.length));
  assert.ok(bullets[0].includes("src/f0.py") && bullets[49].includes("src/f49.py"), manyBody);
  assert.ok(!manyBody.includes("src/f55.py"), manyBody);
  assert.match(manyBody, /\b10 more\b/);
});

test("doesn't merge an exhausted loop whose comment can't be posted, and warns", async () => {
  const exhaustionCommentError = Object.assign(new Error("Resource not accessible by integration"), { status: 403 });
  const { merges, logs, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [], { exhaustionCommentError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && /exhaust/i.test(line)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed:")), logs.join("\n"));
});

test("doesn't merge an exhausted loop whose comments can't be read in full, and posts nothing", async () => {
  const manyComments = { totalCount: 150, nodes: Array.from({ length: 100 }, () => askedBy("someone", 3600, "Looks good.")) };
  for (const comments of [manyComments, undefined]) {
    const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments }));

    assert.deepEqual(merges, []);
    assert.deepEqual(exhaustionPosts, []);
    assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
  }
});

test("keeps only the earliest of two runs' exhaustion comments: a run whose own comes second deletes it and still merges", async () => {
  const result = await evaluate(readyPr({ copilotReviews: exhaustedReviewed() }), [], { exhaustionRival: true });

  assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 9000 }]);
  assert.equal(result.merges.length, 1);
  // It posted before it read again, and deleted before it merged.
  const post = result.order.indexOf("exhaustion-record");
  const del = result.order.indexOf("exhaustion-delete");
  const merge = result.order.indexOf("merge");
  assert.ok(post !== -1 && post < del && del < merge, result.order.join(","));
});

// The hold's record of an unreviewed head is no rival of a reviewed head's record (#142), but is of another hold's.
test("two runs holding an unreviewed head keep only the earliest of their comments", async () => {
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [], { exhaustionRival: "unreviewed" });

  heldUnreviewed(result);
  assert.ok(result.exhaustionPosts[0].body.includes(UNREVIEWED_MARKER), result.exhaustionPosts[0].body);
  assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 9000 }]);
});

test("a run whose own exhaustion comment is first deletes nothing", async () => {
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }));

  assert.deepEqual(result.deletedComments, []);
});

test("a failure to delete the duplicate exhaustion comment only warns, and the merge goes on", async () => {
  const deleteCommentError = Object.assign(new Error("Not Found"), { status: 404 });
  const { merges, logs } = await evaluate(readyPr({ copilotReviews: exhaustedReviewed() }), [], { exhaustionRival: true, deleteCommentError });

  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

// Criterion 6: the owner re-adding review:claude starts a new loop.
const MARKER_AT = "2026-01-02T01:00:00Z";
const RE_ADDED_AT = "2026-01-02T02:00:00Z";
const oldRounds = () => [
  dirty("one", { at: "2026-01-02T00:00:00Z" }),
  dirty("two", { at: "2026-01-02T00:01:00Z" }),
  dirty("three", { at: "2026-01-02T00:02:00Z" })
];
const newRound = (oid, minute, extra = {}) => dirty(oid, { at: `2026-01-02T03:${String(minute).padStart(2, "0")}:00Z`, ...extra });
const documented = () => commentsOf(askedBy(ACTIONS, 3600), exhaustionComment(MARKER_AT));
const readded = (extra = []) => [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT), ...extra];

test("the owner re-adding review:claude after the comment starts a new loop: earlier rounds don't count", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const { merges, exhaustionPosts, removedLabels, logs } = await evaluate(pr, readded());

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.deepEqual(removedLabels, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("a new loop exhausts after MAX_CLAUDE_ROUNDS new dirty rounds, and is documented again", async () => {
  const reviews = copilotReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 1), newRound("six", 2));
  const pr = readyPr({ copilotReviews: reviews, comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const result = await evaluate(pr, readded());

  assert.equal(result.exhaustionPosts.length, 1);
  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  heldUnreviewed(result);
});

test("a new loop's clean review of the head merges, however the old loop ended", async () => {
  const reviews = copilotReviewsOf(...oldRounds(), newRound("four", 0), { oid: HEAD, threads: 0, at: "2026-01-02T03:10:00Z" });
  const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: reviews, comments: documented() }), readded());

  assert.equal(merges.length, 1);
  assert.deepEqual(exhaustionPosts, []);
});

// A design decision: the loop
// restarts at the first review:claude added by a login with write access after
// the exhausting round. An add by PR Auto-Merge later in the new loop (its PAT
// adds as the owner, once Copilot took the label off), before the loop is
// exhausted again, mustn't discard the loop's rounds, or the loop could never
// be exhausted.
test("restarts at the first review:claude added after the exhausting round, not at a later add inside the new loop", async () => {
  const reviews = copilotReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 10), newRound("six", 20));
  const pr = readyPr({ copilotReviews: reviews, comments: documented() });
  const events = readded([
    labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T03:12:00Z", "github-actions[bot]"),
    labelEventAt("labeled", CLAUDE_LABEL, "2026-01-02T03:15:00Z", "octo")
  ]);
  const result = await evaluate(pr, events);

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("ignores other labels and unlabeled events when finding the owner's re-add", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented() });
  const events = [
    labelEventAt("labeled", "enhancement", RE_ADDED_AT),
    labelEventAt("unlabeled", CLAUDE_LABEL, RE_ADDED_AT)
  ];
  // Neither is a re-add of review:claude: the old rounds and the new one are all rounds, and the loop stays exhausted and documented.
  const result = await evaluate(pr, events);

  assert.equal(result.exhaustionPosts.length, 1, "a dirty round after the comment is documented again");
  heldUnreviewed(result);
});

// Automation never adds the label while the comment is the newest word.
const CLEAN_AFTER_COMMENT = () => copilotReviewsOf(...oldRounds(), { oid: "four", threads: 0, at: "2026-01-02T01:30:00Z" }, { oid: HEAD, note: true });

test("never adds review:claude while the exhaustion comment is the newest word on the PR", async () => {
  const stalled = await evaluate(readyPr({ copilotReviews: CLEAN_AFTER_COMMENT(), comments: documented() }));
  assert.deepEqual(stalled.addedLabels, []);

  // The same PR without the comment gets the label.
  const control = await evaluate(readyPr({ copilotReviews: CLEAN_AFTER_COMMENT() }));
  assert.deepEqual(control.addedLabels, LABEL_FOR_CLAUDE);
});

test("adds review:claude again once a person has added it after the comment", async () => {
  // PR Auto-Merge took the label off at exhaustion, before the person's re-add (a removal after an add
  // and before the next round would make the add an ignored one).
  const events = [labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T01:45:00Z", "github-actions[bot]"), ...readded()];
  const { addedLabels } = await evaluate(readyPr({ copilotReviews: CLEAN_AFTER_COMMENT(), comments: documented() }), events);

  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
});

test("neither merges nor adds review:claude, and warns, when the label events can't be read for a documented PR", async () => {
  // The first read is the review loop's.
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), comments: documented() });
  const { merges, addedLabels, exhaustionPosts, logs, eventRequests } = await evaluate(pr, [], { eventsError: new Error("Server Error") });

  assert.ok(eventRequests.length >= 1, String(eventRequests.length));
  assert.deepEqual(merges, []);
  assert.deepEqual(addedLabels, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("label events")), logs.join("\n"));
});

test("reads the label events for the loop once its dirty streak has reached MAX_CLAUDE_ROUNDS, with or without a comment, and not before", async () => {
  const none = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }));
  const marked = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: documented() }));
  // Copilot's request is pending, so the run waits for it: an unreviewed head with no ask on record would be asked for
  // (and called in for).
  const below = await evaluate(readyPr({ copilotReviews: copilotRounds("d d"), reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) }));

  assert.equal(below.eventRequests.length, 0);
  assert.ok(none.eventRequests.length > 0, String(none.eventRequests.length));
  assert.ok(marked.eventRequests.length > 0, String(marked.eventRequests.length));
});

test("says in the workflow header that merges of main are no rounds and that an exhausted loop is documented, then merges", () => {
  const header = workflowLines().slice(0, workflowLines().findIndex((line) => line.startsWith('"on":'))).join("\n");

  assert.match(header, /exhaust/i);
  assert.match(header, /dirty/i);
  assert.match(header, /review-loop-exhausted|exhaustion (comment|marker)/i);
  assert.ok(!/Past the cap every unresolved thread still holds/.test(header), "the old rule is gone");
  assert.ok(!/at the cap[^.]*owner decides|the owner decides/.test(header), "no wait for the owner at the cap");
});

test("says in the comment above github-token that GITHUB_TOKEN also posts the exhaustion comment and deletes a duplicate", () => {
  const comment = commentAbove(/^\s*github-token: /);

  assert.match(comment, /exhaust/i);
  assert.match(comment, /comment/i);
});

// ── Merges from main onto a reviewed commit ─────────────────────────────────

// Asserts the run waited for a review of head, with no API error on the way.
function assertWaitsForReview({ merges, logs }, head) {
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + head)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
}

// A PR whose head is the given commit of graph(), reviewed by Copilot at rev.
function mergedPr(head, overrides = {}) {
  return readyPr({ headRefOid: head, copilotReviews: copilotReviewsOf("rev"), headRef: checksOn(head, requiredCheck("Build Solution")), ...overrides });
}

test("merges a clean merge of main into a reviewed commit without a new review", async () => {
  const { merges, logs } = await evaluate(mergedPr("merge1"));

  assert.equal(merges.length, 1);
  assert.equal(merges[0].sha, "merge1");
  assert.ok(logs.some((line) => line.includes("merge1 is a clean merge from main onto rev")), logs.join("\n"));
});

test("follows a chain of clean merges from main down to the reviewed commit", async () => {
  const { merges } = await evaluate(mergedPr("merge2"));

  assert.equal(merges.length, 1);
});

test("counts a file main deleted as clean", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app0" } },
    merge1: { parents: ["rev", "main1"], files: { app: "app1" } }
  });
  const { merges } = await evaluate(mergedPr("merge1"), [], { commits });

  assert.equal(merges.length, 1);
});

test("waits on a merge from main that also changes a file", async () => {
  const commits = graph({ merge1: { parents: ["rev", "main1"], files: { app: "app2", lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main that only changes a file's mode", async () => {
  const commits = graph({ merge1: { parents: ["rev", "main1"], files: { app: { sha: "app1", mode: "100755" }, lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main that swaps a file for a symlink with the same blob", async () => {
  const commits = graph({ merge1: { parents: ["rev", "main1"], files: { app: "app1", lib: { sha: "lib1", mode: "120000" } } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("counts a mode change main made as clean", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app0", lib: { sha: "lib1", mode: "100755" } } },
    merge1: { parents: ["rev", "main1"], files: { app: "app1", lib: { sha: "lib1", mode: "100755" } } }
  });
  const { merges } = await evaluate(mergedPr("merge1"), [], { commits });

  assert.equal(merges.length, 1);
});

test("waits on a merge from main that adds a file neither side has", async () => {
  const commits = graph({ merge1: { parents: ["rev", "main1"], files: { app: "app1", lib: "lib1", extra: "x" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main where both sides changed the same file", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app3", lib: "lib0" } },
    merge1: { parents: ["rev", "main1"], files: { app: "app4", lib: "lib0" } }
  });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge whose second parent isn't on main", async () => {
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { onMain: ["base0"] }), "merge1");
});

test("waits on a merge from main into a commit nobody reviewed", async () => {
  assertWaitsForReview(await evaluate(mergedPr("merge1", { copilotReviews: copilotReviewsOf("other") })), "merge1");
});

test("waits on a merge of the reviewed commit into main's side", async () => {
  // First parent main, second the reviewed commit: the PR's side isn't the reviewed one.
  const commits = graph({ merge1: { parents: ["main1", "rev"], files: { app: "app1", lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main when a tree listing is truncated", async () => {
  const commits = graph({ merge1: { parents: ["rev", "main1"], files: { app: "app1", lib: "lib1" }, truncated: true } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("stops following merges from main past the chain limit", async () => {
  const commits = graph();
  let previous = "rev";
  for (let n = 1; n <= 6; n++) {
    commits[`m${n}`] = { parents: [previous, "main1"], files: { app: "app1", lib: "lib1" } };
    previous = `m${n}`;
  }
  assert.equal((await evaluate(mergedPr("m5"), [], { commits })).merges.length, 1);
  assertWaitsForReview(await evaluate(mergedPr("m6"), [], { commits }), "m6");
});

test("waits, with a warning, when the merge check can't read a commit", async () => {
  const { merges, logs } = await evaluate(mergedPr("missing"));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("clean merge from main")), logs.join("\n"));
});

test("keeps Claude's off-diff hold on the commit a merge from main covers", async () => {
  const pr = mergedPr("merge1", { copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf({ oid: "rev", offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("Claude's review of rev has findings outside the diff")), logs.join("\n"));
});

test("keeps Claude's off-diff hold on the commit a merge from main covers when Copilot reviewed the merge", async () => {
  // Copilot reviews every push, so it reviews merge1, which Claude Review skips.
  const pr = mergedPr("merge1", { copilotReviews: copilotReviewsOf({ oid: "merge1", merge: true }), claudeReviews: claudeReviewsOf({ oid: "rev", offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("Claude's review of rev has findings outside the diff")), logs.join("\n"));
});

test("keeps Claude's off-diff hold down a chain of merges Copilot reviewed", async () => {
  const copilot = copilotReviewsOf({ oid: "merge1", merge: true }, { oid: "merge2", merge: true });
  const pr = mergedPr("merge2", { copilotReviews: copilot, claudeReviews: claudeReviewsOf({ oid: "rev", offDiff: true }) });
  const { merges, updates, logs } = await evaluate(pr);
  const behind = await evaluate({ ...pr, mergeStateStatus: "BEHIND" });

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("Claude's review of rev has findings outside the diff")), logs.join("\n"));
  assert.deepEqual(behind.updates, []);
  assert.deepEqual(updates, []);
});

test("merges a Copilot-reviewed merge from main onto a commit Claude cleared", async () => {
  const claude = claudeReviewsOf({ oid: "rev", offDiff: true }, "rev");
  const pr = mergedPr("merge1", { copilotReviews: copilotReviewsOf({ oid: "merge1", merge: true }), claudeReviews: claude });

  assert.equal((await evaluate(pr)).merges.length, 1);
});

test("lets a fix pushed after Claude's off-diff review clear the hold, even under a merge from main", async () => {
  // fix sits on rev; merge1 merges main into fix. Copilot reviewed fix and merge1.
  const commits = graph({
    fix: { parents: ["rev"], files: { app: "app3", lib: "lib0" } },
    merge1: { parents: ["fix", "main1"], files: { app: "app3", lib: "lib1" } }
  });
  const copilot = copilotReviewsOf("fix", { oid: "merge1", merge: true });
  const pr = mergedPr("merge1", { copilotReviews: copilot, claudeReviews: claudeReviewsOf({ oid: "rev", offDiff: true }) });

  assert.equal((await evaluate(pr, [], { commits })).merges.length, 1);
});

test("waits, with a warning, when the merge check can't read the head, even with the loop exhausted", async () => {
  const pr = mergedPr("missing", { copilotReviews: exhaustedCopilot() });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("clean merge from main")), logs.join("\n"));
});

// ── Bringing a ready PR up to date with main ────────────────────────────────

test("brings a ready PR that is BEHIND main up to date, pinned to its head", async () => {
  const { merges, updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }));

  assert.deepEqual(merges, []);
  assert.deepEqual(updates, [{ owner: OWNER, repo: "demo", pull_number: 7, expected_head_sha: HEAD }]);
  assert.ok(logs.some((line) => line.includes("Bringing PR #7 up to date with main from " + HEAD)), logs.join("\n"));
});

test("brings a BEHIND merge from main up to date again", async () => {
  const { updates } = await evaluate(mergedPr("merge1", { mergeStateStatus: "BEHIND" }));

  assert.equal(updates.length, 1);
  assert.equal(updates[0].expected_head_sha, "merge1");
});

test("leaves a BEHIND PR waiting with a notice when RELEASE_PR_PAT isn't set", async () => {
  const { updates, posted, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { pat: false });

  assert.deepEqual(updates, []);
  assert.deepEqual(posted, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("RELEASE_PR_PAT is not set")), logs.join("\n"));
});

test("doesn't update a BEHIND PR still waiting on a review", async () => {
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", copilotReviews: copilotReviewsOf("older") }));

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("doesn't update a BEHIND PR with an unresolved thread", async () => {
  const { updates } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", reviewThreads: threadsBy(OWNER) }));

  assert.deepEqual(updates, []);
});

test("doesn't update a BEHIND PR held by Claude's off-diff findings", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf({ oid: HEAD, offDiff: true }) });
  const { updates } = await evaluate(pr);

  assert.deepEqual(updates, []);
});

test("never updates a BEHIND draft or fork PR", async () => {
  assert.deepEqual((await evaluate(readyPr({ mergeStateStatus: "BEHIND", isDraft: true }))).updates, []);
  assert.deepEqual((await evaluate(readyPr({ mergeStateStatus: "BEHIND", isCrossRepository: true }))).updates, []);
  const armedFork = readyPr({ mergeStateStatus: "BEHIND", isCrossRepository: true, autoMergeRequest: { enabledAt: "now" } });
  assert.deepEqual((await evaluate(armedFork)).updates, []);
});

test("updates a BEHIND PR with an exhausted review loop once a review covers its head, and not before (#125)", async () => {
  const { updates } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", copilotReviews: exhaustedReviewed() }));
  const unreviewed = await evaluate(readyPr({ mergeStateStatus: "BEHIND", copilotReviews: exhaustedCopilot() }));

  assert.equal(updates.length, 1);
  assert.deepEqual(unreviewed.updates, []);
  heldUnreviewed(unreviewed);
});

test("doesn't update a BEHIND PR that can't merge cleanly", async () => {
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", mergeable: "CONFLICTING" }));

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("BEHIND main, mergeable=CONFLICTING")), logs.join("\n"));
});

test("doesn't update a BEHIND PR until its required checks pass", async () => {
  const running = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Build Solution", { status: "IN_PROGRESS", conclusion: null })) });
  const failed = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) });
  const failedStatus = readyPr({
    mergeStateStatus: "BEHIND",
    headRef: checksOn(HEAD, { __typename: "StatusContext", context: "ci/legacy", state: "FAILURE", createdAt: "x", isRequired: true })
  });
  const otherHead = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn("older", requiredCheck("Build Solution")) });
  const noChecks = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD) });

  const result = await evaluate(running);
  assert.deepEqual(result.updates, []);
  assert.ok(result.logs.some((line) => line.includes("required checks not passed: Build Solution")), result.logs.join("\n"));
  for (const pr of [failed, failedStatus, otherHead, noChecks]) {
    assert.deepEqual((await evaluate(pr)).updates, []);
  }
});

test("judges a BEHIND PR's required checks by their newest runs, and only the required ones", async () => {
  const rerun = checksOn(
    HEAD,
    requiredCheck("Build Solution", { conclusion: "CANCELLED", databaseId: 1 }),
    requiredCheck("Build Solution", { conclusion: "SUCCESS", databaseId: 2 }),
    requiredCheck("Coverage", { conclusion: "SKIPPED", isRequired: false }),
    requiredCheck("Merge same-repo PRs when ready", { status: "IN_PROGRESS", conclusion: null, isRequired: false }),
    { __typename: "StatusContext", context: "ci/legacy", state: "SUCCESS", createdAt: "x", isRequired: true }
  );
  const regressed = checksOn(
    HEAD,
    requiredCheck("Build Solution", { conclusion: "SUCCESS", databaseId: 1 }),
    requiredCheck("Build Solution", { conclusion: "FAILURE", databaseId: 2 })
  );

  const queuedRerun = checksOn(
    HEAD,
    requiredCheck("Build Solution", { conclusion: "SUCCESS", databaseId: 1 }),
    requiredCheck("Build Solution", { status: "QUEUED", conclusion: null, databaseId: 2 })
  );
  // Cancelled before it started (no startedAt), then a later run passed.
  const cancelledWhileQueued = checksOn(
    HEAD,
    requiredCheck("Build Solution", { conclusion: "CANCELLED", startedAt: null, databaseId: 1 }),
    requiredCheck("Build Solution", { conclusion: "SUCCESS", databaseId: 2 })
  );

  assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: rerun }))).updates.length, 1);
  assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: regressed }))).updates.length, 0);
  assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: queuedRerun }))).updates.length, 0);
  assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: cancelledWhileQueued }))).updates.length, 1);
});

test("says so where it shows when a BEHIND PR has no required check at all", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Lint", { isRequired: false })) });
  const { updates, logs } = await evaluate(pr, [], { push: true, requiredChecks: [] });

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("no required check")), logs.join("\n"));
});

test("doesn't flag a head whose CI is still creating its checks", async () => {
  const pr = readyPr({
    mergeStateStatus: "BEHIND",
    headRef: checksOn(HEAD, requiredCheck("Detect Changes", { isRequired: false, status: "IN_PROGRESS", conclusion: null }))
  });
  const { updates, logs } = await evaluate(pr, [], { push: true });

  assert.deepEqual(updates, []);
  assert.ok(!logs.some((line) => line.startsWith("notice: ")), logs.join("\n"));
});

test("doesn't flag a PR event that came before CI created its checks", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Merge same-repo PRs when ready", { isRequired: false })) });
  const { updates, logs } = await evaluate(pr, [], { requiredChecks: [] });

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("no required check")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("notice: ")), logs.join("\n"));
});

test("doesn't update a BEHIND PR while a required check hasn't reported yet", async () => {
  // Branch name has passed; Test Suite's job isn't queued yet, so it has no check run.
  const pr = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Branch name")) });
  const { updates, logs, rulesRequests } = await evaluate(pr, [], { requiredChecks: ["Branch name", "Test Suite"] });

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("required checks not reported yet: Test Suite")), logs.join("\n"));
  assert.deepEqual(rulesRequests, [{ owner: OWNER, repo: "demo", branch: "main", per_page: 100 }]);
});

test("counts a check main's rulesets require even when isRequired doesn't", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", headRef: checksOn(HEAD, requiredCheck("Test Suite", { isRequired: false, conclusion: "FAILURE" })) });
  const { updates, logs } = await evaluate(pr, [], { requiredChecks: ["Test Suite"] });

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("required checks not passed: Test Suite")), logs.join("\n"));
});

test("waits, with a warning, when main's required checks can't be read", async () => {
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { rulesError: new Error("boom") });

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("boom")), logs.join("\n"));
});

test("doesn't update a BEHIND PR with a failed check that isn't required", async () => {
  // Claude Review's post job fails on purpose to hold the PR at UNSTABLE.
  const failedPost = checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Post the review", { isRequired: false, conclusion: "FAILURE" }));
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: failedPost }));

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes(`checks failed on ${HEAD}: Post the review`)), logs.join("\n"));
  for (const conclusion of ["CANCELLED", "TIMED_OUT", "ACTION_REQUIRED", "STARTUP_FAILURE"]) {
    const headRef = checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Coverage", { isRequired: false, conclusion }));
    assert.deepEqual((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef }))).updates, [], conclusion);
  }
  const erroredStatus = checksOn(HEAD, requiredCheck("Build Solution"), { __typename: "StatusContext", context: "ci/legacy", state: "ERROR", createdAt: "x", isRequired: false });
  assert.deepEqual((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: erroredStatus }))).updates, []);
});

test("updates a BEHIND PR once a failed optional check's rerun passes", async () => {
  const headRef = checksOn(
    HEAD,
    requiredCheck("Build Solution"),
    requiredCheck("Coverage", { isRequired: false, conclusion: "FAILURE", databaseId: 1 }),
    requiredCheck("Coverage", { isRequired: false, conclusion: "SUCCESS", databaseId: 2 }),
    requiredCheck("Docs", { isRequired: false, conclusion: "NEUTRAL" })
  );
  assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef }))).updates.length, 1);
});

test("still updates a PR with native auto-merge armed past a failed optional check", async () => {
  // GitHub merges it on its required checks alone, so the failure holds nothing.
  const headRef = checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Coverage", { isRequired: false, conclusion: "FAILURE" }));
  const pr = readyPr({ mergeStateStatus: "BEHIND", autoMergeRequest: { enabledAt: "now" }, copilotReviews: copilotReviewsOf(), headRef });

  assert.equal((await evaluate(pr)).updates.length, 1);
});

test("reads the head's checks from headRef, not the last commit listed", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.some((query) => /headRef\s*\{\s*target\s*\{\s*\.\.\. on Commit\s*\{\s*oid\s+statusCheckRollup/.test(query)), queries.join("\n"));
  assert.ok(!queries.some((query) => query.includes("commits(last")), queries.join("\n"));
});

test("doesn't update a BEHIND PR whose head branch is gone", async () => {
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef: null }));

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("the head's checks aren't reported yet")), logs.join("\n"));
});

// The two jobs' names (#83): the PAT's job, and the pull_request_target job,
// whose run reports on the PR's head.
const SELF_CHECKS = ["Merge same-repo PRs when ready", "Judge a PR event without RELEASE_PR_PAT"];

test("doesn't let a failed run of either of its own jobs hold an update", async () => {
  // A transient failure of a pull_request_target run stays on the head until the next PR event.
  for (const name of SELF_CHECKS) {
    const headRef = checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck(name, { isRequired: false, conclusion: "FAILURE" }));
    assert.equal((await evaluate(readyPr({ mergeStateStatus: "BEHIND", headRef }))).updates.length, 1, name);
  }
});

test("names its own jobs as the checks it leaves out", () => {
  assert.ok(jobLines("merge-when-ready").includes(`    name: ${SELF_CHECKS[0]}`), "merge-when-ready's name");
  assert.ok(jobLines("judge-pr-event").includes(`    name: ${SELF_CHECKS[1]}`), "judge-pr-event's name");
  assert.match(inlineScript(), new RegExp(`const SELF_CHECKS = \\[${SELF_CHECKS.map((name) => `"${name}"`).join(", ")}\\];`));
});

test("takes a 422 from update-branch quietly", async () => {
  const updateError = Object.assign(new Error("expected head sha didn't match current head ref"), { status: 422 });
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { updateError });

  assert.equal(updates.length, 1);
  assert.ok(logs.some((line) => line.includes("Not updating PR #7")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("warns, but doesn't fail, when update-branch fails otherwise", async () => {
  const updateError = Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 });
  const { logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { updateError });

  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("Resource not accessible")), logs.join("\n"));
});

test("brings a PR with native auto-merge armed up to date without a review", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", autoMergeRequest: { enabledAt: "now" }, copilotReviews: copilotReviewsOf(), headRefName: "docs/release-notes" });
  const { updates, merges } = await evaluate(pr);

  assert.equal(updates.length, 1);
  assert.deepEqual(merges, []);
});

test("leaves a PR with native auto-merge armed alone when it's up to date", async () => {
  const { updates, merges, logs } = await evaluate(readyPr({ autoMergeRequest: { enabledAt: "now" } }));

  assert.deepEqual(updates, []);
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("auto-merge is already enabled")), logs.join("\n"));
});

// Dependabot's PR, armed by dependabot-auto-merge.yml.
function dependabotPr(overrides = {}) {
  return readyPr({
    mergeStateStatus: "BEHIND",
    author: { login: "dependabot" },
    autoMergeRequest: { enabledAt: "now" },
    copilotReviews: copilotReviewsOf(),
    ...overrides
  });
}
const DEPENDABOT_COMMITS = [{ sha: HEAD, author: { login: "dependabot[bot]" } }];

test("asks Dependabot to rebase its own BEHIND PR instead of updating it", async () => {
  const { updates, posted } = await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS });

  assert.deepEqual(updates, []);
  assert.equal(posted.length, 1);
  assert.equal(posted[0].issue_number, 7);
  assert.match(posted[0].body, /^@dependabot rebase\n/);
  assert.ok(posted[0].body.includes(`<!-- pr-automerge:dependabot-rebase ${HEAD} -->`), posted[0].body);
});

test("asks Dependabot to rebase only once per head", async () => {
  const asked = [{ user: { login: POSTER }, body: `@dependabot rebase\n\n<!-- pr-automerge:dependabot-rebase ${HEAD} -->` }];
  const askedBefore = [
    { user: { login: POSTER }, body: "@dependabot rebase\n\n<!-- pr-automerge:dependabot-rebase older -->" },
    { user: { login: POSTER }, body: null }
  ];

  const again = await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS, comments: asked });
  assert.deepEqual(again.posted, []);
  assert.deepEqual(again.updates, []);
  assert.ok(again.logs.some((line) => line.includes("already asked to rebase " + HEAD)), again.logs.join("\n"));
  assert.equal((await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS, comments: askedBefore })).posted.length, 1);
});

test("doesn't count a rebase marker someone else posted", async () => {
  const forged = [
    { user: { login: "stranger" }, body: `<!-- pr-automerge:dependabot-rebase ${HEAD} -->` },
    { user: null, body: `<!-- pr-automerge:dependabot-rebase ${HEAD} -->` }
  ];
  const { posted } = await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS, comments: forged });

  assert.equal(posted.length, 1);
});

test("updates a BEHIND Dependabot PR someone else pushed to", async () => {
  const prCommits = [...DEPENDABOT_COMMITS, { sha: "fix", author: { login: "mpaulosky" } }];
  const { updates, posted } = await evaluate(dependabotPr(), [], { prCommits });

  assert.equal(updates.length, 1);
  assert.deepEqual(posted, []);
});

test("doesn't ask Dependabot to rebase without RELEASE_PR_PAT", async () => {
  const { posted } = await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS, pat: false });

  assert.deepEqual(posted, []);
});

// ── Dependabot's PR without auto-merge armed waits for a person ──
// dependabot-auto-merge.yml arms auto-merge on the updates it lets through, and
// leaves the rest (a major update) for a person to review and merge. PR
// Auto-Merge doesn't merge one of those: it says so once per PR, in a comment
// posted with GITHUB_TOKEN, and does nothing else with it: no Copilot ask, no
// Claude, no update, no `@dependabot rebase`, no exhaustion comment, no merge.
const DEPENDABOT_LOGINS = ["dependabot", "dependabot[bot]"];
const unarmedDependabotPr = (login, overrides = {}) =>
  readyPr({ author: { login }, autoMergeRequest: null, mergeStateStatus: "CLEAN", ...overrides });
const HOLD_BODY = `PR Auto-Merge doesn't merge this PR: auto-merge isn't armed.\n\n${DEPENDABOT_HOLD_MARKER}`;
// A hold comment by login (null: a deleted account), as REST lists it and as the comments query reports it.
const holdCommentBy = (login) => ({ user: login === null ? null : { login }, body: HOLD_BODY });
const holdNodeBy = (login) => askedBy(login, 60, HOLD_BODY);

function assertHeld(result, label) {
  const why = `${label}\n${result.logs.join("\n")}`;
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.updates, [], why);
  // Nothing through the PAT: no `@dependabot rebase`, and no hold comment either.
  assert.deepEqual(result.posted, [], why);
  assert.deepEqual(result.requests, [], why);
  assert.deepEqual(result.asked, [], why);
  assert.deepEqual(result.addedLabels, [], why);
  assert.deepEqual(result.exhaustionPosts, [], why);
  assert.equal(result.holdPosts.length, 1, why);
  assert.equal(result.holdPosts[0].issue_number, 7, why);
  assert.ok(result.holdPosts[0].body.includes(DEPENDABOT_HOLD_MARKER), result.holdPosts[0].body);
  assert.doesNotMatch(result.holdPosts[0].body, /^@dependabot/m);
  assert.ok(
    result.logs.some((line) => line.includes("PR #7") && /auto-merge/i.test(line) && /(by hand|a person)/i.test(line)),
    why
  );
}

test("holds Dependabot's PR that auto-merge isn't armed on, where it would merge, for a person", async () => {
  for (const login of DEPENDABOT_LOGINS) {
    assertHeld(await evaluate(unarmedDependabotPr(login), [], { prCommits: DEPENDABOT_COMMITS }), login);
    // The hold comment goes through GITHUB_TOKEN, so it doesn't need the PAT.
    assertHeld(await evaluate(unarmedDependabotPr(login), [], { prCommits: DEPENDABOT_COMMITS, pat: false }), `${login}, no PAT`);
    assertHeld(await evaluate(unarmedDependabotPr(login), [], { prCommits: DEPENDABOT_COMMITS, push: true }), `${login}, sweep`);
  }
});

test("holds Dependabot's unarmed PR only once", async () => {
  for (const login of DEPENDABOT_LOGINS) {
    const pr = unarmedDependabotPr(login, { comments: commentsOf(holdNodeBy(ACTIONS)) });
    const result = await evaluate(pr, [], { prCommits: DEPENDABOT_COMMITS, comments: [holdCommentBy("github-actions[bot]")] });
    const why = `${login}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.holdPosts, [], why);
    assert.deepEqual(result.posted, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.updates, [], why);
    assert.deepEqual(result.requests, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
  }
});

test("doesn't count a hold marker someone else posted", async () => {
  for (const other of ["stranger", POSTER, null]) {
    const pr = unarmedDependabotPr("dependabot", { comments: commentsOf(holdNodeBy(other)) });
    const result = await evaluate(pr, [], { prCommits: DEPENDABOT_COMMITS, comments: [holdCommentBy(other)] });
    assertHeld(result, `marker by ${other}`);
  }
});

test("holds Dependabot's unarmed BEHIND PR without updating it or asking Dependabot to rebase", async () => {
  const foreign = [...DEPENDABOT_COMMITS, { sha: "fix", author: { login: "mpaulosky" } }];
  for (const login of DEPENDABOT_LOGINS) {
    for (const prCommits of [DEPENDABOT_COMMITS, foreign]) {
      const result = await evaluate(unarmedDependabotPr(login, { mergeStateStatus: "BEHIND" }), [], { prCommits });
      assertHeld(result, `${login}, ${prCommits.length} commits`);
    }
  }
});

test("holds Dependabot's unarmed PR at an exhausted review loop, with no exhaustion comment", async () => {
  for (const login of DEPENDABOT_LOGINS) {
    const result = await evaluate(unarmedDependabotPr(login, { copilotReviews: exhaustedCopilot() }), [], { prCommits: DEPENDABOT_COMMITS });
    assertHeld(result, login);
  }
});

test("holds Dependabot's unarmed grouped and security PRs the same way", async () => {
  const kinds = [
    { title: "Bump the nuget group with 4 updates", labels: labelled("dependencies", ".NET") },
    { title: "Bump the npm_and_yarn group across 1 directory with 2 updates", labels: labelled("dependencies", "javascript") },
    { title: "Bump System.Text.Json from 8.0.0 to 8.0.5 [security]", labels: labelled("dependencies", "security") },
    { title: "Bump actions/checkout from 4 to 5", labels: labelled("dependencies", "github_actions") }
  ];
  for (const login of DEPENDABOT_LOGINS) {
    for (const kind of kinds) {
      assertHeld(await evaluate(unarmedDependabotPr(login, kind), [], { prCommits: DEPENDABOT_COMMITS }), `${login}: ${kind.title}`);
    }
  }
});

test("finds a hold comment that scrolled off the last 100 comments, and posts no second one", async () => {
  const filler = Array.from({ length: 149 }, (_, i) => ({ user: { login: "stranger" }, body: `comment ${i}` }));
  const pr = unarmedDependabotPr("dependabot[bot]", { comments: { totalCount: 150, nodes: [] } });
  const held = await evaluate(pr, [], { prCommits: DEPENDABOT_COMMITS, comments: [holdCommentBy("github-actions[bot]"), ...filler] });
  assert.deepEqual(held.holdPosts, [], held.logs.join("\n"));
  assert.deepEqual(held.merges, []);
  assert.equal(held.commentRequests.length, 1);
  // And with none among all 150, it posts the one.
  const none = await evaluate(pr, [], { prCommits: DEPENDABOT_COMMITS, comments: [...filler, { user: { login: "stranger" }, body: "hi" }] });
  assertHeld(none, "none among 150");
});

test("posts no hold comment when the comments can't be read in full, and still doesn't merge", async () => {
  const pr = unarmedDependabotPr("dependabot", { comments: { totalCount: 150, nodes: [] } });
  for (const [why, options] of [
    ["a failed read", { allCommentsError: Object.assign(new Error("Server Error"), { status: 500 }) }],
    ["a short read", { comments: [holdCommentBy("stranger")] }]
  ]) {
    const result = await evaluate(pr, [], { prCommits: DEPENDABOT_COMMITS, ...options });
    const logs = result.logs.join("\n");
    assert.deepEqual(result.holdPosts, [], `${why}\n${logs}`);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.updates, [], why);
    assert.deepEqual(result.posted, [], why);
    assert.ok(result.logs.some((line) => line.startsWith("warning: Couldn't read PR #7's comments")), `${why}\n${logs}`);
    assert.ok(!result.logs.some((line) => line.startsWith("failed: ")), `${why}\n${logs}`);
  }
});

test("doesn't hold a PR whose author only looks like Dependabot", async () => {
  for (const login of ["dependabot-preview-fan", "notdependabot[bot]", "dependabot[bot]-fan", "xdependabot"]) {
    const { merges, holdPosts, logs } = await evaluate(readyPr({ author: { login } }));
    assert.equal(merges.length, 1, `${login}\n${logs.join("\n")}`);
    assert.deepEqual(holdPosts, [], login);
  }
});

test("doesn't hold Dependabot's PR that auto-merge is armed on", async () => {
  for (const login of DEPENDABOT_LOGINS) {
    for (const mergeStateStatus of ["BEHIND", "CLEAN"]) {
      const { holdPosts, merges } = await evaluate(dependabotPr({ author: { login }, mergeStateStatus }), [], { prCommits: DEPENDABOT_COMMITS });
      assert.deepEqual(holdPosts, [], `${login}, ${mergeStateStatus}`);
      assert.deepEqual(merges, [], `${login}, ${mergeStateStatus}`);
    }
  }
});

// ── The hold waits for Dependabot Auto-Merge, and is taken down once armed ──
// dependabot-auto-merge.yml arms a patch or minor PR from its own run, which
// takes some seconds after the PR opens or gets a new head (a Dependabot
// rebase can drop the armed request). A run that read the PR before the
// arming landed would post a permanent hold comment on a PR that then merges
// itself. So the hold comment waits until that workflow's runs for the head
// have finished, and reads the PR again before posting. A hold comment on a
// PR seen armed later is deleted, so a later disarm holds it again.
const DEPENDABOT_REQUEST = (request) => request.workflow_id === "dependabot-auto-merge.yml";

function assertWaited(result, label) {
  const why = `${label}\n${result.logs.join("\n")}`;
  assert.deepEqual(result.holdPosts, [], why);
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.updates, [], why);
  assert.deepEqual(result.posted, [], why);
  assert.deepEqual(result.requests, [], why);
  assert.deepEqual(result.asked, [], why);
  assert.deepEqual(result.exhaustionPosts, [], why);
  assert.ok(!result.logs.some((line) => line.startsWith("failed: ")), why);
}

test("posts no hold comment while Dependabot Auto-Merge hasn't finished with the head", async () => {
  for (const dependabotRuns of [[], [{ status: "queued" }], [{ status: "in_progress" }],
    [{ status: "completed", conclusion: "success" }, { status: "waiting" }]]) {
    for (const push of [false, true]) {
      const result = await evaluate(unarmedDependabotPr("dependabot[bot]"), [], { prCommits: DEPENDABOT_COMMITS, dependabotRuns, push });
      const label = `${JSON.stringify(dependabotRuns)}, push ${push}`;
      assertWaited(result, label);
      assert.deepEqual(result.runRequests.filter(DEPENDABOT_REQUEST).map((request) => request.head_sha), [HEAD], label);
      assert.ok(result.logs.some((line) => line.includes("PR #7") && line.includes("Dependabot Auto-Merge")), `${label}\n${result.logs.join("\n")}`);
    }
  }
});

test("posts no hold comment when auto-merge is armed while the hold is decided", async () => {
  // autoMergeRequest is null on the reads before the run check and set on the one after it.
  const armed = unarmedDependabotPr("dependabot", { autoMergeRequest: { enabledAt: "now" } });
  for (const snapshots of [[unarmedDependabotPr("dependabot"), unarmedDependabotPr("dependabot"), armed]]) {
    const result = await evaluate(snapshots, [], { prCommits: DEPENDABOT_COMMITS });
    assertWaited(result, `${snapshots.length} reads`);
    assert.deepEqual(result.deletedComments, []);
  }
});

test("posts no hold comment when the PR's head moved while the hold is decided", async () => {
  const moved = unarmedDependabotPr("dependabot", { headRefOid: "def456" });
  const result = await evaluate([unarmedDependabotPr("dependabot"), unarmedDependabotPr("dependabot"), moved], [], { prCommits: DEPENDABOT_COMMITS });
  assertWaited(result, "moved head");
});

test("posts no hold comment when Dependabot Auto-Merge's runs can't be read, and still doesn't merge", async () => {
  const result = await evaluate(unarmedDependabotPr("dependabot"), [], {
    prCommits: DEPENDABOT_COMMITS,
    dependabotRunsError: Object.assign(new Error("Server Error"), { status: 500 })
  });
  assertWaited(result, "unreadable runs");
  assert.ok(result.logs.some((line) => line.startsWith("warning: Couldn't read Dependabot Auto-Merge's runs")), result.logs.join("\n"));
});

test("holds once Dependabot Auto-Merge has finished with the head and left it unarmed, whatever its conclusion", async () => {
  for (const conclusion of ["success", "skipped", "failure", "cancelled"]) {
    const result = await evaluate(unarmedDependabotPr("dependabot"), [], { prCommits: DEPENDABOT_COMMITS, dependabotRuns: [{ status: "completed", conclusion }] });
    assertHeld(result, conclusion);
  }
});

test("takes the hold comment down once auto-merge is armed, and holds again when it's disarmed", async () => {
  const record = { ...holdNodeBy(ACTIONS), databaseId: 4242 };
  for (const mergeStateStatus of ["CLEAN", "BEHIND"]) {
    const armed = dependabotPr({ mergeStateStatus, comments: commentsOf(askedBy("stranger", 90, "hi"), record) });
    const result = await evaluate(armed, [], { prCommits: DEPENDABOT_COMMITS });
    const why = `${mergeStateStatus}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 4242 }], why);
    assert.deepEqual(result.holdPosts, [], why);
    assert.deepEqual(result.merges, [], why);
  }
  // Disarmed, with the record gone: held again.
  assertHeld(await evaluate(unarmedDependabotPr("dependabot"), [], { prCommits: DEPENDABOT_COMMITS }), "disarmed");
});

test("takes down only github-actions' hold comment, and reads nothing more for an armed PR without one", async () => {
  for (const other of ["stranger", POSTER, null]) {
    const armed = dependabotPr({ mergeStateStatus: "CLEAN", comments: commentsOf({ ...holdNodeBy(other), databaseId: 4243 }) });
    const result = await evaluate(armed, [], { prCommits: DEPENDABOT_COMMITS });
    assert.deepEqual(result.deletedComments, [], `${other}\n${result.logs.join("\n")}`);
    assert.deepEqual(result.commentRequests, [], `${other}`);
  }
});

test("finds a hold comment to take down past the last 100 comments, and a failed delete only warns", async () => {
  const filler = Array.from({ length: 149 }, (_, i) => ({ id: i + 1, user: { login: "stranger" }, body: `comment ${i}` }));
  const armed = dependabotPr({ mergeStateStatus: "CLEAN", comments: { totalCount: 150, nodes: [] } });
  const held = { id: 4244, ...holdCommentBy("github-actions[bot]") };
  const result = await evaluate(armed, [], { prCommits: DEPENDABOT_COMMITS, comments: [held, ...filler] });
  assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 4244 }], result.logs.join("\n"));

  const failed = await evaluate(armed, [], {
    prCommits: DEPENDABOT_COMMITS,
    comments: [held, ...filler],
    deleteCommentError: Object.assign(new Error("Server Error"), { status: 500 })
  });
  assert.deepEqual(failed.merges, []);
  assert.ok(failed.logs.some((line) => line.startsWith("warning: Couldn't take down PR #7's hold comment")), failed.logs.join("\n"));
  assert.ok(!failed.logs.some((line) => line.startsWith("failed: ")), failed.logs.join("\n"));
});

test("asks again while GitHub still computes the merge state", async () => {
  const unknown = readyPr({ mergeStateStatus: "UNKNOWN" });
  const { merges, graphqlRequests } = await evaluate([readyPr(), unknown, unknown, readyPr()]);

  assert.equal(merges.length, 1);
  assert.equal(graphqlRequests, 4);
});

test("gives up on an UNKNOWN merge state after a few tries", async () => {
  const unknown = readyPr({ mergeStateStatus: "UNKNOWN" });
  const { merges, graphqlRequests, logs } = await evaluate([readyPr(), unknown]);

  assert.deepEqual(merges, []);
  assert.equal(graphqlRequests, 6);
  assert.ok(logs.some((line) => line.includes("mergeStateStatus=UNKNOWN")), logs.join("\n"));
});

test("a push to main sweeps the open PRs and brings the ready ones up to date", async () => {
  const { updates, listRequests } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { push: true });

  assert.equal(updates.length, 1);
  assert.deepEqual(
    listRequests.map(({ sort, direction }) => ({ sort, direction })),
    [{ sort: "created", direction: "asc" }],
    "the sweep lists open PRs oldest first"
  );
});

test("a sweep brings only one ready BEHIND PR up to date, the first listed", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const { updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8, 9] });

  assert.deepEqual(updates.map((update) => update.pull_number), [7]);
  assert.ok(logs.some((line) => line.includes("Waiting on PR #8") && line.includes("already brought PR #7 up to date")), logs.join("\n"));
  assert.ok(logs.some((line) => line.includes("Waiting on PR #9")), logs.join("\n"));
});

test("a sweep that asks Dependabot to rebase the first BEHIND PR leaves the next one waiting", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const byNumber = { 7: [dependabotPr()], 8: [behind] };
  const { updates, posted, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], prCommits: DEPENDABOT_COMMITS, byNumber });

  assert.equal(posted.length, 1);
  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("Waiting on PR #8") && line.includes("already brought PR #7 up to date")), logs.join("\n"));
});

test("a sweep moves on to the next BEHIND PR when Dependabot was already asked for the first's head", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const byNumber = { 7: [dependabotPr()], 8: [behind] };
  const asked = [{ user: { login: POSTER }, body: `@dependabot rebase\n\n<!-- pr-automerge:dependabot-rebase ${HEAD} -->` }];
  const { updates, posted } = await evaluate(behind, [], { push: true, openPrs: [7, 8], prCommits: DEPENDABOT_COMMITS, comments: asked, byNumber });

  assert.deepEqual(posted, []);
  assert.deepEqual(updates.map((update) => update.pull_number), [8]);
});

test("a sweep tries the next BEHIND PR when updating the first fails with a 422", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const { updates } = await evaluate(behind, [], { push: true, openPrs: [7, 8], updateError: Object.assign(new Error("head moved"), { status: 422 }) });

  assert.deepEqual(updates.map((update) => update.pull_number), [7, 8]);
});

test("a sweep that merges a later PR leaves the earlier BEHIND one for the merge's push", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const byNumber = { 7: [behind], 8: [readyPr()] };
  const { updates, merges, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], byNumber });

  assert.deepEqual(merges.map((merge) => merge.pull_number), [8]);
  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("Waiting on PR #7") && line.includes("this sweep merged PR #8")), logs.join("\n"));
});

test("a sweep reads a candidate again before its update, and skips one no longer ready", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const drafted = readyPr({ mergeStateStatus: "BEHIND", isDraft: true });
  // PR 7 is read twice while the sweep evaluates it, then is turned back into a draft.
  const byNumber = { 7: [behind, behind, drafted], 8: [behind] };
  const { updates } = await evaluate(behind, [], { push: true, openPrs: [7, 8], byNumber });

  assert.deepEqual(updates.map((update) => update.pull_number), [8]);
});

test("a sweep merges a candidate that is CLEAN when read again, and updates no other", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  // PR 7 is read twice while the sweep evaluates it, then is CLEAN (someone brought it up to date).
  const byNumber = { 7: [behind, behind, readyPr()], 8: [behind] };
  const { merges, updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], byNumber });

  assert.deepEqual(merges.map((merge) => merge.pull_number), [7]);
  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("Waiting on PR #8") && line.includes("this sweep merged PR #7")), logs.join("\n"));
});

test("a sweep updates the next candidate when reading one again throws, then fails the run", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const byNumber = { 7: [behind, behind, new Error("Server error reading PR #7")], 8: [behind] };
  const { updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], byNumber });

  assert.deepEqual(updates.map((update) => update.pull_number), [8]);
  assert.ok(logs.some((line) => line.startsWith("failed: ") && line.includes("#7")), logs.join("\n"));
});

test("a sweep still makes its update when evaluating another PR throws, then fails the run", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const { updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], readErrors: [8] });

  assert.deepEqual(updates.map((update) => update.pull_number), [7]);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("PR #8") && line.includes("Server error")), logs.join("\n"));
  assert.ok(logs.some((line) => line.startsWith("failed: ") && line.includes("#8")), logs.join("\n"));
});

for (const [name, error] of [
  ["a 401", Object.assign(new Error("Bad credentials"), { status: 401 })],
  [
    "a 403 rate limit",
    Object.assign(new Error("You have exceeded a secondary rate limit"), { status: 403, response: { headers: { "retry-after": "60" } } })
  ],
  ["a 403 with no requests left", Object.assign(new Error("Forbidden"), { status: 403, response: { headers: { "x-ratelimit-remaining": "0" } } })],
  ["a 429", Object.assign(new Error("Too many requests"), { status: 429 })],
  ["a GraphQL RATE_LIMITED error", Object.assign(new Error("rate limited"), { errors: [{ type: "RATE_LIMITED" }] })]
]) {
  test(`a sweep stops at ${name}, which holds for the whole run`, async () => {
    const behind = readyPr({ mergeStateStatus: "BEHIND" });
    const byNumber = { 7: [behind], 8: [error], 9: [behind] };

    const thrown = await evaluate(behind, [], { push: true, openPrs: [7, 8, 9], byNumber }).then(() => null, (e) => e);

    assert.equal(thrown, error);
    assert.equal(thrown.observed.reads[9], undefined, "PR 9 is never read");
    assert.deepEqual(thrown.observed.updates, [], "no update is made");
  });
}

test("a sweep treats a 403 that isn't a rate limit as one PR's error, and still makes its update", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const forbidden = Object.assign(new Error("Resource not accessible by integration"), { status: 403, response: { headers: {} } });
  const byNumber = { 7: [behind], 8: [forbidden] };
  const { updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], byNumber });

  assert.deepEqual(updates.map((update) => update.pull_number), [7]);
  assert.ok(logs.some((line) => line.startsWith("failed: ") && line.includes("#8")), logs.join("\n"));
});

test("a sweep stops when its update hits a rate limit, without trying the next candidate", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const updateError = Object.assign(new Error("You have exceeded a secondary rate limit"), { status: 403, response: { headers: { "retry-after": "60" } } });

  const thrown = await evaluate(behind, [], { push: true, openPrs: [7, 8], updateError }).then(() => null, (e) => e);

  assert.equal(thrown, updateError);
  assert.deepEqual(thrown.observed.updates.map((update) => update.pull_number), [7]);
});

test("a sweep whose update fails tries the next candidate, then fails the run", async () => {
  const behind = readyPr({ mergeStateStatus: "BEHIND" });
  const updateError = Object.assign(new Error("Server error"), { status: 502 });
  const { updates, logs } = await evaluate(behind, [], { push: true, openPrs: [7, 8], updateError });

  assert.deepEqual(updates.map((update) => update.pull_number), [7, 8]);
  assert.ok(logs.some((line) => line.startsWith("failed: ") && line.includes("#7") && line.includes("#8")), logs.join("\n"));
});

test("a PR event's update that hits a rate limit is only a warning", async () => {
  const updateError = Object.assign(new Error("Too many requests"), { status: 429 });
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { updateError });

  assert.equal(updates.length, 1);
  assert.ok(logs.some((line) => line.startsWith("warning: Couldn't bring PR #7 up to date")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed: ")), logs.join("\n"));
});

test("a PR event still brings its own PR up to date", async () => {
  const { updates } = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }));

  assert.equal(updates.length, 1);
});

test("evaluates a PR on a Claude Review run of an older commit", async () => {
  // Claude Review reviewed rev, which merge1, the PR's head now, covers.
  const workflowRun = { name: "Claude Review", head_sha: "rev" };
  const associated = [{ number: 7, state: "open", head: { sha: "merge1" } }, { number: 8, state: "closed", head: { sha: "x" } }];
  const { merges } = await evaluate(mergedPr("merge1"), [], { workflowRun, associated });

  assert.deepEqual(merges.map((merge) => merge.pull_number), [7]);
});

test("ignores another workflow's run of a commit that is no longer the head", async () => {
  const workflowRun = { name: "Build and Test Suite", head_sha: "rev" };
  const associated = [{ number: 7, state: "open", head: { sha: "merge1" } }];
  const { merges, logs } = await evaluate(mergedPr("merge1"), [], { workflowRun, associated });

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("No open pull request")), logs.join("\n"));
});

test("runs on a push to main", () => {
  const workflow = readFileSync(WORKFLOW, "utf8");

  assert.match(workflow, /\n {2}push:\n {4}branches: \[main\]\n/);
});

// The comments that say what the PAT and GITHUB_TOKEN do.
// A repo's owner sets up RELEASE_PR_PAT from them, so they must say the PAT
// adds review:claude and needs Pull requests (or Issues) write to do it, and
// that GITHUB_TOKEN takes the label off.

// The comment lines directly above the first line matching `anchor`, as one
// string with the comment markers and line breaks removed.
function commentAbove(anchor) {
  const lines = readFileSync(WORKFLOW, "utf8").split("\n");
  const at = lines.findIndex((line) => anchor.test(line));
  assert.notEqual(at, -1, `pr-automerge.yml has no line matching ${anchor}`);
  const block = [];
  for (let i = at - 1; i >= 0 && /^\s*(#|\/\/)/.test(lines[i]); i--) {
    block.unshift(lines[i].replace(/^\s*(#|\/\/)\s?/, "").trim());
  }
  return block.join(" ").replace(/\s+/g, " ");
}

// Which client makes each API call. A PAT is the
// owner's account, whose 5,000 REST requests an hour everything acting as the
// owner shares, so only the calls GitHub must treat as a person's use it:
// the ones that have to start another workflow, and `@dependabot rebase`, and
// the one Copilot review request, which GitHub should
// treat as a person's. Every other call is made with GITHUB_TOKEN, which has an
// allowance of its own for this repo.
const PAT_CALLS = [
  "pulls.merge",
  "pulls.updateBranch",
  "issues.addLabels",
  "issues.createComment",
  "users.getAuthenticated",
  "graphql"
];
// Both clients make these: GITHUB_TOKEN's graphql reads the PR and the PAT's
// graphql requests Copilot's review; GITHUB_TOKEN posts the record that Copilot
// was asked and the PAT `@dependabot rebase`.
const BOTH_CALLS = ["graphql", "issues.createComment"];
const TOKEN_CALLS = [
  "graphql",
  "issues.createComment",
  "pulls.list",
  "pulls.listCommits",
  "repos.getBranchRules",
  "repos.listPullRequestsAssociatedWithCommit",
  "repos.compareCommitsWithBasehead",
  "git.getCommit",
  "git.getTree",
  "issues.listEvents",
  "issues.listComments",
  "issues.removeLabel",
  "issues.deleteComment",
  "repos.getCollaboratorPermissionLevel",
  "actions.listWorkflowRuns",
  "actions.listWorkflowRunsForRepo"
];

// The script with its // comments taken out, so a client named in a comment isn't a call.
function scriptCode() {
  return inlineScript()
    .split("\n")
    .map((line) => line.replace(/(^|\s)\/\/.*$/, "$1"))
    .join("\n");
}

test("pins which client makes each call: the PAT's six calls, GITHUB_TOKEN's reads and its record comment", () => {
  const code = scriptCode();
  const used = { patClient: new Set(), github: new Set() };
  for (const [, client, call] of code.matchAll(/\b(github|patClient)\.(graphql|paginate|rest\.\w+\.\w+)/g)) {
    used[client].add(call.replace(/^rest\./, ""));
  }

  // paginate is only ever GITHUB_TOKEN's; the PAT's graphql is the one Copilot request.
  assert.ok(!used.patClient.has("paginate"), "patClient.paginate");
  assert.ok(used.patClient.has("graphql"), "patClient.graphql requests Copilot's review");
  assert.deepEqual([...used.patClient].sort(), [...PAT_CALLS].sort(), "calls made through patClient");
  const tokenNames = [...used.github].filter((name) => name !== "paginate").sort();
  assert.deepEqual(tokenNames, [...TOKEN_CALLS].sort(), "calls made through github");
  assert.deepEqual(PAT_CALLS.filter((name) => TOKEN_CALLS.includes(name)).sort(), [...BOTH_CALLS].sort(), "calls on both lists");
});

test("has no client but github and patClient in front of .rest, so a read can't go through an alias", () => {
  const code = scriptCode();
  const clients = new Set([...code.matchAll(/([\w$]+)\.rest\./g)].map((match) => match[1]));

  assert.deepEqual([...clients].sort(), ["github", "patClient"]);
  assert.ok(!/eventsClient/.test(code), "eventsClient is gone: github is GITHUB_TOKEN's client now");
});

test("makes the one PAT client from PAT_TOKEN and nothing else, and none on a PR event", () => {
  const code = scriptCode();

  assert.equal(code.match(/getOctokit\(/g)?.length, 1);
  assert.match(code, /const patClient = prEvent \? null : getOctokit\(process\.env\.PAT_TOKEN\);/);
  assert.match(code, /const prEvent = Boolean\(context\.payload\.pull_request\);/);
});

// Every call on the PAT must be one of PAT_CALLS, and every call on
// GITHUB_TOKEN one that isn't.
function assertClients({ calls }, scenario) {
  assert.ok(calls.length > 0, `${scenario}: no calls`);
  for (const { client, call } of calls) {
    if (client === "pat") {
      assert.ok(PAT_CALLS.includes(call), `${scenario}: ${call} went through the PAT`);
    } else {
      assert.ok(BOTH_CALLS.includes(call) || !PAT_CALLS.includes(call), `${scenario}: ${call} went through GITHUB_TOKEN`);
      assert.ok(TOKEN_CALLS.includes(call), `${scenario}: ${call} is missing from TOKEN_CALLS`);
    }
  }
}

const patCallsOf = ({ calls }) => calls.filter(({ client }) => client === "pat").map(({ call }) => call);
const tokenCallsOf = ({ calls }) => calls.filter(({ client }) => client === "token").map(({ call }) => call);

test("makes every read with GITHUB_TOKEN and only the PAT's six calls with the PAT", async () => {
  const exhausted = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-3", reviewBody: CLAUDE_MARKER }),
    labels: labelled("enhancement", CLAUDE_LABEL)
  });
  const workflowRun = { name: "Claude Review", head_sha: "rev" };
  const associated = [{ number: 7, state: "open", head: { sha: "merge1" } }];
  const scenarios = {
    "a ready merge": { run: await evaluate(readyPr()), pat: ["pulls.merge"], token: ["graphql"] },
    "an update of a BEHIND PR": {
      run: await evaluate(readyPr({ mergeStateStatus: "BEHIND" })),
      pat: ["pulls.updateBranch"],
      token: ["graphql"]
    },
    "a sweep that updates a BEHIND PR": {
      run: await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { push: true }),
      pat: ["pulls.updateBranch"],
      token: ["pulls.list", "graphql", "repos.getBranchRules"]
    },
    "a rebase request to Dependabot": {
      run: await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS }),
      pat: ["users.getAuthenticated", "issues.createComment"],
      token: ["pulls.listCommits", "issues.listComments"]
    },
    "calling in Claude when Copilot's quota is used up": {
      run: await evaluate(readyPr({ copilotReviews: DECLINED })),
      pat: ["issues.addLabels"],
      token: ["graphql"]
    },
    "asking Copilot once, then calling in Claude when the request is dropped": {
      run: await evaluate(readyPr({ copilotReviews: copilotReviewsOf("one") })),
      pat: ["graphql", "issues.addLabels"],
      token: ["graphql", "issues.createComment"]
    },
    "taking review:claude off, documenting the exhausted loop and merging it with a thread open": {
      run: await evaluate(exhausted),
      pat: ["pulls.merge"],
      token: ["issues.removeLabel", "issues.createComment"]
    },
    "deleting this run's exhaustion comment when another run's is ahead of it": {
      run: await evaluate(exhausted, [], { exhaustionRival: true }),
      pat: ["pulls.merge"],
      token: ["issues.removeLabel", "issues.createComment", "issues.deleteComment"]
    },
    "reading the permission of the login that added review:claude after an exhausted loop, which holds its unreviewed head": {
      run: await evaluate(
        readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 3600), exhaustionComment("2026-01-02T01:00:00Z")) }),
        [labelEventAt("labeled", CLAUDE_LABEL, "2026-01-02T00:30:00Z", "colleague")],
        { permissions: { colleague: "read" } }
      ),
      pat: [],
      token: ["issues.listEvents", "repos.getCollaboratorPermissionLevel"]
    },
    "a workflow_run event on a clean merge from main": {
      run: await evaluate(mergedPr("merge1"), [], { workflowRun, associated }),
      pat: ["pulls.merge"],
      token: [
        "repos.listPullRequestsAssociatedWithCommit",
        "repos.compareCommitsWithBasehead",
        "git.getCommit",
        "git.getTree"
      ]
    }
  };

  for (const [name, { run: result, pat, token }] of Object.entries(scenarios)) {
    assertClients(result, name);
    assert.deepEqual([...new Set(patCallsOf(result))].sort(), [...pat].sort(), `${name}: the PAT's calls`);
    for (const call of token) {
      assert.ok(tokenCallsOf(result).includes(call), `${name}: ${call} should go through GITHUB_TOKEN`);
    }
  }
});

test("reads a head's workflow runs with GITHUB_TOKEN when no check is required, and adds review:claude with the PAT", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Build Solution", { isRequired: false }));
  const result = await evaluate(readyPr({ copilotReviews: DECLINED, headRef }), [], { push: true, requiredChecks: [] });

  assertClients(result, "no required check");
  assert.ok(tokenCallsOf(result).includes("actions.listWorkflowRunsForRepo"), JSON.stringify(result.calls));
  assert.deepEqual(patCallsOf(result), ["issues.addLabels"]);
});

test("makes no PAT call at all when it writes nothing", async () => {
  const failing = { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) };
  const result = await evaluate(readyPr(failing));

  assertClients(result, "a run that writes nothing");
  assert.deepEqual(patCallsOf(result), []);
  assert.ok(tokenCallsOf(result).length > 0);
});

// The workflow's own text: the token each client is made from, and the
// permissions GITHUB_TOKEN's reads need.
function workflowLines() {
  return readFileSync(WORKFLOW, "utf8").split("\n");
}

test("authenticates github with GITHUB_TOKEN and the PAT client with RELEASE_PR_PAT, falling back to GITHUB_TOKEN", () => {
  const lines = workflowLines();

  assert.ok(lines.some((line) => /^\s*github-token: \$\{\{ secrets\.GITHUB_TOKEN \}\}\s*$/.test(line)), "with: github-token");
  assert.ok(
    lines.some((line) => /^\s*PAT_TOKEN: \$\{\{ secrets\.RELEASE_PR_PAT \|\| secrets\.GITHUB_TOKEN \}\}\s*$/.test(line)),
    "env: PAT_TOKEN"
  );
  assert.ok(!lines.some((line) => /EVENTS_TOKEN/.test(line)), "EVENTS_TOKEN is gone");
  assert.ok(!lines.some((line) => /^\s*github-token: .*RELEASE_PR_PAT/.test(line)), "with: github-token is not the PAT");
});

// The lines of a job in pr-automerge.yml, the job's own key line left out.
function jobLines(id) {
  const lines = workflowLines();
  const job = lines.findIndex((line) => new RegExp(`^ {2}${id}:\\s*$`).test(line));
  assert.notEqual(job, -1, `pr-automerge.yml has no ${id} job`);
  const end = lines.findIndex((line, index) => index > job && /^ {2}[a-z][\w-]*:\s*$/.test(line));
  return lines.slice(job + 1, end === -1 ? undefined : end);
}

// The scopes a job's permissions: block grants.
function jobPermissions(id) {
  const lines = jobLines(id);
  const at = lines.findIndex((line) => /^ {4}permissions:\s*$/.test(line));
  assert.notEqual(at, -1, `${id} has no permissions: block`);
  const granted = {};
  for (const line of lines.slice(at + 1)) {
    if (line.trim() === "" || line.trim().startsWith("#")) {
      continue;
    }
    const match = line.match(/^ {6}([a-z-]+): (read|write|none)\s*$/);
    if (!match) {
      break;
    }
    granted[match[1]] = match[2];
  }
  return granted;
}

test("grants the workflow nothing, and each job the permissions GITHUB_TOKEN's reads need", () => {
  // The workflow level grants nothing, so a job added later gets no token
  // scope it doesn't ask for (River's audit, #10).
  const topLevel = workflowLines().filter((line) => /^permissions:/.test(line));
  assert.deepEqual(topLevel, ["permissions: {}"], "pr-automerge.yml's workflow-level permissions");

  // issues: label events and comments; actions: workflow runs; checks and
  // statuses: the head's check runs and commit statuses in the GraphQL read;
  // pull-requests: write takes review:claude off, and merges without a PAT.
  const reads = { issues: "read", actions: "read", checks: "read", statuses: "read", "pull-requests": "write" };
  assert.deepEqual(jobPermissions("merge-when-ready"), { ...reads, contents: "write" });
  // The pull_request_target job merges and updates nothing (#83), so it
  // reads the PR's commits with contents: read.
  assert.deepEqual(jobPermissions("judge-pr-event"), { ...reads, contents: "read" });
});

test("says in the comment above github-token that GITHUB_TOKEN makes the reads and takes review:claude off at MAX_CLAUDE_ROUNDS", () => {
  const comment = commentAbove(/^\s*github-token: /);

  assert.match(comment, /GITHUB_TOKEN/);
  assert.match(comment, /review:claude/);
  assert.match(comment, /MAX_CLAUDE_ROUNDS/);
});

test("says in the patClient comment that the PAT adds review:claude and needs Pull requests (or Issues) write", () => {
  const comment = commentAbove(/^\s*const patClient = /);

  assert.match(comment, /\badd(s|ed)?\b[^.]*review:claude|review:claude[^.]*\badd(s|ed)?\b/);
  assert.match(comment, /RELEASE_PR_PAT|\bthe PAT\b/);
  assert.match(comment, /pull[ -]requests/i);
  assert.match(comment, /\bwrite\b/i);
});

// ── Resolved bot threads nobody replied to: a notice, never a hold ──────────

const UNREPLIED = "resolved without a reply";
const CLAUDE_REVIEW_BODY = CLAUDE_MARKER + "\nNo findings.";

const unrepliedNotices = (logs) => logs.filter((line) => line.startsWith("notice: PR #7") && line.includes(UNREPLIED));

test("merges a PR with a resolved Copilot thread nobody replied to, and logs a notice naming path:line and the url", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy({ login: COPILOT, resolved: true, path: "src/a.py", line: 12, url: "https://github.com/octo/repo/pull/7#discussion_r99" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  const notices = unrepliedNotices(logs);
  assert.equal(notices.length, 1, logs.join("\n"));
  assert.ok(notices[0].includes("src/a.py:12") && notices[0].includes("https://github.com/octo/repo/pull/7#discussion_r99"), notices[0]);
  assert.ok(notices[0].includes("PROCESS.md"), notices[0]);
});

test("logs the notice for a resolved Claude Review thread nobody replied to", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1", reviewBody: CLAUDE_REVIEW_BODY, resolved: true, path: "b.py", line: 3 })
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.ok(unrepliedNotices(logs).some((line) => line.includes("b.py:3")), logs.join("\n"));
});

test("logs no notice for a resolved bot thread that has a reply", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(
      { login: COPILOT, resolved: true, replies: [OWNER] },
      { login: ACTIONS, review: "claude-1", reviewBody: CLAUDE_REVIEW_BODY, resolved: true, replies: [OWNER] }
    )
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("counts a reply by the opener itself as no reply", async () => {
  const pr = readyPr({ reviewThreads: threadsBy({ login: COPILOT, resolved: true, replies: [COPILOT] }) });
  const { logs } = await evaluate(pr);

  assert.equal(unrepliedNotices(logs).length, 1, logs.join("\n"));
});

test("logs no notice for a person's resolved thread, one with no author or another bot's", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(
      { login: OWNER, resolved: true },
      { login: null, resolved: true },
      { login: "dependabot", kind: "Bot", resolved: true },
      { login: COPILOT, kind: "User", resolved: true }
    )
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("logs no notice for a github-actions thread whose review is not Claude Review's", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy({ login: ACTIONS, review: "other-1", reviewBody: "Some other workflow's review.", resolved: true })
  });
  const { logs } = await evaluate(pr);

  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("logs no notice for a resolved thread with more comments than were read", async () => {
  const pr = readyPr({ reviewThreads: threadsBy({ login: COPILOT, resolved: true, total: 11 }) });
  const { logs } = await evaluate(pr);

  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("an unresolved bot thread still waits and logs no notice", async () => {
  const pr = readyPr({ reviewThreads: threadsBy(COPILOT, { login: COPILOT, resolved: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("names at most three unreplied threads in the notice and counts the rest", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(...[1, 2, 3, 4, 5].map((line) => ({ login: COPILOT, resolved: true, path: `f${line}.py`, line })))
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  const notices = unrepliedNotices(logs);
  assert.equal(notices.length, 1, logs.join("\n"));
  for (const named of ["f1.py:1", "f2.py:2", "f3.py:3", "and 2 more"]) {
    assert.ok(notices[0].includes(named), notices[0]);
  }
  assert.ok(!notices[0].includes("f4.py") && !notices[0].includes("f5.py"), notices[0]);
});

test("escapes control, bidi and zero-width characters in a thread's path in the notice, as the Python status line does", async () => {
  const path = "a\nb\x1b[31m\u202Ec\u200Bd\x7F\x85.py";
  const { merges, logs } = await evaluate(readyPr({ reviewThreads: threadsBy({ login: COPILOT, resolved: true, path, line: 4 }) }));

  assert.equal(merges.length, 1, logs.join("\n"));
  const notices = unrepliedNotices(logs);
  assert.equal(notices.length, 1, logs.join("\n"));
  assert.ok(notices[0].includes("a\\nb\\x1b[31m\\u202ec\\u200bd\\x7f\\x85.py:4"), notices[0]);
  assert.ok(!/[\u0000-\u0008\u000B-\u001F\u007F-\u009F\u200B\u202E]/u.test(notices[0].replace(/\n/g, "")), notices[0]);
});

test("names a thread by line ?? originalLine and strips [bot] from the opener's login", async () => {
  const thread = threadsBy({ login: COPILOT + "[bot]", resolved: true, path: "d.py", kind: "Bot" }).nodes[0];
  thread.line = null;
  thread.originalLine = 9;
  const { merges, logs } = await evaluate(readyPr({ reviewThreads: { totalCount: 1, nodes: [thread] } }));

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.ok(unrepliedNotices(logs).some((line) => line.includes("d.py:9")), logs.join("\n"));
});

test("old thread nodes without comments or a path log no notice and don't throw", async () => {
  const pr = readyPr({ reviewThreads: { totalCount: 2, nodes: [{ isResolved: true }, { isResolved: true, comments: null }] } });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("asks GraphQL for each thread's path, comments, their authors and their review's body", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.length > 0);
  for (const query of queries) {
    const threads = query.slice(query.indexOf("reviewThreads(first: 100)"));
    for (const field of ["path", "originalLine", "comments(first:", "totalCount", "url", "__typename", "pullRequestReview", "body"]) {
      assert.ok(threads.includes(field), `reviewThreads lacks ${field}\n${query}`);
    }
  }
});

// ── Claude reviews only where Copilot can't ────────
// A PR never gets both reviewers' reviews. review:claude means "call Claude in",
// and only where Copilot can't review the PR: its quota note is on the head, or
// it was asked, the ask settled and no request is pending (copilotGone). While
// Copilot can review it is ignored: PR Auto-Merge takes it off at once, whoever
// added it, and Claude Review starts no paid review (claude-review.yml).

// review:claude on a PR whose head Copilot hasn't reviewed (it reviewed an older commit), with the label added
// by a person and Copilot still available unless the overrides say otherwise.
const labelOn = (overrides = {}) =>
  readyPr({ copilotReviews: copilotReviewsOf("older"), labels: labelled(CLAUDE_LABEL), quotaNotes: false, ...overrides });
const claudeLabelRemoval = [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }];
const ADDED_AT = "2026-01-01T00:00:00Z";
const mentions = (logs, ...fragments) => logs.some((line) => fragments.every((fragment) => line.includes(fragment)));

test("takes review:claude off in the same run while Copilot's request is pending, whoever added the label, and logs why", async () => {
  for (const login of [OWNER, POSTER, "github-actions[bot]", "stranger"]) {
    const pr = labelOn({ reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) });
    const { removedLabels, addedLabels, merges, logs } = await evaluate(pr, [labelEventAt("labeled", CLAUDE_LABEL, ADDED_AT, login)]);

    assert.deepEqual(removedLabels, claudeLabelRemoval, login);
    assert.deepEqual(addedLabels, [], login);
    assert.deepEqual(merges, [], login);
    assert.ok(mentions(logs, "PR #7", CLAUDE_LABEL, "Copilot"), `${login}: ${logs.join("\n")}`);
  }
});

test("takes review:claude off a PR Copilot was asked for less than 30 seconds ago", async () => {
  const { removedLabels, logs } = await evaluate(labelOn({ comments: commentsOf(askedBy(ACTIONS, 5)) }));

  assert.deepEqual(removedLabels, claudeLabelRemoval);
  assert.ok(mentions(logs, "PR #7", "30 seconds"), logs.join("\n"));
});

test("takes review:claude off a PR Copilot was never asked for, and says so", async () => {
  const { removedLabels, logs } = await evaluate(labelOn(), [labelEventAt("labeled", CLAUDE_LABEL, ADDED_AT)]);

  assert.deepEqual(removedLabels, claudeLabelRemoval);
  assert.ok(mentions(logs, "PR #7", "not been asked"), logs.join("\n"));
});

test("takes review:claude off a PR whose record of Copilot's ask can't be read, and says so", async () => {
  const { removedLabels, logs } = await evaluate(labelOn({ comments: undefined }));

  assert.deepEqual(removedLabels, claudeLabelRemoval);
  assert.ok(mentions(logs, "PR #7", "couldn't be read"), logs.join("\n"));
});

test("takes review:claude off even from a draft or a red PR, since the removal precedes any check that ends the run", async () => {
  for (const overrides of [{ isDraft: true }, { mergeStateStatus: "UNSTABLE" }]) {
    const { removedLabels, merges } = await evaluate(labelOn(overrides));

    assert.deepEqual(removedLabels.map((params) => params.name), [CLAUDE_LABEL], JSON.stringify(overrides));
    assert.deepEqual(merges, []);
  }
});

test("leaves review:claude alone on a fork PR and on a PR into another branch, whatever Copilot can do", async () => {
  for (const overrides of [{ isCrossRepository: true }, { baseRefName: "release" }, { state: "MERGED" }]) {
    assert.deepEqual((await evaluate(labelOn(overrides))).removedLabels, [], JSON.stringify(overrides));
  }
});

test("takes review:claude off in a sweep too, and a failed removal is a warning, never a failed run", async () => {
  const sweep = await evaluate(labelOn(), [], { push: true });
  assert.deepEqual(sweep.removedLabels, claudeLabelRemoval);

  const refused = Object.assign(new Error("Resource not accessible"), { status: 403 });
  const { logs } = await evaluate(labelOn(), [], { removeLabelError: refused });
  assert.ok(logs.some((line) => line.startsWith("warning: Couldn't remove review:claude")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed:")), logs.join("\n"));
});

test("leaves review:claude on where Copilot can't review: its note on the head, or gone", async () => {
  const noted = await evaluate(labelOn({ copilotReviews: DECLINED }));
  const gone = await evaluate(labelOn({ ...COPILOT_GONE() }));

  assert.deepEqual(noted.removedLabels, []);
  assert.deepEqual(gone.removedLabels, []);
  // A stalled head still gets Claude as before: the label is on, so nothing more to add, and the PR waits for the review.
  assert.deepEqual(gone.merges, []);
  assert.ok(mentions(gone.logs, "PR #7"), gone.logs.join("\n"));
});

test("takes review:claude off when Copilot is gone but has really reviewed the head, since its budget is back", async () => {
  const pr = labelOn({ copilotReviews: copilotReviewsOf(HEAD), ...COPILOT_GONE() });
  const { removedLabels, logs } = await evaluate(pr);

  assert.deepEqual(removedLabels, claudeLabelRemoval);
  assert.ok(logs.some((line) => line.includes("Copilot has reviewed the head")), logs.join("\n"));
});

test("a Claude review of the head counts only where Copilot can't review: gone covers it, a pending request does not", async () => {
  const claude = { copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(HEAD), labels: labelled(CLAUDE_LABEL), quotaNotes: false };
  const gone = await evaluate(readyPr({ ...claude, ...COPILOT_GONE() }));
  assert.equal(gone.merges.length, 1);
  assert.deepEqual(gone.removedLabels, []);

  const pending = await evaluate(readyPr({ ...claude, reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) }));
  assert.deepEqual(pending.merges, []);
  assert.deepEqual(pending.removedLabels, claudeLabelRemoval);
});

test("never adds review:claude while Copilot can review, and removes nothing from a PR without it", async () => {
  const pending = await evaluate(readyPr({ copilotReviews: copilotReviewsOf("older"), reviewRequests: COPILOT_PENDING, comments: commentsOf(askedBy(ACTIONS, 3600)) }));

  assert.deepEqual(pending.addedLabels, []);
  assert.deepEqual(pending.removedLabels, []);
});

// pr-automerge.yml starts on a label event too, so a label added by a person is dealt with at once, not at the next
// event; no other label starts it.
function triggerTypes() {
  const lines = workflowLines();
  const start = lines.findIndex((line) => /^ {2}pull_request_target:/.test(line));
  const types = lines.slice(start).find((line) => /^\s*types:/.test(line));
  return types.replace(/^\s*types:\s*\[|\]\s*(#.*)?$/g, "").split(",").map((type) => type.trim());
}

// A job's `if:` evaluated for an event; the expression is read out of the workflow. A
// pull_request_target event runs judge-pr-event, and every other event merge-when-ready (#83).
function jobRuns({ job = "judge-pr-event", eventName = "pull_request_target", ref = "refs/heads/main", action, label } = {}) {
  const lines = jobLines(job);
  const at = lines.findIndex((line) => /^ {4}if:/.test(line));
  assert.notEqual(at, -1, `${job} has no if:`);
  let expression = lines[at].replace(/^ {4}if:\s*/, "");
  if (/^[>|][-+]?$/.test(expression.trim())) {
    expression = "";
    for (const line of lines.slice(at + 1)) {
      if (line.trim() !== "" && line.search(/\S/) <= 4) break;
      expression += " " + line.trim();
    }
  }
  expression = expression.replace(/^\s*\$\{\{\s*|\s*\}\}\s*$/g, "").replace(/!=/g, "!==").replace(/(?<![!=])==(?!=)/g, "===");
  const github = { event_name: eventName, ref, event: { action, label: { name: label } } };
  return Boolean(new Function("github", `return (${expression});`)(github));
}

const JOBS = ["judge-pr-event", "merge-when-ready"];
// The jobs that run for an event.
const jobsFor = (event) => JOBS.filter((job) => jobRuns({ ...event, job }));

test("starts on a labeled event, and the job runs for it only when the label is review:claude", () => {
  assert.ok(triggerTypes().includes("labeled"), triggerTypes().join(","));
  assert.ok(!triggerTypes().includes("unlabeled"), "removing a label makes no PR ready, so it starts nothing");
  assert.deepEqual(jobsFor({ action: "labeled", label: CLAUDE_LABEL }), ["judge-pr-event"]);
  assert.deepEqual(jobsFor({ action: "labeled", label: "enhancement" }), []);
});

test("a PR event runs only the job with no PAT, every other event only the PAT's job, and a manual sweep only from main", () => {
  for (const action of triggerTypes().filter((type) => type !== "labeled")) {
    assert.deepEqual(jobsFor({ action }), ["judge-pr-event"], action);
  }
  for (const eventName of ["push", "workflow_run", "schedule"]) {
    assert.deepEqual(jobsFor({ eventName, action: eventName === "workflow_run" ? "completed" : undefined }), ["merge-when-ready"], eventName);
  }
  assert.deepEqual(jobsFor({ eventName: "workflow_dispatch", ref: "refs/heads/main" }), ["merge-when-ready"]);
  assert.deepEqual(jobsFor({ eventName: "workflow_dispatch", ref: "refs/heads/feature" }), []);
});

// The harness runs the script as the job that really runs each event (#159's review): a PR event as judge-pr-event,
// every other event as merge-when-ready, with that id in GITHUB_JOB and context.job, as Actions sets them.
test("runs each event as the job its if: picks, with that job's id in GITHUB_JOB and context.job", async () => {
  for (const action of triggerTypes().filter((type) => type !== "labeled")) {
    assert.deepEqual(jobsFor({ action }), [jobFor(true)], action);
  }
  for (const eventName of ["push", "workflow_run"]) {
    assert.deepEqual(jobsFor({ eventName, action: eventName === "workflow_run" ? "completed" : undefined }), [jobFor(false)], eventName);
  }

  const seen = [];
  for (const options of [{ prEvent: true }, {}, { push: true }]) {
    const { context } = await evaluate(readyPr(), [], options);
    seen.push([context.eventName, process.env.GITHUB_EVENT_NAME, context.job, process.env.GITHUB_JOB]);
  }
  assert.deepEqual(seen, [
    ["pull_request_target", "pull_request_target", "judge-pr-event", "judge-pr-event"],
    ["workflow_run", "workflow_run", "merge-when-ready", "merge-when-ready"],
    ["push", "push", "merge-when-ready", "merge-when-ready"]
  ]);
});

// What the script may read of the run it's in: these process.env names and context members, and nothing else. Which
// job runs it (GITHUB_JOB, context.job), the event's name (GITHUB_EVENT_NAME, context.eventName) or anything else of
// the run's is left out on purpose: the script tells a PR event by its payload, so both jobs run the same code on it,
// and a new read of the run's identity fails here, whatever the harness sets.
const ENV_READS = [
  "COPILOT_ASK_POLL_MS", "COPILOT_ASK_REREAD_MS", "COPILOT_ASK_WAIT_MS", "EXHAUSTION_REREAD_MS", "HAS_RELEASE_PR_PAT",
  "MERGE_STATE_RETRY_MS", "PAT_TOKEN"
];
const CONTEXT_READS = ["payload", "repo"];

test("reads only its own env names and context's payload and repo, never which job or event runs it", () => {
  // StatusContext's `context` field, in the GraphQL query, is text, not a read.
  const code = scriptCode().replace(/(\.\.\. on StatusContext \{\s*)context\b/g, "$1");

  const env = [...code.matchAll(/(?<![\w$])process\b(\s*\.\s*env\s*\.\s*([A-Za-z_$][\w$]*))?/g)];
  for (const [text, member, name] of env) {
    assert.ok(member, `process read other than process.env.NAME: ${text}`);
    assert.ok(ENV_READS.includes(name), `process.env.${name} is not a read the script may make`);
  }
  assert.deepEqual([...new Set(env.map((match) => match[2]))].sort(), ENV_READS);

  const reads = [...code.matchAll(/(?<![\w$.])context\b(\s*\.\s*([A-Za-z_$][\w$]*))?/g)];
  for (const [text, member, name] of reads) {
    assert.ok(member, `context read other than context.member: ${text}`);
    assert.ok(CONTEXT_READS.includes(name), `context.${name} is not a read the script may make`);
  }
  assert.deepEqual([...new Set(reads.map((match) => match[2]))].sort(), CONTEXT_READS);
});

// ── #83: the pull_request_target job holds no PAT ───────────────────────────
// A PR event, a fork's PR's included, runs judge-pr-event, which names no environment and holds no secret but
// GITHUB_TOKEN. It judges the PR as merge-when-ready does and makes its GITHUB_TOKEN calls, but leaves each call the
// PAT makes to merge-when-ready's next run: the workflow_run of a workflow every type of PR event starts
// (PrAutomergeTriggersTests in tests/Workflows.Tests), or a sweep. Each test runs the same PR on both events.

const leftForPat = (logs, what) => logs.some((line) => line.startsWith(`Leaving ${what} for PR #7 to the next run with RELEASE_PR_PAT`));
// No PAT client was made and no call went through one, and nothing said the PAT is missing: the job just has none.
function patless(result) {
  const why = result.logs.join("\n");
  assert.deepEqual(result.patTokens, [], why);
  assert.deepEqual(patCallsOf(result), [], why);
  assert.ok(!result.logs.some((line) => line.includes("RELEASE_PR_PAT is not set")), why);
  assert.ok(!result.logs.some((line) => line.startsWith("failed: ")), why);
}

test("a PR event leaves a ready PR's merge to the PAT's job, whose workflow_run merges it", async () => {
  const onPr = await evaluate(readyPr(), [], { prEvent: true });
  const onRun = await evaluate(readyPr());

  patless(onPr);
  assert.deepEqual(onPr.merges, []);
  assert.ok(leftForPat(onPr.logs, "the merge"), onPr.logs.join("\n"));
  assert.deepEqual(onRun.merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }]);
});

test("a PR event leaves a ready BEHIND PR's update to the PAT's job", async () => {
  const onPr = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }), [], { prEvent: true });
  const onRun = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }));

  patless(onPr);
  assert.deepEqual(onPr.updates, []);
  assert.ok(leftForPat(onPr.logs, "the update from main"), onPr.logs.join("\n"));
  assert.equal(onRun.updates.length, 1);
});

test("a PR event leaves `@dependabot rebase` to the PAT's job, and doesn't read the PAT's login", async () => {
  const onPr = await evaluate(dependabotPr(), [], { prEvent: true, prCommits: DEPENDABOT_COMMITS });
  const onRun = await evaluate(dependabotPr(), [], { prCommits: DEPENDABOT_COMMITS });

  patless(onPr);
  assert.deepEqual(onPr.posted, []);
  assert.ok(leftForPat(onPr.logs, "the update from main"), onPr.logs.join("\n"));
  assert.equal(onRun.posted.length, 1);
});

test("a PR event leaves the ask for Copilot's review to the PAT's job, and posts no record of an ask it didn't make", async () => {
  const onPr = await evaluate(readyPr(unreviewed), [], { prEvent: true });
  const onRun = await evaluate(readyPr(unreviewed));

  patless(onPr);
  assert.deepEqual(onPr.asked, []);
  assert.deepEqual(onPr.requests, []);
  assert.deepEqual(onPr.addedLabels, []);
  assert.ok(leftForPat(onPr.logs, "the ask for Copilot's review"), onPr.logs.join("\n"));
  assert.equal(onRun.asked.length, 1);
  assert.equal(onRun.requests.length, 1);
});

test("a PR event at an exhausted loop leaves the ask to the PAT's job, before documenting the unreviewed head", async () => {
  const onPr = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [], { prEvent: true });
  const onRun = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }));

  patless(onPr);
  assert.deepEqual(onPr.asked, []);
  assert.deepEqual(onPr.exhaustionPosts, []);
  assert.ok(!onPr.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), onPr.logs.join("\n"));
  assert.ok(leftForPat(onPr.logs, "the ask for Copilot's review"), onPr.logs.join("\n"));
  assert.equal(onRun.asked.length, 1);
  heldUnreviewed(onRun);
});

test("a PR event leaves calling in Claude to the PAT's job", async () => {
  const onPr = await evaluate(readyPr({ copilotReviews: DECLINED }), [], { prEvent: true });
  const onRun = await evaluate(readyPr({ copilotReviews: DECLINED }));

  patless(onPr);
  assert.deepEqual(onPr.addedLabels, []);
  assert.ok(leftForPat(onPr.logs, `adding ${CLAUDE_LABEL}`), onPr.logs.join("\n"));
  assert.equal(onRun.addedLabels.length, 1);
});

test("a PR event still makes GITHUB_TOKEN's calls: it takes review:claude off and documents an exhausted loop", async () => {
  const label = await evaluate(labelOn(), [labelEventAt("labeled", CLAUDE_LABEL, ADDED_AT)], { prEvent: true });
  patless(label);
  assert.deepEqual(label.removedLabels, claudeLabelRemoval);

  // A reviewed head at an exhausted loop: the comment is posted, and the merge is left to the PAT's job.
  const exhausted = await evaluate(readyPr({ copilotReviews: exhaustedReviewed() }), [], { prEvent: true });
  patless(exhausted);
  assert.equal(exhausted.exhaustionPosts.length, 1, exhausted.logs.join("\n"));
  assert.deepEqual(exhausted.merges, []);
  assert.ok(leftForPat(exhausted.logs, "the merge"), exhausted.logs.join("\n"));
});

// ── A person's open threads still hold the merge at an exhausted loop ───────

const CLAUDE_BOT_THREAD = { login: ACTIONS, reviewBody: CLAUDE_MARKER };
const heldByPerson = (logs) => logs.some((line) => line.includes("PR #7") && /opened by a person/.test(line));

test("an exhausted loop's merge waits for an unresolved thread a person opened, and the comment is posted once", async () => {
  const pr = readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy(OWNER) });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(heldByPerson(logs), logs.join("\n"));
});

test("an exhausted loop merges with Copilot's and Claude's unresolved threads still open", async () => {
  const pr = readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy(COPILOT, CLAUDE_BOT_THREAD, { login: COPILOT, kind: "Bot", resolved: true }) });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(!heldByPerson(logs), logs.join("\n"));
});

test("a person's thread holds an exhausted loop's merge when bots' threads are open too", async () => {
  const pr = readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy(COPILOT, OWNER, CLAUDE_BOT_THREAD) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(heldByPerson(logs) && logs.some((line) => line.includes("1 unresolved")), logs.join("\n"));
});

test("a thread whose author can't be read, or that has no opening comment, holds an exhausted loop's merge", async () => {
  const noOpening = { totalCount: 1, nodes: [{ isResolved: false, path: "src/a.py", line: 3, originalLine: 3, comments: { totalCount: 0, nodes: [] } }] };
  for (const reviewThreads of [threadsBy({ login: null }), noOpening]) {
    const { merges, logs } = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads }));

    assert.deepEqual(merges, []);
    assert.ok(heldByPerson(logs), logs.join("\n"));
  }
});

test("only Copilot's and Claude Review's threads are bots': a user named like Copilot and an unmarked github-actions thread hold", async () => {
  for (const author of [{ login: COPILOT, kind: "User" }, { login: ACTIONS, kind: "Bot" }, { login: ACTIONS, kind: "Bot", reviewBody: "Another workflow's review." }, { login: "dependabot", kind: "Bot" }]) {
    const { merges } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), reviewThreads: threadsBy(author) }));

    assert.deepEqual(merges, [], JSON.stringify(author));
  }
});

test("a person's thread, once resolved, no longer holds an exhausted loop's merge", async () => {
  const { merges } = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy({ login: OWNER, resolved: true }, COPILOT) }));

  assert.equal(merges.length, 1);
});

test("more review threads than one page at an exhausted loop hold the merge, with a notice naming the PR", async () => {
  const many = threadsBy(...Array.from({ length: 100 }, () => COPILOT));
  const { merges, logs } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), reviewThreads: { ...many, totalCount: 150 } }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("PR #7") && /by hand/.test(line)), logs.join("\n"));
});

test("the exhaustion comment lists both kinds of thread and marks the ones that hold the merge", async () => {
  const pr = readyPr({
    copilotReviews: exhaustedCopilot(),
    reviewThreads: threadsBy(
      { login: COPILOT, path: "src/bot.py", line: 4, body: "A bot's finding" },
      { login: OWNER, path: "src/person.py", line: 9, body: "A person's remark" }
    )
  });
  const body = exhaustionBody(await evaluate(pr));
  const bullets = bulletsOf(body);
  const person = bullets.find((bullet) => bullet.includes("src/person.py:9"));
  const bot = bullets.find((bullet) => bullet.includes("src/bot.py:4"));

  assert.ok(person && bot, body);
  assert.ok(person.includes("(holds the merge)"), person);
  assert.ok(!bot.includes("holds the merge"), bot);
  assert.match(body, /Copilot or Claude Review[^.]*no longer hold|no longer hold[^.]*Copilot or Claude Review/i);
});

test("the exhaustion comment lists a person's threads before the bots', so the 50-bullet cut never drops them", async () => {
  const bots = Array.from({ length: 60 }, (_, index) => ({ login: COPILOT, path: `src/f${index}.py`, line: index + 1, body: `Finding ${index}` }));
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), reviewThreads: threadsBy(...bots, { login: OWNER, path: "src/last.py", line: 1, body: "A person's remark" }) });
  const bullets = bulletsOf(exhaustionBody(await evaluate(pr)));

  assert.ok(bullets[0].includes("src/last.py:1") && bullets[0].includes("(holds the merge)"), bullets[0]);
  assert.ok(bullets.length <= 51);
});

test("below exhaustion a person's thread holds as before, and so does a bot's", async () => {
  const reviews = copilotReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 });
  for (const author of [OWNER, COPILOT]) {
    const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: reviews, reviewThreads: threadsBy(author) }));

    assert.deepEqual(merges, [], author);
    assert.deepEqual(exhaustionPosts, [], author);
  }
});

// ── The comment names the head, and says whether a review covers it ────────

test("the exhaustion comment says the head was not reviewed when no review covers it, and that the PR waits for a person (#125)", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot() })));

  assert.ok(body.includes(`The head \`${HEAD.slice(0, 7)}\` was not reviewed.`), body);
  assert.ok(body.includes("the PR isn't merged without a review of its head, so it waits for a person"), body);
  assert.ok(body.includes("review and merge it by hand"), body);
  assert.ok(!body.includes("the PR merges once"), body);
  // Mal's A2 on #142: where Copilot can still review the head, the PR waits for that review too.
  const available = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 5)) })));
  assert.ok(available.includes("so it waits for Copilot's review of it or for a person"), available);
});

test("the exhaustion comment says the head was reviewed when a review covers it, and that the PR merges once ready", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)) })));

  assert.ok(body.includes(`The head \`${HEAD.slice(0, 7)}\` was reviewed.`), body);
  assert.ok(!body.includes("was not reviewed"), body);
  assert.ok(body.includes("the PR merges once its required checks pass"), body);
  assert.ok(!body.includes("waits for a person"), body);
});

test("the exhaustion comment names the commit a clean merge of main sits on, and says the head itself wasn't reviewed", async () => {
  const pr = mergedPr("merge1", { copilotReviews: copilotReviewsOf(dirty("one"), dirty("two"), dirty("rev")) });
  const body = exhaustionBody(await evaluate(pr));

  assert.match(body, /The head `merge1` was not itself reviewed/);
  assert.ok(body.includes("`rev`"), body);
  assert.ok(!body.includes("The head `merge1` was not reviewed."), body);
});

test("the exhaustion comment advises adding review:claude again only where Copilot can't review the head", async () => {
  const gone = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 3600)) })));
  const available = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 5)) })));

  assert.ok(gone.includes(`add \`${CLAUDE_LABEL}\` again`), gone);
  assert.ok(!available.includes(`add \`${CLAUDE_LABEL}\` again to`) && !available.includes("To start a new loop"), available);
  assert.ok(available.includes("starts no new loop while Copilot can review the head"), available);
});

test("the unreviewed head is held at an exhausted loop, and a reviewed one merged (#125)", async () => {
  heldUnreviewed(await evaluate(readyPr({ copilotReviews: exhaustedCopilot() })));
  assert.equal((await evaluate(readyPr({ copilotReviews: exhaustedReviewed() }))).merges.length, 1);
});

// ── The comment is accurate and posted when the PR is ready ─────────────────

test("the exhaustion comment says review:claude is off when the removal succeeded, or was already off", async () => {
  const removed = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), labels: labelled(CLAUDE_LABEL) })));
  const absent = exhaustionBody(await evaluate(readyPr({ copilotReviews: exhaustedCopilot() })));

  for (const body of [removed, absent]) {
    assert.ok(body.includes(`\`${CLAUDE_LABEL}\` is off`), body);
    assert.ok(!body.includes("is being removed"), body);
  }
});

test("the exhaustion comment says review:claude is being removed when the removal failed", async () => {
  const removeLabelError = Object.assign(new Error("Resource not accessible"), { status: 403 });
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), labels: labelled(CLAUDE_LABEL) }), [], { removeLabelError });
  const body = exhaustionBody(result);

  assert.ok(body.includes(`\`${CLAUDE_LABEL}\` is being removed`), body);
  assert.ok(!body.includes(`\`${CLAUDE_LABEL}\` is off`), body);
  heldUnreviewed(result);
});

test("the exhaustion comment of a reviewed head waits until the PR is not BEHIND, has no conflict and its required checks are green", async () => {
  const running = checksOn(HEAD, requiredCheck("Build Solution", { status: "IN_PROGRESS", conclusion: null }));
  const failing = checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" }));
  const cases = {
    "a required check still running": { mergeStateStatus: "BLOCKED", headRef: running },
    "a required check failed": { mergeStateStatus: "UNSTABLE", headRef: failing },
    "a conflict": { mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" },
    "mergeability still unknown": { mergeable: "UNKNOWN", mergeStateStatus: "UNKNOWN" }
  };
  for (const [name, overrides] of Object.entries(cases)) {
    const { exhaustionPosts, merges } = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), ...overrides }));

    assert.deepEqual(exhaustionPosts, [], name);
    assert.deepEqual(merges, [], name);
  }
  // BEHIND is brought up to date first; the comment follows on the new head.
  const behind = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), mergeStateStatus: "BEHIND" }));
  assert.deepEqual(behind.exhaustionPosts, []);
  assert.equal(behind.updates.length, 1);
  // Ready: the comment, then the merge.
  const ready = await evaluate(readyPr({ copilotReviews: exhaustedReviewed() }));
  assert.equal(ready.exhaustionPosts.length, 1);
  assert.equal(ready.merges.length, 1);
});

test("a person's thread doesn't keep the comment from a PR that is BEHIND, whose update goes ahead", async () => {
  const behind = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy(OWNER), mergeStateStatus: "BEHIND" }));

  assert.equal(behind.updates.length, 1);
  assert.deepEqual(behind.merges, []);
  const ready = await evaluate(readyPr({ copilotReviews: exhaustedReviewed(), reviewThreads: threadsBy(OWNER) }));
  assert.equal(ready.exhaustionPosts.length, 1);
  assert.deepEqual(ready.merges, []);
});

test("a new dirty round after the comment gets a new comment", async () => {
  const reviews = copilotReviewsOf(
    dirty("one", { at: "2026-01-02T00:00:00Z" }),
    dirty("two", { at: "2026-01-02T00:01:00Z" }),
    dirty("three", { at: "2026-01-02T00:02:00Z" }),
    dirty(HEAD, { at: "2026-01-04T00:00:00Z" })
  );
  const { exhaustionPosts } = await evaluate(readyPr({ copilotReviews: reviews, comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")) }));

  assert.equal(exhaustionPosts.length, 1);
  assert.ok(exhaustionPosts[0].body.includes("was reviewed."), exhaustionPosts[0].body);
});

// ── A Copilot review with only a body is a clean round ──────────────────────

const bodyOnly = (oid, at) => ({ oid, threads: 0, at });
function withBody(reviews, index, body) {
  reviews.nodes[index] = { ...reviews.nodes[index], body };
  return reviews;
}
const NO_COMMENTS_BODY = "Copilot reviewed 4 out of 4 changed files in this pull request and generated no comments.";

test("a Copilot review with only a body and no inline comments is a clean round: it ends the count", async () => {
  const reviews = withBody(copilotReviewsOf(dirty("one", { at: "2026-01-02T00:00:00Z" }), dirty("two", { at: "2026-01-02T00:01:00Z" }), bodyOnly("three", "2026-01-02T00:02:00Z"), dirty("four", { at: "2026-01-02T00:03:00Z" })), 2, NO_COMMENTS_BODY);
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ copilotReviews: reviews }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), logs.join("\n"));
});

test("a body-only Copilot review of the head merges it below exhaustion, with nothing documented", async () => {
  const reviews = withBody(copilotReviewsOf(dirty("one", { at: "2026-01-02T00:00:00Z" }), dirty("two", { at: "2026-01-02T00:01:00Z" }), bodyOnly(HEAD, "2026-01-02T00:02:00Z")), 2, NO_COMMENTS_BODY);
  const { merges, exhaustionPosts } = await evaluate(readyPr({ copilotReviews: reviews }));

  assert.equal(merges.length, 1);
  assert.deepEqual(exhaustionPosts, []);
});

// ── An exhaustion comment is read in full, not from the last 100 comments ───

const restComment = (comment, id = 1) => ({
  id: comment.databaseId ?? id,
  user: { login: comment.author.login === ACTIONS ? "github-actions[bot]" : comment.author.login },
  body: comment.body,
  created_at: comment.createdAt
});
const fillerRest = (count) => Array.from({ length: count }, (_, index) => ({ id: 1000 + index, user: { login: "someone" }, body: "Looks good.", created_at: "2026-01-02T05:00:00Z" }));
// The last page of 100 of a PR with 150 comments, none of them the exhaustion comment.
const scrolledOff = () => ({ totalCount: 150, nodes: Array.from({ length: 100 }, () => askedBy("someone", 3600, "Looks good.")) });
const MARKER_COMMENT_AT = "2026-01-03T00:00:00Z";

test("pages through the comments of an exhausted loop whose marker scrolled off the last 100, and finds it", async () => {
  const allComments = [restComment(exhaustionComment(MARKER_COMMENT_AT)), ...fillerRest(149)];
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: scrolledOff() }), [], { allComments });
  const { exhaustionPosts, commentRequests, logs } = result;

  assert.ok(commentRequests.length >= 1, "the comments were read in full");
  assert.equal(commentRequests[0].issue_number, 7);
  assert.deepEqual(exhaustionPosts, [], "documented already: no second comment");
  heldUnreviewed(result);
  assert.ok(!logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("pages through the comments, finds no marker, and documents the exhaustion once", async () => {
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: scrolledOff() }), [], { allComments: fillerRest(150) });

  assert.ok(result.commentRequests.length >= 1);
  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("a PR with more than 100 comments whose full read fails gets a notice naming it, posts nothing and doesn't merge", async () => {
  const allCommentsError = new Error("Server Error");
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: scrolledOff() }), [], { allCommentsError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("PR #7")), logs.join("\n"));
  assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("a sweep stops on a rate-limit error reading the full comments", async () => {
  const allCommentsError = Object.assign(new Error("API rate limit exceeded"), { status: 429 });

  await assert.rejects(evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: scrolledOff() }), [], { push: true, allCommentsError }), /rate limit/);
});

test("reads the full comments only for a loop that could be exhausted, and only when the marker isn't among the last 100", async () => {
  const below = await evaluate(readyPr({ copilotReviews: copilotRounds("d d"), comments: scrolledOff() }), [], { allComments: fillerRest(150) });
  assert.deepEqual(below.commentRequests, []);

  const found = commentsOf(exhaustionComment(MARKER_COMMENT_AT));
  const onThePage = await evaluate(readyPr({ copilotReviews: exhaustedCopilot(), comments: { ...found, totalCount: 150 } }), [], { allComments: fillerRest(150) });
  assert.deepEqual(onThePage.commentRequests, []);
  heldUnreviewed(onThePage);
});

// ── Only a login with write access restarts a loop ──────────────────────────

const AFTER_ROUNDS = "2026-01-02T00:30:00Z";
const addedBy = (login, at = AFTER_ROUNDS, type) => ({
  event: "labeled",
  label: { name: CLAUDE_LABEL },
  created_at: at,
  actor: login === null ? null : { login, ...(type ? { type } : {}) }
});
// An exhausted, documented loop of Copilot's rounds with Copilot gone: an add after the third round can restart it.
const documentedLoop = (overrides = {}) => readyPr({ copilotReviews: exhaustedCopilot(), comments: documented(), ...overrides });
const restartedBy = (result) => result.merges.length === 0 && result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD));

test("an add by a login with write or admin access restarts the loop", async () => {
  for (const permission of ["write", "admin"]) {
    const result = await evaluate(documentedLoop(), [addedBy("colleague")], { permissions: { colleague: permission } });

    assert.ok(restartedBy(result), `${permission}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.exhaustionPosts, []);
    assert.ok(result.permissionRequests.includes("colleague"), "the permission is read");
  }
});

test("an add by a login with read or no access starts no loop: the PR is held as exhausted", async () => {
  for (const permission of ["read", "none", "triage"]) {
    const result = await evaluate(documentedLoop(), [addedBy("stranger")], { permissions: { stranger: permission } });

    heldUnreviewed(result, { why: `${permission}: ${result.logs.join("\n")}` });
    assert.deepEqual(result.exhaustionPosts, [], permission);
  }
});

test("an add by a bot, by github-actions or by an account that no longer exists starts no loop, and costs no permission lookup", async () => {
  for (const event of [addedBy("some-app", AFTER_ROUNDS, "Bot"), addedBy("github-actions[bot]"), addedBy("dependabot[bot]"), addedBy(null)]) {
    const result = await evaluate(documentedLoop(), [event], { permissions: { "some-app": "admin", "github-actions[bot]": "admin", "dependabot[bot]": "write" } });

    heldUnreviewed(result, { why: JSON.stringify(event) });
    assert.ok(!result.permissionRequests.some((login) => ["some-app", "github-actions[bot]", "dependabot[bot]"].includes(login)), JSON.stringify(result.permissionRequests));
  }
});

test("the first add by a writer after any number by readers is the restart", async () => {
  const events = [addedBy("stranger", "2026-01-02T00:30:00Z"), addedBy("passerby", "2026-01-02T00:40:00Z"), addedBy("colleague", "2026-01-02T00:50:00Z")];
  const result = await evaluate(documentedLoop(), events, { permissions: { stranger: "read", passerby: "none", colleague: "write" } });

  assert.ok(restartedBy(result), result.logs.join("\n"));
});

test("a permission that can't be read starts no loop, waits and warns, and posts and merges nothing", async () => {
  const permissions = { stranger: new Error("Server Error") };
  const { merges, exhaustionPosts, addedLabels, logs } = await evaluate(documentedLoop(), [addedBy("stranger")], { permissions });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && /permission/i.test(line)), logs.join("\n"));
});

test("a sweep stops on a rate-limit error reading a permission", async () => {
  const permissions = { stranger: Object.assign(new Error("API rate limit exceeded"), { status: 429 }) };

  await assert.rejects(evaluate(documentedLoop(), [addedBy("stranger")], { push: true, permissions }), /rate limit/);
});

test("a login's permission is read once, however many times it added the label", async () => {
  const events = [addedBy("stranger", "2026-01-02T00:30:00Z"), addedBy("stranger", "2026-01-02T00:40:00Z"), addedBy("stranger", "2026-01-02T00:50:00Z")];
  const { permissionRequests } = await evaluate(documentedLoop(), events, { permissions: { stranger: "read" } });

  assert.equal(permissionRequests.filter((login) => login === "stranger").length, 1, JSON.stringify(permissionRequests));
});

test("reads GITHUB_TOKEN's collaborator permission for the login, in this repository", async () => {
  const { calls } = await evaluate(documentedLoop(), [addedBy("colleague")], { permissions: { colleague: "write" } });

  assert.ok(calls.some(({ client, call }) => client === "token" && call === "repos.getCollaboratorPermissionLevel"), JSON.stringify(calls));
  assert.ok(!calls.some(({ client, call }) => client === "pat" && call === "repos.getCollaboratorPermissionLevel"));
});

// ── A recognised restart stays recognised ──────────
// Whether a writer's add restarts the loop is decided from the label events and the rounds, not from whether Copilot
// can review the head now: an add counts unless github-actions removed review:claude after it, before the next round
// (PR Auto-Merge removes at once an add made while Copilot can review).

const removedByActions = (at) => ({ ...labelEventAt("unlabeled", CLAUDE_LABEL, at, "github-actions[bot]"), actor: { login: "github-actions[bot]", type: "Bot" } });
// Copilot really reviewed the head, with a thread, long after the add.
const REVIEWED_HEAD_AT = "2026-01-02T03:00:00Z";
const copilotReviewedDirtyHead = () => copilotReviewsOf(...roundEntries("d d d"), { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });

test("a writer's restart still counts once Copilot really reviews a later head: d d d, add, one dirty review is a streak of 1, not 4", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr, [addedBy(OWNER)]);

  assert.deepEqual(result.exhaustionPosts, [], "not exhausted again: " + result.logs.join("\n"));
  assert.deepEqual(result.merges, [], "Copilot's new thread holds the merge");
  assert.deepEqual(result.removedLabels, []);
});

test("a writer's restart still counts while a Copilot request is pending for the new head", async () => {
  const pr = documentedLoop({ reviewRequests: COPILOT_PENDING });
  const result = await evaluate(pr, [addedBy(OWNER)]);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, [], "the new loop waits for its review, the old streak doesn't merge it");
});

const copilotRequestedAt = (at, reviewer = { login: "Copilot", type: "Bot" }) => ({ event: "review_requested", created_at: at, requested_reviewer: reviewer, actor: { login: "ruleset" } });

test("a request for a copilot-x user or team does not save an add that PR Auto-Merge removed", async () => {
  for (const event of [
    { event: "review_requested", created_at: "2026-01-02T00:30:03Z", requested_reviewer: { login: "copilot-x", type: "User" }, actor: { login: "ruleset" } },
    { event: "review_requested", created_at: "2026-01-02T00:30:03Z", requested_team: { name: "copilot-team" }, actor: { login: "ruleset" } },
    { event: "review_requested", created_at: "2026-01-02T00:30:03Z", requested_reviewer: { type: "Bot" }, actor: { login: "ruleset" } },
    { event: "review_requested", created_at: "2026-01-02T00:30:03Z", requested_reviewer: { login: null, type: "Bot" }, actor: { login: "ruleset" } }
  ]) {
    const result = await evaluate(documentedLoop({ reviewRequests: COPILOT_PENDING }), [addedBy(OWNER), event, removedByActions("2026-01-02T00:30:05Z")]);
    heldUnreviewed(result, { pending: true });
  }
});

test("a writer's restart survives PR Auto-Merge's removal made for a Copilot request that came after the add", async () => {
  // d d d, the owner's add while Copilot can't review, then a request goes pending (a ruleset on a push) and PR Auto-Merge takes the label off.
  const pr = documentedLoop({ reviewRequests: COPILOT_PENDING });
  const events = [addedBy(OWNER), copilotRequestedAt("2026-01-02T00:30:03Z"), removedByActions("2026-01-02T00:30:05Z")];
  const result = await evaluate(pr, events);

  assert.deepEqual(result.exhaustionPosts, [], result.logs.join("\n"));
  assert.deepEqual(result.merges, [], "the new loop waits for its review");
});

test("a dirty Copilot review of the new head after such a removal is a streak of 1, not 4", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const events = [addedBy(OWNER), copilotRequestedAt("2026-01-02T00:30:03Z"), removedByActions("2026-01-02T00:30:05Z")];
  const result = await evaluate(pr, events);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, [], "Copilot's new thread holds the merge");
});

test("a Copilot request before the add, or a request for someone else, does not save an add that PR Auto-Merge removed", async () => {
  const before = await evaluate(documentedLoop({ reviewRequests: COPILOT_PENDING }),
    [copilotRequestedAt("2026-01-02T00:29:00Z"), addedBy(OWNER), removedByActions("2026-01-02T00:30:05Z")]);
  heldUnreviewed(before, { pending: true });

  const other = await evaluate(documentedLoop({ reviewRequests: COPILOT_PENDING }),
    [addedBy(OWNER), copilotRequestedAt("2026-01-02T00:30:03Z", { login: "octo", type: "User" }), removedByActions("2026-01-02T00:30:05Z")]);
  heldUnreviewed(other, { pending: true });
});

test("a restart by a collaborator with write access stays recognised after Copilot reviews too", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr, [addedBy("colleague")], { permissions: { colleague: "write" } });

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

test("two dirty rounds after a recognised restart are not an exhausted loop, three are", async () => {
  const twoMore = copilotReviewsOf(...roundEntries("d d d"), { oid: "four", threads: 1, at: "2026-01-02T02:00:00Z" }, { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });
  const two = await evaluate(readyPr({ copilotReviews: twoMore, comments: documented(), reviewThreads: threadsBy(COPILOT) }), [addedBy(OWNER)]);
  assert.deepEqual(two.exhaustionPosts, []);
  assert.deepEqual(two.merges, []);

  const threeMore = copilotReviewsOf(...roundEntries("d d d"), { oid: "four", threads: 1, at: "2026-01-02T02:00:00Z" }, { oid: "five", threads: 1, at: "2026-01-02T02:30:00Z" },
    { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });
  const three = await evaluate(readyPr({ copilotReviews: threeMore, comments: documented(), reviewThreads: threadsBy(COPILOT) }), [addedBy(OWNER)]);
  assert.equal(three.exhaustionPosts.length, 1);
  assert.equal(three.merges.length, 1);
});

test("an add that PR Auto-Merge removed (made while Copilot could review) is not a restart, even when Copilot can't review now", async () => {
  const events = [addedBy(OWNER, AFTER_ROUNDS), removedByActions("2026-01-02T00:30:05Z")];
  const result = await evaluate(documentedLoop(), events);

  heldUnreviewed(result);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("an add removed by PR Auto-Merge is not a restart once Copilot reviewed the head either", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr, [addedBy(OWNER, AFTER_ROUNDS), removedByActions("2026-01-02T00:30:05Z")]);

  assert.equal(result.exhaustionPosts.length, 1, "four dirty rounds in a row: exhausted again");
  assert.equal(result.merges.length, 1);
});

test("a removal by a person is not PR Auto-Merge's: the add it follows still restarts", async () => {
  const events = [addedBy(OWNER, AFTER_ROUNDS), labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T00:30:05Z", "octo")];
  const result = await evaluate(documentedLoop(), events);

  assert.deepEqual(result.merges, []);
});

test("a removal after the next round does not undo the restart that round belongs to", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr, [addedBy(OWNER, AFTER_ROUNDS), removedByActions("2026-01-02T04:00:00Z")]);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

test("an add by a login without write access is no restart even after Copilot reviewed a later head", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr, [addedBy("stranger")], { permissions: { stranger: "read" } });

  assert.equal(result.exhaustionPosts.length, 1);
  assert.equal(result.merges.length, 1);
});

// ── A 404 from the permission lookup is no write access ──

const notFound = () => Object.assign(new Error("Not Found"), { status: 404 });

test("a 404 from the permission lookup counts as no write access: the add is no restart and the loop is read", async () => {
  const result = await evaluate(documentedLoop(), [addedBy("ghost")], { permissions: { ghost: notFound() } });

  heldUnreviewed(result);
  assert.deepEqual(result.exhaustionPosts, []);
  assert.ok(!result.logs.some((line) => line.startsWith("warning: ") && /permission/i.test(line)), result.logs.join("\n"));
  assert.ok(result.permissionRequests.includes("ghost"));
});

test("a 404 is cached like a found permission: a login that 404s is asked once however many adds", async () => {
  const events = [addedBy("ghost", "2026-01-02T00:30:00Z"), addedBy("ghost", "2026-01-02T00:40:00Z"), addedBy("ghost", "2026-01-02T00:50:00Z")];
  const result = await evaluate(documentedLoop(), events, { permissions: { ghost: notFound() } });

  assert.equal(result.permissionRequests.filter((login) => login === "ghost").length, 1, JSON.stringify(result.permissionRequests));
  heldUnreviewed(result);
});

test("a login that 404s doesn't hide a later add by a writer: that one restarts the loop", async () => {
  const events = [addedBy("ghost", "2026-01-02T00:30:00Z"), addedBy("colleague", "2026-01-02T00:50:00Z")];
  const result = await evaluate(documentedLoop(), events, { permissions: { ghost: notFound(), colleague: "write" } });

  assert.ok(restartedBy(result), result.logs.join("\n"));
});

test("a 5xx, a network error and a rate limit still leave the loop unread: nothing is posted or merged, and it warns", async () => {
  const errors = {
    "a 500": Object.assign(new Error("Internal Server Error"), { status: 500 }),
    "a 502": Object.assign(new Error("Bad Gateway"), { status: 502 }),
    "a 503": Object.assign(new Error("Service Unavailable"), { status: 503 }),
    "a network error": Object.assign(new Error("socket hang up"), { code: "ECONNRESET" }),
    "a 403 rate limit": Object.assign(new Error("API rate limit exceeded"), { status: 403 }),
    "a 429": Object.assign(new Error("Too Many Requests"), { status: 429 })
  };
  for (const [name, error] of Object.entries(errors)) {
    const { merges, exhaustionPosts, addedLabels, logs } = await evaluate(documentedLoop(), [addedBy("stranger")], { permissions: { stranger: error } });

    assert.deepEqual(merges, [], name);
    assert.deepEqual(exhaustionPosts, [], name);
    assert.deepEqual(addedLabels, [], name);
    assert.ok(logs.some((line) => line.startsWith("warning: ") && /permission/i.test(line)), `${name}: ${logs.join("\n")}`);
  }
});

test("a sweep still stops on a 429 reading a permission, and a 404 in a sweep is no write access", async () => {
  const limited = { stranger: Object.assign(new Error("Too Many Requests"), { status: 429 }) };
  await assert.rejects(evaluate(documentedLoop(), [addedBy("stranger")], { push: true, permissions: limited }), /Too Many Requests/);

  const result = await evaluate(documentedLoop(), [addedBy("ghost")], { push: true, permissions: { ghost: notFound() } });
  heldUnreviewed(result);
});

// ── An owner's add on an exhausted PR starts a new loop, comment or not ─────

test("an add before the exhausting round is no restart", async () => {
  const result = await evaluate(documentedLoop(), [addedBy(OWNER, "2026-01-02T00:01:30Z")]);

  heldUnreviewed(result);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("an add while Copilot can review is ignored: the loop stays exhausted, is documented and holds the unreviewed head", async () => {
  // No record that Copilot was asked, so it may still review: the label means nothing.
  // PR Auto-Merge removed it at once: a removal by github-actions after the add is what tells it apart.
  const result = await evaluate(readyPr({ copilotReviews: exhaustedCopilot() }), [addedBy(OWNER), removedByActions("2026-01-02T00:30:05Z")]);
  const { exhaustionPosts, permissionRequests } = result;

  assert.equal(exhaustionPosts.length, 1);
  heldUnreviewed(result);
  assert.deepEqual(permissionRequests, [], "no permission is read for an add that can't count");
});

test("an add while a Copilot request is pending is ignored too", async () => {
  const pr = documentedLoop({ reviewRequests: COPILOT_PENDING });
  const result = await evaluate(pr, [addedBy(OWNER), removedByActions("2026-01-02T00:30:05Z")]);

  assert.deepEqual(result.exhaustionPosts, []);
  heldUnreviewed(result, { pending: true });
});

test("an add counts once Copilot's quota note is on the head, with no record of an ask", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(...roundEntries("d d d"), { oid: HEAD, note: true }), comments: documented() });
  const result = await evaluate(pr, [addedBy(OWNER)]);

  assert.deepEqual(result.merges, []);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("the owner's add on an exhausted PR with no comment documents the old loop first, then starts a new one", async () => {
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
  const result = await evaluate(pr, [addedBy(OWNER)]);
  const body = exhaustionBody(result);

  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
  assert.match(body, /new (review )?loop/i);
  assert.ok(!body.includes("is being removed") && !body.includes(`\`${CLAUDE_LABEL}\` is off`), "the label the owner just added stays: " + body);
  // The new loop's label stays on, and the PR waits for its review.
  assert.deepEqual(result.removedLabels, []);
  assert.deepEqual(result.merges, []);
  assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), result.logs.join("\n"));
  // The comment is posted before anything of the new loop is acted on.
  assert.ok(result.order.indexOf("exhaustion-record") !== -1);
});

test("the old loop's comment is posted once, and rounds after the add count only toward the new loop", async () => {
  const reviews = copilotReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 1));
  const pr = readyPr({ copilotReviews: reviews, ...COPILOT_GONE() });
  const result = await evaluate(pr, readded());

  assert.equal(result.exhaustionPosts.length, 1);
  assert.deepEqual(result.merges, [], "two dirty rounds of the new loop don't exhaust it");
});

test("a restart whose old loop's comment can't be posted waits and warns", async () => {
  const exhaustionCommentError = Object.assign(new Error("Resource not accessible by integration"), { status: 403 });
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), ...COPILOT_GONE() });
  const { merges, exhaustionPosts, logs } = await evaluate(pr, [addedBy(OWNER)], { exhaustionCommentError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("an add by a login without write access, on a PR with no comment, starts no loop: it is documented and held", async () => {
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), ...COPILOT_GONE() });
  const result = await evaluate(pr, [addedBy("stranger")], { permissions: { stranger: "read" } });

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("a second exhaustion after a restart is documented again, and the next add restarts again", async () => {
  const second = [newRound("four", 0), newRound("five", 1), newRound("six", 2)];
  const reviews = copilotReviewsOf(...oldRounds(), ...second);
  // Documented once; the loop restarted at 02:00; its three rounds exhausted it again, and nobody documented that yet.
  const exhaustedAgain = await evaluate(readyPr({ copilotReviews: reviews, comments: documented() }), readded());
  assert.equal(exhaustedAgain.exhaustionPosts.length, 1);
  heldUnreviewed(exhaustedAgain);

  // The owner adds the label once more after those rounds: a third loop, and the second one's comment first.
  const third = await evaluate(readyPr({ copilotReviews: reviews, comments: documented() }), readded([labelEventAt("labeled", CLAUDE_LABEL, "2026-01-02T04:00:00Z")]));
  assert.equal(third.exhaustionPosts.length, 1);
  assert.deepEqual(third.merges, []);
});

test("the comment of a loop that a restart already replaced is not posted again", async () => {
  // The first loop was documented after the add, say, by an earlier run: a comment no older than its newest round is on record.
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), comments: commentsOf(askedBy(ACTIONS, 3600), exhaustionComment("2026-01-02T01:00:00Z")), ...{} });
  const result = await evaluate(pr, [addedBy(OWNER, "2026-01-02T02:00:00Z")]);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

// ── The headers and the pinned calls ────────────────────────────────────────

test("says in the workflow header that review:claude is ignored while Copilot can review and that a person's threads hold at an exhausted loop", () => {
  const lines = workflowLines();
  const header = lines.slice(0, lines.findIndex((line) => line.startsWith('"on":'))).join("\n");

  assert.match(header, /ignored while Copilot/);
  assert.match(header, /opened by a person|a person's (open )?thread/i);
  assert.match(header.replace(/\n#\s*/g, " "), /not reviewed|wasn't reviewed|was not reviewed/i);
  assert.match(header, /write access/i);
  assert.ok(!/Exhaustion doesn't hold the merge, and neither do the threads\s+#?\s*still open then/.test(header.replace(/\n#\s*/g, " ")), "the old rule that no thread holds is gone");
  // #125: an exhausted loop holds a head no review covers, and the old rule that it merges one is gone.
  const prose = header.replace(/\n#\s*/g, " ");
  assert.match(prose, /Exhaustion releases no hold for a head no review covers \(#125/);
  assert.ok(!/though its head was not reviewed/.test(prose), "the old rule that an unreviewed head merges at exhaustion is gone");
});

// ── #100: review:claude comes off at Claude's review cap, or at a clean review of the head ──
// The owner's rule (decision 605f825c): the label comes off once Claude Review has posted MAX_CLAUDE_ROUNDS reviews in
// the review loop (each paid review counts: a re-review of one commit, a review of a merge commit), and as soon as
// Claude's latest review of the head is clean: no thread, no finding outside the diff, and the clean headline
// post_claude_review.cs writes only then. An advisory doesn't make a review dirty. The cap only takes the label off
// and stops calling Claude in: every merge hold stays (decision f053cc75), and a head after it waits for a person.
// Only MAX_CLAUDE_ROUNDS dirty rounds in a row exhaust the loop, as before.

const CAP_LOG = "Claude's review cap reached (3 reviews in this review loop) on PR #7: removed review:claude";
const CAP_NOTICE = "notice: PR #7: Claude's review cap is reached (3 reviews in this review loop)";
const claudeLoop = (pattern, overrides = {}) =>
  readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE(), ...overrides });

test("takes review:claude off at Claude's third review in the loop, clean or dirty, and holds an unreviewed head for a person", async () => {
  for (const pattern of ["c c c", "d c d", "c d c", "d d c", "c c c c"]) {
    const result = await evaluate(claudeLoop(pattern));

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], pattern);
    assert.ok(result.logs.some((line) => line.includes(CAP_LOG)), `${pattern}: ${result.logs.join("\n")}`);
    assert.ok(result.logs.some((line) => line.startsWith(CAP_NOTICE) && line.includes("write access") && line.includes("merge it by hand")),
      `${pattern}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.exhaustionPosts, [], pattern);
    assert.deepEqual(result.merges, [], pattern);
    assert.deepEqual(result.addedLabels, [], pattern);
  }
});

test("the cap holds the merge on Claude's dirty third review of the head: its open thread, or its findings outside the diff", async () => {
  const changes = CLAUDE_MARKER + "\n### 🟡 Changes recommended\n\nA bug.";
  const thread = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf({ oid: "r1" }, { oid: "r2" }, { oid: HEAD, threads: 1, body: changes }),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-3", reviewBody: CLAUDE_MARKER }),
    labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE()
  });
  const offDiff = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf({ oid: "r1" }, { oid: "r2" }, { oid: HEAD, findings: ["- `src/x.py:9`: A finding"] }),
    labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE()
  });
  for (const [why, pr] of [["thread", thread], ["off-diff", offDiff]]) {
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], why);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
  }
});

test("a clean third review of the head takes the label off and merges on the normal path, with no exhaustion comment", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(dirty("r1"), dirty("r2"), { oid: HEAD, clean: true }),
    labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
  const result = await evaluate(pr);

  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  assert.equal(result.merges.length, 1);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("the cap counts every paid Claude review: a re-review of one commit, and reviews of merge commits", async () => {
  const reReview = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf({ oid: "r1", threads: 1 }, { oid: "r2", threads: 1 }, { oid: "r2", threads: 1 }),
    labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE()
  });
  // #55's shape: reviews of a merge, a merge, a fix, a merge and a fix.
  const pr55 = readyPr({
    copilotReviews: copilotReviewsOf(),
    claudeReviews: claudeReviewsOf({ oid: "m1", merge: true, threads: 1 }, { oid: "m2", merge: true, threads: 1 }, { oid: "r3" },
      { oid: "m4", merge: true, threads: 1 }, { oid: "r5" }),
    labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE()
  });
  for (const [why, pr] of [["re-review", reReview], ["#55", pr55], ["c m c", claudeLoop("c m c")]]) {
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], why);
    assert.ok(result.logs.some((line) => line.includes("Claude's review cap reached")), `${why}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.addedLabels, [], why);
  }
});

test("leaves review:claude on below Claude's third review, and Copilot's rounds don't count toward it", async () => {
  for (const pattern of ["c", "c c", "d c", "c m", "d n"]) {
    const result = await evaluate(claudeLoop(pattern));

    assert.deepEqual(result.removedLabels, [], pattern);
    assert.deepEqual(result.exhaustionPosts, [], pattern);
    assert.deepEqual(result.merges, [], pattern);
  }
  // Three rounds, but only the last is Claude's.
  const mixed = readyPr({
    copilotReviews: copilotRounds("c c"),
    claudeReviews: claudeReviewsOf({ oid: "r3", at: "2026-01-02T00:02:00Z" }),
    labels: labelled(CLAUDE_LABEL),
    ...COPILOT_GONE()
  });
  const result = await evaluate(mixed);
  assert.deepEqual(result.removedLabels, []);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("calls Claude in for no later head once it has reviewed three times in the loop, and for the next one before that", async () => {
  const three = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds("c c c"), ...COPILOT_GONE() }));
  assert.deepEqual(three.addedLabels, []);
  assert.deepEqual(three.exhaustionPosts, []);
  assert.deepEqual(three.merges, []);
  assert.ok(three.logs.some((line) => line.startsWith(CAP_NOTICE)), three.logs.join("\n"));

  const two = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeRounds("c c"), ...COPILOT_GONE() }));
  assert.deepEqual(two.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]]);
  assert.ok(!two.logs.some((line) => line.includes("review cap")), two.logs.join("\n"));
});

test("the owner's add after Claude's third review restarts the count: review:claude stays on, with no cap and no comment", async () => {
  for (const comments of [documented(), commentsOf(askedBy(ACTIONS, 3600))]) {
    const result = await evaluate(claudeLoop("c c c", { comments }), [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);

    assert.deepEqual(result.removedLabels, []);
    // A capped loop has no exhaustion to document.
    assert.deepEqual(result.exhaustionPosts, []);
    assert.deepEqual(result.merges, []);
    assert.ok(!result.logs.some((line) => line.includes("review cap")), result.logs.join("\n"));
    assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), result.logs.join("\n"));
  }
  // Three more reviews after the add reach the cap again, counted in the new loop.
  const again = claudeReviewsOf(...roundEntries("c c c"), { oid: "r4", at: "2026-01-02T03:00:00Z" }, { oid: "r5", at: "2026-01-02T03:01:00Z" },
    { oid: "r6", at: "2026-01-02T03:02:00Z" });
  const capped = await evaluate(claudeLoop("", { claudeReviews: again, comments: documented() }), [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(capped.removedLabels.map((params) => params.name), [CLAUDE_LABEL], capped.logs.join("\n"));
  assert.ok(capped.logs.some((line) => line.includes(CAP_LOG)), capped.logs.join("\n"));
});

test("the exhaustion comment names what ended the loop and doesn't say what took review:claude off", async () => {
  for (const pr of [exhaustedClaude(), readyPr({ copilotReviews: exhaustedCopilot() })]) {
    const body = exhaustionBody(await evaluate(pr));

    assert.ok(body.includes("The review loop ended at: 3 dirty rounds in a row."), body);
    assert.ok(!body.includes("took it off"), body);
  }
});

test("takes review:claude off as soon as Claude's review of the head comes back clean, with an advisory or not, and merges", async () => {
  for (const reviews of [[{ oid: HEAD, clean: true }], [{ oid: HEAD, clean: true, advisory: true }], [dirty("one"), { oid: HEAD, clean: true }]]) {
    const result = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL) }));
    const why = JSON.stringify(reviews);

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], why);
    assert.ok(result.logs.some((line) => line.includes(`Claude's review of ${HEAD} came back clean on PR #7: removed review:claude`)), `${why}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.exhaustionPosts, [], why);
    assert.equal(result.merges.length, 1, why);
  }
});

test("leaves review:claude on when Claude's latest review of the head isn't clean, or no review of the head is", async () => {
  const changes = CLAUDE_MARKER + "\n### 🟡 Changes recommended\n\nA bug.";
  for (const [why, reviews] of [
    ["a thread", [{ oid: HEAD, body: changes, threads: 1 }]],
    ["the clean headline, but a thread", [{ oid: HEAD, clean: true, threads: 1 }]],
    ["findings outside the diff", [{ oid: HEAD, findings: ["- `src/x.py:9`: A finding"] }]],
    ["no clean headline: post_claude_review.cs writes it whenever Claude found nothing", [HEAD]],
    ["the headline without the marker: not Claude Review's", [{ oid: HEAD, body: CLAUDE_CLEAN_HEADING }]],
    ["an earlier commit's clean review", [{ oid: "one", clean: true }]],
    ["a clean review of the head, then one with a thread", [{ oid: HEAD, clean: true }, { oid: HEAD, body: changes, threads: 1 }]],
    // The headline counts only on the line after the marker.
    ["the clean headline further down, under Changes recommended", [{ oid: HEAD, body: changes + "\n\n" + CLAUDE_CLEAN_HEADING + "\n" }]],
    ["findings outside the diff quoting the clean headline", [{ oid: HEAD, findings: ["- `src/x.py:9`: " + CLAUDE_CLEAN_HEADING] }]]
  ]) {
    // Copilot is gone, so the label isn't taken off for Copilot's sake when the head has no quota note.
    const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels, [], why);
    assert.ok(!result.logs.some((line) => line.includes("came back clean")), `${why}: ${result.logs.join("\n")}`);
  }
});

test("a clean review of the head from before the owner's restart leaves the new loop's review:claude on; one after it doesn't", async () => {
  const before = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, clean: true, at: "2026-01-02T00:02:00Z" });
  const kept = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: before, labels: labelled(CLAUDE_LABEL), comments: documented() }),
    [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(kept.removedLabels, [], kept.logs.join("\n"));

  const after = claudeReviewsOf(dirty("one"), dirty("two"), { oid: "three", clean: true, at: "2026-01-02T00:02:00Z" }, { oid: HEAD, clean: true, at: "2026-01-02T03:00:00Z" });
  const removed = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: after, labels: labelled(CLAUDE_LABEL), comments: documented() }),
    [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(removed.removedLabels.map((params) => params.name), [CLAUDE_LABEL], removed.logs.join("\n"));
  assert.ok(removed.logs.some((line) => line.includes("came back clean")), removed.logs.join("\n"));
});

test("a clean review of the head leaves review:claude on when the label events can't be read, since a restart can't be ruled out", async () => {
  // Three paid reviews, so the loop's state is read; the clean one of the head may predate an owner's restart nobody can see.
  const reviews = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, clean: true, at: "2026-01-02T00:02:00Z" });
  const pr = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: reviews, labels: labelled(CLAUDE_LABEL), comments: documented() });
  const result = await evaluate(pr, [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)], { eventsError: Object.assign(new Error("Server Error"), { status: 500 }) });

  assert.deepEqual(result.removedLabels, [], result.logs.join("\n"));
  assert.ok(!result.logs.some((line) => line.includes("came back clean")), result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.startsWith("warning: ") && line.includes("label events")), result.logs.join("\n"));
});

test("an add after Claude's third paid review restarts the loop even when the dirty run reaches three only after the add", async () => {
  // m m d: the third paid review (the cap's) is r3 at 00:02. The owner adds the label at 02:00, and two dirty rounds follow,
  // so the dirty run r3 r4 r5 reaches three at 03:01, after the add. The cap's review comes first, so the add is the restart.
  const reviews = claudeReviewsOf(...roundEntries("m m d"), dirty("r4", { at: "2026-01-02T03:00:00Z" }), dirty("r5", { at: "2026-01-02T03:01:00Z" }));
  const result = await evaluate(claudeLoop("", { claudeReviews: reviews }), [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);

  // The new loop starts at the add: r4 and r5 are two dirty rounds and two paid reviews, short of exhaustion and of the cap.
  assert.deepEqual(result.removedLabels, [], result.logs.join("\n"));
  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
  assert.ok(!result.logs.some((line) => line.includes("review cap") || line.includes("Review loop exhausted")), result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), result.logs.join("\n"));
});

test("says in the workflow header that review:claude comes off at Claude's review cap and at a clean review of the head", () => {
  const lines = workflowLines();
  const header = lines.slice(0, lines.findIndex((line) => line.startsWith('"on":'))).join("\n").replace(/\n#\s*/g, " ");

  assert.match(header, /MAX_CLAUDE_ROUNDS reviews in this review loop/);
  assert.match(header, /The cap releases no merge hold/);
  assert.match(header, /comes back clean[^.]*takes review:claude off/);
  // The cap doesn't exhaust the loop: an unreviewed head after it waits for a person.
  assert.doesNotMatch(header, /cap[^.]*(merges|exhausts)/i);
  assert.doesNotMatch(header, /the rule that took it off|which of the two rules/);
});

// ── A writer's re-add after a clean review, and merge-commit reviews in a restarted loop (PR #122's Copilot review) ──
// Below the cap, a writer who adds review:claude back after a clean review took it off asks for a re-review of that
// commit: the add restarts the loop, so the old clean review doesn't take the new label off and the old paid reviews
// stop counting. PR Auto-Merge's own add is only ever for a head no review covers, so it never looks like one.
const CLEAN_REMOVED_AT = "2026-01-02T00:30:00Z";
const cleanThenReAdded = (login = OWNER) => [
  labelEventAt("unlabeled", CLAUDE_LABEL, CLEAN_REMOVED_AT, ACTIONS),
  labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT, login)
];
const reAddPr = (reviews) =>
  readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL), ...COPILOT_GONE() });

test("a writer's re-add after a clean review of the head isn't taken off by that old review", async () => {
  const result = await evaluate(reAddPr([dirty("one"), { oid: HEAD, clean: true }]), cleanThenReAdded());

  assert.deepEqual(result.removedLabels, [], result.logs.join("\n"));
  assert.ok(!result.logs.some((line) => line.includes("came back clean")), result.logs.join("\n"));
});

test("the re-review a writer's re-add asked for starts a new count: the paid reviews before the add don't reach the cap", async () => {
  const result = await evaluate(reAddPr([dirty("one"), { oid: HEAD, clean: true }, dirty(HEAD, { at: "2026-01-02T03:00:00Z" })]), cleanThenReAdded());

  assert.deepEqual(result.removedLabels, [], result.logs.join("\n"));
  assert.ok(!result.logs.some((line) => line.includes("review cap")), result.logs.join("\n"));
});

test("a clean re-review after a writer's re-add takes the label off again and merges", async () => {
  const result = await evaluate(reAddPr([dirty("one"), { oid: HEAD, clean: true }, { oid: HEAD, clean: true, at: "2026-01-02T03:00:00Z" }]), cleanThenReAdded());

  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes("came back clean")), result.logs.join("\n"));
  assert.equal(result.merges.length, 1);
});

test("an add for a new head after a clean review is no restart: PR Auto-Merge's own add doesn't reset Claude's review cap", async () => {
  // c c, then the label is added for a new head, which Claude reviews: the third paid review reaches the cap.
  const cleanTwice = [{ oid: "r1", clean: true }, { oid: "r2", clean: true }];
  const result = await evaluate(reAddPr([...cleanTwice, { oid: HEAD, at: "2026-01-02T03:00:00Z" }]), cleanThenReAdded());
  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes(CAP_LOG)), result.logs.join("\n"));

  // Before Claude reviews the new head, the label stays on for it, in the old loop: its next review is the third.
  const pending = await evaluate(reAddPr(cleanTwice), cleanThenReAdded());
  assert.deepEqual(pending.removedLabels, [], pending.logs.join("\n"));
});

test("a writer's remove and re-add after a dirty review is no restart: the paid reviews still reach the cap", async () => {
  // c d, then the owner takes review:claude off and puts it back: the review before the add raised threads, so the add
  // asks for no re-review of a clean commit. Claude's next review of the head is the third paid one in the same loop.
  const events = [labelEventAt("unlabeled", CLAUDE_LABEL, CLEAN_REMOVED_AT, OWNER), labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT, OWNER)];
  const result = await evaluate(reAddPr([{ oid: HEAD, clean: true }, dirty(HEAD), dirty(HEAD, { at: "2026-01-02T03:00:00Z" })]), events);

  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes(CAP_LOG)), result.logs.join("\n"));
});

test("a re-add by a login without write access after a clean review is no restart: the old clean review takes the label off", async () => {
  const result = await evaluate(reAddPr([dirty("one"), { oid: HEAD, clean: true }]), cleanThenReAdded("colleague"), { permissions: { colleague: "read" } });

  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes("came back clean")), result.logs.join("\n"));
});

test("a clean review of the head below the cap keeps review:claude and holds the merge when the label events can't be read", async () => {
  // The label's read fails first, then the merge's: each fails closed on its own.
  for (const eventsErrorAt of [1, 2]) {
    const result = await evaluate(reAddPr([{ oid: HEAD, clean: true }]), cleanThenReAdded(),
      { eventsError: Object.assign(new Error("Server Error"), { status: 500 }), eventsErrorAt });

    if (eventsErrorAt === 1) {
      assert.deepEqual(result.removedLabels, [], result.logs.join("\n"));
    } else {
      assert.deepEqual(result.merges, [], result.logs.join("\n"));
      assert.ok(result.logs.some((line) => line.includes("its review loop's state couldn't be read")), result.logs.join("\n"));
    }
    assert.ok(result.logs.some((line) => line.startsWith("warning: ") && line.includes("label events")), result.logs.join("\n"));
  }
});

test("a clean review of a merge head after a writer's restart doesn't undo the restart: its removal isn't the add's", async () => {
  // c c c caps the loop; the owner restarts it; Claude reviews a merge of main cleanly and PR Auto-Merge takes the
  // label off; the next head is in the new loop, with one paid review, so Claude is called in for it.
  const reviews = claudeReviewsOf(...roundEntries("c c c"), { oid: "m4", merge: true, clean: true, at: "2026-01-02T03:00:00Z" });
  const result = await evaluate(claudeLoop("", { claudeReviews: reviews, labels: labelled() }),
    [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT), labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T03:05:00Z", ACTIONS)]);

  assert.ok(!result.logs.some((line) => line.includes("review cap")), result.logs.join("\n"));
  assert.deepEqual(result.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]], result.logs.join("\n"));
});


test("a commit re-reviewed cleanly after a writer's restart is a clean round of the new loop: its dirty review before the restart doesn't carry over", async () => {
  // d d d exhausts the old loop (documented); the owner restarts it; Claude reviews "three" again, cleanly, then four
  // and five dirty: c d d is capped, not exhausted, so every merge hold stays. An unreviewed head waits for a person,
  // and a reviewed one with Claude's open thread waits on the thread.
  const newLoop = (last) => [
    ...oldRounds(), { oid: "three", clean: true, at: "2026-01-02T03:00:00Z" }, newRound("four", 1), newRound(last, 2)
  ];
  const unreviewed = readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(...newLoop("five")), comments: documented() });
  const held = await evaluate(unreviewed, readded());
  assert.deepEqual(held.merges, [], held.logs.join("\n"));
  assert.deepEqual(held.exhaustionPosts, [], held.logs.join("\n"));
  assert.ok(held.logs.some((line) => line.includes(CAP_NOTICE)), held.logs.join("\n"));

  const threaded = readyPr({
    copilotReviews: copilotReviewsOf(), claudeReviews: claudeReviewsOf(...newLoop(HEAD)), comments: documented(),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-6", reviewBody: CLAUDE_MARKER })
  });
  const onThread = await evaluate(threaded, readded());
  assert.deepEqual(onThread.merges, [], onThread.logs.join("\n"));
  assert.deepEqual(onThread.exhaustionPosts, [], onThread.logs.join("\n"));
});

test("an undocumented exhausted loop is still documented at a restart when the new loop re-reviews its last commit", async () => {
  // d d d with no comment; the owner restarts; Claude reviews "three" again, cleanly. The old loop's rounds are its
  // own reviews, so "three" is still its third dirty round: its comment is posted, and the unreviewed head waits.
  const reviews = claudeReviewsOf(...oldRounds(), { oid: "three", clean: true, at: "2026-01-02T03:00:00Z" });
  const result = await evaluate(readyPr({ copilotReviews: copilotReviewsOf(), claudeReviews: reviews, ...COPILOT_GONE() }), readded());

  assert.equal(result.exhaustionPosts.length, 1, result.logs.join("\n"));
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
});

// ── #83: judge-pr-event's GITHUB_TOKEN work for #122 and #142 (Mal's W1 on #159) ──
// Each case runs on a PR event (judge-pr-event, no PAT) and on the default workflow_run (merge-when-ready). It asserts
// what the PR event does with GITHUB_TOKEN, and what it leaves to the PAT's job: a named leftForPat call, or nothing.

const onBothEvents = async (pr, events = [], options = {}) =>
  [await evaluate(pr, events, { ...options, prEvent: true }), await evaluate(pr, events, options)];
// The PAT calls a PR event left to merge-when-ready's next run, by what leftForPat named.
const leftToPat = ({ logs }) =>
  logs.map((line) => line.match(/^Leaving (.+) for PR #7 to the next run with RELEASE_PR_PAT/)?.[1]).filter(Boolean);
const recordedAsk = () => commentsOf(askedBy(ACTIONS, 3600));

test("a PR event documents an exhausted loop's unreviewed head whose ask is on record, with no PAT call left over", async () => {
  // Asked long ago, nothing pending: Copilot can't review the head, so the record (UNREVIEWED_MARKER) goes up now.
  const [onPr, onRun] = await onBothEvents(readyPr({ copilotReviews: exhaustedCopilot(), comments: recordedAsk() }));

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.asked, [], why);
    assert.deepEqual(result.requests, [], why);
    assert.equal(result.exhaustionPosts.length, 1, why);
    assert.ok(result.exhaustionPosts[0].body.includes(UNREVIEWED_MARKER), result.exhaustionPosts[0].body);
    heldUnreviewed(result);
    assert.deepEqual(leftToPat(result), [], why);
  }
});

test("a PR event waits, with the pending-Copilot notice, at an exhausted loop whose ask is on record and whose request is pending", async () => {
  const pr = readyPr({ copilotReviews: exhaustedCopilot(), comments: recordedAsk(), reviewRequests: COPILOT_PENDING });
  const [onPr, onRun] = await onBothEvents(pr);

  patless(onPr);
  for (const result of [onPr, onRun]) {
    assert.deepEqual(result.exhaustionPosts, [], result.logs.join("\n"));
    assert.deepEqual(result.requests, [], result.logs.join("\n"));
    heldUnreviewed(result, { pending: true });
    assert.deepEqual(leftToPat(result), [], result.logs.join("\n"));
  }
});

test("a PR event takes review:claude off at an exhausted loop's third round, documents it, and leaves the merge to the PAT's job", async () => {
  const [onPr, onRun] = await onBothEvents(exhaustedClaudeReviewed(COPILOT_GONE()), [claudeLabelled(ADDED_AT)]);

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, claudeLabelRemoval, why);
    assert.ok(result.logs.some((line) => line.includes("Review loop exhausted (3 dirty rounds in a row)")), why);
    assert.equal(result.exhaustionPosts.length, 1, why);
  }
  assert.deepEqual(onPr.merges, []);
  assert.deepEqual(leftToPat(onPr), ["the merge"], onPr.logs.join("\n"));
  assert.equal(onRun.merges.length, 1, onRun.logs.join("\n"));
});

test("a PR event takes review:claude off at Claude's review cap and gives the cap's notice, with nothing left to the PAT", async () => {
  // d n d: three paid reviews, two rounds. The head is unreviewed and Copilot can't review it: a person decides.
  const [onPr, onRun] = await onBothEvents(claudeLoop("d n d"), [claudeLabelled(ADDED_AT)]);

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, claudeLabelRemoval, why);
    assert.ok(result.logs.some((line) => line.includes(CAP_LOG)), why);
    assert.ok(result.logs.some((line) => line.startsWith(CAP_NOTICE)), why);
    assert.deepEqual(result.addedLabels, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(leftToPat(result), [], why);
  }
});

test("a PR event takes review:claude off after a clean review of the head, and leaves the merge to the PAT's job", async () => {
  const [onPr, onRun] = await onBothEvents(reAddPr([dirty("one"), { oid: HEAD, clean: true }]));

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, claudeLabelRemoval, why);
    assert.ok(result.logs.some((line) => line.includes(`Claude's review of ${HEAD} came back clean`)), why);
  }
  assert.deepEqual(onPr.merges, []);
  assert.deepEqual(leftToPat(onPr), ["the merge"], onPr.logs.join("\n"));
  assert.equal(onRun.merges.length, 1, onRun.logs.join("\n"));
});

test("a PR event leaves a writer's re-added review:claude on after a clean review, and leaves the merge to the PAT's job", async () => {
  // The re-add asks for a re-review, so the old clean review doesn't take the label off; it still covers the head.
  const [onPr, onRun] = await onBothEvents(reAddPr([dirty("one"), { oid: HEAD, clean: true }]), cleanThenReAdded());

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, [], why);
    assert.ok(!result.logs.some((line) => line.includes("came back clean")), why);
    assert.deepEqual(result.addedLabels, [], why);
  }
  assert.deepEqual(onPr.merges, []);
  assert.deepEqual(leftToPat(onPr), ["the merge"], onPr.logs.join("\n"));
  assert.equal(onRun.merges.length, 1, onRun.logs.join("\n"));
});

test("a PR event leaves a writer's restart of an exhausted loop alone: no label off, no second record, nothing for the PAT", async () => {
  const pr = readyPr({ copilotReviews: copilotReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const [onPr, onRun] = await onBothEvents(pr, readded());

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes("no Copilot or Claude review of " + HEAD)), why);
  }
  assert.deepEqual(leftToPat(onPr), [], onPr.logs.join("\n"));
});

test("a PR event posts Dependabot's hold comment once with GITHUB_TOKEN, and leaves nothing to the PAT's job", async () => {
  const [onPr, onRun] = await onBothEvents(unarmedDependabotPr("dependabot"), [], { prCommits: DEPENDABOT_COMMITS });
  patless(onPr);
  assertHeld(onPr, "PR event");
  assertHeld(onRun, "workflow_run");
  assert.deepEqual(leftToPat(onPr), [], onPr.logs.join("\n"));

  // Held already: no second comment.
  const held = unarmedDependabotPr("dependabot", { comments: commentsOf(holdNodeBy(ACTIONS)) });
  const [again] = await onBothEvents(held, [], { prCommits: DEPENDABOT_COMMITS, comments: [holdCommentBy("github-actions[bot]")] });
  patless(again);
  assert.deepEqual(again.holdPosts, [], again.logs.join("\n"));
  assert.deepEqual(leftToPat(again), [], again.logs.join("\n"));
});

test("a PR event takes Dependabot's hold comment down once auto-merge is armed, and leaves a BEHIND PR's rebase to the PAT's job", async () => {
  const record = { ...holdNodeBy(ACTIONS), databaseId: 4242 };
  for (const mergeStateStatus of ["CLEAN", "BEHIND"]) {
    const armed = dependabotPr({ mergeStateStatus, comments: commentsOf(record) });
    const [onPr, onRun] = await onBothEvents(armed, [], { prCommits: DEPENDABOT_COMMITS });

    patless(onPr);
    for (const result of [onPr, onRun]) {
      const why = `${mergeStateStatus}\n${result.logs.join("\n")}`;
      assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 4242 }], why);
      assert.deepEqual(result.holdPosts, [], why);
      assert.deepEqual(result.merges, [], why);
    }
    assert.deepEqual(onPr.posted, [], mergeStateStatus);
    assert.deepEqual(leftToPat(onPr), mergeStateStatus === "BEHIND" ? ["the update from main"] : [], onPr.logs.join("\n"));
    assert.equal(onRun.posted.length, mergeStateStatus === "BEHIND" ? 1 : 0, onRun.logs.join("\n"));
  }
});

// ── #163: GitHub's auto-merge stalls on a CLEAN PR ──────────────────────────
// #158 and #160, release-blog PRs that release.yml armed, stood CLEAN with every check green and auto-merge on, and
// GitHub never merged them. Once AUTO_MERGE_STALL_MS (five minutes) has passed since the PR was armed and since its
// head's last check finished, the PR is judged as any other and merged here, under every condition a merge here meets.

const minutesAgo = (minutes) => new Date(Date.now() - minutes * 60 * 1000).toISOString();
const STALL_NOTICE = "notice: PR #7: GitHub hasn't merged it, though it's CLEAN, auto-merge has been enabled since";
// A release-blog PR armed `armed` minutes ago, whose head's one check finished `checked` minutes ago.
function armedPr({ armed = 10, checked = 9, ...overrides } = {}) {
  return readyPr({
    headRefName: "docs/release-notes",
    autoMergeRequest: { enabledAt: minutesAgo(armed) },
    headRef: checksOn(HEAD, requiredCheck("Hook tests", { completedAt: minutesAgo(checked) })),
    ...overrides
  });
}
// Left to GitHub's auto-merge: no merge, the skip's log line, and no stall notice.
function skippedArmed({ merges, logs }, name) {
  const why = `${name}\n${logs.join("\n")}`;
  assert.deepEqual(merges, [], why);
  assert.ok(logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
  assert.ok(!logs.some((line) => line.startsWith(STALL_NOTICE)), why);
}

test("merges a CLEAN PR whose auto-merge has stood unmerged for five minutes, at the head it checked (#163)", async () => {
  const { merges, logs } = await evaluate(armedPr());

  assert.deepEqual(merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }]);
  assert.ok(logs.some((line) => line.startsWith(STALL_NOTICE) && line.includes("at least 9 minute(s) ago")), logs.join("\n"));
});

test("leaves an armed PR to GitHub until both its arming and its last check are five minutes old (#163)", async () => {
  const cases = {
    "armed four minutes ago": armedPr({ armed: 4, checked: 4 }),
    "a check that finished four minutes ago": armedPr({ armed: 60, checked: 4 }),
    "a status set a minute ago": armedPr({
      headRef: checksOn(
        HEAD,
        requiredCheck("Hook tests", { completedAt: minutesAgo(9) }),
        { __typename: "StatusContext", context: "deploy", state: "SUCCESS", createdAt: minutesAgo(1), isRequired: false }
      )
    })
  };
  for (const [name, pr] of Object.entries(cases)) {
    skippedArmed(await evaluate(pr), name);
  }
  // Just past the line, it's stalled.
  assert.equal((await evaluate(armedPr({ armed: 6, checked: 5.05 }))).merges.length, 1);
});

test("times a commit status from when it was set: one set well past the line lets the stalled PR merge (#163)", async () => {
  // A status has no completedAt; read as one, it'd make the time unreadable and the PR never stalled.
  const { merges, logs } = await evaluate(armedPr({
    headRef: checksOn(
      HEAD,
      requiredCheck("Hook tests", { completedAt: minutesAgo(9) }),
      { __typename: "StatusContext", context: "deploy", state: "SUCCESS", createdAt: minutesAgo(7), isRequired: false }
    )
  }));

  assert.deepEqual(merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }]);
  // Timed from the status, the latest of the three.
  assert.ok(logs.some((line) => line.startsWith(STALL_NOTICE) && line.includes("at least 7 minute(s) ago")), logs.join("\n"));
});

test("leaves an armed PR to GitHub when it can't tell how long the PR has stood (#163)", async () => {
  const nineMinutes = requiredCheck("Hook tests", { completedAt: minutesAgo(9) });
  const cases = {
    "a check with no completedAt": armedPr({ headRef: checksOn(HEAD, requiredCheck("Hook tests")) }),
    "an enabledAt that doesn't parse": armedPr({ autoMergeRequest: { enabledAt: "now" } }),
    "checks of another commit": armedPr({ headRef: checksOn("old", nineMinutes) }),
    "more checks than one page": armedPr({
      headRef: { target: { oid: HEAD, statusCheckRollup: { contexts: { totalCount: 101, nodes: [nineMinutes] } } } }
    })
  };
  for (const [name, pr] of Object.entries(cases)) {
    skippedArmed(await evaluate(pr), name);
  }
});

test("leaves a stalled armed PR to GitHub when it isn't CLEAN and MERGEABLE, or is Dependabot's (#163)", async () => {
  const cases = {
    BLOCKED: armedPr({ mergeStateStatus: "BLOCKED" }),
    UNSTABLE: armedPr({ mergeStateStatus: "UNSTABLE" }),
    "a conflict": armedPr({ mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" }),
    "CLEAN, but its mergeability not yet worked out": armedPr({ mergeable: "UNKNOWN", mergeStateStatus: "CLEAN" })
  };
  for (const [name, pr] of Object.entries(cases)) {
    skippedArmed(await evaluate(pr), name);
  }
  skippedArmed(await evaluate(armedPr({ author: { login: "dependabot" } }), [], { prCommits: DEPENDABOT_COMMITS }), "Dependabot's");
});

test("holds a stalled armed PR to the merge's conditions: a review of the head, and no unresolved thread (#163)", async () => {
  const unreviewed = await evaluate(armedPr({ copilotReviews: copilotReviewsOf() }));
  assert.deepEqual(unreviewed.merges, []);
  assert.ok(unreviewed.logs.some((line) => line.startsWith(STALL_NOTICE)), unreviewed.logs.join("\n"));
  assert.ok(unreviewed.logs.some((line) => line.includes(`no Copilot or Claude review of ${HEAD}`)), unreviewed.logs.join("\n"));

  const threaded = await evaluate(armedPr({ reviewThreads: threadsBy(COPILOT) }));
  assert.deepEqual(threaded.merges, []);
  assert.ok(threaded.logs.some((line) => line.includes("1 unresolved review thread(s)")), threaded.logs.join("\n"));
});

test("a PR event leaves a stalled armed PR's merge to the PAT's job (#163)", async () => {
  const onPr = await evaluate(armedPr(), [], { prEvent: true });

  patless(onPr);
  assert.deepEqual(onPr.merges, []);
  assert.ok(leftForPat(onPr.logs, "the merge"), onPr.logs.join("\n"));
});
