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
const HEAD = "abc1234";
// graph()'s reviewed commit, which its merges from main sit on: hex, so a Final row can approve it (#217).
const REV = "4e7ec0d";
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

// A PR description whose Review rounds record ends in the team's final review
// (Q54 a, #217): a Final row whose Finding, Fix commit and Re-review are
// finding, fix and reReview: a finding fixed and re-reviewed "Approved at
// <sha>" unless a test says otherwise.
// reviewer: the Final row's (River, whose final review a workflow or CI change needs, decision Q80 b).
function finalApproval(sha, { finding = "F2: a name misleads", fix = "2b3c4d5", reReview = `Approved at ${sha}`, reviewer = "River" } = {}) {
  return "## Why\n\nA fix.\n\n## Review rounds\n\n" +
    "| Round | Reviewer | Finding | Fix commit | Re-review |\n" +
    "| --- | --- | --- | --- | --- |\n" +
    `| 1 | Simon | F1: a test misses a case | 1a2b3c4 | Approved at ${sha} |\n` +
    `| Final | ${reviewer} | ${finding} | ${fix} | ${reReview} |\n\n` +
    "Closes #1\n";
}

// docs/PROCESS.md's clean final review: the Finding says "Approved at <sha>",
// with the decision after it, and there's nothing to fix or re-review.
function cleanFinalApproval(sha, finding = `Approved at ${sha} (decision 1943d50d)`) {
  return finalApproval(sha, { finding, fix: "none", reReview: "n/a" });
}

// A same-repo PR into main that is ready to merge unless a test changes it:
// Claude's review of the head covers it, and the team's final review approved
// the head (#217).
function readyPr(overrides = {}) {
  return {
    // The head given, or graph()'s REV under a chain of merges from main (merge1, merge2) that a test names.
    body: finalApproval(/^[0-9a-f]{7,40}$/.test(overrides.headRefOid ?? HEAD) ? overrides.headRefOid ?? HEAD : REV),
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
    comments: { totalCount: 0, nodes: [] },
    claudeReviews: claudeReviewsOf(HEAD),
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
  const nodes = authors.map((author, index) => {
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
      // A reply is a login, or { login, kind, body }.
      ...(author.replies ?? []).map((reply) => ({
        url: "https://github.com/octo/repo/pull/7#discussion_r2",
        ...(typeof reply === "object" && reply.body !== undefined ? { body: reply.body } : {}),
        author: { login: reply.login ?? reply, __typename: reply.kind ?? "User" },
        pullRequestReview: null
      }))
    ];
    return {
      id: author.id ?? `thread-${index}`,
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
// The label PR Auto-Merge puts on a PR whose unresolved review threads hold its merge (decision 52a34c26).
const CHANGES_LABEL = "review:changes";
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
// The notice of a person's auto-merge this run turned off, one per head (#175).
const DISARMED_MARKER = "<!-- pr-automerge:auto-merge-off";
const disarmedMarker = (head) => `${DISARMED_MARKER} ${head} -->`;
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
const claudeRounds = (pattern) => claudeReviewsOf(...roundEntries(pattern));

// Three dirty Claude rounds of earlier commits, the head unreviewed.
const exhaustedRounds = () => claudeRounds("d d d");
// Three dirty Claude rounds of earlier commits with review:claude on, the head
// unreviewed.
const exhaustedClaude = (overrides = {}) =>
  readyPr({ claudeReviews: claudeRounds("d d d"), labels: labelled(CLAUDE_LABEL), ...overrides });
// The same loops exhausted on a dirty review of the head itself, so a review covers it and the PR can merge (#125).
const exhaustedReviewed = () => claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD));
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
    [REV]: { parents: ["base0"], files: { app: "app1", lib: "lib0" } },
    merge1: { parents: [REV, "main1"], files: { app: "app1", lib: "lib1" } },
    merge2: { parents: ["merge1", "main2"], files: { app: "app1", lib: "lib2", docs: "docs2" } },
    // readyPr()'s head: an ordinary commit, never a merge from main.
    [HEAD]: { parents: [REV], files: { app: "app2", lib: "lib0" } },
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
// The id of the job that runs the script for an event (#83): judge-pr-event on a PR event, but disarm-auto-merge on
// auto_merge_enabled and synchronize (#175), and merge-when-ready on any other. "runs each event as the job its if:
// picks" checks this against the jobs' if: expressions.
// Copilot's thread z2X3 on #223: edited withdraws a final approval, so it is disarm-auto-merge's too, as a push is.
const DISARM_ACTIONS = ["auto_merge_enabled", "synchronize", "edited"];
function jobFor(prEvent, action) {
  if (!prEvent) {
    return "merge-when-ready";
  }
  return DISARM_ACTIONS.includes(action) ? "disarm-auto-merge" : "judge-pr-event";
}
async function evaluate(pr, events = [], options = {}) {
  const {
    commits = graph(),
    onMain = ON_MAIN,
    prCommits = [],
    // The PR's changed files as pulls.listFiles lists them (filename, status, patch, changes, previous_filename), and
    // an error that read throws. Unset: graph()'s HEAD changes app, a text file.
    prFiles = [{ filename: "app", status: "modified", changes: 2, patch: "@@ -1 +1 @@\n-app1\n+app2" }],
    prFilesError,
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
    // The PR event's action (payload.action), when prEvent is set.
    action,
    // MERGE_STATE_RETRY_MS, as the workflow's env sets it. "0" unless a test needs a delay to tell apart.
    mergeStateRetryMs = "0",
    // An array that, when given, records each wait the script makes ({ ms, readsBefore }: its delay, and how many PR
    // reads came before it) through a setTimeout stub that fires at once, so the test proves the wait without sleeping.
    waits,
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
    allCommentsError,
    // The repo's issues as issues.listForRepo lists them (a follow-up issue a run made before), an error creating
    // one, errors thrown by a GraphQL mutation by its name, and whether review:changes exists yet.
    repoIssues = [],
    issueCreateError,
    mutationErrors = {},
    changesLabelExists = true,
    // What two runs that judge one PR at once share (sharedWorld): the follow-up issues GITHUB_TOKEN opened, each
    // thread's replies (GraphQL reads a thread's comments from here), and a rendezvous that holds each run at an issue
    // create and at each reply until the other gets there too. Unset, the run has a world of its own.
    world = sharedWorld(1),
    // The head's blob contents by sha, which git.getBlob serves (a blob not named here holds its sha as one line), and
    // an error that read throws, and the encoding it serves them in ("base64", or another such as "utf-8" that it
    // serves the text as is in).
    blobs = {},
    blobError,
    blobEncoding = "base64"
  } = options;
  // The follow-up issues and the comments on them GITHUB_TOKEN made, the GraphQL mutations (thread replies and
  // resolves) in order, the review:changes adds and the labels created.
  const createdIssues = [];
  const issueComments = [];
  // The follow-up issues this run closed, the comments it closed them with, and the threads it read again.
  const closedIssues = [];
  const duplicateComments = [];
  const threadReads = [];
  const mutations = [];
  const changesLabelAdds = [];
  const createdLabels = [];
  const issueListRequests = [];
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
  // The changed-files reads (pulls.listFiles).
  const fileRequests = [];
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
  // Any comment GITHUB_TOKEN posted that is neither an exhaustion record nor a
  // Dependabot hold (the old ask for Copilot's review, #175), any GraphQL call
  // the PAT made (the old Copilot review request), and every write in order.
  const asked = [];
  const requests = [];
  const order = [];
  // The exhaustion comments GITHUB_TOKEN posted, and the ones it deleted.
  const exhaustionPosts = [];
  // The Dependabot hold comments GITHUB_TOKEN posted.
  const holdPosts = [];
  // The notices GITHUB_TOKEN posted on turning a person's auto-merge off (#175).
  const disarmPosts = [];
  const deletedComments = [];
  // What a read shows once this run has acted: its own exhaustion comments.
  const withRunsOwnWrites = (snapshot) => {
    if (!snapshot || typeof snapshot !== "object" || snapshot instanceof Error) {
      return snapshot;
    }
    let shown = snapshot;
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
      }),
      listFiles: viaToken("pulls.listFiles", async () => {
        throw new Error("pulls.listFiles is only called through paginate");
      })
    },
    issues: {
      listEvents: viaToken("issues.listEvents", async () => {
        throw new Error("issues.listEvents is only called through paginate");
      }),
      listComments: viaToken("issues.listComments", async () => {
        throw new Error("issues.listComments is only called through paginate");
      }),
      // GITHUB_TOKEN: the exhaustion record and the Dependabot hold.
      createComment: viaToken("issues.createComment", async (params) => {
        // A comment on a follow-up issue, not on the PR.
        if (params.issue_number !== 7 && (params.body ?? "").startsWith("More of Claude Review's threads")) {
          order.push("issue-comment");
          issueComments.push(params);
          (world.issueComments[params.issue_number] ??= []).push({ body: params.body, user: { login: "github-actions[bot]" } });
          return { data: { id: 6000 + issueComments.length - 1 } };
        }
        // The comment that closes a run's own follow-up issue as a duplicate of an earlier one.
        if (params.issue_number !== 7 && (params.body ?? "").startsWith("Duplicate of #")) {
          order.push("issue-duplicate");
          duplicateComments.push(params);
          return { data: { id: 5000 + duplicateComments.length - 1 } };
        }
        // Nor is the comment that holds a Dependabot PR for a person.
        if ((params.body ?? "").includes(DEPENDABOT_HOLD_MARKER)) {
          order.push("hold");
          holdPosts.push(params);
          return { data: { id: 7000 + holdPosts.length - 1 } };
        }
        // The notice that this run turned a person's auto-merge off (#175).
        if ((params.body ?? "").includes(DISARMED_MARKER)) {
          order.push("disarm-notice");
          disarmPosts.push(params);
          return { data: { id: 3000 + disarmPosts.length - 1 } };
        }
        // The exhaustion record.
        if ((params.body ?? "").includes(EXHAUSTED_MARKER)) {
          order.push("exhaustion-record");
          if (exhaustionCommentError) {
            throw exhaustionCommentError;
          }
          exhaustionPosts.push(params);
          return { data: { id: 9000 + exhaustionPosts.length - 1 } };
        }
        order.push("record");
        asked.push(params);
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
      // With the PAT for review:claude: a label added with GITHUB_TOKEN starts no workflow. review:changes starts
      // none and needs none, so GITHUB_TOKEN adds it.
      addLabels: viaToken("issues.addLabels", async (params) => {
        if (JSON.stringify(params.labels) !== JSON.stringify([CHANGES_LABEL])) {
          throw new Error("issues.addLabels goes through the PAT client");
        }
        order.push("changes-label");
        changesLabelAdds.push(params);
      }),
      getLabel: viaToken("issues.getLabel", async ({ name }) => {
        if (name === CHANGES_LABEL && !changesLabelExists && createdLabels.length === 0) {
          throw Object.assign(new Error("Not Found"), { status: 404 });
        }
        return { data: { name } };
      }),
      createLabel: viaToken("issues.createLabel", async (params) => {
        createdLabels.push(params);
      }),
      create: viaToken("issues.create", async (params) => {
        order.push("issue");
        if (issueCreateError) {
          throw issueCreateError;
        }
        await world.meet("create");
        createdIssues.push(params);
        const number = world.nextIssue++;
        world.issues.push({ number, body: params.body, user: { login: "github-actions[bot]" }, state: "open" });
        return { data: { number, html_url: `https://github.com/octo/demo/issues/${number}` } };
      }),
      update: viaToken("issues.update", async (params) => {
        order.push("issue-close");
        closedIssues.push(params);
        const issue = world.issues.find(({ number }) => number === params.issue_number);
        if (issue && params.state) {
          issue.state = params.state;
        }
      }),
      listForRepo: viaToken("issues.listForRepo", async () => {
        throw new Error("issues.listForRepo is only called through paginate");
      })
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
        // A file is a blob sha, or { sha, mode, size } for another mode (an executable, a symlink, a submodule's
        // 160000) or size (12 unless given).
        const files = Object.entries(commit.files).map(([path, file]) => {
          const { sha, mode = "100644", size = 12 } = typeof file === "string" ? { sha: file } : file;
          return { path, mode, type: mode === "160000" ? "commit" : "blob", sha, ...(mode === "160000" ? {} : { size }) };
        });
        // A directory entry, which the comparison has to leave out.
        return { data: { truncated: commit.truncated ?? false, tree: [{ path: "src", mode: "040000", type: "tree", sha: "t" }, ...files] } };
      }),
      getBlob: viaToken("git.getBlob", async ({ owner: ownerName, repo: repoName, file_sha: sha }) => {
        assert.equal(ownerName, OWNER);
        assert.equal(repoName, "demo");
        if (blobError) {
          throw blobError;
        }
        const text = blobs[sha] ?? `${sha}\n`;
        const content = blobEncoding === "base64" ? Buffer.from(text, "utf8").toString("base64") : text;
        return { data: { sha, encoding: blobEncoding, content } };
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
  const github = {
    rest,
    graphql: async (query, variables = {}) => {
      clientCall("token", "graphql");
      // A mutation: a reply on a review thread, or its resolve.
      if (/^\s*mutation\b/.test(query)) {
        const name = query.match(/mutation[^{]*\{\s*(\w+)/)?.[1];
        mutations.push({ name, variables });
        order.push(name);
        if (mutationErrors[name]) {
          throw mutationErrors[name];
        }
        if (name === "addPullRequestReviewThreadReply") {
          const id = `reply-${world.replyCount++}`;
          (world.replies[variables.thread] ??= []).push({ id, body: variables.body, author: { login: ACTIONS, __typename: "Bot" } });
          await world.meet(`reply:${variables.thread}`);
          return { addPullRequestReviewThreadReply: { comment: { id } } };
        }
        if (name === "deletePullRequestReviewComment") {
          for (const replies of Object.values(world.replies)) {
            const at = replies.findIndex(({ id }) => id === variables.id);
            if (at !== -1) replies.splice(at, 1);
          }
        }
        return {};
      }
      // A read of one review thread's comments, oldest first: its opening comment, then the replies made to it.
      if (variables.thread !== undefined) {
        threadReads.push(variables.thread);
        return {
          node: {
            comments: { nodes: [{ id: `opening-${variables.thread}`, body: "A finding.", author: { login: ACTIONS, __typename: "Bot" } }, ...(world.replies[variables.thread] ?? [])] }
          }
        };
      }
      queries.push(query);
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
        return { repository: { pullRequest: withRunsOwnWrites(snapshot) } };
      }
      const served = pullRequests[Math.min(graphqlRequests++, pullRequests.length - 1)];
      // An Error among the snapshots is a failed read of the PR.
      if (served instanceof Error) {
        throw served;
      }
      return { repository: { pullRequest: withRunsOwnWrites(served) } };
    },
    paginate: async (method, params) => {
      clientCall("token", methodNames.get(method) ?? "unknown paginate method");
      if (method === rest.pulls.listCommits) {
        assert.equal(params.pull_number, 7);
        // An Error in place of the list is thrown by the read.
        if (prCommits instanceof Error) {
          throw prCommits;
        }
        return prCommits;
      }
      if (method === rest.pulls.listFiles) {
        assert.equal(params.pull_number, 7);
        fileRequests.push(params);
        if (prFilesError) {
          throw prFilesError;
        }
        return prFiles;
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
      if (method === rest.issues.listForRepo) {
        issueListRequests.push(params);
        return [...repoIssues, ...world.issues.map((issue) => ({ ...issue }))];
      }
      // A follow-up issue's comments: those a repoIssues entry gives ({ comments }), then the ones GITHUB_TOKEN made.
      if (method === rest.issues.listComments && params.issue_number !== 7) {
        const given = repoIssues.find(({ number }) => number === params.issue_number)?.comments ?? [];
        return [...given, ...(world.issueComments[params.issue_number] ?? [])];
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
    // The script makes no GraphQL call with the PAT since it stopped asking for Copilot's review (#175): one is recorded.
    graphql: viaPat("graphql", async (query, variables) => {
      order.push("request");
      requests.push({ query, variables });
      return {};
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
  // The job that runs the script (#83): judge-pr-event takes pull_request_target (but disarm-auto-merge
  // auto_merge_enabled and synchronize, #175), and merge-when-ready every other event. The run carries that job's id, as Actions gives it (GITHUB_JOB, context.job), so a script that branched
  // on which job runs it would be tested as the job that really runs each event.
  const job = jobFor(prEvent, action);
  const eventName = prEvent ? "pull_request_target" : workflowRun ? "workflow_run" : "push";
  const context = {
    repo: { owner: OWNER, repo: "demo" },
    eventName,
    job,
    payload: prEvent ? { ...(action === undefined ? {} : { action }), pull_request: { number: 7 } } : workflowRun ? { workflow_run: workflowRun } : { ref: "refs/heads/main" }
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
  process.env.MERGE_STATE_RETRY_MS = mergeStateRetryMs;
  process.env.EXHAUSTION_REREAD_MS = "0";
  const realSetTimeout = globalThis.setTimeout;
  if (waits) {
    globalThis.setTimeout = (callback, ms, ...args) => {
      waits.push({ ms, readsBefore: queries.length });
      return realSetTimeout(callback, 0, ...args);
    };
  }
  try {
    await run(github, context, core, getOctokit);
  } catch (error) {
    // What the run did before it threw, for tests of a run that ends early.
    error.observed = { updates, reads, logs, order, requests };
    throw error;
  } finally {
    globalThis.setTimeout = realSetTimeout;
  }
  return {
    merges, updates, posted, logs, eventRequests, queries, patTokens, calls, graphqlRequests, rulesRequests, removedLabels, fileRequests,
    addedLabels, listRequests, runRequests, headRunRequests, asked, requests, order, exhaustionPosts, deletedComments,
    permissionRequests, commentRequests, addedLabelAt, holdPosts, context, createdIssues, issueComments, mutations,
    changesLabelAdds, createdLabels, issueListRequests, closedIssues, duplicateComments, threadReads, disarmPosts
  };
}

// What runs that judge one PR at once share (evaluate's world): the follow-up issues opened, numbered from 300, and
// each thread's replies. meet(name) holds a run until `parties` runs have reached the same name, so two runs both list
// the issues before either opens one, and both reply on a thread before either reads it again. meets: the names that
// hold runs (all, unset), for runs that don't all reach the same names, such as runs that see different threads.
function sharedWorld(parties = 2, meets = null) {
  const meetings = new Map();
  return {
    issues: [],
    nextIssue: 300,
    // The comments GITHUB_TOKEN made on each follow-up issue, by its number, as issues.listComments lists them.
    issueComments: {},
    replies: {},
    replyCount: 0,
    meet(name) {
      if (meets && !meets.includes(name)) return Promise.resolve();
      let meeting = meetings.get(name);
      if (!meeting) {
        let release;
        meeting = { arrived: 0, done: new Promise((resolve) => { release = resolve; }) };
        meeting.release = release;
        meetings.set(name, meeting);
      }
      if (++meeting.arrived >= parties) meeting.release();
      return meeting.done;
    }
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
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }));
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
  const latestPr = readyPr({ headRefOid: "def4567", claudeReviews: claudeReviewsOf("def4567") });
  const { merges } = await evaluate([readyPr(), latestPr]);

  assert.equal(merges.length, 1);
  assert.equal(merges[0].sha, "def4567");
});

test("waits for a review of the head below the review cap", async () => {
  const { merges, logs } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf("one", "two") }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("waits on an unresolved Copilot thread below the review cap", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", HEAD), reviewThreads: threadsBy(COPILOT) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("holds a head no review covers once Claude's last three rounds each raised threads (#125)", async () => {
  heldUnreviewed(await evaluate(readyPr({ claudeReviews: exhaustedRounds() })));
});

// #125, the owner's option A (decision f053cc75): an exhausted loop still holds a head no review covers, as the cap does.
const EXHAUSTED_NOTICE = "notice: PR #7: its review loop is exhausted (3 dirty rounds in a row)";

// An exhausted loop holding a head no review covers: no merge, no Claude called in, and the notice.
function heldUnreviewed({ merges, addedLabels = [], logs }, { why = logs.join("\n") } = {}) {
  assert.deepEqual(merges, [], why);
  assert.deepEqual(addedLabels, [], why);
  assert.ok(logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), why);
}

// A thread Claude Review opened: github-actions' comment in a review that starts with CLAUDE_MARKER.
const claudeThread = (review = "claude-1", extra = {}) => ({ login: ACTIONS, review, reviewBody: CLAUDE_MARKER, ...extra });

test("holds an unreviewed head at an exhausted loop (d d d): documents the loop, posts a notice, calls in no Claude and doesn't merge", async () => {
  for (const pr of [exhaustedClaude(), readyPr({ claudeReviews: exhaustedRounds() })]) {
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

test("holds an unreviewed head at an exhausted loop whatever else is ready: no update of a BEHIND PR, no merge once threads are resolved", async () => {
  const behind = await evaluate(readyPr({ mergeStateStatus: "BEHIND", claudeReviews: exhaustedRounds() }));
  const resolved = await evaluate(readyPr({
    claudeReviews: exhaustedRounds(),
    reviewThreads: threadsBy({ login: COPILOT, resolved: true }, { login: ACTIONS, review: "claude-1", resolved: true })
  }));

  const failing = await evaluate(readyPr({
    claudeReviews: exhaustedRounds(), mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" }))
  }));

  assert.deepEqual(behind.updates, []);
  for (const result of [behind, resolved, failing]) {
    heldUnreviewed(result);
    // Not ready, so nothing waits on readiness: the exhaustion is documented at once.
    assert.equal(result.exhaustionPosts.length, 1, result.logs.join("\n"));
  }
});

test("merges a reviewed head at an exhausted loop (d d d) with Claude's threads still open", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)),
    reviewThreads: threadsBy(claudeThread("claude-2"), claudeThread("claude-1"))
  });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(!logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), logs.join("\n"));
  assert.ok(logs.some((line) => line.includes("Review loop exhausted on PR #7: merging now that its 2 thread(s) of Claude's are tracked")), logs.join("\n"));
});

test("waits for a review of the head after two clean rounds: only dirty rounds exhaust the loop", async () => {
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ claudeReviews: claudeRounds("c c") }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

// Calling in Claude: no Claude review covers the head (Claude reviewed an earlier commit only).
const UNREVIEWED_HEAD = claudeReviewsOf("one");

test("calls in Claude past Claude Review's own failed checks and this job's own", async () => {
  const pr = readyPr({
    claudeReviews: UNREVIEWED_HEAD,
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
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }));

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude while a required check runs, after one failed, or before CI reports", async () => {
  const cases = {
    failed: checksOn(HEAD, requiredCheck("Build Solution"), requiredCheck("Lint", { isRequired: false, conclusion: "FAILURE" })),
    "required not passed": checksOn(HEAD, requiredCheck("Build Solution", { status: "QUEUED", conclusion: null })),
    "no checks yet": checksOn(HEAD)
  };
  for (const [name, headRef] of Object.entries(cases)) {
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }));
    assert.deepEqual(addedLabels, [], name);
    assert.ok(logs.some((line) => line.startsWith("Not calling in Claude for PR #7 yet")), `${name}: ${logs.join("\n")}`);
  }
});

test("calls in Claude, with a notice, when no check is required and the head's checks have all settled", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), requiredCheck("Docs", { isRequired: false }));
  const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });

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
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude with no required check while a check is still running or one failed", async () => {
  const cases = {
    "a check running": checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), requiredCheck("Detect Changes", { isRequired: false, status: "IN_PROGRESS", conclusion: null })),
    "a status pending": checksOn(HEAD, requiredCheck("Lint", { isRequired: false }), { __typename: "StatusContext", context: "ci/legacy", state: "PENDING", createdAt: "2026-01-01T00:00:00Z" }),
    "a failed check": checksOn(HEAD, requiredCheck("Lint", { isRequired: false, conclusion: "FAILURE" }))
  };
  for (const [name, headRef] of Object.entries(cases)) {
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });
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
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });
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
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef });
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
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [], headRuns });
    assert.deepEqual(addedLabels, [], `held by ${shape}`);
    assert.ok(asksForApproval(logs), `held by ${shape}: ${logs.join("\n")}`);
    assert.ok(!logs.some((line) => line.startsWith("notice: ") && line.includes("no required check")), `held by ${shape}: ${logs.join("\n")}`);
  }
});

test("doesn't tell the owner there is no CI while a CI run for the head is held for approval", async () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  const headRef = checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
  for (const shape of ["status", "conclusion"]) {
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], {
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
  const evaluateHeadRuns = (headRuns) => evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [], headRuns });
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
    const called = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef: settled }), [], {
      push: true,
      requiredChecks: [],
      headRuns: ownRuns(shape)
    });
    assert.equal(called.addedLabels.length, 1, `held by ${shape}: ${called.logs.join("\n")}`);

    // CI has not: the owner is still told there is no CI.
    const told = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef: quiet }), [], {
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
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef: noRollup });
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
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });

  assert.equal(addedLabels.length, 1);
});

test("doesn't call in Claude with no required check while a workflow run for the head is queued, waiting or in progress", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  for (const status of ["requested", "queued", "pending", "waiting", "in_progress"]) {
    const headRuns = [{ id: 1, head_sha: HEAD, status: "completed", conclusion: "success" }, { id: 2, head_sha: HEAD, status }];
    const { addedLabels, logs, headRunRequests } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], {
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
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [], headRuns });

  assert.equal(addedLabels.length, 1);
});

// A run's checks can land between the snapshot and the runs read.
test("doesn't call in Claude with no required check when the head's checks changed while its workflow runs were read", async () => {
  const lint = (overrides) => requiredCheck("Lint", { isRequired: false, ...overrides });
  const before = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef: checksOn(HEAD, lint({ databaseId: 1 })) });
  // The run finished, failing, after the first snapshot: its check run is new.
  const after = readyPr({
    claudeReviews: UNREVIEWED_HEAD,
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
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef });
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
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef });
  const headRunsError = Object.assign(new Error("Too many requests"), { status: 429 });
  const thrown = await evaluate(pr, [], { push: true, openPrs: [7], requiredChecks: [], headRunsError }).then(() => null, (e) => e);

  assert.equal(thrown, headRunsError);
});

// The notice follows the decision: it says Claude is called in, so it comes after addLabels succeeds.
test("logs the no-required-check notice only once review:claude is added", async () => {
  const headRef = checksOn(HEAD, requiredCheck("Lint", { isRequired: false }));
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef });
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
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef });
  const events = [labeledEvent(CLAUDE_LABEL, "octo"), unlabeledEvent(CLAUDE_LABEL, "octo")];
  const { addedLabels, logs } = await evaluate(pr, events, { push: true, requiredChecks: [] });

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes(`@octo took ${CLAUDE_LABEL} off`)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("no required check")), logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("called in")), logs.join("\n"));
});

test("doesn't call in Claude for a head with a merge conflict, which blocks the merge", async () => {
  for (const conflict of [{ mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" }, { mergeable: "UNKNOWN", mergeStateStatus: "DIRTY" }]) {
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, ...conflict }));
    assert.deepEqual(addedLabels, []);
    assert.ok(logs.some((line) => line.includes("it has a merge conflict with main")), logs.join("\n"));
  }
});

test("doesn't add review:claude when it's already on", async () => {
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, labels: labelled(CLAUDE_LABEL) }));

  assert.deepEqual(addedLabels, []);
});

test("says so when review:claude is on but Claude Review won't review the head", async () => {
  const labelledAt = "2026-10-18T10:00:00Z";
  const events = [{ ...labeledEvent(CLAUDE_LABEL, "octo"), created_at: labelledAt }];
  const run = (login, conclusion, createdAt = "2026-10-18T11:00:00Z", status = "completed", rerunBy = login) => ({
    status, conclusion, created_at: createdAt, actor: { login }, triggering_actor: { login: rerunBy }
  });
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, labels: labelled(CLAUDE_LABEL) });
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
    pr: readyPr({ claudeReviews: UNREVIEWED_HEAD, labels: labelled(CLAUDE_LABEL), author: { login: "dependabot[bot]" } })
  });
  // Only Dependabot Auto-Merge's runs are read, for the hold.
  assert.deepEqual(dependabot.runRequests.filter((request) => request.workflow_id === "claude-review.yml"), []);
  assert.ok(dependabot.logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), dependabot.logs.join("\n"));
});

test("a sweep stops when reading Claude Review's runs hits a rate limit", async () => {
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD, labels: labelled(CLAUDE_LABEL) });
  const claudeRunsError = Object.assign(new Error("Too many requests"), { status: 429 });
  const thrown = await evaluate(pr, [], { push: true, openPrs: [7], claudeRunsError }).then(() => null, (e) => e);

  assert.equal(thrown, claudeRunsError);
});

test("calls Claude in for the next head after fewer than MAX_CLAUDE_ROUNDS dirty rounds, a merge of main Claude reviewed included", async () => {
  // Two commits Claude reviewed, one of them a merge of main, which is never a round.
  const merges = [{ oid: "m1", merge: true, threads: 1 }, { oid: "m2", merge: true, threads: 1 }];
  const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), merges[0]) });
  const { addedLabels, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }]);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(!logs.some((line) => line.includes("the owner decides")), logs.join("\n"));

  // A third paid review, of the second merge, is no round but reaches Claude's review cap (#100).
  const capped = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), ...merges) }));
  assert.deepEqual(capped.addedLabels, []);
  assert.deepEqual(capped.exhaustionPosts, []);
  assert.ok(capped.logs.some((line) => line.startsWith("notice: PR #7: Claude's review cap is reached")), capped.logs.join("\n"));
});

test("doesn't put review:claude back after a person took it off, but does after the cap removal", async () => {
  const pr = readyPr({ claudeReviews: UNREVIEWED_HEAD });
  const byPerson = await evaluate(pr, [labeledEvent(CLAUDE_LABEL, "octo"), unlabeledEvent(CLAUDE_LABEL, "octo")]);
  assert.deepEqual(byPerson.addedLabels, []);
  // A notice, so the stalled PR shows on the run, not only in its log.
  assert.ok(
    byPerson.logs.some((line) => {
      return line.startsWith("notice: PR #7") && line.includes("no Claude review covers") &&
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
  const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD }), [], { pat: false });

  assert.deepEqual(addedLabels, []);
  assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), logs.join("\n"));
});

test("a failure to add review:claude is a warning on a PR event, never a failed check", async () => {
  const { logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD }), [], {
    addLabelError: Object.assign(new Error("Resource not accessible by personal access token"), { status: 403 })
  });

  assert.ok(logs.some((line) => line.startsWith(`warning: Couldn't add ${CLAUDE_LABEL} to PR #7`)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed:")), logs.join("\n"));
});

test("doesn't call in Claude for a draft or a PR whose review loop is exhausted", async () => {
  const draft = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, isDraft: true }));
  assert.deepEqual(draft.addedLabels, []);
  const exhausted = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty("three")) }));
  assert.deepEqual(exhausted.addedLabels, []);
});

test("doesn't call in Claude for Dependabot's PR, which Claude Review never reviews", async () => {
  for (const login of ["dependabot", "dependabot[bot]"]) {
    const { addedLabels, logs } = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, author: { login } }));
    assert.deepEqual(addedLabels, [], login);
    // A notice: no review of this head is coming, so the owner reviews and merges it.
    assert.ok(logs.some((line) => line.startsWith("notice: PR #7") && line.includes("by hand")), logs.join("\n"));
  }
});

// ── Calling in Claude ──
// Claude Review is the fallback AI reviewer (#175, #217): PR Auto-Merge adds review:claude itself to a ready PR whose
// head no Claude review covers and that Copilot hasn't reviewed, and never asks Copilot.
const LABEL_FOR_CLAUDE = [{ owner: OWNER, repo: "demo", issue_number: 7, labels: ["review:claude"] }];

// A comment as the comments query reports it: posted by login, ageSeconds ago.
function commentBy(login, ageSeconds, body = "A comment.") {
  return { author: login === null ? null : { login }, body, createdAt: new Date(Date.now() - ageSeconds * 1000).toISOString() };
}

function commentsOf(...nodes) {
  return { totalCount: nodes.length, nodes };
}

// A head Claude hasn't reviewed (it reviewed an earlier commit only), whose checks passed.
const unreviewed = { claudeReviews: claudeReviewsOf("one") };
// Claude's review of the head, with review:claude on.
const claudeOnly = () => ({ claudeReviews: claudeReviewsOf(HEAD), labels: labelled(CLAUDE_LABEL) });

test("asks for the PR's last 100 comments with their author, body and time, and not the reviewable events", async () => {
  const { queries } = await evaluate(readyPr());

  assert.ok(queries.length > 0);
  assert.ok(
    queries.every((query) => /\bcomments\(last: 100\)\s*\{\s*totalCount\s+nodes\s*\{[^}]*author\s*\{\s*login\s*\}[^}]*\bbody\b[^}]*\bcreatedAt\b/.test(query)),
    queries.join("\n")
  );
  assert.ok(queries.every((query) => !/reviewableEvents|READY_FOR_REVIEW_EVENT/.test(query)), queries.join("\n"));
});

test("doesn't take Claude's review of an earlier commit for a review of the head", async () => {
  const result = await evaluate(readyPr({ ...claudeOnly(), claudeReviews: claudeReviewsOf("older") }));

  assert.deepEqual(result.merges, []);
  assert.ok(result.logs.some((line) => line.includes("no Claude review of")), result.logs.join("\n"));
});

test("exhausts the loop on Claude's dirty reviews of earlier commits", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("d d d") });
  const result = await evaluate(pr);

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("doesn't exhaust the loop on Claude's clean reviews of earlier commits; the third reaches its cap, which holds the merge (#100)", async () => {
  const pr = readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("c c") });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);

  const third = await evaluate(readyPr({ ...claudeOnly(), claudeReviews: claudeRounds("c c c") }));
  assert.deepEqual(third.exhaustionPosts, []);
  assert.deepEqual(third.merges, []);
  assert.deepEqual(third.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
});

// A head with no check besides Claude Review's and the job's own: the unlabelled head's notice says to review and merge by hand.
const noCiHead = () => {
  const skipped = (name) => requiredCheck(name, { isRequired: false, conclusion: "SKIPPED" });
  return checksOn(HEAD, skipped("Review with Claude"), requiredCheck("Merge same-repo PRs when ready", { isRequired: false }));
};
const noCiNotice = (logs) => logs.find((line) => line.startsWith("notice: PR #7") && line.includes("no CI check"));

test("counts dirty commits, not reviews, toward the exhausted state", async () => {
  const reviews = claudeReviewsOf(dirty("one"), dirty("one"), dirty("two"));
  const { merges, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: reviews }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("still waits on unresolved Copilot threads while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy(COPILOT, COPILOT, { login: OWNER, resolved: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("2 unresolved review thread(s)")), logs.join("\n"));
});

test("still waits on a person's unresolved thread while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy(OWNER)
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("treats a thread with no known author as a person's while the review loop isn't exhausted", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", "two", HEAD), reviewThreads: threadsBy({ login: null }) });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("still needs green checks once the review loop is exhausted", async () => {
  const pr = readyPr({ claudeReviews: exhaustedRounds(), mergeStateStatus: "BLOCKED" });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("doesn't count reviews of merge commits toward the exhausted state, dirty or not", async () => {
  const reviews = claudeReviewsOf(dirty("one"), dirty("merge-main-1", { merge: true }), dirty("merge-main-2", { merge: true }));
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ claudeReviews: reviews }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("accepts a Claude review of a merge commit at the head below the cap", async () => {
  const { merges } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf({ oid: HEAD, merge: true }) }));

  assert.equal(merges.length, 1);
});

test("exhausts the loop on three dirty non-merge commits among merges from main", async () => {
  const reviews = claudeReviewsOf(dirty("one"), { oid: "merge-main", merge: true }, dirty("two"), dirty("three"));
  heldUnreviewed(await evaluate(readyPr({ claudeReviews: reviews })));
});

test("keeps the loop exhausted through many re-reviews of one commit", async () => {
  const reviews = claudeReviewsOf(dirty("one"), dirty("two"), dirty("three"), ...Array(30).fill(dirty("three")));
  const result = await evaluate(readyPr({ claudeReviews: reviews }));
  const { queries } = result;

  heldUnreviewed(result);
  assert.ok(queries.every((query) => query.includes("reviews(last: 100,")), "Claude reviews are fetched 100 at a time");
});

test("doesn't log an exhausted loop when it didn't change the outcome", async () => {
  const { merges, logs } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf("one", "two", HEAD) }));

  assert.equal(merges.length, 1);
  assert.ok(!logs.some((line) => line.includes("Review loop exhausted") || line.includes("Review cap")), logs.join("\n"));
});

test("merges a reviewed head once the loop is exhausted and every thread is resolved, and logs no exhaustion it didn't act on", async () => {
  const pr = readyPr({
    claudeReviews: exhaustedReviewed(),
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

test("leaves review:claude on below the review cap and MAX_CLAUDE_ROUNDS", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", HEAD), labels: labelled(CLAUDE_LABEL) });
  const { removedLabels } = await evaluate(pr);

  assert.deepEqual(removedLabels, []);
});

test("keeps review:claude on after a second round with findings, so the fix is reviewed too", async () => {
  // Claude reviewed two commits; the second left a thread, and a fix was pushed.
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", "two"), labels: labelled(CLAUDE_LABEL) });
  const { removedLabels, merges, logs } = await evaluate(pr, [claudeLabelled("2026-01-01T00:00:00Z")]);

  assert.deepEqual(removedLabels, []);
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("merges on a clean review of the head after rounds with findings: that's when reviewing is done", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", HEAD), labels: labelled(CLAUDE_LABEL) });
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
  const withMerge = await evaluate(readyPr({ claudeReviews: claudeRounds("d n d"), labels: labelled(CLAUDE_LABEL) }), label);
  assert.deepEqual(withMerge.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  assert.ok(withMerge.logs.some((line) => line.includes("Claude's review cap reached")), withMerge.logs.join("\n"));
  assert.deepEqual(withMerge.exhaustionPosts, []);
  assert.deepEqual(withMerge.merges, []);
  // Two of them: neither.
  const two = readyPr({ claudeReviews: claudeRounds("d n"), labels: labelled(CLAUDE_LABEL) });
  assert.deepEqual((await evaluate(two, label)).removedLabels, []);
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
    const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)), labels: labelled(CLAUDE_LABEL), ...overrides });
    const { removedLabels } = await evaluate(pr);

    assert.deepEqual(removedLabels, []);
  });
}

test("removes nothing from an exhausted loop when the PR doesn't carry review:claude", async () => {
  const { removedLabels } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)) }));

  assert.deepEqual(removedLabels, []);
});

test("still merges an exhausted loop when taking review:claude off fails, warning about it", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)), labels: labelled(CLAUDE_LABEL) });
  const { merges, logs } = await evaluate(pr, [], { removeLabelError: Object.assign(new Error("Resource not accessible"), { status: 403 }) });

  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.startsWith("warning: Couldn't remove review:claude")), logs.join("\n"));
});

for (const [scenario, overrides] of [
  ["a draft", { isDraft: true }],
  ["red on CI", { mergeStateStatus: "UNSTABLE" }]
]) {
  test(`takes review:claude off a PR with an exhausted review loop that's ${scenario}`, async () => {
    const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty("three")), labels: labelled(CLAUDE_LABEL), ...overrides });
    const { merges, removedLabels } = await evaluate(pr);

    assert.deepEqual(merges, []);
    assert.deepEqual(removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  });
}

test("says nothing about review:claude at an exhausted loop when it is already gone (404)", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)), labels: labelled(CLAUDE_LABEL) });
  const { merges, logs } = await evaluate(pr, [], { removeLabelError: Object.assign(new Error("Label does not exist"), { status: 404 }) });

  assert.equal(merges.length, 1);
  assert.ok(!logs.some((line) => line.startsWith("warning:") || line.includes("removed review:claude")), logs.join("\n"));
});

test("merges on a Claude review of the head with no threads", async () => {
  const { merges } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(HEAD) }));

  assert.equal(merges.length, 1);
});

test("waits on an unresolved Claude thread", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf(HEAD),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("waits on a Claude review of an older head", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("older") });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("ignores a github-actions[bot] review without the marker", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf({ oid: HEAD, marked: false }) });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("doesn't count unmarked github-actions[bot] reviews toward the cap", async () => {
  // One Claude review and two unmarked ones: counted, they would reach the cap (three) and keep Claude off the head.
  const { merges, addedLabels, logs } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf("one", { oid: "two", marked: false }, { oid: "three", marked: false }) }));

  assert.deepEqual(merges, []);
  // #182: below the cap, the head no review covers gets review:claude, and no cap notice is logged.
  assert.deepEqual(addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }], logs.join("\n"));
  assert.ok(!logs.some((line) => line.includes("review cap")), logs.join("\n"));
});

test("doesn't count Claude reviews of merge commits toward the exhausted state", async () => {
  const { merges, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), { oid: "merge-main", merge: true, threads: 1 }) }));

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
});

test("still waits on unresolved Copilot and Claude threads while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy(COPILOT, { login: ACTIONS, review: "claude-1" }, { login: ACTIONS, review: "claude-1" })
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("3 unresolved review thread(s)")), logs.join("\n"));
});

test("still waits on an unresolved Claude thread while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf("one", "two", HEAD),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-1" })
  });
  const { merges } = await evaluate(pr);

  assert.deepEqual(merges, []);
});

test("still waits on a github-actions thread outside a Claude review while the review loop isn't exhausted", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf("one", "two", HEAD, { oid: "two", marked: false }),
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
  const pr = readyPr({ claudeReviews: claudeReviewsOf(HEAD, { oid: HEAD, offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("findings outside the diff")), logs.join("\n"));
});

test("judges off-diff findings by the latest Claude review of the head", async () => {
  const blocked = claudeReviewsOf(HEAD, { oid: HEAD, offDiff: true });
  const cleared = claudeReviewsOf({ oid: HEAD, offDiff: true }, HEAD);

  assert.equal((await evaluate(readyPr({ claudeReviews: blocked }))).merges.length, 0);
  assert.equal((await evaluate(readyPr({ claudeReviews: cleared }))).merges.length, 1);
});

test("ignores off-diff findings on an older head", async () => {
  const { merges } = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(HEAD, { oid: "older", offDiff: true }) }));

  assert.equal(merges.length, 1);
});

test("still waits on off-diff findings while the review loop isn't exhausted", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf("one", "two", { oid: HEAD, offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("findings outside the diff")), logs.join("\n"));
});

test("still waits on off-diff findings of the commit a merge from main covers while the review loop isn't exhausted", async () => {
  const pr = mergedPr("merge1", {
    claudeReviews: claudeReviewsOf("one", "two", { oid: REV, offDiff: true }),
  });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes(`Claude's review of ${REV} has findings outside the diff`)), logs.join("\n"));
});

test("ignores off-diff findings on an older head once the loop is exhausted: they are a dirty round, and only the unreviewed head holds the merge", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), { oid: "older", offDiff: true }) });
  const result = await evaluate(pr);

  heldUnreviewed(result);
  assert.ok(!result.logs.some((line) => line.includes("findings outside the diff")), result.logs.join("\n"));
});

// ── The review loop: dirty rounds in a row, merges of main never rounds ──
// Claude Review's reviews alone (#175). A round is a review of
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

test("the review loop's constants: MAX_CLAUDE_ROUNDS is 3, and Copilot's old cap is gone (#175)", () => {
  const code = scriptCode();

  assert.doesNotMatch(code, /COPILOT_REVIEW_CAP/);
  assert.match(code, /const MAX_CLAUDE_ROUNDS = 3;/);
  assert.match(code, /const EXHAUSTED_MARKER = "<!-- pr-automerge:review-loop-exhausted";/);
});

test("asks for what the review loop counts: each review's submission time and thread count, a thread's first comment, a comment's id", async () => {
  const { queries } = await evaluate(readyPr());
  const query = queries[0];
  const between = (from, to) => query.slice(query.indexOf(from), query.indexOf(to));

  assert.match(between("claudeReviews:", "reviewThreads("), /\bsubmittedAt\b/);
  assert.match(between("claudeReviews:", "reviewThreads("), /comments\s*\{\s*totalCount\s*\}/);
  // The opening comment's text, apart from the review's body that is already read.
  assert.match(between("reviewThreads(", "labels(").replace(/pullRequestReview\s*\{[^}]*\}/, ""), /\bbody\b/);
  assert.match(between("comments(last: 100)", "claudeReviews:"), /\bdatabaseId\b/);
});

// Criterion 1: a merge of main is never a round.
test("a reviewed merge of main is no round: the loop ends the same with and without it, Claude's rounds", async () => {
  for (const [without, withMerge, exhausted] of [
    ["d d", "d d m", false],
    ["d d", "d n d", false],
    ["d d d", "d d d m", true],
    ["d d d", "d m d m d", true]
  ]) {
    const claude = (pattern) => readyPr({ claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL) });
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
  // The update's merge commit: hex, so the default Final row approves it (#217).
  const head = (reviews) => ({ headRefOid: "0bdc0de", headRef: checksOn("0bdc0de", requiredCheck("Build Solution")), ...reviews });
  const update = { oid: "0bdc0de", merge: true, at: "2026-01-02T00:09:00Z" };

  // Two dirty rounds and a clean review of the merge head: not exhausted, so it merges on that review.
  const copilot = await evaluate(readyPr(head({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), update) })));
  assert.equal(copilot.merges.length, 1);
  assert.deepEqual(copilot.exhaustionPosts, []);

  // The same, reviewed by Claude: it is no third round, so the loop isn't exhausted and the PR merges on that review.
  // It is Claude's third paid review, though, so its review cap takes the label off (#100).
  const claudePr = readyPr(head({
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), update),
    labels: labelled(CLAUDE_LABEL)
  }));
  const claude = await evaluate(claudePr);
  assert.equal(claude.merges.length, 1);
  assert.deepEqual(claude.exhaustionPosts, []);
  assert.deepEqual(claude.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);

  // Three dirty rounds under it: exhausted with or without it.
  const third = await evaluate(readyPr(head({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty("three"), update) })));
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

test("exhausts Claude's loop after MAX_CLAUDE_ROUNDS dirty rounds in a row, and no sooner", async () => {
  for (const [pattern, exhausted, why] of LOOP_CASES) {
    const result = await evaluate(readyPr({ claudeReviews: claudeRounds(pattern) }));

    assert.equal(result.exhaustionPosts.length, exhausted ? 1 : 0, `${pattern}: ${why}`);
    assert.deepEqual(result.merges, [], `${pattern}: ${why}`);
    assert.equal(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), exhausted, `${pattern}: ${result.logs.join("\n")}`);
    if (!exhausted) {
      // The head still gets a review before it merges.
      assert.ok(result.logs.some((line) => line.includes("no Claude review of " + HEAD)), `${pattern}: ${result.logs.join("\n")}`);
    }
  }
});

// The number of Claude's paid reviews in a roundEntries pattern: every token, merges of main included (#100).
const reviewCount = (pattern) => pattern.split(/\s+/).filter(Boolean).length;

test("exhausts Claude's loop the same way, and takes review:claude off then or at its review cap, which merges nothing", async () => {
  for (const [pattern, exhausted, why] of LOOP_CASES) {
    // #100: the label also comes off at Claude's third paid review in the loop; neither merges the unreviewed head (#125).
    const removed = exhausted || reviewCount(pattern) >= 3;
    const pr = readyPr({ claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL) });
    const result = await evaluate(pr);

    assert.equal(result.exhaustionPosts.length, exhausted ? 1 : 0, `${pattern}: ${why}`);
    assert.deepEqual(result.merges, [], `${pattern}: ${why}`);
    assert.equal(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), exhausted, `${pattern}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.removedLabels.map((params) => params.name), removed ? [CLAUDE_LABEL] : [], `${pattern}: ${why}`);
  }
});

test("a Claude review with findings outside the diff is a dirty round, and one with inline threads is too", async () => {
  const claude = claudeReviewsOf(
    dirty("one"),
    { oid: "two", offDiff: true, at: "2026-01-02T00:01:00Z" },
    { oid: "three", findings: ["- `src/x.py:9`: A finding"], at: "2026-01-02T00:02:00Z" }
  );
  const offDiff = await evaluate(readyPr({ claudeReviews: claude, labels: labelled(CLAUDE_LABEL) }));
  assert.equal(offDiff.exhaustionPosts.length, 1);

  const inline = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one", { threads: 4 }), dirty("two"), dirty("three")) }));
  assert.equal(inline.exhaustionPosts.length, 1);
  // A review with no thread and no off-diff finding is clean.
  const clean = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), { oid: "three", threads: 0 }) }));
  assert.equal(clean.exhaustionPosts.length, 0);
});

test("two reviews of one commit are one round, dirty when either raised a thread", async () => {
  const reviews = claudeReviewsOf(
    { oid: "one", threads: 0, at: "2026-01-02T00:00:00Z" },
    { oid: "one", threads: 2, at: "2026-01-02T00:01:00Z" },
    dirty("two", { at: "2026-01-02T00:02:00Z" }),
    dirty("three", { at: "2026-01-02T00:03:00Z" })
  );
  const three = await evaluate(readyPr({ claudeReviews: reviews }));
  assert.equal(three.exhaustionPosts.length, 1);

  // Two reviews of one dirty commit don't make two rounds.
  const two = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("one"), dirty("two")) }));
  assert.equal(two.exhaustionPosts.length, 0);
});

test("a clean review of the head after dirty rounds merges: that is when reviewing is done", async () => {
  const reviews = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 });
  const { merges, exhaustionPosts, removedLabels } = await evaluate(readyPr({ claudeReviews: reviews, labels: labelled(CLAUDE_LABEL) }));

  assert.equal(merges.length, 1);
  assert.deepEqual(exhaustionPosts, []);
  // Copilot really reviewed the head, so Claude's label comes off for that reason, not for exhaustion.
  assert.equal(removedLabels.length, 1);
});

// Criterion 4: a new non-merge head nobody reviewed gets review:claude while the loop isn't exhausted.
// #371's shape: a real commit reviewed with threads, two merges of main PR
// Auto-Merge made, then a fix commit as the head; Copilot has no budget. Claude reviewed the real commit and the first
// merge: two paid reviews, under its review cap (#100); a review of the second merge too would reach it.
function stalledPr(overrides = {}) {
  return readyPr({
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
    claudeReviews: claudeRounds(pattern)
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

test("merges an exhausted loop once the unresolved threads Claude opened are tracked and resolved, and says how many", async () => {
  const pr = readyPr({
    claudeReviews: exhaustedReviewed(),
    reviewThreads: threadsBy(claudeThread("claude-1"), claudeThread("claude-2"), { login: ACTIONS, reviewBody: CLAUDE_MARKER }, { login: COPILOT, resolved: true })
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.ok(logs.some((line) => line.includes("Review loop exhausted") && line.includes("its 3 thread(s) of Claude's are tracked")), logs.join("\n"));
});

test("merges an exhausted loop with a Claude finding outside the diff unanswered on the head", async () => {
  const claude = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, findings: ["- `src/x.py:9`: Leaks the handle"] });
  const { merges, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: claude, labels: labelled(CLAUDE_LABEL) }));

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
});

test("merges an exhausted loop whose head a clean merge from main covers, with threads still open", async () => {
  const pr = mergedPr("merge1", {
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(REV)),
    reviewThreads: threadsBy(claudeThread("claude-3"))
  });
  const { merges, exhaustionPosts } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
});

test("still holds an exhausted loop's merge for a failing or running required check, a conflict and BEHIND", async () => {
  // Claude's own thread: one Claude Review didn't open would hold the PR before any of these, BEHIND's update included.
  const threads = { reviewThreads: threadsBy(claudeThread("claude-1")) };
  const cases = {
    "a failed required check": { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) },
    "a running required check": { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { status: "IN_PROGRESS", conclusion: null })) },
    "a conflict": { mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" },
    "an unknown mergeability": { mergeable: "UNKNOWN", mergeStateStatus: "UNKNOWN" },
    "a draft": { isDraft: true }
  };
  for (const [name, overrides] of Object.entries(cases)) {
    const { merges } = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), ...threads, ...overrides }));

    assert.deepEqual(merges, [], name);
  }
  // A person's auto-merge with Claude's thread unresolved is turned off first (#175), and the PR judged as any other:
  // the thread goes to the follow-up issue before the merge.
  const armed = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), ...threads, autoMergeRequest: { enabledAt: "2026-01-01T00:00:00Z" } }));
  assert.deepEqual(disarms(armed), [DISABLE_AUTO_MERGE], armed.logs.join("\n"));
  const steps = armed.order.filter((step) => ["disablePullRequestAutoMerge", "resolveReviewThread", "merge"].includes(step));
  assert.deepEqual(steps, ["disablePullRequestAutoMerge", "resolveReviewThread", "merge"], armed.order.join(","));
  // BEHIND is brought up to date first, and merged once CI passes on the new head.
  const behind = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), ...threads, mergeStateStatus: "BEHIND" }));
  assert.deepEqual(behind.merges, []);
  assert.equal(behind.updates.length, 1);
});

test("still holds a merge below exhaustion for an unresolved thread", async () => {
  const pr = readyPr({
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 }),
    reviewThreads: threadsBy(COPILOT)
  });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.includes("1 unresolved review thread(s)")), logs.join("\n"));
});

test("a second run over an exhausted, documented PR posts nothing new and merges", async () => {
  const pr = readyPr({ claudeReviews: exhaustedReviewed(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")), reviewThreads: threadsBy(claudeThread("claude-3")) });
  const { exhaustionPosts, merges } = await evaluate(pr);

  assert.deepEqual(exhaustionPosts, []);
  assert.equal(merges.length, 1);
});

test("a second run over a documented PR whose head changed since posts nothing either", async () => {
  // PR Auto-Merge's own update-branch moved the head after the comment named an earlier one.
  const pr = readyPr({ claudeReviews: exhaustedRounds(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z", { head: "olderhead" })) });
  const { exhaustionPosts } = await evaluate(pr);

  assert.deepEqual(exhaustionPosts, []);
});

test("a comment with the marker from anyone but github-actions doesn't count as the record", async () => {
  for (const login of ["mallory", OWNER]) {
    const pr = readyPr({ claudeReviews: exhaustedRounds(), comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z", { login })) });
    const { exhaustionPosts } = await evaluate(pr);

    assert.equal(exhaustionPosts.length, 1, login);
  }
});

test("one run posts the comment once, though it evaluates the PR twice", async () => {
  const { exhaustionPosts } = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }), [], { push: true, openPrs: [7, 7] });

  assert.equal(exhaustionPosts.length, 1);
});

test("posts a new comment for a dirty round that lands after the comment", async () => {
  const reviews = claudeReviewsOf(
    dirty("one", { at: "2026-01-02T00:00:00Z" }),
    dirty("two", { at: "2026-01-02T00:01:00Z" }),
    dirty("three", { at: "2026-01-02T00:02:00Z" }),
    dirty(HEAD, { at: "2026-01-04T00:00:00Z" })
  );
  const { exhaustionPosts, merges } = await evaluate(readyPr({ claudeReviews: reviews, comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")) }));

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
  const held = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(...rounds) }));
  assert.equal(held.exhaustionPosts.length, 1, held.logs.join("\n"));
  assert.deepEqual(held.merges, []);
  const holdRecord = { ...exhaustionComment("2026-01-03T00:00:00Z"), body: held.exhaustionPosts[0].body };
  assert.ok(holdRecord.body.includes("was not reviewed"), holdRecord.body);

  // Claude then reviews the merge-commit head, dirty, opening a thread the hold's comment never listed.
  const pr = readyPr({
    claudeReviews: claudeReviewsOf(...rounds, dirty(HEAD, { merge: true, at: "2026-01-04T00:00:00Z" })),
    comments: commentsOf(holdRecord),
    reviewThreads: threadsBy(claudeThread("claude-4", { path: "src/merged.py", line: 7, body: "A finding on the merge commit" }))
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
    claudeReviews: claudeReviewsOf(...rounds, dirty(HEAD, { merge: true, at: "2026-01-04T00:00:00Z" })),
    comments: commentsOf(holdRecord, { ...exhaustionComment("2026-01-05T00:00:00Z"), body }),
    reviewThreads: pr.reviewThreads
  }));
  assert.deepEqual(again.exhaustionPosts, [], again.logs.join("\n"));
  assert.equal(again.merges.length, 1, again.logs.join("\n"));
});

test("posts no comment while the loop isn't exhausted", async () => {
  for (const overrides of [{ claudeReviews: claudeRounds("d d") }, { claudeReviews: claudeRounds("d d c") }]) {
    assert.deepEqual((await evaluate(readyPr(overrides))).exhaustionPosts, []);
  }
});

test("the exhaustion comment lists every unresolved thread: path and line, the first line of its first comment, and a link", async () => {
  const urls = ["https://github.com/octo/repo/pull/7#discussion_r11", "https://github.com/octo/repo/pull/7#discussion_r12", "https://github.com/octo/repo/pull/7#discussion_r13"];
  const pr = readyPr({
    claudeReviews: exhaustedRounds(),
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
    claudeReviews: exhaustedRounds(),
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
  const pr = readyPr({ claudeReviews: claude, labels: labelled(CLAUDE_LABEL) });
  const bullets = bulletsOf(exhaustionBody(await evaluate(pr)));

  assert.deepEqual(bullets, ["- `src/x.py:9`: Leaks the handle", "- `src/y.py:2`: Wrong default"]);
});

test("the exhaustion comment has no bullets when nothing is left open, and ends with the marker naming the head", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds() })));

  assert.deepEqual(bulletsOf(body), []);
  assert.match(body, /exhaust/i);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
  assert.equal(body.split(EXHAUSTED_MARKER).length - 1, 1, "the marker appears once");
});

test("the exhaustion comment ends with the marker when threads and findings are listed too", async () => {
  const claude = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, findings: ["- `src/x.py:9`: Leaks the handle"] });
  const pr = readyPr({ claudeReviews: claude, labels: labelled(CLAUDE_LABEL), reviewThreads: threadsBy(COPILOT) });
  const body = exhaustionBody(await evaluate(pr));

  assert.equal(bulletsOf(body).length, 2, body);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
});

test("the exhaustion comment quotes PR-controlled text safely: no ping, tag, link, forged marker or control character", async () => {
  const FORGED_ID = "<!-- pr-automerge:exhausted-id forged -->";
  const hostile = `Ping @octocat <b>bold</b> [x](http://evil.example) ${FORGED_ID} ${exhaustedMarker("forged")} ‮evil​ end`;
  const pr = readyPr({
    claudeReviews: exhaustedRounds(),
    reviewThreads: threadsBy({ login: OWNER, path: "src/<img>.py", line: 3, body: hostile })
  });
  const body = exhaustionBody(await evaluate(pr));

  assert.equal(bulletsOf(body).length, 1, body);
  // A forged run id would make another run's comment look like this one's (documentExhaustion).
  assert.ok(!body.includes(FORGED_ID), body);
  assert.equal(body.split(EXHAUSTED_MARKER).length - 1, 1, body);
  assert.ok(!body.includes("@octocat") && !body.includes("<b>") && !body.includes("<img>") && !body.includes("[x](http"), body);
  assert.ok(!/[‮​]/.test(body), body);
  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
});

test("the exhaustion comment cuts a long first line and names at most 50 bullets, counting the rest", async () => {
  const long = threadsBy({ login: COPILOT, body: "a".repeat(400) });
  const longBody = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds(), reviewThreads: long })));
  assert.ok(!longBody.includes("a".repeat(201)), longBody);

  const many = threadsBy(...Array.from({ length: 60 }, (_, index) => ({ login: COPILOT, path: `src/f${index}.py`, line: index + 1, body: `Finding ${index}` })));
  const manyBody = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds(), reviewThreads: many })));
  const bullets = bulletsOf(manyBody);
  assert.ok(bullets.length >= 50 && bullets.length <= 51, String(bullets.length));
  assert.ok(bullets[0].includes("src/f0.py") && bullets[49].includes("src/f49.py"), manyBody);
  assert.ok(!manyBody.includes("src/f55.py"), manyBody);
  assert.match(manyBody, /\b10 more\b/);
});

test("doesn't merge an exhausted loop whose comment can't be posted, and warns", async () => {
  const exhaustionCommentError = Object.assign(new Error("Resource not accessible by integration"), { status: 403 });
  const { merges, logs, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }), [], { exhaustionCommentError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && /exhaust/i.test(line)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("failed:")), logs.join("\n"));
});

test("doesn't merge an exhausted loop whose comments can't be read in full, and posts nothing", async () => {
  const manyComments = { totalCount: 150, nodes: Array.from({ length: 100 }, () => commentBy("someone", 3600, "Looks good.")) };
  for (const comments of [manyComments, undefined]) {
    const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments }));

    assert.deepEqual(merges, []);
    assert.deepEqual(exhaustionPosts, []);
    assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
  }
});

test("keeps only the earliest of two runs' exhaustion comments: a run whose own comes second deletes it and still merges", async () => {
  const result = await evaluate(readyPr({ claudeReviews: exhaustedReviewed() }), [], { exhaustionRival: true });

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
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }), [], { exhaustionRival: "unreviewed" });

  heldUnreviewed(result);
  assert.ok(result.exhaustionPosts[0].body.includes(UNREVIEWED_MARKER), result.exhaustionPosts[0].body);
  assert.deepEqual(result.deletedComments, [{ owner: OWNER, repo: "demo", comment_id: 9000 }]);
});

test("a run whose own exhaustion comment is first deletes nothing", async () => {
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }));

  assert.deepEqual(result.deletedComments, []);
});

test("a failure to delete the duplicate exhaustion comment only warns, and the merge goes on", async () => {
  const deleteCommentError = Object.assign(new Error("Not Found"), { status: 404 });
  const { merges, logs } = await evaluate(readyPr({ claudeReviews: exhaustedReviewed() }), [], { exhaustionRival: true, deleteCommentError });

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
const documented = () => commentsOf(exhaustionComment(MARKER_AT));
const readded = (extra = []) => [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT), ...extra];

test("the owner re-adding review:claude after the comment starts a new loop: earlier rounds don't count", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const { merges, exhaustionPosts, removedLabels, logs } = await evaluate(pr, readded());

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.deepEqual(removedLabels, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("a new loop exhausts after MAX_CLAUDE_ROUNDS new dirty rounds, and is documented again", async () => {
  const reviews = claudeReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 1), newRound("six", 2));
  const pr = readyPr({ claudeReviews: reviews, comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const result = await evaluate(pr, readded());

  assert.equal(result.exhaustionPosts.length, 1);
  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  heldUnreviewed(result);
});

test("a new loop's clean review of the head merges, however the old loop ended", async () => {
  const reviews = claudeReviewsOf(...oldRounds(), newRound("four", 0), { oid: HEAD, threads: 0, at: "2026-01-02T03:10:00Z" });
  const { merges, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: reviews, comments: documented() }), readded());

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
  const reviews = claudeReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 10), newRound("six", 20));
  const pr = readyPr({ claudeReviews: reviews, comments: documented() });
  const events = readded([
    labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T03:12:00Z", "github-actions[bot]"),
    labelEventAt("labeled", CLAUDE_LABEL, "2026-01-02T03:15:00Z", "octo")
  ]);
  const result = await evaluate(pr, events);

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("ignores other labels and unlabeled events when finding the owner's re-add", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented() });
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
const CLEAN_AFTER_COMMENT = () => claudeReviewsOf(...oldRounds(), { oid: "four", threads: 0, at: "2026-01-02T01:30:00Z" });

test("never adds review:claude while the exhaustion comment is the newest word on the PR", async () => {
  const stalled = await evaluate(readyPr({ claudeReviews: CLEAN_AFTER_COMMENT(), comments: documented() }));
  assert.deepEqual(stalled.addedLabels, []);
  assert.ok(stalled.logs.some((line) => line.includes("its review loop was exhausted and documented")), stalled.logs.join("\n"));
  // Without the comment, the four paid reviews of this loop are past Claude's review cap (#100), which adds nothing either:
  // every Claude review is paid since #175, so an exhausted loop is always at the cap too.
  const control = await evaluate(readyPr({ claudeReviews: CLEAN_AFTER_COMMENT() }));
  assert.deepEqual(control.addedLabels, []);
  assert.ok(control.logs.some((line) => line.startsWith("notice: PR #7: Claude's review cap is reached")), control.logs.join("\n"));
});

test("adds review:claude again once a person has added it after the comment", async () => {
  // PR Auto-Merge took the label off at exhaustion, before the person's re-add (a removal after an add
  // and before the next round would make the add an ignored one).
  const events = [labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T01:45:00Z", "github-actions[bot]"), ...readded()];
  const { addedLabels } = await evaluate(readyPr({ claudeReviews: CLEAN_AFTER_COMMENT(), comments: documented() }), events);

  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
});

test("neither merges nor adds review:claude, and warns, when the label events can't be read for a documented PR", async () => {
  // The first read is the review loop's.
  const pr = readyPr({ claudeReviews: exhaustedRounds(), comments: documented() });
  const { merges, addedLabels, exhaustionPosts, logs, eventRequests } = await evaluate(pr, [], { eventsError: new Error("Server Error") });

  assert.ok(eventRequests.length >= 1, String(eventRequests.length));
  assert.deepEqual(merges, []);
  assert.deepEqual(addedLabels, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ") && line.includes("label events")), logs.join("\n"));
});

test("reads the label events for the loop once its dirty streak has reached MAX_CLAUDE_ROUNDS, with or without a comment, and not before", async () => {
  const none = await evaluate(readyPr({ claudeReviews: exhaustedRounds() }));
  const marked = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: documented() }));
  // review:claude is on, so the run calls nothing in (which would read the events for a person's removal).
  const below = await evaluate(readyPr({ claudeReviews: claudeRounds("d d"), labels: labelled(CLAUDE_LABEL) }));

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
  assert.ok(logs.some((line) => line.includes("no Claude review of " + head)), logs.join("\n"));
  assert.ok(!logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
}

// A PR whose head is the given commit of graph(), reviewed by Claude at rev.
function mergedPr(head, overrides = {}) {
  return readyPr({ headRefOid: head, claudeReviews: claudeReviewsOf(REV), headRef: checksOn(head, requiredCheck("Build Solution")), ...overrides });
}

test("merges a clean merge of main into a reviewed commit without a new review", async () => {
  const { merges, logs } = await evaluate(mergedPr("merge1"));

  assert.equal(merges.length, 1);
  assert.equal(merges[0].sha, "merge1");
  assert.ok(logs.some((line) => line.includes(`merge1 is a clean merge from main onto ${REV}`)), logs.join("\n"));
});

test("follows a chain of clean merges from main down to the reviewed commit", async () => {
  const { merges } = await evaluate(mergedPr("merge2"));

  assert.equal(merges.length, 1);
});

test("counts a file main deleted as clean", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app0" } },
    merge1: { parents: [REV, "main1"], files: { app: "app1" } }
  });
  const { merges } = await evaluate(mergedPr("merge1"), [], { commits });

  assert.equal(merges.length, 1);
});

test("waits on a merge from main that also changes a file", async () => {
  const commits = graph({ merge1: { parents: [REV, "main1"], files: { app: "app2", lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main that only changes a file's mode", async () => {
  const commits = graph({ merge1: { parents: [REV, "main1"], files: { app: { sha: "app1", mode: "100755" }, lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main that swaps a file for a symlink with the same blob", async () => {
  const commits = graph({ merge1: { parents: [REV, "main1"], files: { app: "app1", lib: { sha: "lib1", mode: "120000" } } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("counts a mode change main made as clean", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app0", lib: { sha: "lib1", mode: "100755" } } },
    merge1: { parents: [REV, "main1"], files: { app: "app1", lib: { sha: "lib1", mode: "100755" } } }
  });
  const { merges } = await evaluate(mergedPr("merge1"), [], { commits });

  assert.equal(merges.length, 1);
});

test("waits on a merge from main that adds a file neither side has", async () => {
  const commits = graph({ merge1: { parents: [REV, "main1"], files: { app: "app1", lib: "lib1", extra: "x" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main where both sides changed the same file", async () => {
  const commits = graph({
    main1: { parents: ["base0"], files: { app: "app3", lib: "lib0" } },
    merge1: { parents: [REV, "main1"], files: { app: "app4", lib: "lib0" } }
  });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge whose second parent isn't on main", async () => {
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { onMain: ["base0"] }), "merge1");
});

test("waits on a merge from main into a commit nobody reviewed", async () => {
  assertWaitsForReview(await evaluate(mergedPr("merge1", { claudeReviews: claudeReviewsOf("other") })), "merge1");
});

test("waits on a merge of the reviewed commit into main's side", async () => {
  // First parent main, second the reviewed commit: the PR's side isn't the reviewed one.
  const commits = graph({ merge1: { parents: ["main1", REV], files: { app: "app1", lib: "lib1" } } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("waits on a merge from main when a tree listing is truncated", async () => {
  const commits = graph({ merge1: { parents: [REV, "main1"], files: { app: "app1", lib: "lib1" }, truncated: true } });
  assertWaitsForReview(await evaluate(mergedPr("merge1"), [], { commits }), "merge1");
});

test("stops following merges from main past the chain limit", async () => {
  const commits = graph();
  let previous = REV;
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
  const pr = mergedPr("merge1", { claudeReviews: claudeReviewsOf({ oid: REV, offDiff: true }) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes(`Claude's review of ${REV} has findings outside the diff`)), logs.join("\n"));
});

test("keeps Claude's off-diff hold down a chain of merges from main", async () => {
  const pr = mergedPr("merge2", { claudeReviews: claudeReviewsOf({ oid: REV, offDiff: true }) });
  const { merges, updates, logs } = await evaluate(pr);
  const behind = await evaluate({ ...pr, mergeStateStatus: "BEHIND" });

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes(`Claude's review of ${REV} has findings outside the diff`)), logs.join("\n"));
  assert.deepEqual(behind.updates, []);
  assert.deepEqual(updates, []);
});

test("merges a merge from main onto a commit Claude cleared", async () => {
  const pr = mergedPr("merge1", { claudeReviews: claudeReviewsOf({ oid: REV, offDiff: true }, REV) });

  assert.equal((await evaluate(pr)).merges.length, 1);
});

test("lets a fix pushed after Claude's off-diff review clear the hold, even under a merge from main", async () => {
  // FIX sits on REV; merge1 merges main into FIX. Claude reviewed FIX, and the team approved it.
  const FIX = "f1c0de0";
  const commits = graph({
    [FIX]: { parents: [REV], files: { app: "app3", lib: "lib0" } },
    merge1: { parents: [FIX, "main1"], files: { app: "app3", lib: "lib1" } }
  });
  const pr = mergedPr("merge1", { claudeReviews: claudeReviewsOf({ oid: REV, offDiff: true }, FIX), body: finalApproval(FIX) });

  assert.equal((await evaluate(pr, [], { commits })).merges.length, 1);
});

test("waits, with a warning, when the merge check can't read the head, even with the loop exhausted", async () => {
  const pr = mergedPr("missing", { claudeReviews: exhaustedRounds() });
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
  const { updates, logs } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", claudeReviews: claudeReviewsOf("older") }));

  assert.deepEqual(updates, []);
  assert.ok(logs.some((line) => line.includes("no Claude review of " + HEAD)), logs.join("\n"));
});

test("doesn't update a BEHIND PR with an unresolved thread", async () => {
  const { updates } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", reviewThreads: threadsBy(OWNER) }));

  assert.deepEqual(updates, []);
});

test("doesn't update a BEHIND PR held by Claude's off-diff findings", async () => {
  const pr = readyPr({ mergeStateStatus: "BEHIND", claudeReviews: claudeReviewsOf({ oid: HEAD, offDiff: true }) });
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
  const { updates } = await evaluate(readyPr({ mergeStateStatus: "BEHIND", claudeReviews: exhaustedReviewed() }));
  const unreviewed = await evaluate(readyPr({ mergeStateStatus: "BEHIND", claudeReviews: exhaustedRounds() }));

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
  // release.yml's PR, which stays armed unreviewed (#175).
  const pr = readyPr({ mergeStateStatus: "BEHIND", autoMergeRequest: { enabledAt: "now" }, claudeReviews: claudeReviewsOf(), headRef, headRefName: "docs/release-notes" });

  assert.equal((await evaluate(pr, [], { prCommits: BOT_DOCS_COMMITS })).updates.length, 1);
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
  const pr = readyPr({ mergeStateStatus: "BEHIND", autoMergeRequest: { enabledAt: "now" }, claudeReviews: claudeReviewsOf(), headRefName: "docs/release-notes" });
  const { updates, merges } = await evaluate(pr, [], { prCommits: BOT_DOCS_COMMITS });

  assert.equal(updates.length, 1);
  assert.deepEqual(merges, []);
});

test("leaves a PR with native auto-merge armed alone when it's up to date", async () => {
  const { updates, merges, logs } = await evaluate(readyPr({ autoMergeRequest: { enabledAt: "now" } }));

  assert.deepEqual(updates, []);
  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.includes("auto-merge is already enabled")), logs.join("\n"));
});

// ── #175: a person's auto-merge waits for Claude's review of the head ────────
// GitHub's native auto-merge merges once the required checks pass, and none of them is Claude's, so a PR a person armed
// would merge with no Claude review of its head. While no Claude review covers the head, the run turns auto-merge off
// with GITHUB_TOKEN, posts one notice per head, and judges the PR as any other, so it merges here once a review covers
// its head. The bot docs PRs (release.yml's and backfill-blog-posts.yml's) and Dependabot's stay armed: the owner decides
// those.

const DISABLE_AUTO_MERGE = { name: "disablePullRequestAutoMerge", variables: { pullRequestId: PR_NODE_ID } };
const disarms = ({ mutations }) => mutations.filter(({ name }) => name === DISABLE_AUTO_MERGE.name);
// A PR a person armed, whose head only Copilot reviewed (Claude reviewed nothing, so nothing covers it).
const personArmed = (overrides = {}) => readyPr({ autoMergeRequest: { enabledAt: "now" }, claudeReviews: claudeReviewsOf(), ...overrides });
// release.yml's docs PR: its branch, and every commit github-actions[bot]'s but a merge from main.
const BOT_DOCS_COMMITS = [
  { sha: "bot1", parents: [{ sha: "base0" }], author: { login: "github-actions[bot]" } },
  { sha: HEAD, parents: [{ sha: "bot1" }, { sha: "main2" }], author: { login: OWNER } }
];
const botDocsArmed = (overrides = {}) => personArmed({ headRefName: "docs/release-notes", ...overrides });

test("#175: turns off a person's auto-merge while no Claude review covers the head, on a push to the PR, a workflow_run and a sweep", async () => {
  for (const options of [{ prEvent: true, action: "synchronize" }, {}, { push: true }]) {
    const result = await evaluate(personArmed(), [], options);
    const why = `${JSON.stringify(options)}\n${result.logs.join("\n")}`;

    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
    assert.deepEqual(result.merges, [], why);
    assert.ok(!result.logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
    assert.ok(result.logs.some((line) => line.startsWith("notice: PR #7: turned auto-merge off") && line.includes(`no Claude review covers ${HEAD}`)), why);
    assert.equal(result.disarmPosts.length, 1, why);
    assert.equal(result.disarmPosts[0].issue_number, 7, why);
    assert.ok(result.disarmPosts[0].body.endsWith(disarmedMarker(HEAD)), result.disarmPosts[0].body);
    assert.match(result.disarmPosts[0].body, /merges it once Claude's review covers its head/);
    // GITHUB_TOKEN's call: the pull_request_target job holds no PAT (#83).
    assert.ok(!patCallsOf(result).includes("graphql"), why);
  }
});

test("#175: judges a PR it turned auto-merge off on as any other: Claude is called in for the head", async () => {
  const { addedLabels, merges, order } = await evaluate(personArmed({ headRef: checksOn(HEAD, requiredCheck("Build Solution", { completedAt: "2026-01-01T00:00:00Z" })) }));

  assert.deepEqual(addedLabels, LABEL_FOR_CLAUDE);
  assert.deepEqual(merges, []);
  assert.ok(order.indexOf(DISABLE_AUTO_MERGE.name) < order.indexOf("disarm-notice"), order.join(","));
});

test("#175: turns off a stalled person's auto-merge too, rather than merging the unreviewed head (#163)", async () => {
  const minutes = (n) => new Date(Date.now() - n * 60 * 1000).toISOString();
  const pr = personArmed({
    autoMergeRequest: { enabledAt: minutes(10) },
    headRef: checksOn(HEAD, requiredCheck("Hook tests", { completedAt: minutes(9) }))
  });
  const result = await evaluate(pr);

  assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE]);
  assert.deepEqual(result.merges, []);
  assert.ok(!result.logs.some((line) => line.includes("GitHub hasn't merged it, though it's CLEAN")), result.logs.join("\n"));
});

test("#175: turns auto-merge off on a later head no review covers, though Claude reviewed an earlier one", async () => {
  const result = await evaluate(personArmed({ claudeReviews: claudeReviewsOf("one") }));

  assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE]);
});

test("#175: turns auto-merge off when the merge check can't tell whether a review covers the head", async () => {
  // The head isn't in the graph, so reading it throws: no cover, and the turn-off fails closed.
  const result = await evaluate(personArmed({ headRefOid: "gone", headRef: checksOn("gone", requiredCheck("Build Solution")) }));

  assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], result.logs.join("\n"));
  assert.deepEqual(result.merges, []);
});

test("#175: leaves auto-merge on when a Claude review covers the head: of the head, or under a clean merge from main", async () => {
  const ofHead = await evaluate(personArmed({ claudeReviews: claudeReviewsOf(HEAD) }));
  assert.deepEqual(disarms(ofHead), [], ofHead.logs.join("\n"));
  assert.ok(ofHead.logs.includes("Skipping PR #7: auto-merge is already enabled."), ofHead.logs.join("\n"));

  // graph()'s merge1: a clean merge of main1 onto rev, which Claude reviewed.
  const underMerge = await evaluate(personArmed({ headRefOid: "merge1", headRef: checksOn("merge1", requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(REV) }));
  assert.deepEqual(disarms(underMerge), [], underMerge.logs.join("\n"));
});

test("#175: leaves the bot docs PRs and Dependabot's armed, unreviewed as they are", async () => {
  const docs = await evaluate(botDocsArmed(), [], { prCommits: BOT_DOCS_COMMITS });
  assert.deepEqual(disarms(docs), [], docs.logs.join("\n"));
  assert.ok(docs.logs.includes("Skipping PR #7: auto-merge is already enabled."), docs.logs.join("\n"));
  for (const branch of ["docs/backfill-blog-posts"]) {
    const backfill = await evaluate(botDocsArmed({ headRefName: branch }), [], { prCommits: BOT_DOCS_COMMITS });
    assert.deepEqual(disarms(backfill), [], branch);
  }
  // The branch is read from the PR, so the query asks for it.
  assert.ok(docs.queries.some((query) => /\bheadRefName\b/.test(query)), docs.queries.join("\n"));

  const dependabot = await evaluate(personArmed({ author: { login: "dependabot" } }), [], { prCommits: DEPENDABOT_COMMITS });
  assert.deepEqual(disarms(dependabot), [], dependabot.logs.join("\n"));
});

test("#175: turns auto-merge off on a bot docs branch that a person's commit is on, or that has no commits listed", async () => {
  const personsCommit = [...BOT_DOCS_COMMITS, { sha: "p1", parents: [{ sha: "bot1" }], author: { login: OWNER } }];
  for (const [name, prCommits] of Object.entries({ "a person's commit": personsCommit, "no commits": [] })) {
    const result = await evaluate(botDocsArmed(), [], { prCommits });
    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], name);
  }
  // A commit list that can't be read isn't a bot's: the turn-off fails closed.
  const unread = await evaluate(botDocsArmed(), [], { prCommits: new Error("Server error") });
  assert.deepEqual(disarms(unread), [DISABLE_AUTO_MERGE], unread.logs.join("\n"));
  // Another branch under docs/ is a person's.
  const other = await evaluate(botDocsArmed({ headRefName: "docs/release-notes-2" }), [], { prCommits: BOT_DOCS_COMMITS });
  assert.deepEqual(disarms(other), [DISABLE_AUTO_MERGE]);
});

test("#175: posts the notice once per head, however often a person arms the PR again", async () => {
  const comments = commentsOf(commentBy(ACTIONS, 60, `**PR Auto-Merge turned auto-merge off.**\n\n${disarmedMarker(HEAD)}`));
  const again = await evaluate(personArmed({ comments }));
  assert.deepEqual(disarms(again), [DISABLE_AUTO_MERGE]);
  assert.deepEqual(again.disarmPosts, []);

  // Another login's comment with the marker, or one of an earlier head, isn't this run's notice.
  for (const node of [commentBy("someone", 60, disarmedMarker(HEAD)), commentBy(ACTIONS, 60, disarmedMarker("older"))]) {
    assert.equal((await evaluate(personArmed({ comments: commentsOf(node) }))).disarmPosts.length, 1, node.body);
  }
});

test("#175: a failed turn-off fails the run, posts no notice and merges nothing, and the PR is still judged: Claude is called in", async () => {
  const mutationErrors = { [DISABLE_AUTO_MERGE.name]: new Error("Resource not accessible by integration") };
  const headRef = checksOn(HEAD, requiredCheck("Build Solution", { completedAt: "2026-01-01T00:00:00Z" }));
  const minutes = (n) => new Date(Date.now() - n * 60 * 1000).toISOString();
  const stalled = { autoMergeRequest: { enabledAt: minutes(10) }, headRef: checksOn(HEAD, requiredCheck("Build Solution", { completedAt: minutes(9) })) };
  // A workflow_run, a sweep and a stalled PR's run (disarm-auto-merge's own runs are below).
  for (const [options, overrides] of [[{ mutationErrors }, { headRef }], [{ push: true, mutationErrors }, { headRef }], [{ mutationErrors }, stalled]]) {
    const result = await evaluate(personArmed(overrides), [], options);
    const why = `${JSON.stringify(options)}\n${result.logs.join("\n")}`;
    const failure = (line) => line.includes("Couldn't turn off PR #7's auto-merge") && line.includes("Resource not accessible");

    assert.ok(result.logs.some((line) => line.startsWith("failed: ") && failure(line)), why);
    assert.ok(!result.logs.some((line) => line.startsWith("warning: ") && failure(line)), why);
    assert.ok(!result.logs.some((line) => line.includes("turned auto-merge off")), why);
    assert.deepEqual(result.disarmPosts, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.ok(!result.logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
    // A sweep makes no add while it's still listing.
    if (!options.push) {
      assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE, why);
    }
  }
});

// judge-pr-event holds contents: read, which the turn-off takes, so it makes none (#175): disarm-auto-merge takes
// arming and a push, the only events that leave an armed head no review covers, and merge-when-ready's next run any
// other. It judges the PR as one not armed, with no call to turn auto-merge off, so it can't race disarm-auto-merge.
test("#175: judge-pr-event makes no turn-off on an armed head no review covers, and judges the PR as one not armed", async () => {
  const mutationErrors = { [DISABLE_AUTO_MERGE.name]: new Error("Resource not accessible by integration") };
  const headRef = checksOn(HEAD, requiredCheck("Build Solution", { completedAt: "2026-01-01T00:00:00Z" }));
  for (const action of [undefined, ...triggerTypes().filter((type) => jobFor(true, type) === "judge-pr-event")]) {
    const result = await evaluate(personArmed({ headRef }), [], { prEvent: true, action, mutationErrors });
    const why = `${action}\n${result.logs.join("\n")}`;

    assert.equal(result.context.job, "judge-pr-event", why);
    assert.deepEqual(disarms(result), [], why);
    assert.ok(!result.logs.some((line) => line.includes("Couldn't turn off")), why);
    assert.ok(!result.logs.some((line) => line.startsWith("failed: ") || line.startsWith("warning: ")), why);
    assert.deepEqual(result.disarmPosts, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.ok(!result.logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
    assert.ok(result.logs.some((line) => line.includes("Leaving PR #7's auto-merge to be turned off")), why);
    // Claude is called in: the PAT's add, left to merge-when-ready (#83).
    assert.ok(result.logs.some((line) => line.startsWith("Leaving ") && line.includes("RELEASE_PR_PAT")), why);
    patless(result);
  }
  // A covered head stays armed on judge-pr-event too.
  const covered = await evaluate(personArmed({ claudeReviews: claudeReviewsOf(HEAD) }), [], { prEvent: true, action: "opened" });
  assert.deepEqual(disarms(covered), [], covered.logs.join("\n"));
  assert.ok(covered.logs.includes("Skipping PR #7: auto-merge is already enabled."), covered.logs.join("\n"));
});

test("#175: runs disarm-auto-merge alone on a same-repo PR's auto_merge_enabled and synchronize, no job on a fork's, and none on auto_merge_disabled", () => {
  for (const action of DISARM_ACTIONS) {
    assert.ok(triggerTypes().includes(action), triggerTypes().join(","));
    assert.deepEqual(jobsFor({ action }), ["disarm-auto-merge"], action);
    assert.deepEqual(jobsFor({ action, fork: true }), [], `a fork's ${action}`);
  }
  // Its own turn-off sends auto_merge_disabled, which starts nothing, so the run can't loop on its own event.
  assert.ok(!triggerTypes().includes("auto_merge_disabled"), triggerTypes().join(","));
  // No other event runs it.
  for (const action of triggerTypes().filter((type) => !DISARM_ACTIONS.includes(type))) {
    assert.ok(!jobRuns({ job: "disarm-auto-merge", action, label: CLAUDE_LABEL }), action);
  }
  for (const eventName of ["push", "workflow_run", "schedule", "workflow_dispatch"]) {
    for (const action of DISARM_ACTIONS) {
      assert.ok(!jobRuns({ job: "disarm-auto-merge", eventName, action }), `${eventName} ${action}`);
    }
  }
});

// disarm-auto-merge's runs (#175): auto_merge_enabled's, and synchronize's, as native auto-merge stays armed across a
// push and would merge the new head once its required checks pass.
const onDisarmEvent = (action, pr, options = {}, events = []) => evaluate(pr, events, { prEvent: true, action, ...options });
// Nothing but the turn-off and its notice: no label, issue, update, merge, PAT call or judging (a second PR read).
function onlyDisarmed(result, { failed = false } = {}) {
  const why = result.logs.join("\n");
  // A refused turn-off reads the PR again, to tell whether auto-merge is still on (#176).
  assert.equal(result.queries.length, failed ? 2 : 1, why);
  assert.deepEqual(result.mutations.filter(({ name }) => name !== DISABLE_AUTO_MERGE.name), [], why);
  for (const writes of ["merges", "updates", "posted", "removedLabels", "addedLabels", "changesLabelAdds", "createdLabels", "createdIssues", "exhaustionPosts", "holdPosts", "issueComments"]) {
    assert.deepEqual(result[writes], [], `${writes}\n${why}`);
  }
  assert.ok(!result.logs.some((line) => line.startsWith("Leaving ") && line.includes("RELEASE_PR_PAT")), why);
  assert.ok(!result.logs.some((line) => line.startsWith("Skipping PR #7")), why);
  if (failed) {
    assert.deepEqual(result.patTokens, [], why);
    assert.deepEqual(patCallsOf(result), [], why);
  } else {
    patless(result);
  }
}

test("#175: on auto_merge_enabled and synchronize, turns a person's auto-merge off while no Claude review covers the head, and does nothing else", async () => {
  for (const action of DISARM_ACTIONS) {
    // review:claude, an unresolved thread and a BEHIND head: a judging run would read the PR again and act on them.
    const pr = personArmed({ mergeStateStatus: "BEHIND", labels: labelled(CLAUDE_LABEL), reviewThreads: threadsBy(OWNER) });
    const result = await onDisarmEvent(action, pr, {}, [labelEventAt("labeled", CLAUDE_LABEL, ADDED_AT)]);
    const why = `${action}\n${result.logs.join("\n")}`;

    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
    assert.equal(result.disarmPosts.length, 1, why);
    assert.ok(result.disarmPosts[0].body.endsWith(disarmedMarker(HEAD)), result.disarmPosts[0].body);
    onlyDisarmed(result);
  }
});

// A push that is a clean merge from main onto a head Claude reviewed (graph()'s merge1 onto rev) leaves the head
// covered (claude-review.yml), so its synchronize leaves the PR armed.
test("#175: on synchronize, leaves auto-merge on after a clean merge from main onto a reviewed head, but not after another push", async () => {
  const merged = await onDisarmEvent("synchronize", personArmed({ headRefOid: "merge1", headRef: checksOn("merge1", requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(REV) }));
  assert.deepEqual(disarms(merged), [], merged.logs.join("\n"));
  assert.deepEqual(merged.disarmPosts, [], merged.logs.join("\n"));
  assert.ok(merged.logs.includes("Leaving PR #7's auto-merge on: a Claude review covers merge1, or it's a bot docs PR."), merged.logs.join("\n"));
  onlyDisarmed(merged);

  // A commit of the PR's own on top of the reviewed rev (graph()'s HEAD) isn't covered.
  const pushed = await onDisarmEvent("synchronize", personArmed({ claudeReviews: claudeReviewsOf(REV) }));
  assert.deepEqual(disarms(pushed), [DISABLE_AUTO_MERGE], pushed.logs.join("\n"));
  onlyDisarmed(pushed);
});

test("#175: on auto_merge_enabled and synchronize, leaves auto-merge alone on a covered head, a bot docs PR, Dependabot's, a fork's, a closed, draft or unarmed PR", async () => {
  const cases = {
    "a covered head": [personArmed({ claudeReviews: claudeReviewsOf(HEAD) }), {}],
    // graph()'s merge1: a clean merge from main onto rev, which Claude reviewed; no fresh review is needed.
    "a clean merge from main onto a reviewed head": [personArmed({ headRefOid: "merge1", headRef: checksOn("merge1", requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(REV) }), {}],
    "a bot docs PR": [botDocsArmed(), { prCommits: BOT_DOCS_COMMITS }],
    "Dependabot's": [personArmed({ author: { login: "dependabot" } }), { prCommits: DEPENDABOT_COMMITS }],
    "a fork's": [personArmed({ isCrossRepository: true }), {}],
    "a closed PR": [personArmed({ state: "CLOSED" }), {}],
    "a PR into another branch": [personArmed({ baseRefName: "release" }), {}],
    "a draft": [personArmed({ isDraft: true }), {}],
    "an unarmed PR": [readyPr({ claudeReviews: claudeReviewsOf() }), {}]
  };
  for (const action of DISARM_ACTIONS) {
    for (const [name, [pr, options]] of Object.entries(cases)) {
      const result = await onDisarmEvent(action, pr, options);
      const why = `${action}: ${name}\n${result.logs.join("\n")}`;
      assert.deepEqual(disarms(result), [], why);
      assert.deepEqual(result.disarmPosts, [], why);
      assert.deepEqual(result.mutations, [], why);
      // #182: an unarmed PR's auto_merge_enabled reads it once more, in case the arming didn't show yet.
      assert.equal(result.queries.length, name === "an unarmed PR" && action === "auto_merge_enabled" ? 2 : 1, why);
      assert.deepEqual(result.merges, [], why);
      assert.deepEqual(result.removedLabels, [], why);
      patless(result);
    }
  }
});

test("#175: on auto_merge_enabled and synchronize, a refused turn-off fails the run, with no notice and nothing else", async () => {
  const mutationErrors = { [DISABLE_AUTO_MERGE.name]: new Error("Resource not accessible by integration") };
  for (const action of DISARM_ACTIONS) {
    const result = await onDisarmEvent(action, personArmed(), { mutationErrors });
    const why = `${action}\n${result.logs.join("\n")}`;

    assert.ok(result.logs.some((line) => line.startsWith("failed: ") && line.includes("Couldn't turn off PR #7's auto-merge")), why);
    assert.ok(!result.logs.some((line) => line.startsWith("warning: ")), why);
    assert.deepEqual(result.disarmPosts, [], why);
    onlyDisarmed(result, { failed: true });
  }
});

// A covering review alone doesn't let a person's auto-merge stay on (decision 52a34c26: never merge with an unresolved
// thread). GitHub's native auto-merge merges on the required checks alone, so it stays armed only while a Claude review
// covers the head, that review has no findings outside the diff, and no review thread is unresolved (a thread page
// that wasn't all read counts as one). Every path that turns auto-merge off checks it: disarm-auto-merge's events,
// merge-when-ready's runs and sweeps; judge-pr-event judges such a PR as one not armed.
const coveredBut = {
  "a Claude thread left unresolved": { claudeReviews: claudeReviewsOf(HEAD), reviewThreads: threadsBy(claudeThread("claude-1")) },
  "a person's thread left unresolved": { claudeReviews: claudeReviewsOf(HEAD), reviewThreads: threadsBy(OWNER) },
  "more threads than were read": { claudeReviews: claudeReviewsOf(HEAD), reviewThreads: { ...threadsBy({ login: OWNER, resolved: true }), totalCount: 101 } },
  "findings outside the diff": { claudeReviews: claudeReviewsOf({ oid: HEAD, offDiff: true }) },
  "findings outside the diff, under a clean merge from main": {
    headRefOid: "merge1", headRef: checksOn("merge1", requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf({ oid: REV, offDiff: true })
  },
  "a later off-diff review of the head than a clean one": { claudeReviews: claudeReviewsOf({ oid: HEAD, clean: true }, { oid: HEAD, offDiff: true }) }
};

test("#175: turns a person's auto-merge off when a review covers the head but a thread is unresolved or it has findings outside the diff", async () => {
  const runs = { "auto_merge_enabled": { prEvent: true, action: "auto_merge_enabled" }, "synchronize": { prEvent: true, action: "synchronize" }, "a workflow_run": {}, "a sweep": { push: true } };
  for (const [name, overrides] of Object.entries(coveredBut)) {
    for (const [run, options] of Object.entries(runs)) {
      const result = await evaluate(personArmed(overrides), [], options);
      const why = `${name}, ${run}\n${result.logs.join("\n")}`;

      assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
      assert.deepEqual(result.merges, [], why);
      assert.ok(!result.logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
      assert.equal(result.disarmPosts.length, 1, why);
      assert.match(result.disarmPosts[0].body, /merges it once Claude's review covers its head/, why);
    }
  }
});

test("#175: judge-pr-event judges a covered head with an unresolved thread or off-diff findings as not armed, with no turn-off", async () => {
  for (const [name, overrides] of Object.entries(coveredBut)) {
    const result = await evaluate(personArmed(overrides), [], { prEvent: true, action: "opened" });
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.deepEqual(disarms(result), [], why);
    assert.ok(!result.logs.includes("Skipping PR #7: auto-merge is already enabled."), why);
    assert.ok(result.logs.some((line) => line.includes("Leaving PR #7's auto-merge to be turned off")), why);
  }
});

test("#175: leaves a person's auto-merge on over a covered head with resolved threads and no findings outside the diff", async () => {
  const pr = personArmed({ claudeReviews: claudeReviewsOf({ oid: HEAD, clean: true }), reviewThreads: threadsBy({ login: OWNER, resolved: true }, { ...claudeThread("claude-1"), resolved: true }) });
  for (const options of [{ prEvent: true, action: "synchronize" }, {}]) {
    const result = await evaluate(pr, [], options);
    assert.deepEqual(disarms(result), [], `${JSON.stringify(options)}\n${result.logs.join("\n")}`);
  }
});

// Dependabot's PR, armed by dependabot-auto-merge.yml.
function dependabotPr(overrides = {}) {
  return readyPr({
    mergeStateStatus: "BEHIND",
    author: { login: "dependabot" },
    autoMergeRequest: { enabledAt: "now" },
    claudeReviews: claudeReviewsOf(),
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
const holdNodeBy = (login) => commentBy(login, 60, HOLD_BODY);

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
    const result = await evaluate(unarmedDependabotPr(login, { claudeReviews: exhaustedRounds() }), [], { prCommits: DEPENDABOT_COMMITS });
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
  const moved = unarmedDependabotPr("dependabot", { headRefOid: "def4567" });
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
    const armed = dependabotPr({ mergeStateStatus, comments: commentsOf(commentBy("stranger", 90, "hi"), record) });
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
  // The fifth is the read of the final approval just before the merge (#217).
  assert.equal(graphqlRequests, 5);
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
  const workflowRun = { name: "Claude Review", head_sha: REV };
  const associated = [{ number: 7, state: "open", head: { sha: "merge1" } }, { number: 8, state: "closed", head: { sha: "x" } }];
  const { merges } = await evaluate(mergedPr("merge1"), [], { workflowRun, associated });

  assert.deepEqual(merges.map((merge) => merge.pull_number), [7]);
});

test("ignores another workflow's run of a commit that is no longer the head", async () => {
  const workflowRun = { name: "Build and Test Suite", head_sha: REV };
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
// the ones that have to start another workflow, and `@dependabot rebase`.
// The PAT makes no GraphQL call: the Copilot review request it made is gone
// (#175). Every other call is made with GITHUB_TOKEN, which has an
// allowance of its own for this repo.
const PAT_CALLS = [
  "pulls.merge",
  "pulls.updateBranch",
  "issues.addLabels",
  "issues.createComment",
  "users.getAuthenticated"
];
// Both clients make these: GITHUB_TOKEN posts the exhaustion record, the
// Dependabot hold and a follow-up issue's comment, and the PAT `@dependabot
// rebase`; GITHUB_TOKEN adds review:changes, and the PAT review:claude, whose
// add has to start Claude Review.
const BOTH_CALLS = ["issues.addLabels", "issues.createComment"];
const TOKEN_CALLS = [
  "graphql",
  "issues.createComment",
  "issues.addLabels",
  "issues.getLabel",
  "issues.createLabel",
  "issues.create",
  "issues.update",
  "issues.listForRepo",
  "pulls.list",
  "pulls.listCommits",
  "pulls.listFiles",
  "repos.getBranchRules",
  "repos.listPullRequestsAssociatedWithCommit",
  "repos.compareCommitsWithBasehead",
  "git.getCommit",
  "git.getTree",
  "git.getBlob",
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

test("pins which client makes each call: the PAT's five calls, GITHUB_TOKEN's reads and its record comment", () => {
  const code = scriptCode();
  const used = { patClient: new Set(), github: new Set() };
  for (const [, client, call] of code.matchAll(/\b(github|patClient)\.(graphql|paginate|rest\.\w+\.\w+)/g)) {
    used[client].add(call.replace(/^rest\./, ""));
  }

  // paginate and graphql are only ever GITHUB_TOKEN's: the PAT's one GraphQL call, the Copilot request, is gone (#175).
  assert.ok(!used.patClient.has("paginate"), "patClient.paginate");
  assert.ok(!used.patClient.has("graphql"), "patClient.graphql");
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

test("makes every read with GITHUB_TOKEN and only the PAT's five calls with the PAT", async () => {
  const exhausted = readyPr({
    claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-3", reviewBody: CLAUDE_MARKER }),
    labels: labelled("enhancement", CLAUDE_LABEL)
  });
  const workflowRun = { name: "Claude Review", head_sha: REV };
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
    "calling in Claude for a head no Claude review covers": {
      run: await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD })),
      pat: ["issues.addLabels"],
      token: ["graphql"]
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
        readyPr({ claudeReviews: exhaustedRounds(), comments: commentsOf(exhaustionComment("2026-01-02T01:00:00Z")) }),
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
  const result = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, headRef }), [], { push: true, requiredChecks: [] });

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
  // pull-requests: write takes review:claude off, and merges without a PAT;
  // issues: write opens an exhausted loop's follow-up issue and creates
  // review:changes (#175).
  const reads = { issues: "write", actions: "read", checks: "read", statuses: "read", "pull-requests": "write" };
  assert.deepEqual(jobPermissions("merge-when-ready"), { ...reads, contents: "write" });
  // The pull_request_target job merges and updates nothing (#83), so it
  // reads the PR's commits with contents: read.
  assert.deepEqual(jobPermissions("judge-pr-event"), { ...reads, contents: "read" });
});

test("#175: disarm-auto-merge holds exactly the turn-off's scopes and its PR read's, no environment and no PAT", () => {
  // disablePullRequestAutoMerge takes contents: write and pull-requests: write; the PR query reads the head's checks
  // and statuses; issues: read reads the review loop's label events, since an exhausted loop holds a PR only Copilot
  // reviewed (#223). No actions: scope, which only judging uses.
  assert.deepEqual(jobPermissions("disarm-auto-merge"), {
    contents: "write",
    "pull-requests": "write",
    issues: "read",
    checks: "read",
    statuses: "read"
  });
  const lines = jobLines("disarm-auto-merge");
  assert.ok(!lines.some((line) => /^ {4}environment:/.test(line)), "names no environment");
  assert.deepEqual([...new Set(lines.join("\n").match(/secrets\.\w+/gi))], ["secrets.GITHUB_TOKEN"]);
  assert.ok(!lines.some((line) => /^\s*(env|PAT_TOKEN):/.test(line)), "sets no env:");
  assert.ok(!lines.some((line) => /actions\/checkout|^\s*run:/.test(line)), "checks nothing out and runs no shell");
  assert.ok(lines.some((line) => /^ {10}script: \*judge-and-merge\s*$/.test(line)), "runs main's script");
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

// ── Resolved Claude threads nobody replied to: a notice, never a hold ───────

const UNREPLIED = "resolved without a reply";
const CLAUDE_REVIEW_BODY = CLAUDE_MARKER + "\nNo findings.";

const unrepliedNotices = (logs) => logs.filter((line) => line.startsWith("notice: PR #7") && line.includes(UNREPLIED));

test("merges a PR with a resolved Claude Review thread nobody replied to, and logs a notice naming path:line and the url", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(claudeThread("claude-1", { resolved: true, path: "src/a.py", line: 12, url: "https://github.com/octo/repo/pull/7#discussion_r99" }))
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  const notices = unrepliedNotices(logs);
  assert.equal(notices.length, 1, logs.join("\n"));
  assert.ok(notices[0].includes("src/a.py:12") && notices[0].includes("https://github.com/octo/repo/pull/7#discussion_r99"), notices[0]);
  assert.ok(notices[0].includes("PROCESS.md"), notices[0]);
});

test("logs no notice for a resolved Claude thread that has a reply", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(
      { login: ACTIONS, review: "claude-1", reviewBody: CLAUDE_REVIEW_BODY, resolved: true, replies: [OWNER] }
    )
  });
  const { merges, logs } = await evaluate(pr);

  assert.equal(merges.length, 1, logs.join("\n"));
  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

test("counts a reply by the opener itself as no reply", async () => {
  const pr = readyPr({ reviewThreads: threadsBy(claudeThread("claude-1", { resolved: true, replies: [ACTIONS] })) });
  const { logs } = await evaluate(pr);

  assert.equal(unrepliedNotices(logs).length, 1, logs.join("\n"));
});

test("logs no notice for a person's resolved thread, one with no author or another bot's, Copilot's included (#175)", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(
      { login: OWNER, resolved: true },
      { login: COPILOT, resolved: true },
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
  const pr = readyPr({ reviewThreads: threadsBy(claudeThread("claude-1", { resolved: true, total: 11 })) });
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
    reviewThreads: threadsBy(...[1, 2, 3, 4, 5].map((line) => claudeThread("claude-1", { resolved: true, path: `f${line}.py`, line })))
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
  const { merges, logs } = await evaluate(readyPr({ reviewThreads: threadsBy(claudeThread("claude-1", { resolved: true, path, line: 4 })) }));

  assert.equal(merges.length, 1, logs.join("\n"));
  const notices = unrepliedNotices(logs);
  assert.equal(notices.length, 1, logs.join("\n"));
  assert.ok(notices[0].includes("a\\nb\\x1b[31m\\u202ec\\u200bd\\x7f\\x85.py:4"), notices[0]);
  assert.ok(!/[\u0000-\u0008\u000B-\u001F\u007F-\u009F\u200B\u202E]/u.test(notices[0].replace(/\n/g, "")), notices[0]);
});

test("names a thread by line ?? originalLine and strips [bot] from the opener's login", async () => {
  const thread = threadsBy(claudeThread("claude-1", { login: ACTIONS + "[bot]", resolved: true, path: "d.py", kind: "Bot" })).nodes[0];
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

// ── review:claude and the jobs that see it ────────
// review:claude means "review the head with Claude", whoever adds it (#175).

// review:claude on a PR whose head Claude hasn't reviewed (it reviewed an older commit).
const labelOn = (overrides = {}) =>
  readyPr({ claudeReviews: claudeReviewsOf("older"), labels: labelled(CLAUDE_LABEL), ...overrides });
const claudeLabelRemoval = [{ owner: OWNER, repo: "demo", issue_number: 7, name: CLAUDE_LABEL }];
const ADDED_AT = "2026-01-01T00:00:00Z";
const mentions = (logs, ...fragments) => logs.some((line) => fragments.every((fragment) => line.includes(fragment)));

test("leaves review:claude alone on a fork PR and on a PR into another branch", async () => {
  for (const overrides of [{ isCrossRepository: true }, { baseRefName: "release" }, { state: "MERGED" }]) {
    assert.deepEqual((await evaluate(labelOn(overrides))).removedLabels, [], JSON.stringify(overrides));
  }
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
// pull_request_target event runs judge-pr-event (auto_merge_enabled and synchronize disarm-auto-merge, #175), and every other event
// merge-when-ready (#83). fork: the PR's head is in another repository.
function jobRuns({ job = "judge-pr-event", eventName = "pull_request_target", ref = "refs/heads/main", action, label, fork = false } = {}) {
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
  const repository = `${OWNER}/demo`;
  const pullRequest = { head: { repo: { full_name: fork ? "someone/demo" : repository } } };
  const github = { event_name: eventName, ref, repository, event: { action, label: { name: label }, pull_request: pullRequest } };
  return Boolean(new Function("github", `return (${expression});`)(github));
}

const JOBS = ["judge-pr-event", "merge-when-ready", "disarm-auto-merge"];
// The jobs that run for an event.
const jobsFor = (event) => JOBS.filter((job) => jobRuns({ ...event, job }));

test("starts on a labeled event, and the job runs for it only when the label is review:claude", () => {
  assert.ok(triggerTypes().includes("labeled"), triggerTypes().join(","));
  assert.ok(!triggerTypes().includes("unlabeled"), "removing a label makes no PR ready, so it starts nothing");
  assert.deepEqual(jobsFor({ action: "labeled", label: CLAUDE_LABEL }), ["judge-pr-event"]);
  assert.deepEqual(jobsFor({ action: "labeled", label: "enhancement" }), []);
});

test("a PR event runs only the job with no PAT, every other event only the PAT's job, and a manual sweep only from main", () => {
  for (const action of triggerTypes().filter((type) => type !== "labeled" && !DISARM_ACTIONS.includes(type))) {
    assert.deepEqual(jobsFor({ action }), ["judge-pr-event"], action);
    assert.deepEqual(jobsFor({ action, fork: true }), ["judge-pr-event"], `a fork's ${action}`);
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
    assert.deepEqual(jobsFor({ action }), [jobFor(true, action)], action);
  }
  for (const eventName of ["push", "workflow_run"]) {
    assert.deepEqual(jobsFor({ eventName, action: eventName === "workflow_run" ? "completed" : undefined }), [jobFor(false)], eventName);
  }

  const seen = [];
  for (const options of [{ prEvent: true }, { prEvent: true, action: "auto_merge_enabled" }, { prEvent: true, action: "synchronize" }, {}, { push: true }]) {
    const { context } = await evaluate(readyPr(), [], options);
    seen.push([context.eventName, process.env.GITHUB_EVENT_NAME, context.job, process.env.GITHUB_JOB]);
  }
  assert.deepEqual(seen, [
    ["pull_request_target", "pull_request_target", "judge-pr-event", "judge-pr-event"],
    ["pull_request_target", "pull_request_target", "disarm-auto-merge", "disarm-auto-merge"],
    ["pull_request_target", "pull_request_target", "disarm-auto-merge", "disarm-auto-merge"],
    ["workflow_run", "workflow_run", "merge-when-ready", "merge-when-ready"],
    ["push", "push", "merge-when-ready", "merge-when-ready"]
  ]);
});

// What the script may read of the run it's in: these process.env names and context members, and nothing else. Which
// job runs it (GITHUB_JOB, context.job), the event's name (GITHUB_EVENT_NAME, context.eventName) or anything else of
// the run's is left out on purpose: the script tells a PR event by its payload, so both jobs run the same code on it,
// and a new read of the run's identity fails here, whatever the harness sets.
const ENV_READS = ["EXHAUSTION_REREAD_MS", "HAS_RELEASE_PR_PAT", "MERGE_STATE_RETRY_MS", "PAT_TOKEN"];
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

test("a PR event leaves calling in Claude to the PAT's job", async () => {
  const onPr = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD }), [], { prEvent: true });
  const onRun = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD }));

  patless(onPr);
  assert.deepEqual(onPr.addedLabels, []);
  assert.ok(leftForPat(onPr.logs, `adding ${CLAUDE_LABEL}`), onPr.logs.join("\n"));
  assert.equal(onRun.addedLabels.length, 1);
});

test("a PR event still makes GITHUB_TOKEN's calls: it takes review:claude off and documents an exhausted loop", async () => {
  // An exhausted loop's label comes off on the PR event too.
  const label = await evaluate(exhaustedClaude(), [labelEventAt("labeled", CLAUDE_LABEL, ADDED_AT)], { prEvent: true });
  patless(label);
  assert.deepEqual(label.removedLabels, claudeLabelRemoval);

  // A reviewed head at an exhausted loop: the comment is posted, and the merge is left to the PAT's job.
  const exhausted = await evaluate(readyPr({ claudeReviews: exhaustedReviewed() }), [], { prEvent: true });
  patless(exhausted);
  assert.equal(exhausted.exhaustionPosts.length, 1, exhausted.logs.join("\n"));
  assert.deepEqual(exhausted.merges, []);
  assert.ok(leftForPat(exhausted.logs, "the merge"), exhausted.logs.join("\n"));
});

// ── Threads Claude Review didn't open still hold the merge at an exhausted loop ──

const CLAUDE_BOT_THREAD = { login: ACTIONS, reviewBody: CLAUDE_MARKER };
const heldByPerson = (logs) => logs.some((line) => line.includes("PR #7") && /Claude Review didn't open/.test(line));

test("an exhausted loop's merge waits for an unresolved thread a person opened, and the comment is posted once", async () => {
  const pr = readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads: threadsBy(OWNER) });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(heldByPerson(logs), logs.join("\n"));
});

test("an exhausted loop merges with Claude's unresolved threads still open", async () => {
  const pr = readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads: threadsBy(claudeThread("claude-1"), CLAUDE_BOT_THREAD, { login: COPILOT, kind: "Bot", resolved: true }) });
  const { merges, exhaustionPosts, logs } = await evaluate(pr);

  assert.equal(merges.length, 1);
  assert.equal(exhaustionPosts.length, 1);
  assert.ok(!heldByPerson(logs), logs.join("\n"));
});

test("a person's thread holds an exhausted loop's merge when Claude's threads are open too", async () => {
  const pr = readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads: threadsBy(claudeThread("claude-1"), OWNER, CLAUDE_BOT_THREAD) });
  const { merges, logs } = await evaluate(pr);

  assert.deepEqual(merges, []);
  assert.ok(heldByPerson(logs) && logs.some((line) => line.includes("1 unresolved")), logs.join("\n"));
});

test("a thread whose author can't be read, or that has no opening comment, holds an exhausted loop's merge", async () => {
  const noOpening = { totalCount: 1, nodes: [{ isResolved: false, path: "src/a.py", line: 3, originalLine: 3, comments: { totalCount: 0, nodes: [] } }] };
  for (const reviewThreads of [threadsBy({ login: null }), noOpening]) {
    const { merges, logs } = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads }));

    assert.deepEqual(merges, []);
    assert.ok(heldByPerson(logs), logs.join("\n"));
  }
});

test("only Claude Review's threads stop holding: Copilot's, a user named like Copilot and an unmarked github-actions thread hold", async () => {
  for (const author of [{ login: COPILOT, kind: "Bot" }, { login: COPILOT, kind: "User" }, { login: ACTIONS, kind: "Bot" }, { login: ACTIONS, kind: "Bot", reviewBody: "Another workflow's review." }, { login: "dependabot", kind: "Bot" }]) {
    const { merges } = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), reviewThreads: threadsBy(author) }));

    assert.deepEqual(merges, [], JSON.stringify(author));
  }
});

test("a person's thread, once resolved, no longer holds an exhausted loop's merge", async () => {
  const { merges } = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads: threadsBy({ login: OWNER, resolved: true }, claudeThread("claude-1")) }));

  assert.equal(merges.length, 1);
});

test("more review threads than one page at an exhausted loop hold the merge, with a notice naming the PR", async () => {
  const many = threadsBy(...Array.from({ length: 100 }, () => COPILOT));
  const { merges, logs } = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), reviewThreads: { ...many, totalCount: 150 } }));

  assert.deepEqual(merges, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("PR #7") && /by hand/.test(line)), logs.join("\n"));
});

test("the exhaustion comment lists both kinds of thread and marks the ones that hold the merge", async () => {
  const pr = readyPr({
    claudeReviews: exhaustedRounds(),
    reviewThreads: threadsBy(
      claudeThread("claude-1", { path: "src/bot.py", line: 4, body: "Claude's finding" }),
      { login: OWNER, path: "src/person.py", line: 9, body: "A person's remark" },
      { login: COPILOT, path: "src/copilot.py", line: 2, body: "Copilot's finding" }
    )
  });
  const body = exhaustionBody(await evaluate(pr));
  const bullets = bulletsOf(body);
  const person = bullets.find((bullet) => bullet.includes("src/person.py:9"));
  const bot = bullets.find((bullet) => bullet.includes("src/bot.py:4"));
  const copilot = bullets.find((bullet) => bullet.includes("src/copilot.py:2"));

  assert.ok(person && bot && copilot, body);
  assert.ok(person.includes("(holds the merge)"), person);
  assert.ok(copilot.includes("(holds the merge)"), copilot);
  assert.ok(!bot.includes("holds the merge"), bot);
  assert.ok(body.includes("Unresolved threads (those opened by Claude Review no longer hold the merge; any other does):"), body);
});

test("the exhaustion comment lists a person's threads before Claude's, so the 50-bullet cut never drops them", async () => {
  const bots = Array.from({ length: 60 }, (_, index) => claudeThread("claude-1", { path: `src/f${index}.py`, line: index + 1, body: `Finding ${index}` }));
  const pr = readyPr({ claudeReviews: exhaustedRounds(), reviewThreads: threadsBy(...bots, { login: OWNER, path: "src/last.py", line: 1, body: "A person's remark" }) });
  const bullets = bulletsOf(exhaustionBody(await evaluate(pr)));

  assert.ok(bullets[0].includes("src/last.py:1") && bullets[0].includes("(holds the merge)"), bullets[0]);
  assert.ok(bullets.length <= 51);
});

test("below exhaustion a person's thread holds as before, and so does Copilot's", async () => {
  const reviews = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, threads: 0 });
  for (const author of [OWNER, COPILOT]) {
    const { merges, exhaustionPosts } = await evaluate(readyPr({ claudeReviews: reviews, reviewThreads: threadsBy(author) }));

    assert.deepEqual(merges, [], author);
    assert.deepEqual(exhaustionPosts, [], author);
  }
});

// ── The comment names the head, and says whether a review covers it ────────

test("the exhaustion comment says the head was not reviewed when no review covers it, and that the PR waits for a person (#125)", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds() })));

  assert.ok(body.includes(`The head \`${HEAD.slice(0, 7)}\` was not reviewed.`), body);
  assert.ok(body.includes("the PR isn't merged without a review of its head, so it waits for a person"), body);
  assert.ok(body.includes("review and merge it by hand"), body);
  assert.ok(!body.includes("the PR merges once"), body);
  // #175: never Copilot's review, which nothing waits for.
  assert.ok(!body.includes("Copilot"), body);
});

test("the exhaustion comment says the head was reviewed when a review covers it, and that the PR merges once ready", async () => {
  const body = exhaustionBody(await evaluate(readyPr({ claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(HEAD)) })));

  assert.ok(body.includes(`The head \`${HEAD.slice(0, 7)}\` was reviewed.`), body);
  assert.ok(!body.includes("was not reviewed"), body);
  assert.ok(body.includes("the PR merges once its required checks pass"), body);
  assert.ok(!body.includes("waits for a person"), body);
});

test("the exhaustion comment names the commit a clean merge of main sits on, and says the head itself wasn't reviewed", async () => {
  const pr = mergedPr("merge1", { claudeReviews: claudeReviewsOf(dirty("one"), dirty("two"), dirty(REV)) });
  const body = exhaustionBody(await evaluate(pr));

  assert.match(body, /The head `merge1` was not itself reviewed/);
  assert.ok(body.includes(`\`${REV}\``), body);
  assert.ok(!body.includes("The head `merge1` was not reviewed."), body);
});

test("the unreviewed head is held at an exhausted loop, and a reviewed one merged (#125)", async () => {
  heldUnreviewed(await evaluate(readyPr({ claudeReviews: exhaustedRounds() })));
  assert.equal((await evaluate(readyPr({ claudeReviews: exhaustedReviewed() }))).merges.length, 1);
});

// ── The comment is accurate and posted when the PR is ready ─────────────────

test("the exhaustion comment says review:claude is off when the removal succeeded, or was already off", async () => {
  const removed = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds(), labels: labelled(CLAUDE_LABEL) })));
  const absent = exhaustionBody(await evaluate(readyPr({ claudeReviews: exhaustedRounds() })));

  for (const body of [removed, absent]) {
    assert.ok(body.includes(`\`${CLAUDE_LABEL}\` is off`), body);
    assert.ok(!body.includes("is being removed"), body);
  }
});

test("the exhaustion comment says review:claude is being removed when the removal failed", async () => {
  const removeLabelError = Object.assign(new Error("Resource not accessible"), { status: 403 });
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), labels: labelled(CLAUDE_LABEL) }), [], { removeLabelError });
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
    const { exhaustionPosts, merges } = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), ...overrides }));

    assert.deepEqual(exhaustionPosts, [], name);
    assert.deepEqual(merges, [], name);
  }
  // BEHIND is brought up to date first; the comment follows on the new head.
  const behind = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), mergeStateStatus: "BEHIND" }));
  assert.deepEqual(behind.exhaustionPosts, []);
  assert.equal(behind.updates.length, 1);
  // Ready: the comment, then the merge.
  const ready = await evaluate(readyPr({ claudeReviews: exhaustedReviewed() }));
  assert.equal(ready.exhaustionPosts.length, 1);
  assert.equal(ready.merges.length, 1);
});

test("a person's thread holds an exhausted loop's PR that is BEHIND or red before any update, and the comment is posted at once", async () => {
  const red = { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) };
  for (const shape of [{ mergeStateStatus: "BEHIND" }, red, {}]) {
    const held = await evaluate(readyPr({ claudeReviews: exhaustedReviewed(), reviewThreads: threadsBy(OWNER), ...shape }));
    const why = `${JSON.stringify(shape)}\n${held.logs.join("\n")}`;

    assert.deepEqual(held.updates, [], why);
    assert.deepEqual(held.merges, [], why);
    assert.ok(heldByPerson(held.logs), why);
    assert.deepEqual(held.changesLabelAdds, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CHANGES_LABEL] }], why);
    assert.equal(held.exhaustionPosts.length, 1, why);
  }
});

test("a new dirty round after the comment gets a new comment", async () => {
  const reviews = claudeReviewsOf(
    dirty("one", { at: "2026-01-02T00:00:00Z" }),
    dirty("two", { at: "2026-01-02T00:01:00Z" }),
    dirty("three", { at: "2026-01-02T00:02:00Z" }),
    dirty(HEAD, { at: "2026-01-04T00:00:00Z" })
  );
  const { exhaustionPosts } = await evaluate(readyPr({ claudeReviews: reviews, comments: commentsOf(exhaustionComment("2026-01-03T00:00:00Z")) }));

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

// ── An exhaustion comment is read in full, not from the last 100 comments ───

const restComment = (comment, id = 1) => ({
  id: comment.databaseId ?? id,
  user: { login: comment.author.login === ACTIONS ? "github-actions[bot]" : comment.author.login },
  body: comment.body,
  created_at: comment.createdAt
});
const fillerRest = (count) => Array.from({ length: count }, (_, index) => ({ id: 1000 + index, user: { login: "someone" }, body: "Looks good.", created_at: "2026-01-02T05:00:00Z" }));
// The last page of 100 of a PR with 150 comments, none of them the exhaustion comment.
const scrolledOff = () => ({ totalCount: 150, nodes: Array.from({ length: 100 }, () => commentBy("someone", 3600, "Looks good.")) });
const MARKER_COMMENT_AT = "2026-01-03T00:00:00Z";

test("pages through the comments of an exhausted loop whose marker scrolled off the last 100, and finds it", async () => {
  const allComments = [restComment(exhaustionComment(MARKER_COMMENT_AT)), ...fillerRest(149)];
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: scrolledOff() }), [], { allComments });
  const { exhaustionPosts, commentRequests, logs } = result;

  assert.ok(commentRequests.length >= 1, "the comments were read in full");
  assert.equal(commentRequests[0].issue_number, 7);
  assert.deepEqual(exhaustionPosts, [], "documented already: no second comment");
  heldUnreviewed(result);
  assert.ok(!logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("pages through the comments, finds no marker, and documents the exhaustion once", async () => {
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: scrolledOff() }), [], { allComments: fillerRest(150) });

  assert.ok(result.commentRequests.length >= 1);
  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("a PR with more than 100 comments whose full read fails gets a notice naming it, posts nothing and doesn't merge", async () => {
  const allCommentsError = new Error("Server Error");
  const { merges, exhaustionPosts, logs } = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: scrolledOff() }), [], { allCommentsError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("notice: ") && line.includes("PR #7")), logs.join("\n"));
  assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("a sweep stops on a rate-limit error reading the full comments", async () => {
  const allCommentsError = Object.assign(new Error("API rate limit exceeded"), { status: 429 });

  await assert.rejects(evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: scrolledOff() }), [], { push: true, allCommentsError }), /rate limit/);
});

test("reads the full comments only for a loop that could be exhausted, and only when the marker isn't among the last 100", async () => {
  const below = await evaluate(readyPr({ claudeReviews: claudeRounds("d d"), comments: scrolledOff() }), [], { allComments: fillerRest(150) });
  assert.deepEqual(below.commentRequests, []);

  const found = commentsOf(exhaustionComment(MARKER_COMMENT_AT));
  const onThePage = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), comments: { ...found, totalCount: 150 } }), [], { allComments: fillerRest(150) });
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
const documentedLoop = (overrides = {}) => readyPr({ claudeReviews: exhaustedRounds(), comments: documented(), ...overrides });
const restartedBy = (result) => result.merges.length === 0 && result.logs.some((line) => line.includes("no Claude review of " + HEAD));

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
// Whether a writer's add restarts the loop is decided from the label events and the rounds alone. A removal of
// review:claude after the add, by anyone, doesn't undo it (#175: PR Auto-Merge no longer removes an add at once).

const removedByActions = (at) => ({ ...labelEventAt("unlabeled", CLAUDE_LABEL, at, "github-actions[bot]"), actor: { login: "github-actions[bot]", type: "Bot" } });
// Claude reviewed the head, with a thread, long after the add.
const REVIEWED_HEAD_AT = "2026-01-02T03:00:00Z";
const reviewedDirtyHead = () => claudeReviewsOf(...roundEntries("d d d"), { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });

test("a writer's restart still counts once Claude reviews a later head: d d d, add, one dirty review is a streak of 1, not 4", async () => {
  const pr = readyPr({ claudeReviews: reviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) });
  const result = await evaluate(pr, [addedBy(OWNER)]);

  assert.deepEqual(result.exhaustionPosts, [], "not exhausted again: " + result.logs.join("\n"));
  assert.deepEqual(result.merges, [], "the new dirty round holds the merge");
  assert.deepEqual(result.removedLabels, []);
});

test("a restart by a collaborator with write access stays recognised after Claude reviews a later head too", async () => {
  const pr = readyPr({ claudeReviews: reviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) });
  const result = await evaluate(pr, [addedBy("colleague")], { permissions: { colleague: "write" } });

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

test("two dirty rounds after a recognised restart are not an exhausted loop, three are", async () => {
  const twoMore = claudeReviewsOf(...roundEntries("d d d"), { oid: "four", threads: 1, at: "2026-01-02T02:00:00Z" }, { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });
  const two = await evaluate(readyPr({ claudeReviews: twoMore, comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) }), [addedBy(OWNER)]);
  assert.deepEqual(two.exhaustionPosts, []);
  assert.deepEqual(two.merges, []);

  const threeMore = claudeReviewsOf(...roundEntries("d d d"), { oid: "four", threads: 1, at: "2026-01-02T02:00:00Z" }, { oid: "five", threads: 1, at: "2026-01-02T02:30:00Z" },
    { oid: HEAD, threads: 1, at: REVIEWED_HEAD_AT });
  const three = await evaluate(readyPr({ claudeReviews: threeMore, comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) }), [addedBy(OWNER)]);
  assert.equal(three.exhaustionPosts.length, 1);
  assert.equal(three.merges.length, 1);
});

test("a removal by a person is not PR Auto-Merge's: the add it follows still restarts", async () => {
  const events = [addedBy(OWNER, AFTER_ROUNDS), labelEventAt("unlabeled", CLAUDE_LABEL, "2026-01-02T00:30:05Z", "octo")];
  const result = await evaluate(documentedLoop(), events);

  assert.deepEqual(result.merges, []);
});

test("a removal after the next round does not undo the restart that round belongs to", async () => {
  const pr = readyPr({ claudeReviews: reviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) });
  const result = await evaluate(pr, [addedBy(OWNER, AFTER_ROUNDS), removedByActions("2026-01-02T04:00:00Z")]);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

test("an add by a login without write access is no restart even after Claude reviewed a later head", async () => {
  const pr = readyPr({ claudeReviews: reviewedDirtyHead(), comments: documented(), reviewThreads: threadsBy(claudeThread("claude-1")) });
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

test("the owner's add on an exhausted PR with no comment documents the old loop first, then starts a new one", async () => {
  const pr = readyPr({ claudeReviews: exhaustedRounds(), labels: labelled(CLAUDE_LABEL) });
  const result = await evaluate(pr, [addedBy(OWNER)]);
  const body = exhaustionBody(result);

  assert.ok(body.trimEnd().endsWith(exhaustedMarker(HEAD)), body);
  assert.match(body, /new (review )?loop/i);
  assert.ok(!body.includes("is being removed") && !body.includes(`\`${CLAUDE_LABEL}\` is off`), "the label the owner just added stays: " + body);
  // The new loop's label stays on, and the PR waits for its review.
  assert.deepEqual(result.removedLabels, []);
  assert.deepEqual(result.merges, []);
  assert.ok(result.logs.some((line) => line.includes("no Claude review of " + HEAD)), result.logs.join("\n"));
  // The comment is posted before anything of the new loop is acted on.
  assert.ok(result.order.indexOf("exhaustion-record") !== -1);
});

test("the old loop's comment is posted once, and rounds after the add count only toward the new loop", async () => {
  const reviews = claudeReviewsOf(...oldRounds(), newRound("four", 0), newRound("five", 1));
  const pr = readyPr({ claudeReviews: reviews });
  const result = await evaluate(pr, readded());

  assert.equal(result.exhaustionPosts.length, 1);
  assert.deepEqual(result.merges, [], "two dirty rounds of the new loop don't exhaust it");
});

test("a restart whose old loop's comment can't be posted waits and warns", async () => {
  const exhaustionCommentError = Object.assign(new Error("Resource not accessible by integration"), { status: 403 });
  const pr = readyPr({ claudeReviews: exhaustedRounds() });
  const { merges, exhaustionPosts, logs } = await evaluate(pr, [addedBy(OWNER)], { exhaustionCommentError });

  assert.deepEqual(merges, []);
  assert.deepEqual(exhaustionPosts, []);
  assert.ok(logs.some((line) => line.startsWith("warning: ")), logs.join("\n"));
});

test("an add by a login without write access, on a PR with no comment, starts no loop: it is documented and held", async () => {
  const pr = readyPr({ claudeReviews: exhaustedRounds() });
  const result = await evaluate(pr, [addedBy("stranger")], { permissions: { stranger: "read" } });

  assert.equal(result.exhaustionPosts.length, 1);
  heldUnreviewed(result);
});

test("a second exhaustion after a restart is documented again, and the next add restarts again", async () => {
  const second = [newRound("four", 0), newRound("five", 1), newRound("six", 2)];
  const reviews = claudeReviewsOf(...oldRounds(), ...second);
  // Documented once; the loop restarted at 02:00; its three rounds exhausted it again, and nobody documented that yet.
  const exhaustedAgain = await evaluate(readyPr({ claudeReviews: reviews, comments: documented() }), readded());
  assert.equal(exhaustedAgain.exhaustionPosts.length, 1);
  heldUnreviewed(exhaustedAgain);

  // The owner adds the label once more after those rounds: a third loop, and the second one's comment first.
  const third = await evaluate(readyPr({ claudeReviews: reviews, comments: documented() }), readded([labelEventAt("labeled", CLAUDE_LABEL, "2026-01-02T04:00:00Z")]));
  assert.equal(third.exhaustionPosts.length, 1);
  assert.deepEqual(third.merges, []);
});

test("the comment of a loop that a restart already replaced is not posted again", async () => {
  // The first loop was documented after the add, say, by an earlier run: a comment no older than its newest round is on record.
  const pr = readyPr({ claudeReviews: exhaustedRounds(), comments: commentsOf(exhaustionComment("2026-01-02T01:00:00Z")), ...{} });
  const result = await evaluate(pr, [addedBy(OWNER, "2026-01-02T02:00:00Z")]);

  assert.deepEqual(result.exhaustionPosts, []);
  assert.deepEqual(result.merges, []);
});

// ── The headers and the pinned calls ────────────────────────────────────────

test("says in the workflow header that review:claude starts a review whoever adds it and that a thread Claude Review didn't open holds at an exhausted loop", () => {
  const lines = workflowLines();
  const header = lines.slice(0, lines.findIndex((line) => line.startsWith('"on":'))).join("\n");

  assert.doesNotMatch(header, /ignored while Copilot/);
  assert.match(header.replace(/\n#\s*/g, " "), /review:claude starts Claude Review's review of the head, whoever adds it/);
  assert.match(header.replace(/\n#\s*/g, " "), /only one Claude Review didn't open does/);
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
  readyPr({ claudeReviews: claudeRounds(pattern), labels: labelled(CLAUDE_LABEL), ...overrides });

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
    claudeReviews: claudeReviewsOf({ oid: "r1" }, { oid: "r2" }, { oid: HEAD, threads: 1, body: changes }),
    reviewThreads: threadsBy({ login: ACTIONS, review: "claude-3", reviewBody: CLAUDE_MARKER }),
    labels: labelled(CLAUDE_LABEL)
  });
  const offDiff = readyPr({
    claudeReviews: claudeReviewsOf({ oid: "r1" }, { oid: "r2" }, { oid: HEAD, findings: ["- `src/x.py:9`: A finding"] }),
    labels: labelled(CLAUDE_LABEL)
  });
  for (const [why, pr] of [["thread", thread], ["off-diff", offDiff]]) {
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], why);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
  }
});

test("a clean third review of the head takes the label off and merges on the normal path, with no exhaustion comment", async () => {
  const pr = readyPr({ claudeReviews: claudeReviewsOf(dirty("r1"), dirty("r2"), { oid: HEAD, clean: true }),
    labels: labelled(CLAUDE_LABEL) });
  const result = await evaluate(pr);

  assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL]);
  assert.equal(result.merges.length, 1);
  assert.deepEqual(result.exhaustionPosts, []);
});

test("the cap counts every paid Claude review: a re-review of one commit, and reviews of merge commits", async () => {
  const reReview = readyPr({
    claudeReviews: claudeReviewsOf({ oid: "r1", threads: 1 }, { oid: "r2", threads: 1 }, { oid: "r2", threads: 1 }),
    labels: labelled(CLAUDE_LABEL)
  });
  // #55's shape: reviews of a merge, a merge, a fix, a merge and a fix.
  const pr55 = readyPr({
    claudeReviews: claudeReviewsOf({ oid: "m1", merge: true, threads: 1 }, { oid: "m2", merge: true, threads: 1 }, { oid: "r3" },
      { oid: "m4", merge: true, threads: 1 }, { oid: "r5" }),
    labels: labelled(CLAUDE_LABEL)
  });
  for (const [why, pr] of [["re-review", reReview], ["#55", pr55], ["c m c", claudeLoop("c m c")]]) {
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels.map((params) => params.name), [CLAUDE_LABEL], why);
    assert.ok(result.logs.some((line) => line.includes("Claude's review cap reached")), `${why}: ${result.logs.join("\n")}`);
    assert.deepEqual(result.addedLabels, [], why);
  }
});

test("leaves review:claude on below Claude's third review", async () => {
  for (const pattern of ["c", "c c", "d c", "c m", "d n"]) {
    const result = await evaluate(claudeLoop(pattern));

    assert.deepEqual(result.removedLabels, [], pattern);
    assert.deepEqual(result.exhaustionPosts, [], pattern);
    assert.deepEqual(result.merges, [], pattern);
  }
});

test("calls Claude in for no later head once it has reviewed three times in the loop, and for the next one before that", async () => {
  const three = await evaluate(readyPr({ claudeReviews: claudeRounds("c c c") }));
  assert.deepEqual(three.addedLabels, []);
  assert.deepEqual(three.exhaustionPosts, []);
  assert.deepEqual(three.merges, []);
  assert.ok(three.logs.some((line) => line.startsWith(CAP_NOTICE)), three.logs.join("\n"));

  const two = await evaluate(readyPr({ claudeReviews: claudeRounds("c c") }));
  assert.deepEqual(two.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]]);
  assert.ok(!two.logs.some((line) => line.includes("review cap")), two.logs.join("\n"));
});

test("the owner's add after Claude's third review restarts the count: review:claude stays on, with no cap and no comment", async () => {
  for (const comments of [documented(), commentsOf()]) {
    const result = await evaluate(claudeLoop("c c c", { comments }), [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);

    assert.deepEqual(result.removedLabels, []);
    // A capped loop has no exhaustion to document.
    assert.deepEqual(result.exhaustionPosts, []);
    assert.deepEqual(result.merges, []);
    assert.ok(!result.logs.some((line) => line.includes("review cap")), result.logs.join("\n"));
    assert.ok(result.logs.some((line) => line.includes("no Claude review of " + HEAD)), result.logs.join("\n"));
  }
  // Three more reviews after the add reach the cap again, counted in the new loop.
  const again = claudeReviewsOf(...roundEntries("c c c"), { oid: "r4", at: "2026-01-02T03:00:00Z" }, { oid: "r5", at: "2026-01-02T03:01:00Z" },
    { oid: "r6", at: "2026-01-02T03:02:00Z" });
  const capped = await evaluate(claudeLoop("", { claudeReviews: again, comments: documented() }), [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(capped.removedLabels.map((params) => params.name), [CLAUDE_LABEL], capped.logs.join("\n"));
  assert.ok(capped.logs.some((line) => line.includes(CAP_LOG)), capped.logs.join("\n"));
});

test("the exhaustion comment names what ended the loop and doesn't say what took review:claude off", async () => {
  for (const pr of [exhaustedClaude(), readyPr({ claudeReviews: exhaustedRounds() })]) {
    const body = exhaustionBody(await evaluate(pr));

    assert.ok(body.includes("The review loop ended at: 3 dirty rounds in a row."), body);
    assert.ok(!body.includes("took it off"), body);
  }
});

test("takes review:claude off as soon as Claude's review of the head comes back clean, with an advisory or not, and merges", async () => {
  for (const reviews of [[{ oid: HEAD, clean: true }], [{ oid: HEAD, clean: true, advisory: true }], [dirty("one"), { oid: HEAD, clean: true }]]) {
    const result = await evaluate(readyPr({ claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL) }));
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
    const pr = readyPr({ claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL) });
    const result = await evaluate(pr);

    assert.deepEqual(result.removedLabels, [], why);
    assert.ok(!result.logs.some((line) => line.includes("came back clean")), `${why}: ${result.logs.join("\n")}`);
  }
});

test("a clean review of the head from before the owner's restart leaves the new loop's review:claude on; one after it doesn't", async () => {
  const before = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, clean: true, at: "2026-01-02T00:02:00Z" });
  const kept = await evaluate(readyPr({ claudeReviews: before, labels: labelled(CLAUDE_LABEL), comments: documented() }),
    [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(kept.removedLabels, [], kept.logs.join("\n"));

  const after = claudeReviewsOf(dirty("one"), dirty("two"), { oid: "three", clean: true, at: "2026-01-02T00:02:00Z" }, { oid: HEAD, clean: true, at: "2026-01-02T03:00:00Z" });
  const removed = await evaluate(readyPr({ claudeReviews: after, labels: labelled(CLAUDE_LABEL), comments: documented() }),
    [labelEventAt("labeled", CLAUDE_LABEL, RE_ADDED_AT)]);
  assert.deepEqual(removed.removedLabels.map((params) => params.name), [CLAUDE_LABEL], removed.logs.join("\n"));
  assert.ok(removed.logs.some((line) => line.includes("came back clean")), removed.logs.join("\n"));
});

test("a clean review of the head leaves review:claude on when the label events can't be read, since a restart can't be ruled out", async () => {
  // Three paid reviews, so the loop's state is read; the clean one of the head may predate an owner's restart nobody can see.
  const reviews = claudeReviewsOf(dirty("one"), dirty("two"), { oid: HEAD, clean: true, at: "2026-01-02T00:02:00Z" });
  const pr = readyPr({ claudeReviews: reviews, labels: labelled(CLAUDE_LABEL), comments: documented() });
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
  assert.ok(result.logs.some((line) => line.includes("no Claude review of " + HEAD)), result.logs.join("\n"));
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
  readyPr({ claudeReviews: claudeReviewsOf(...reviews), labels: labelled(CLAUDE_LABEL) });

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
  const unreviewed = readyPr({ claudeReviews: claudeReviewsOf(...newLoop("five")), comments: documented() });
  const held = await evaluate(unreviewed, readded());
  assert.deepEqual(held.merges, [], held.logs.join("\n"));
  assert.deepEqual(held.exhaustionPosts, [], held.logs.join("\n"));
  assert.ok(held.logs.some((line) => line.includes(CAP_NOTICE)), held.logs.join("\n"));

  const threaded = readyPr({
    claudeReviews: claudeReviewsOf(...newLoop(HEAD)), comments: documented(),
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
  const result = await evaluate(readyPr({ claudeReviews: reviews }), readded());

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
const recordedAsk = () => commentsOf();

test("a PR event takes review:claude off at an exhausted loop's third round, documents it, and leaves the merge to the PAT's job", async () => {
  const [onPr, onRun] = await onBothEvents(exhaustedClaudeReviewed(), [claudeLabelled(ADDED_AT)]);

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
  const pr = readyPr({ claudeReviews: claudeReviewsOf(...oldRounds(), newRound("four", 0)), comments: documented(), labels: labelled(CLAUDE_LABEL) });
  const [onPr, onRun] = await onBothEvents(pr, readded());

  patless(onPr);
  for (const result of [onPr, onRun]) {
    const why = result.logs.join("\n");
    assert.deepEqual(result.removedLabels, [], why);
    assert.deepEqual(result.exhaustionPosts, [], why);
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes("no Claude review of " + HEAD)), why);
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
  // release.yml's PR, which stays armed unreviewed (#175).
  const unreviewed = await evaluate(armedPr({ claudeReviews: claudeReviewsOf() }), [], { prCommits: BOT_DOCS_COMMITS });
  assert.deepEqual(unreviewed.merges, []);
  assert.ok(unreviewed.logs.some((line) => line.startsWith(STALL_NOTICE)), unreviewed.logs.join("\n"));
  assert.ok(unreviewed.logs.some((line) => line.includes(`no Claude review of ${HEAD}`)), unreviewed.logs.join("\n"));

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

// ── #175: Claude's review, which #217 made the fallback ─────────────────────
// The owner's rule (decision 9533ce7c), as #217 (decision Q50 a) changed it: for a PR Copilot hasn't reviewed, the review
// the merge needs is Claude Review's (CLAUDE_MARKER, from github-actions) of the head, or of the commit a chain of clean
// merges from main sits on. PR Auto-Merge never asks Copilot, never counts a Copilot round in Claude's review loop, never
// takes review:claude off because Copilot could review, and adds review:claude itself to a ready PR whose head no Claude
// review covers and that Copilot hasn't reviewed (the #217 tests below).

// What the old flow read and wrote for Copilot (#175 removed it): a pending Copilot request and the ask's record comment.
const COPILOT_REQUESTED = { totalCount: 1, nodes: [{ requestedReviewer: { __typename: "Bot", login: "copilot-pull-request-reviewer" } }] };
const OLD_ASK_RECORD = "PR Auto-Merge asked Copilot to review this PR.\n\n<!-- pr-automerge:copilot-asked -->";

// A ready PR whose only review is Claude's of the head, and none of Copilot's.
const claudeReviewed = (overrides = {}) =>
  readyPr({ claudeReviews: claudeReviewsOf(HEAD), ...overrides });
// A review of a commit with Copilot's kind of body but neither Copilot's bot as its author nor its overview marker, so
// the script doesn't take it for Copilot's (copilotReview below is one it does).
const copilotReviewOf = (oid, extra = {}) => ({ body: "Copilot reviewed 3 files.", commit: { oid, parents: { totalCount: 1 } }, ...extra });
// Nothing asked Copilot: no record comment, no request, no mutation through either client.
function askedNoCopilot(result) {
  const why = result.logs.join("\n");
  assert.deepEqual(result.asked, [], why);
  assert.deepEqual(result.requests, [], why);
  assert.ok(!result.posted.some((comment) => /copilot/i.test(comment.body ?? "")), why);
  assert.ok(!result.logs.some((line) => /Copilot/.test(line)), why);
}

test("#175: merges on Claude's review of the head with no Copilot review, ask, request or quota note", async () => {
  const result = await evaluate(claudeReviewed());

  askedNoCopilot(result);
  assert.deepEqual(result.merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }], result.logs.join("\n"));
});

test("#175: a review of the head the script doesn't take for Copilot's doesn't merge: the run adds review:claude instead, and asks Copilot nothing", async () => {
  const result = await evaluate(claudeReviewed({ claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReviewOf(HEAD)] } }));
  const why = result.logs.join("\n");

  askedNoCopilot(result);
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]], why);
  assert.ok(result.logs.some((line) => line === `Waiting on PR #7: no Claude review of ${HEAD} yet.`), why);
});

test("#175: adds review:claude itself to a ready PR no review covers, with the PAT, and never asks Copilot", async () => {
  for (const pr of [claudeReviewed({ claudeReviews: { nodes: [] } }), claudeReviewed({ claudeReviews: claudeReviewsOf("one") })]) {
    const result = await evaluate(pr);
    const why = result.logs.join("\n");

    askedNoCopilot(result);
    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.addedLabels, [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CLAUDE_LABEL] }], why);
    assert.ok(result.calls.some((call) => call.client === "pat" && call.call === "issues.addLabels"), JSON.stringify(result.calls));
    assert.ok(result.logs.some((line) => line.startsWith(`No Claude review covers ${HEAD}: added ${CLAUDE_LABEL} to PR #7`)), why);
  }
});

test("#175: waits on the head's checks before adding review:claude, as before, and adds nothing to a draft", async () => {
  const pending = await evaluate(claudeReviewed({
    claudeReviews: { nodes: [] },
    headRef: checksOn(HEAD, requiredCheck("Build Solution", { status: "IN_PROGRESS", conclusion: null }))
  }));
  askedNoCopilot(pending);
  assert.deepEqual(pending.addedLabels, [], pending.logs.join("\n"));

  const draft = await evaluate(claudeReviewed({ claudeReviews: { nodes: [] }, isDraft: true }));
  askedNoCopilot(draft);
  assert.deepEqual(draft.addedLabels, [], draft.logs.join("\n"));
});

test("#175: never takes review:claude off for a review it doesn't take for Copilot's, or a request, or none, or an old ask", async () => {
  const labelled175 = labelled(CLAUDE_LABEL);
  const cases = {
    "a review of the head with no bot author or overview marker": claudeReviewed({ claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReviewOf(HEAD)] }, labels: labelled175 }),
    "Copilot's request is pending": claudeReviewed({ claudeReviews: { nodes: [] }, reviewRequests: COPILOT_REQUESTED, labels: labelled175 }),
    "Copilot was never asked": claudeReviewed({ claudeReviews: { nodes: [] }, labels: labelled175 }),
    "Copilot was asked a second ago": claudeReviewed({ claudeReviews: { nodes: [] }, comments: commentsOf(commentBy(ACTIONS, 1, OLD_ASK_RECORD)), labels: labelled175 })
  };
  for (const [name, pr] of Object.entries(cases)) {
    for (const prEvent of [false, true]) {
      const result = await evaluate(pr, [], { prEvent });
      const why = `${name} (${prEvent ? "PR event" : "PAT's job"})\n${result.logs.join("\n")}`;

      assert.deepEqual(result.removedLabels, [], why);
      assert.deepEqual(result.merges, [], why);
      assert.ok(!result.logs.some((line) => /Copilot/.test(line)), why);
    }
  }
});

test("#175: Copilot's reviews aren't rounds: three dirty ones, the last of the head, neither exhaust the loop nor cover it", async () => {
  // The fake hands back every field of the PR, so a run that read Copilot's reviews again would see these.
  const copilotReviews = { nodes: ["one", "two", HEAD].map((oid) => ({ author: { login: COPILOT }, body: "Copilot reviewed 3 files.", commit: { oid }, comments: { totalCount: 1 } })) };
  const result = await evaluate(readyPr({ claudeReviews: claudeReviewsOf("one"), copilotReviews }));

  askedNoCopilot(result);
  assert.deepEqual(result.exhaustionPosts, [], result.logs.join("\n"));
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE, result.logs.join("\n"));
});

test("#175: Claude's three dirty rounds exhaust the loop with no Copilot note or ask, and an unreviewed head is held without asking Copilot", async () => {
  const result = await evaluate(claudeReviewed({ claudeReviews: claudeRounds("d d d"), labels: labelled(CLAUDE_LABEL) }));
  const why = result.logs.join("\n");

  askedNoCopilot(result);
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels, [], why);
  assert.equal(result.exhaustionPosts.length, 1, why);
  assert.ok(result.exhaustionPosts[0].body.includes(`To start a new loop while the PR is open, add \`${CLAUDE_LABEL}\` again.`), result.exhaustionPosts[0].body);
  assert.ok(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE) &&
    line.includes(`add ${CLAUDE_LABEL} as a login with write access to the repository, or review and merge it by hand.`)), why);
});

test("#175: a stalled armed PR no review covers gets review:claude, and Copilot isn't asked (#163's path)", async () => {
  // Build Solution too, the check the rulesets require before Claude is called in.
  const headRef = checksOn(HEAD, requiredCheck("Hook tests", { completedAt: minutesAgo(9) }), requiredCheck("Build Solution", { completedAt: minutesAgo(9) }));
  const result = await evaluate(armedPr({ claudeReviews: { nodes: [] }, headRef }));
  const why = result.logs.join("\n");

  askedNoCopilot({ ...result, logs: result.logs.filter((line) => !line.startsWith(STALL_NOTICE)) });
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]], why);
});

test("#175: a thread Copilot opened holds the merge at an exhausted loop, like a person's", async () => {
  const pr = claudeReviewed({ claudeReviews: claudeReviewsOf(dirty("r1"), dirty("r2"), dirty(HEAD)), reviewThreads: threadsBy(COPILOT) });
  const result = await evaluate(pr);
  const why = result.logs.join("\n");

  assert.equal(result.exhaustionPosts.length, 1, why);
  assert.ok(result.exhaustionPosts[0].body.includes("(holds the merge)"), result.exhaustionPosts[0].body);
  assert.deepEqual(result.merges, [], why);
  assert.ok(result.logs.some((line) => line.includes("1 unresolved review thread(s) Claude Review didn't open hold the merge")), why);
});

test("#175: an owner's add after an exhausted loop restarts it even when PR Auto-Merge took the label off before the next round", async () => {
  const pr = claudeReviewed({ claudeReviews: claudeRounds("d d d"), comments: commentsOf(exhaustionComment(MARKER_AT)) });
  const result = await evaluate(pr, [addedBy(OWNER, AFTER_ROUNDS), removedByActions("2026-01-02T00:30:05Z")]);
  const why = result.logs.join("\n");

  assert.deepEqual(result.merges, [], why);
  assert.ok(!result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), why);
  assert.deepEqual(result.addedLabels.map((params) => params.labels), [[CLAUDE_LABEL]], why);
});

test("#175: asks GraphQL for no review request and never asks Copilot for a review; #217 reads Copilot's reviews only", async () => {
  const { queries } = await evaluate(claudeReviewed());
  const query = queries.join("\n");

  assert.ok(!/reviewRequests/.test(query), query);
  const code = scriptCode();
  for (const gone of ["requestReviewsByLogin", "reviewRequests", "askCopilotOnce", "requestReviews"]) {
    assert.ok(!code.includes(gone), `the script still has ${gone}`);
  }
});

test("#175, #217: the header says Copilot's review stands in for Claude's, that the run adds review:claude itself, and that it never asks Copilot", () => {
  const header = readFileSync(WORKFLOW, "utf8").split("\n\"on\":")[0];

  assert.match(header, /Copilot's review stands in for\s+(#\s+)?Claude's/);
  assert.match(header, /final approval/);
  assert.match(header, /never asks Copilot/);
  assert.match(header, /adds review:claude itself/);
  assert.doesNotMatch(header, /ignored while Copilot|Copilot's review is requested|asks for\s+(#\s+)?Copilot's review/);
});

// ── #175: a PR marked ready gets its Claude review ──
// claude-review.yml skips drafts. A ready_for_review event runs judge-pr-event, which leaves the add of review:claude to
// the PAT's job; PR Title runs on ready_for_review too, and its completion runs merge-when-ready, which adds it.

test("#175: a PR marked ready gets review:claude: the ready_for_review event leaves the add to the PAT's job, which adds it", async () => {
  const ready = () => readyPr({ claudeReviews: { nodes: [] } });

  const event = await evaluate(ready(), [], { prEvent: true });
  patless(event);
  assert.deepEqual(event.addedLabels, [], event.logs.join("\n"));
  assert.ok(leftForPat(event.logs, `adding ${CLAUDE_LABEL}`), event.logs.join("\n"));

  const workflowRun = { name: "PR Title", head_sha: HEAD };
  const next = await evaluate(ready(), [], { workflowRun, associated: [{ number: 7, state: "open", head: { sha: HEAD } }] });
  assert.deepEqual(next.addedLabels, LABEL_FOR_CLAUDE, next.logs.join("\n"));
  assert.ok(triggerTypes().includes("ready_for_review"), triggerTypes().join(","));
});

// ── Open threads hold the merge, and review:changes shows it (decision 52a34c26) ──
// Below an exhausted loop every unresolved thread holds the merge, and PR Auto-Merge puts review:changes on the PR with
// GITHUB_TOKEN (a label that starts nothing, so #83's split needs no PAT for it), creating the label when the repo lacks
// it. It takes the label off once no thread is unresolved.

const changesAdd = [{ owner: OWNER, repo: "demo", issue_number: 7, labels: [CHANGES_LABEL] }];
const changesRemoval = [{ owner: OWNER, repo: "demo", issue_number: 7, name: CHANGES_LABEL }];

test("#175: an unresolved thread below an exhausted loop holds the merge and gets review:changes, whoever opened it", async () => {
  for (const thread of [claudeThread("claude-1"), OWNER, { login: COPILOT }]) {
    const result = await evaluate(readyPr({ reviewThreads: threadsBy(thread) }));

    assert.deepEqual(result.merges, [], JSON.stringify(thread));
    assert.deepEqual(result.changesLabelAdds, changesAdd, result.logs.join("\n"));
    assert.deepEqual(result.createdIssues, [], "no follow-up issue below an exhausted loop");
    assert.deepEqual(result.mutations, [], "nothing is resolved below an exhausted loop");
  }
});

test("#175: review:changes is added with GITHUB_TOKEN on a PR event too, and created when the repo lacks it", async () => {
  const event = await evaluate(readyPr({ reviewThreads: threadsBy(OWNER) }), [], { prEvent: true });
  patless(event);
  assert.deepEqual(event.changesLabelAdds, changesAdd, event.logs.join("\n"));

  const missing = await evaluate(readyPr({ reviewThreads: threadsBy(OWNER) }), [], { changesLabelExists: false });
  assert.equal(missing.createdLabels.length, 1, missing.logs.join("\n"));
  assert.equal(missing.createdLabels[0].name, CHANGES_LABEL);
  assert.deepEqual(missing.changesLabelAdds, changesAdd);
});

test("#175: review:changes already on is not added again, and comes off once no thread is unresolved", async () => {
  const held = await evaluate(readyPr({ reviewThreads: threadsBy(OWNER), labels: labelled(CHANGES_LABEL) }));
  assert.deepEqual(held.changesLabelAdds, []);
  assert.deepEqual(held.removedLabels, []);

  const cleared = await evaluate(readyPr({ reviewThreads: threadsBy({ login: OWNER, resolved: true }), labels: labelled(CHANGES_LABEL) }));
  assert.deepEqual(cleared.removedLabels, changesRemoval, cleared.logs.join("\n"));
  assert.equal(cleared.merges.length, 1);

  // Even a run that waits on something else takes it off.
  const waiting = await evaluate(readyPr({ claudeReviews: { nodes: [] }, labels: labelled(CHANGES_LABEL) }));
  assert.deepEqual(waiting.removedLabels, changesRemoval, waiting.logs.join("\n"));
});

// The label goes on wherever unresolved threads hold the merge, before any other wait can end the run: a head no review
// covers (whose run calls Claude in and returns), a red or BEHIND PR, and an exhausted loop's head no review covers.
test("#175: review:changes goes on a PR whose head no review covers when an unresolved thread holds it, with no update", async () => {
  for (const thread of [OWNER, claudeThread("claude-1")]) {
    for (const shape of [{}, { mergeStateStatus: "BEHIND" }]) {
      const result = await evaluate(readyPr({ claudeReviews: UNREVIEWED_HEAD, reviewThreads: threadsBy(thread), ...shape }));
      const why = `${JSON.stringify([thread, shape])}\n${result.logs.join("\n")}`;

      assert.deepEqual(result.changesLabelAdds, changesAdd, why);
      assert.deepEqual(result.updates, [], why);
      assert.deepEqual(result.merges, [], why);
    }
  }
});

test("#175: review:changes goes on a red or BEHIND PR below an exhausted loop, and on an exhausted loop's unreviewed head with a person's thread", async () => {
  const red = { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) };
  const cases = [
    { reviewThreads: threadsBy(claudeThread("claude-1")), ...red },
    { reviewThreads: threadsBy(OWNER), mergeStateStatus: "BEHIND" },
    { claudeReviews: exhaustedRounds(), reviewThreads: threadsBy(OWNER) },
    { claudeReviews: exhaustedRounds(), reviewThreads: threadsBy(OWNER), mergeStateStatus: "BEHIND" }
  ];
  for (const shape of cases) {
    const result = await evaluate(readyPr(shape));
    const why = `${JSON.stringify(shape)}\n${result.logs.join("\n")}`;

    assert.deepEqual(result.changesLabelAdds, changesAdd, why);
    assert.deepEqual(result.updates, [], why);
    assert.deepEqual(result.merges, [], why);
  }
});

test("#175: Claude's own threads at an exhausted loop put no review:changes on a PR that isn't ready to move them yet", async () => {
  const red = { mergeStateStatus: "BLOCKED", headRef: checksOn(HEAD, requiredCheck("Build Solution", { conclusion: "FAILURE" })) };
  for (const shape of [{ claudeReviews: exhaustedReviewed(), ...red }, { claudeReviews: exhaustedRounds() }]) {
    const result = await evaluate(readyPr({ reviewThreads: threadsBy(claudeThread("claude-1")), ...shape }));

    assert.deepEqual(result.changesLabelAdds, [], `${JSON.stringify(shape)}\n${result.logs.join("\n")}`);
  }
});

// ── At an exhausted loop Claude's leftover threads go to one follow-up issue ──
// The run opens one issue listing them (marked FOLLOWUP_MARKER for the PR), replies on each "Tracked in #N; resolving
// here so the PR can merge.", resolves each, and goes on to the merge. A thread Claude Review didn't open is never moved:
// it holds the merge. All with GITHUB_TOKEN (issues: write, pull-requests: write), so judge-pr-event does it too.

const followUpMarker = (pullNumber) => `<!-- pr-followup:#${pullNumber} -->`;
const trackedReply = (issue) => `Tracked in #${issue}; resolving here so the PR can merge.`;
const leftover = (overrides = {}) => readyPr({
  claudeReviews: exhaustedReviewed(),
  reviewThreads: threadsBy(
    claudeThread("claude-3", { id: "T1", path: "src/a.cs", line: 4, body: "A null check is missing.", url: "https://github.com/octo/demo/pull/7#discussion_r11" }),
    claudeThread("claude-3", { id: "T2", path: "src/b.cs", line: 9, body: "@someone this leaks.\nMore.", url: "https://github.com/octo/demo/pull/7#discussion_r12" })
  ),
  ...overrides
});
const repliesOf = ({ mutations }) => mutations.filter(({ name }) => name === "addPullRequestReviewThreadReply");
const resolvesOf = ({ mutations }) => mutations.filter(({ name }) => name === "resolveReviewThread");

test("#175: an exhausted loop's leftover Claude threads go to one follow-up issue, each is replied on and resolved, then it merges", async () => {
  const result = await evaluate(leftover({ labels: labelled("squad", "squad:kaylee") }));

  assert.equal(result.createdIssues.length, 1, result.logs.join("\n"));
  const [issue] = result.createdIssues;
  assert.ok(issue.body.includes(followUpMarker(7)), issue.body);
  assert.deepEqual(issue.labels, ["squad", "type:chore", "squad:kaylee"]);
  assert.match(issue.title, /PR #7/);
  for (const part of ["src/a.cs:4", "A null check is missing.", "https://github.com/octo/demo/pull/7#discussion_r11", "src/b.cs:9"]) {
    assert.ok(issue.body.includes(part), `${part}\n${issue.body}`);
  }
  assert.ok(!/(^|[^\u200b])@someone/.test(issue.body.replace(/@\u200b/g, "")), "a mention in a finding pings nobody");
  assert.deepEqual(repliesOf(result).map(({ variables }) => [variables.thread, variables.body]), [["T1", trackedReply(300)], ["T2", trackedReply(300)]]);
  assert.deepEqual(resolvesOf(result).map(({ variables }) => variables.thread), ["T1", "T2"]);
  assert.equal(result.merges.length, 1, result.logs.join("\n"));
  // The issue comes first, each reply before its resolve, and the merge last.
  const steps = result.order.filter((step) => step !== "exhaustion-record");
  assert.deepEqual(steps, ["issue", "addPullRequestReviewThreadReply", "resolveReviewThread", "addPullRequestReviewThreadReply", "resolveReviewThread", "merge"]);
});

test("#175: the follow-up issue gets squad and type:chore alone when the PR has no squad:<member> label", async () => {
  const result = await evaluate(leftover());

  assert.deepEqual(result.createdIssues[0].labels, ["squad", "type:chore"]);
});

test("#175: a PR event moves the threads with GITHUB_TOKEN and leaves only the merge to the PAT's job", async () => {
  const result = await evaluate(leftover(), [], { prEvent: true });

  patless(result);
  assert.equal(result.createdIssues.length, 1, result.logs.join("\n"));
  assert.equal(resolvesOf(result).length, 2);
  assert.ok(leftForPat(result.logs, "the merge"), result.logs.join("\n"));
});

test("#175: a rerun finds the PR's follow-up issue by its marker, opens no second one, and doesn't reply twice", async () => {
  const repoIssues = [
    { number: 41, body: "Another PR's.\n" + followUpMarker(70), user: { login: "github-actions[bot]" } },
    { number: 42, body: followUpMarker(7) + "\nA person's copy.", user: { login: "octo" } },
    { number: 44, body: followUpMarker(7) + "\nOpen threads.", user: { login: "github-actions[bot]" } },
    { number: 45, body: followUpMarker(7), user: { login: "github-actions[bot]" }, pull_request: {} }
  ];
  const pr = leftover({
    reviewThreads: threadsBy(
      claudeThread("claude-3", { id: "T1", replies: [{ login: ACTIONS, kind: "Bot", body: trackedReply(44) }] }),
      claudeThread("claude-3", { id: "T2" })
    )
  });
  const result = await evaluate(pr, [], { repoIssues });

  assert.deepEqual(result.createdIssues, [], result.logs.join("\n"));
  assert.deepEqual(repliesOf(result).map(({ variables }) => [variables.thread, variables.body]), [["T2", trackedReply(44)]]);
  assert.deepEqual(resolvesOf(result).map(({ variables }) => variables.thread), ["T1", "T2"]);
  // T2 wasn't listed in the issue yet: a comment on #44 lists it.
  assert.equal(result.issueComments.length, 1);
  assert.equal(result.issueComments[0].issue_number, 44);
  assert.equal(result.merges.length, 1);
});

// Several runs can judge one exhausted PR at once (workflow_run completions, the sweep, judge-pr-event). Each lists the
// issues, finds none and opens one, then replies on every thread: one issue per PR (decision ac4bb248) needs each run to
// look again after its writes.
test("#175: two runs that judge an exhausted PR at once leave one follow-up issue and one reply on each thread, and merge", { timeout: 10000 }, async () => {
  const world = sharedWorld(2);
  const runs = await Promise.all([evaluate(leftover(), [], { world }), evaluate(leftover(), [], { world })]);
  const logs = runs.flatMap(({ logs }) => logs).join("\n");

  assert.equal(runs.reduce((sum, { createdIssues }) => sum + createdIssues.length, 0), 2, "both runs listed no issue, so both opened one");
  assert.deepEqual(world.issues.filter(({ state }) => state !== "closed").map(({ number }) => number), [300], logs);
  // The run that opened #301 closes it, saying which issue the PR's threads are in.
  const closed = runs.flatMap(({ closedIssues }) => closedIssues);
  assert.deepEqual(closed.map(({ issue_number: number, state }) => [number, state]), [[301, "closed"]], logs);
  const said = runs.flatMap(({ duplicateComments }) => duplicateComments);
  assert.deepEqual(said.map(({ issue_number: number }) => number), [301]);
  assert.match(said[0].body, /^Duplicate of #300\b/);
  // Every reply names the PR's one issue, and each thread keeps one of them.
  for (const run of runs) {
    assert.deepEqual([...new Set(repliesOf(run).map(({ variables }) => variables.body))], [trackedReply(300)], logs);
  }
  assert.deepEqual(Object.fromEntries(Object.entries(world.replies).map(([thread, replies]) => [thread, replies.map(({ body }) => body)])), {
    T1: [trackedReply(300)],
    T2: [trackedReply(300)]
  });
  for (const run of runs) {
    assert.equal(run.merges.length, 1, run.logs.join("\n"));
  }
});

// One issue per PR with every leftover thread listed (decision ac4bb248). A thread is listed when its link is in the
// issue's body or in one of github-actions' comments on it, so a retry after a failed reply (no "Tracked in" reply yet)
// adds only the threads the issue lacks, and a person's comment that names a link lists nothing.
const T1_URL = "https://github.com/octo/demo/pull/7#discussion_r11";
const T2_URL = "https://github.com/octo/demo/pull/7#discussion_r12";
const listing = (url) => `- [ ] \`src/x.cs:1\`: A finding. (${url})`;
const issue44 = (body, comments = []) => [{ number: 44, body: `${followUpMarker(7)}\nOpen threads.\n${body}`, user: { login: "github-actions[bot]" }, comments }];
const BOT_USER = { login: "github-actions[bot]" };

test("#175: a retry after a failed reply adds to the follow-up issue only the threads it doesn't list yet", async () => {
  const cases = {
    "both in the body": [issue44(`${listing(T1_URL)}\n${listing(T2_URL)}`), []],
    "one in the body, one in the bot's comment": [issue44(listing(T1_URL), [{ body: `More.\n${listing(T2_URL)}`, user: BOT_USER }]), []],
    "one in the body only": [issue44(listing(T1_URL)), [T2_URL]],
    "one in the body, one in a person's comment": [issue44(listing(T1_URL), [{ body: listing(T2_URL), user: { login: OWNER } }]), [T2_URL]],
    "none listed": [issue44(""), [T1_URL, T2_URL]]
  };
  for (const [name, [repoIssues, added]] of Object.entries(cases)) {
    const result = await evaluate(leftover(), [], { repoIssues });
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.deepEqual(result.createdIssues, [], why);
    const bodies = result.issueComments.map(({ body }) => body).join("\n");
    assert.equal(result.issueComments.length, added.length > 0 ? 1 : 0, why);
    for (const url of [T1_URL, T2_URL]) {
      assert.equal(bodies.includes(`(${url})`), added.includes(url), `${name}: ${url}\n${bodies}`);
    }
    assert.deepEqual(repliesOf(result).map(({ variables }) => variables.body), [trackedReply(44), trackedReply(44)], why);
    assert.equal(result.merges.length, 1, why);
  }
});

// Two runs can judge one PR from different snapshots: one sees T1, the other T1 and T2. Whichever issue survives, it
// lists both before the other is closed, so no thread is resolved with a link to an issue that doesn't list it.
test("#175: runs that see different threads leave one follow-up issue listing every thread either saw", { timeout: 10000 }, async () => {
  const one = () => leftover({ reviewThreads: threadsBy(claudeThread("claude-3", { id: "T1", path: "src/a.cs", line: 4, url: T1_URL })) });
  for (const order of [[one, leftover], [leftover, one]]) {
    // Both list the issues before either opens one, and both reach T1's reply; only one sees T2.
    const world = sharedWorld(2, ["create", "reply:T1"]);
    const runs = await Promise.all(order.map((pr) => evaluate(pr(), [], { world })));
    const logs = runs.flatMap(({ logs }) => logs).join("\n");

    const open = world.issues.filter(({ state }) => state !== "closed");
    assert.equal(open.length, 1, logs);
    const [survivor] = open;
    const text = [survivor.body, ...(world.issueComments[survivor.number] ?? []).map(({ body }) => body)].join("\n");
    for (const url of [T1_URL, T2_URL]) {
      assert.ok(text.includes(`(${url})`), `#${survivor.number} lacks ${url}\n${text}`);
      assert.equal(text.split(`(${url})`).length - 1, 1, `#${survivor.number} lists ${url} once\n${text}`);
    }
    for (const replies of Object.values(world.replies)) {
      assert.deepEqual([...new Set(replies.map(({ body }) => body))], [trackedReply(survivor.number)], logs);
    }
  }
});

test("#175: a thread Claude Review didn't open is never moved: it holds the exhausted loop's merge and gets review:changes", async () => {
  const pr = leftover({
    reviewThreads: threadsBy(claudeThread("claude-3", { id: "T1" }), { login: OWNER, id: "P1" }, { login: COPILOT, id: "C1" })
  });
  const result = await evaluate(pr);

  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.equal(result.createdIssues.length, 1);
  assert.deepEqual(resolvesOf(result).map(({ variables }) => variables.thread), ["T1"]);
  assert.deepEqual(repliesOf(result).map(({ variables }) => variables.thread), ["T1"]);
  assert.equal(result.createdIssues[0].body.match(/^- \[ \] /gm)?.length, 1, "only Claude's thread is listed: " + result.createdIssues[0].body);
  assert.deepEqual(result.changesLabelAdds, changesAdd, result.logs.join("\n"));
});

test("#175: a failed issue, reply or resolve holds the merge, and a failed issue moves no thread", async () => {
  const noIssue = await evaluate(leftover(), [], { issueCreateError: Object.assign(new Error("boom"), { status: 500 }) });
  assert.deepEqual(noIssue.merges, []);
  assert.deepEqual(noIssue.mutations, []);
  assert.ok(noIssue.logs.some((line) => line.startsWith("warning: ") && line.includes("PR #7")), noIssue.logs.join("\n"));

  for (const name of ["addPullRequestReviewThreadReply", "resolveReviewThread"]) {
    const failed = await evaluate(leftover(), [], { mutationErrors: { [name]: new Error("boom") } });
    assert.deepEqual(failed.merges, [], name);
  }
});

test("#175: a resolved Claude thread whose reply names its follow-up issue is no unreplied thread", async () => {
  const pr = readyPr({
    reviewThreads: threadsBy(claudeThread("claude-1", { resolved: true, replies: [{ login: ACTIONS, kind: "Bot", body: trackedReply(44) }] }))
  });
  const { logs } = await evaluate(pr);

  assert.deepEqual(unrepliedNotices(logs), [], logs.join("\n"));
});

// Only the workflow's own reply (github-actions, a Bot) tracks a thread: anyone who can comment could write the
// same text, which would make the run skip its reply, leave the thread out of the issue and resolve it unrecorded.
const forgers = {
  "a person": { login: OWNER, kind: "User" },
  "another app": { login: "some-app", kind: "Bot" },
  "a user account named like the bot": { login: ACTIONS, kind: "User" }
};

test("#175: a 'Tracked in' reply by anyone but the workflow's bot doesn't track a thread: the run still replies and lists it", async () => {
  const repoIssues = [{ number: 44, body: followUpMarker(7) + "\nOpen threads.", user: { login: "github-actions[bot]" } }];
  for (const [name, forger] of Object.entries(forgers)) {
    const pr = leftover({
      reviewThreads: threadsBy(
        claudeThread("claude-3", { id: "T1", replies: [{ ...forger, body: trackedReply(44) }] }),
        claudeThread("claude-3", { id: "T2", replies: [{ login: ACTIONS, kind: "Bot", body: trackedReply(44) }] })
      )
    });
    const result = await evaluate(pr, [], { repoIssues });
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.deepEqual(repliesOf(result).map(({ variables }) => [variables.thread, variables.body]), [["T1", trackedReply(44)]], why);
    assert.deepEqual(resolvesOf(result).map(({ variables }) => variables.thread), ["T1", "T2"], why);
    // T1 isn't in #44 yet: a comment on #44 lists it, and only it.
    assert.equal(result.issueComments.length, 1, why);
    assert.equal(result.issueComments[0].issue_number, 44, why);
    assert.equal(result.issueComments[0].body.match(/^- \[ \] /gm)?.length, 1, result.issueComments[0].body);
  }
});

test("#175: a forged 'Tracked in' reply in a thread's last comments doesn't track it", async () => {
  const repoIssues = [{ number: 44, body: followUpMarker(7) + "\nOpen threads.", user: { login: "github-actions[bot]" } }];
  for (const [name, forger] of Object.entries(forgers)) {
    const threads = threadsBy(claudeThread("claude-3", { id: "T1" }));
    threads.nodes[0].lastComments = { nodes: [{ body: trackedReply(44), author: { login: forger.login, __typename: forger.kind } }] };
    const result = await evaluate(leftover({ reviewThreads: threads }), [], { repoIssues });

    assert.deepEqual(repliesOf(result).map(({ variables }) => variables.thread), ["T1"], `${name}\n${result.logs.join("\n")}`);
  }
  // The bot's own reply there does.
  const threads = threadsBy(claudeThread("claude-3", { id: "T1" }));
  threads.nodes[0].lastComments = { nodes: [{ body: trackedReply(44), author: { login: ACTIONS, __typename: "Bot" } }] };
  const own = await evaluate(leftover({ reviewThreads: threads }), [], { repoIssues });
  assert.deepEqual(repliesOf(own), [], own.logs.join("\n"));
});

// The fake client answers with an author whatever the query asks, so the queries' selections are pinned here.
test("#175: the thread reads that find a 'Tracked in' reply ask for each comment's author and its type", () => {
  const script = inlineScript().replace(/\s+/g, " ");
  assert.match(script, /lastComments: comments\(last: 5\) \{ nodes \{ body author \{ login __typename \} \} \}/);
  assert.match(script, /comments\(last: 100\) \{ nodes \{ id body author \{ login __typename \} \} \}/);
});

test("#175: a forged 'Tracked in' reply ahead of the run's own doesn't make it delete its reply", async () => {
  for (const [name, forger] of Object.entries(forgers)) {
    const world = sharedWorld(1);
    world.replies.T1 = [{ id: "forged", body: trackedReply(300), author: { login: forger.login, __typename: forger.kind } }];
    const result = await evaluate(leftover({ reviewThreads: threadsBy(claudeThread("claude-3", { id: "T1" })) }), [], { world });
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.equal(repliesOf(result).length, 1, why);
    assert.deepEqual(result.mutations.filter(({ name: mutation }) => mutation === "deletePullRequestReviewComment"), [], why);
    assert.ok(world.replies.T1.some(({ id, author }) => id !== "forged" && author.login === ACTIONS), why);
  }
});

// The comment above followUpIssue says how the issue is found, and the code finds it by its marker alone.
test("#175: followUpIssue's comment says the issue is found by its marker alone, the lowest-numbered first", () => {
  const lines = inlineScript().split("\n");
  const at = lines.findIndex((line) => line.startsWith("async function followUpIssue("));
  assert.notEqual(at, -1);
  let start = at;
  while (start > 0 && lines[start - 1].startsWith("//")) start--;
  const doc = lines.slice(start, at).map((line) => line.replace(/^\/\/\s?/, "")).join(" ");

  assert.doesNotMatch(doc, /reply already names/);
  assert.match(doc, /marker/);
  assert.match(doc, /lowest/);
});

test("#175: both judging jobs may write issues (the follow-up issue and review:changes) and never convert a PR to draft", () => {
  for (const job of ["judge-pr-event", "merge-when-ready"]) {
    assert.ok(jobLines(job).some((line) => /^ {6}issues: write$/.test(line)), job);
  }
  assert.doesNotMatch(scriptCode(), /convertPullRequestToDraft/);
});

// ── #176 (Claude's review of df6b2de): a stale run's add of review:claude restarts no exhausted loop ──
// The PAT's actor is the owner, whose add of review:claude restarts an exhausted loop. A run holding a snapshot from
// before Claude's last dirty round sees the loop short of exhaustion and the head unreviewed; if another run has
// exhausted the loop since, its add would restart it with no person acting. So callInClaude reads the PR again just
// before the add, and makes it only when the fresh read still calls for it.

test("#176: a stale run reads the PR again before adding review:claude, and adds none once another run exhausted the loop", async () => {
  // Two dirty rounds, the head unreviewed: then a third dirty round lands and the loop is exhausted.
  const stale = readyPr({ claudeReviews: claudeRounds("d d") });
  const fresh = readyPr({ claudeReviews: claudeRounds("d d d") });
  const result = await evaluate([stale, stale, fresh]);
  const why = result.logs.join("\n");

  assert.deepEqual(result.addedLabels, [], why);
  // Exhaustion is named, though three paid reviews reach the cap too.
  assert.ok(result.logs.includes("Not adding review:claude to PR #7: a fresh read shows its review loop exhausted."), why);
});

test("#176: the re-read before the add skips it when the label is on by now, a review covers the head, the head moved, or the loop is capped", async () => {
  // One dirty round, the head unreviewed, so a review of the head since leaves the loop short of the cap.
  const stale = readyPr({ claudeReviews: claudeRounds("d") });
  const cases = {
    [`${CLAUDE_LABEL} is on`]: readyPr({ claudeReviews: claudeRounds("d"), labels: labelled(CLAUDE_LABEL) }),
    [`a review of ${HEAD}`]: readyPr({ claudeReviews: claudeReviewsOf(...roundEntries("d"), { oid: HEAD, threads: 0, at: "2026-01-02T00:09:00Z" }) }),
    "its head moved": readyPr({ claudeReviews: claudeRounds("d"), headRefOid: "moved" }),
    // A clean round breaks the dirty run, so three paid reviews reach the cap with the loop not exhausted.
    "Claude's review cap reached": readyPr({ claudeReviews: claudeRounds("d c d") })
  };
  for (const [reason, fresh] of Object.entries(cases)) {
    const result = await evaluate([stale, stale, fresh]);
    const why = `${reason}\n${result.logs.join("\n")}`;

    assert.deepEqual(result.addedLabels, [], why);
    assert.ok(result.logs.includes(`Not adding review:claude to PR #7: a fresh read shows ${reason}.`), why);
  }
});

test("#176: a fresh read that still calls for Claude gets the add, and a failed re-read makes none", async () => {
  const stale = readyPr({ claudeReviews: claudeRounds("d d") });
  const same = await evaluate([stale, stale, stale]);
  assert.deepEqual(same.addedLabels, LABEL_FOR_CLAUDE, same.logs.join("\n"));

  const failed = await evaluate(stale, [], { byNumber: { 7: [stale, stale, new Error("Server error")] } });
  assert.deepEqual(failed.addedLabels, [], failed.logs.join("\n"));
  assert.ok(failed.logs.some((line) => line.startsWith("warning: ") && line.includes("review:claude")), failed.logs.join("\n"));
});

// ── #176 (Claude's review of df6b2de): a refusal to turn off auto-merge that's already off fails nothing ──
// Two runs can both turn a person's auto-merge off; the second may be refused. On a refusal the run reads the PR again,
// and fails only when auto-merge is still on: a red check on the head that outlives a harmless refusal would hold the
// PR (it leaves it UNSTABLE).

test("#176: a refused turn-off of auto-merge another run already turned off fails no run, in disarm-auto-merge, merge-when-ready or a sweep", async () => {
  const mutationErrors = { [DISABLE_AUTO_MERGE.name]: new Error("Auto-merge is not enabled") };
  const headRef = checksOn(HEAD, requiredCheck("Build Solution", { completedAt: "2026-01-01T00:00:00Z" }));
  const armed = personArmed({ headRef });
  const off = personArmed({ headRef, autoMergeRequest: null });
  const runs = [
    ...DISARM_ACTIONS.map((action) => [action, () => onDisarmEvent(action, [armed, off], { mutationErrors })]),
    ["workflow_run", () => evaluate([armed, armed, off], [], { mutationErrors })],
    ["sweep", () => evaluate([armed, armed, off], [], { push: true, mutationErrors })]
  ];
  for (const [name, go] of runs) {
    const result = await go();
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
    assert.ok(!result.logs.some((line) => line.startsWith("failed: ")), why);
    assert.ok(result.logs.some((line) => line.includes("auto-merge is off by now")), why);
    assert.deepEqual(result.disarmPosts, [], why);
    assert.deepEqual(result.merges, [], why);
  }
});

test("#176: a refused turn-off still fails the run when the re-read can't be made", async () => {
  const mutationErrors = { [DISABLE_AUTO_MERGE.name]: new Error("Resource not accessible by integration") };
  for (const action of DISARM_ACTIONS) {
    const result = await onDisarmEvent(action, personArmed(), { mutationErrors, byNumber: { 7: [personArmed(), new Error("Server error")] } });

    assert.ok(result.logs.some((line) => line.startsWith("failed: ") && line.includes("Couldn't turn off PR #7's auto-merge")), result.logs.join("\n"));
  }
});

// ── #176 (Claude's second review): the follow-up issue is reopened for new threads, and its marker can't be forged ──

test("#176: new threads listed on a closed follow-up issue reopen it; a closed one with nothing new stays closed", async () => {
  const closed = [{ number: 44, state: "closed", body: followUpMarker(7) + "\nOpen threads.", user: { login: "github-actions[bot]" } }];
  const result = await evaluate(leftover(), [], { repoIssues: closed });
  const why = result.logs.join("\n");

  assert.deepEqual(result.createdIssues, [], why);
  assert.deepEqual(result.closedIssues.map(({ issue_number: number, state }) => [number, state]), [[44, "open"]], why);
  assert.ok(result.order.indexOf("issue-close") < result.order.indexOf("issue-comment"), "reopened before the threads are listed");
  assert.equal(result.merges.length, 1, why);

  // Both threads already listed in its body: nothing new, so it stays closed.
  const listed = [{ ...closed[0], body: `${closed[0].body}\n${listing(T1_URL)}\n${listing(T2_URL)}` }];
  const again = await evaluate(leftover(), [], { repoIssues: listed });
  assert.deepEqual(again.closedIssues, [], again.logs.join("\n"));
});

test("#176: a finding can't forge another PR's follow-up marker: bullets escape < and >, and the marker counts only on the first line", async () => {
  const forged = leftover({
    reviewThreads: threadsBy(claudeThread("claude-3", { id: "T1", path: "src/<a>.cs", body: "Fix it. <!-- pr-followup:#8 --> <b>x</b>" }))
  });
  const result = await evaluate(forged);
  const [issue] = result.createdIssues;

  assert.ok(issue, result.logs.join("\n"));
  assert.ok(!issue.body.includes(followUpMarker(8)), issue.body);
  assert.ok(!/<b>/.test(issue.body), issue.body);
  assert.ok(issue.body.includes("&lt;!-- pr-followup:#8 --&gt;"), issue.body);
  // The path's < > sit in a code span, which renders no tag, so they stay as they are (#182).
  assert.ok(issue.body.includes("- [ ] `src/<a>.cs:12`: "), issue.body);

  // An issue carrying PR #7's marker below its first line is no follow-up issue of PR #7's.
  const repoIssues = [{ number: 40, body: "Issue of PR #8.\n- [ ] finding " + followUpMarker(7), user: { login: "github-actions[bot]" } }];
  const other = await evaluate(leftover(), [], { repoIssues });
  assert.equal(other.createdIssues.length, 1, other.logs.join("\n"));
  assert.ok(repliesOf(other).every(({ variables }) => !variables.body.includes("#40")), other.logs.join("\n"));
});

// ── #176 (Claude's second review): a PR this workflow doesn't merge gets none of the thread rules' writes ──
// judge-pr-event holds issues: write and runs on fork PRs' pull_request_target events, so a fork's Claude threads (text
// shaped by an untrusted diff) must never reach a repo issue, and no thread of a draft, closed, other-base or conflicting
// PR is replied on or resolved, nor does it get review:changes.

test("#176: a fork, draft, closed, other-base or conflicting PR gets no follow-up issue, reply, resolve or review:changes", async () => {
  const cases = {
    fork: { isCrossRepository: true },
    draft: { isDraft: true },
    closed: { state: "CLOSED" },
    "base not main": { baseRefName: "release" },
    conflicting: { mergeable: "CONFLICTING", mergeStateStatus: "DIRTY" }
  };
  for (const [name, overrides] of Object.entries(cases)) {
    for (const prEvent of [true, false]) {
      // An exhausted loop with Claude's threads left, plus one below it with a person's thread.
      for (const pr of [leftover(overrides), readyPr({ reviewThreads: threadsBy(OWNER), ...overrides })]) {
        const result = await evaluate(pr, [], { prEvent });
        const why = `${name} ${prEvent ? "PR event" : "workflow_run"}\n${result.logs.join("\n")}`;

        assert.deepEqual(result.createdIssues, [], why);
        assert.deepEqual(repliesOf(result), [], why);
        assert.deepEqual(resolvesOf(result), [], why);
        assert.deepEqual(result.mutations, [], why);
        assert.deepEqual(result.merges, [], why);
        if (name !== "conflicting") {
          assert.deepEqual(result.changesLabelAdds, [], why);
        }
      }
    }
  }
});

// ── #182: #176's follow-ups ──
// The comment text of a block of workflow lines, its `#` prefixes taken off and its lines joined by spaces.
const commentText = (lines) => lines.filter((line) => /^\s*#/.test(line)).map((line) => line.replace(/^\s*#\s?/, "")).join(" ").replace(/\s+/g, " ");

// #217 (Q62 a, superseding #182's Claude-only premise): Copilot's review of the head stands in for Claude Review's, so
// it can be the last thing a PR waits on too.
test("#182, #217: PR Review Submitted's header names a person's review and Copilot's as the last blocker", () => {
  const lines = readFileSync(new URL("../../workflows/pr-review-submitted.yml", import.meta.url), "utf8").split("\n");
  const header = commentText(lines.slice(0, lines.findIndex((line) => line.startsWith('"on":'))));

  assert.match(header, /A person's review, or Copilot code review's \(which stands in for Claude Review's on the head it reviewed, #217\), can be the last thing a PR waits on/);
});

test("#182: on auto_merge_enabled, a PR read as unarmed is read once more after a delay, and its auto-merge turned off", async () => {
  const unarmed = readyPr({ claudeReviews: claudeReviewsOf() });
  // A delay no other wait uses, recorded by a setTimeout stub that fires at once: the one wait is
  // MERGE_STATE_RETRY_MS long and comes after the first read and before the second, without the suite sleeping.
  const timed = (snapshots, action = "auto_merge_enabled") => {
    const waits = [];
    return onDisarmEvent(action, snapshots, { mergeStateRetryMs: "1234", waits }).then((result) => ({ ...result, waits }));
  };
  const late = await timed([unarmed, personArmed()]);
  assert.equal(late.queries.length, 2, late.logs.join("\n"));
  assert.deepEqual(late.waits, [{ ms: 1234, readsBefore: 1 }], late.logs.join("\n"));
  assert.deepEqual(disarms(late), [DISABLE_AUTO_MERGE], late.logs.join("\n"));
  assert.equal(late.disarmPosts.length, 1, late.logs.join("\n"));

  // Still unarmed on the second read: left alone, with no third read and no second wait.
  const off = await timed([unarmed, unarmed, personArmed()]);
  assert.equal(off.queries.length, 2, off.logs.join("\n"));
  assert.deepEqual(off.waits, [{ ms: 1234, readsBefore: 1 }], off.logs.join("\n"));
  assert.deepEqual(disarms(off), [], off.logs.join("\n"));

  // synchronize on an unarmed PR is the usual push: no wait and no re-read.
  const pushed = await timed([unarmed, personArmed()], "synchronize");
  assert.equal(pushed.queries.length, 1, pushed.logs.join("\n"));
  assert.deepEqual(pushed.waits, [], pushed.logs.join("\n"));
  assert.deepEqual(disarms(pushed), [], pushed.logs.join("\n"));
});

test("#182: pr-automerge.yml's header says GitHub itself holds an armed PR's native merge on a person's thread added after arming", () => {
  const lines = workflowLines();
  const header = commentText(lines.slice(0, lines.findIndex((line) => line.startsWith('"on":'))));

  assert.match(header, /Require conversation resolution before merging/);
  assert.match(header, /a person's (inline )?thread added after (it is armed|arming)[^.]*GitHub itself/i);
  assert.ok(!/next run[^.]*races/i.test(header), header);
});

test("#182: a follow-up bullet's path keeps its characters in the code span, with backticks replaced and no mention", async () => {
  const odd = leftover({
    reviewThreads: threadsBy(claudeThread("claude-3", { id: "T1", path: "src/a`b&<c>@someone.cs", line: 4, body: "Fix it.", url: T1_URL }))
  });
  const result = await evaluate(odd);
  const [issue] = result.createdIssues;

  assert.ok(issue, result.logs.join("\n"));
  const bullet = issue.body.split("\n").find((line) => line.startsWith("- [ ] "));
  assert.equal(bullet, `- [ ] \`src/a'b&<c>@​someone.cs:4\`: Fix it. (${T1_URL})`);
});

test("#182: a thread counts as listed only from the bot's own bullet line ending in its link, not a link in a finding", async () => {
  // T1's bullet quotes T2's link in its finding; T2 has no bullet of its own.
  const repoIssues = issue44(`- [ ] \`src/x.cs:1\`: Same as (${T2_URL}) above. (${T1_URL})\nSee (${T2_URL})`);
  const result = await evaluate(leftover(), [], { repoIssues });
  const why = result.logs.join("\n");

  assert.deepEqual(result.createdIssues, [], why);
  assert.equal(result.issueComments.length, 1, why);
  assert.ok(result.issueComments[0].body.split("\n").some((line) => line.startsWith("- [ ] ") && line.endsWith(`(${T2_URL})`)), result.issueComments[0].body);
  assert.ok(!result.issueComments[0].body.includes(`(${T1_URL})`), result.issueComments[0].body);
});

test("#182: a bullet the owner ticked (- [x] or - [X]) still lists its thread, so a closed follow-up issue isn't reopened", async () => {
  const ticked = (mark, url) => listing(url).replace("- [ ] ", `- [${mark}] `);
  for (const mark of ["x", "X"]) {
    const cases = {
      "both ticked in the body": [ticked(mark, T1_URL), ticked(mark, T2_URL)].join("\n"),
      "one ticked in the body, one in the bot's comment": [ticked(mark, T1_URL), [{ body: `More.\n${ticked(mark, T2_URL)}`, user: BOT_USER }]]
    };
    for (const [name, value] of Object.entries(cases)) {
      const [body, comments] = Array.isArray(value) ? value : [value, []];
      const [issue] = issue44(body, comments);
      const result = await evaluate(leftover(), [], { repoIssues: [{ ...issue, state: "closed" }] });
      const why = `${mark}: ${name}\n${result.logs.join("\n")}`;

      assert.deepEqual(result.createdIssues, [], why);
      assert.deepEqual(result.issueComments, [], why);
      assert.deepEqual(result.closedIssues, [], why);
      assert.deepEqual(repliesOf(result).map(({ variables }) => variables.body), [trackedReply(44), trackedReply(44)], why);
      assert.equal(result.merges.length, 1, why);
    }

    // River's rules still hold for a ticked bullet: a person's comment, a bullet not at the line start, or a link
    // quoted in another bullet's finding lists nothing, so T2 is listed again and the closed issue reopened.
    const notListed = {
      "a person's comment": [ticked(mark, T1_URL), [{ body: ticked(mark, T2_URL), user: { login: OWNER } }]],
      "not at the line start": [`${ticked(mark, T1_URL)}\n  ${ticked(mark, T2_URL)}`, []],
      "quoted in a finding": [`- [${mark}] \`src/x.cs:1\`: Same as (${T2_URL}) above. (${T1_URL})`, []]
    };
    for (const [name, [body, comments]] of Object.entries(notListed)) {
      const [issue] = issue44(body, comments);
      const result = await evaluate(leftover(), [], { repoIssues: [{ ...issue, state: "closed" }] });
      const why = `${mark}: ${name}\n${result.logs.join("\n")}`;

      assert.equal(result.issueComments.length, 1, why);
      assert.ok(result.issueComments[0].body.includes(`(${T2_URL})`), why);
      assert.ok(!result.issueComments[0].body.includes(`(${T1_URL})`), why);
      assert.deepEqual(result.closedIssues.map(({ issue_number: number, state }) => [number, state]), [[44, "open"]], why);
    }
  }
});

test("#182: judge-pr-event's comment says it holds issues: write on pull_request_target and that a fork's PR returns early, pinned by a test", () => {
  const lines = workflowLines();
  const at = lines.indexOf("  judge-pr-event:");
  let start = at;
  while (start > 0 && lines[start - 1].trim() !== "") start--;
  const end = lines.findIndex((line, index) => index > at && line.startsWith("    permissions:"));
  const comment = commentText(lines.slice(start, end));
  const pin = "#176: a fork, draft, closed, other-base or conflicting PR gets no follow-up issue, reply, resolve or review:changes";

  assert.match(comment, /issues: write on pull_request_target/, comment);
  assert.match(comment, /a fork's PR[^.]*returns? (early|before)/i, comment);
  assert.ok(comment.includes(pin), comment);
  assert.ok(readFileSync(new URL(import.meta.url), "utf8").includes(`test("${pin}"`), "the pinning test exists");
});

// ── #217: Copilot's review stands in for Claude's, and the team's final approval gates the merge ──
// Decision Q61 a: a PR whose current head Copilot reviewed gets no Claude review. Decision Q62 a: its Copilot threads are
// handled as Claude's findings (fixed, replied to and resolved, or left for the owner), and an unresolved one holds the
// merge. A review counts when Copilot's bot submitted it (GraphQL type Bot, login COPILOT) of the head, and its body
// starts with Copilot's overview marker, so a quota or failure note, which has no marker, leaves Claude as the fallback. Decision Q54 a: the PR merges only once every Final row of its
// Review rounds record approves, the last one a commit that covers the head.

const CCR_MARKER = "<!-- ccr-overview-v2 -->";
const COPILOT_BOT = { __typename: "Bot", login: COPILOT };
const COPILOT_QUOTA_NOTE = "Copilot was unable to review this pull request because the user who requested the review has reached their quota limit.";
// Copilot's review of a commit, as the query's copilotReviews alias reads it.
const copilotReview = (oid, extra = {}) => ({
  author: COPILOT_BOT,
  body: `${CCR_MARKER}\n\n## Pull request overview\n\nCopilot reviewed 3 out of 3 changed files.`,
  commit: { oid },
  ...extra
});
// A ready, approved PR that only Copilot reviewed, at the head unless a test says otherwise.
const copilotOnly = (overrides = {}) =>
  readyPr({ claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] }, ...overrides });
const NO_APPROVAL = `Waiting on PR #7: the team's final approval of ${HEAD} isn't recorded`;

test("#217: the query reads Copilot's reviews by its bot login, with author, body and commit, and the PR's body", async () => {
  const { queries } = await evaluate(readyPr());
  const query = queries.join("\n");

  assert.match(query, /copilotReviews:\s*reviews\(last:\s*100,\s*author:\s*"copilot-pull-request-reviewer\[bot\]"\)\s*\{\s*nodes\s*\{\s*author\s*\{\s*__typename\s+login\s*\}\s*body\s+commit\s*\{\s*oid\s*\}/, query);
  assert.match(query, /\n\s*body\n\s*state\n/, query);
});

test("#217: merges a PR only Copilot reviewed, once it's approved and no thread is open, and adds no review:claude", async () => {
  const result = await evaluate(copilotOnly());
  const why = result.logs.join("\n");

  assert.deepEqual(result.merges, [{ owner: OWNER, repo: "demo", pull_number: 7, sha: HEAD, merge_method: "squash" }], why);
  assert.deepEqual(result.addedLabels, [], why);
});

test("#217: waits on an unresolved Copilot thread, resolved Copilot threads merge, and review:changes goes on for an open one", async () => {
  const open = await evaluate(copilotOnly({ reviewThreads: threadsBy(COPILOT) }));
  const why = open.logs.join("\n");

  assert.deepEqual(open.merges, [], why);
  assert.deepEqual(open.addedLabels, [], why);
  assert.ok(open.changesLabelAdds.length > 0, why);
  assert.ok(open.logs.some((line) => line.includes("1 unresolved review thread(s)")), why);

  const resolved = await evaluate(copilotOnly({ reviewThreads: threadsBy({ login: COPILOT, resolved: true, replies: ["octo"] }) }));
  assert.equal(resolved.merges.length, 1, resolved.logs.join("\n"));
});

test("#217: Claude is still called in when Copilot's review is a quota note, a user's lookalike, of an older head, or missing", async () => {
  const cases = {
    "no Copilot review": copilotOnly({ copilotReviews: { nodes: [] } }),
    "Copilot's quota note": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { body: COPILOT_QUOTA_NOTE })] } }),
    "a body with the marker later on": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { body: `Note.\n${CCR_MARKER}` })] } }),
    "a user named like Copilot": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { author: { __typename: "User", login: COPILOT } })] } }),
    "another bot": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { author: { __typename: "Bot", login: "other-reviewer" } })] } }),
    "no author": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { author: null })] } }),
    // Decision Q61 a: only a review of the current head skips Claude, as claude-review.yml's copilot step reads it.
    "a review of an older head": copilotOnly({ copilotReviews: { nodes: [copilotReview("one")] } }),
    "a review with no commit (one force-pushed away)": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { commit: null })] } }),
    "a review with no commit field": copilotOnly({ copilotReviews: { nodes: [copilotReview(HEAD, { commit: undefined })] } })
  };
  for (const [name, pr] of Object.entries(cases)) {
    const result = await evaluate(pr);
    const why = `${name}\n${result.logs.join("\n")}`;

    assert.deepEqual(result.merges, [], why);
    assert.deepEqual(result.addedLabels, LABEL_FOR_CLAUDE, why);
  }
});

test("#217: the re-read before the add skips it once Copilot's review is in", async () => {
  const stale = readyPr({ claudeReviews: claudeRounds("d") });
  const fresh = readyPr({ claudeReviews: claudeRounds("d"), copilotReviews: { nodes: [copilotReview(HEAD)] } });
  const result = await evaluate([stale, stale, fresh]);
  const why = result.logs.join("\n");

  assert.deepEqual(result.addedLabels, [], why);
  assert.ok(result.logs.includes("Not adding review:claude to PR #7: a fresh read shows Copilot's review."), why);
});

test("#217: Q54 a: doesn't merge an AI-reviewed ready PR whose final approval is missing, and merges once it's present", async () => {
  const missing = {
    "no description": { body: null },
    "an empty description": { body: "" },
    "no Review rounds section": { body: "## Why\n\nA fix.\n\nCloses #1\n" },
    "None yet.": { body: "## Review rounds\n\nNone yet.\n" },
    "no Final row": { body: finalApproval(HEAD).replace(/\| Final \|.*\n/, "") },
    "a pending Final row": { body: finalApproval(HEAD, { reReview: "pending" }) },
    "a rejected Final row": { body: finalApproval(HEAD, { reReview: `Rejected at ${HEAD}: F2 is open` }) },
    "a Final row of n/a": { body: finalApproval(HEAD, { reReview: "n/a" }) },
    "a Final row approving a commit that isn't the head": { body: finalApproval("1234567") },
    "an approval too short to be a SHA": { body: finalApproval(HEAD.slice(0, 6)) },
    "an uppercase SHA": { body: finalApproval(HEAD.toUpperCase()) },
    "an approval with text after the SHA": { body: finalApproval(HEAD, { reReview: `Approved at ${HEAD} by me` }) },
    "a later Final row that rejects": { body: finalApproval(HEAD).replace("Closes #1", "").replace(/(\| Final \|.*\n)/, `$1| Final | River | F3 | none | Rejected at ${HEAD} |\n`) },
    "a clean Final row whose Re-review is pending": { body: finalApproval(HEAD, { finding: `Approved at ${HEAD}`, fix: "none", reReview: "pending" }) },
    "a clean Final row with a fix commit": { body: finalApproval(HEAD, { finding: `Approved at ${HEAD}`, fix: "1a2b3c4", reReview: "n/a" }) },
    "a clean Final row with other text after the SHA": { body: cleanFinalApproval(HEAD, `Approved at ${HEAD} but F4 is open`) },
    "a clean Final row approving a commit that isn't the head": { body: cleanFinalApproval("1234567") },
    "a REJECT Finding with nothing re-reviewed": { body: finalApproval(HEAD, { finding: `REJECT at ${HEAD}: F2`, fix: "none", reReview: "n/a" }) },
    "an earlier Final row still pending": { body: finalApproval(HEAD).replace(/(\| 1 \| Simon .*\n)/, `$1| Final | Mal | F3: a gap | 3c4d5e6 | pending |\n`) },
    "a Final row in a code fence": { body: "## Review rounds\n\n```\n| Round | Reviewer | Finding | Fix commit | Re-review |\n| --- | --- | --- | --- | --- |\n" + `| Final | River | none | none | Approved at ${HEAD} |\n` + "```\n" },
    "a Final row under another heading": { body: "## Notes\n\n| Round | Reviewer | Finding | Fix commit | Re-review |\n| --- | --- | --- | --- | --- |\n" + `| Final | River | none | none | Approved at ${HEAD} |\n` }
  };
  for (const reviewed of [{}, { claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }]) {
    for (const [name, overrides] of Object.entries(missing)) {
      const result = await evaluate(readyPr({ ...reviewed, ...overrides }));
      const why = `${name}\n${result.logs.join("\n")}`;

      assert.deepEqual(result.merges, [], why);
      assert.deepEqual(result.addedLabels, [], why);
      assert.ok(result.logs.some((line) => line.startsWith(NO_APPROVAL)), why);
    }
    const approved = await evaluate(readyPr({ ...reviewed }));
    assert.equal(approved.merges.length, 1, approved.logs.join("\n"));
  }
});

test("#217: an approval in backticks, a CRLF description, a short SHA of a full head, and a full SHA all count", async () => {
  const full = HEAD + "0".repeat(33);
  const cases = {
    "in backticks": readyPr({ body: finalApproval(HEAD, { reReview: `Approved at \`${HEAD}\`` }) }),
    "CRLF": readyPr({ body: finalApproval(HEAD).replaceAll("\n", "\r\n") }),
    "a clean final review, as docs/PROCESS.md writes it": readyPr({ body: cleanFinalApproval(HEAD) }),
    "a clean final review with no decision": readyPr({ body: cleanFinalApproval(HEAD, `Approved at ${HEAD}`) }),
    "a clean final review in backticks": readyPr({ body: cleanFinalApproval(HEAD, `Approved at \`${HEAD}\` (decision 1943d50d)`) }),
    "an earlier Final round re-reviewed, then a clean one": readyPr({ body: cleanFinalApproval(HEAD).replace(/(\| 1 \| Simon .*\n)/, `$1| Final | Mal | F3: a gap | 3c4d5e6 | Approved at 3c4d5e6 |\n`) }),
    "a short SHA of a full head": readyPr({ headRefOid: full, headRef: checksOn(full, requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(full), body: finalApproval(HEAD) }),
    "a full SHA": readyPr({ headRefOid: full, headRef: checksOn(full, requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(full), body: finalApproval(full) })
  };
  for (const [name, pr] of Object.entries(cases)) {
    const result = await evaluate(pr, [], { commits: graph({ [full]: { parents: [REV], files: { app: "app2", lib: "lib0" } } }) });
    assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
  }
});

test("#217: an approval of a commit a chain of clean merges from main sits on covers the head; a dirty merge doesn't", async () => {
  const approved = "fedcba9";
  const commits = graph({
    [approved]: { parents: ["base0"], files: { app: "app1", lib: "lib0" } },
    "0123abc": { parents: [approved, "main1"], files: { app: "app1", lib: "lib1" } },
    "0123abd": { parents: [approved, "main1"], files: { app: "app9", lib: "lib1" } }
  });
  const at = (head) => readyPr({ headRefOid: head, headRef: checksOn(head, requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(approved), body: finalApproval(approved) });

  const clean = await evaluate(at("0123abc"), [], { commits });
  assert.equal(clean.merges.length, 1, clean.logs.join("\n"));

  // A merge that changed the reviewed side isn't covered by the review either, so Claude is called in instead.
  const dirty = await evaluate(at("0123abd"), [], { commits });
  assert.deepEqual(dirty.merges, [], dirty.logs.join("\n"));
});

test("#217: an unapproved PR isn't brought up to date: the update waits for the team's final approval", async () => {
  const behind = await evaluate(readyPr({ mergeStateStatus: "BEHIND", body: finalApproval(HEAD, { reReview: "pending" }) }));
  assert.deepEqual(behind.updates, [], behind.logs.join("\n"));
  assert.ok(behind.logs.some((line) => line.startsWith(NO_APPROVAL)), behind.logs.join("\n"));

  const approved = await evaluate(readyPr({ mergeStateStatus: "BEHIND" }));
  assert.equal(approved.updates.length, 1, approved.logs.join("\n"));
});

test("#217: a bot docs PR needs no final approval", async () => {
  const pr = readyPr({ headRefName: "docs/release-notes", body: "Release notes.", claudeReviews: claudeReviewsOf(HEAD) });
  const result = await evaluate(pr, [], { prCommits: BOT_DOCS_COMMITS });

  assert.equal(result.merges.length, 1, result.logs.join("\n"));
});

test("#217: a person's auto-merge stays on for an approved PR Copilot reviewed, and goes off while the final approval is missing", async () => {
  const copilot = await evaluate(personArmed({ copilotReviews: { nodes: [copilotReview(HEAD)] } }), [], { prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(copilot), [], copilot.logs.join("\n"));

  for (const pr of [
    personArmed({ claudeReviews: claudeReviewsOf(HEAD), body: finalApproval(HEAD, { reReview: "pending" }) }),
    personArmed({ copilotReviews: { nodes: [copilotReview(HEAD)] }, body: null })
  ]) {
    const result = await evaluate(pr, [], { prEvent: true, action: "synchronize" });
    const why = result.logs.join("\n");

    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
    assert.ok(result.logs.some((line) => line.startsWith("notice: PR #7: turned auto-merge off") && line.includes(`the team's final approval of ${HEAD} isn't recorded`)), why);
  }
});

// ── #217, pre-push review round 1 ──

test("#217 (Q61 a): Copilot's review of the head counts, with older reviews beside it", async () => {
  const result = await evaluate(copilotOnly({ copilotReviews: { nodes: [copilotReview("one"), copilotReview(HEAD), copilotReview(HEAD, { commit: null })] } }));

  assert.equal(result.merges.length, 1, result.logs.join("\n"));
  assert.deepEqual(result.addedLabels, [], result.logs.join("\n"));
});

test("#217: the final approval is read again just before the merge, so an approval withdrawn meanwhile holds it", async () => {
  for (const reviewed of [{}, { claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }]) {
    // The run reads the PR twice before the gate, so the third read is the one just before the merge.
    const withdrawn = await evaluate([readyPr(reviewed), readyPr(reviewed), readyPr({ ...reviewed, body: finalApproval(HEAD, { reReview: `Rejected at ${HEAD}: F9` }) })]);
    const why = withdrawn.logs.join("\n");

    assert.deepEqual(withdrawn.merges, [], why);
    assert.ok(withdrawn.logs.some((line) => line.startsWith(NO_APPROVAL)), why);

    const kept = await evaluate([readyPr(reviewed), readyPr(reviewed), readyPr(reviewed)]);
    assert.equal(kept.merges.length, 1, kept.logs.join("\n"));
  }
});

// Copilot's thread z2X3 on #223: a body edit that withdraws the final approval of an armed PR turns its auto-merge off at
// once, on edited, in disarm-auto-merge (the one PR-event job that can), before GitHub's native merge can fire.
test("#217: a body edit that withdraws the final approval turns a person's auto-merge off on edited", async () => {
  for (const reviewed of [{ claudeReviews: claudeReviewsOf(HEAD) }, { claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }]) {
    const withdrawn = personArmed({ ...reviewed, body: finalApproval(HEAD, { reReview: `Rejected at ${HEAD}: F9` }) });
    const result = await evaluate(withdrawn, [], { prEvent: true, action: "edited" });
    const why = result.logs.join("\n");

    assert.equal(result.context.job, "disarm-auto-merge", why);
    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], why);
    assert.deepEqual(result.merges, [], why);

    // An edit that leaves the approval standing leaves auto-merge on.
    const kept = await evaluate(personArmed(reviewed), [], { prEvent: true, action: "edited" });
    assert.deepEqual(disarms(kept), [], kept.logs.join("\n"));
  }
});

// Copilot's thread z2Yz on #223: once Copilot has reviewed the head, review:claude comes off, as after a clean review of
// Claude's, so no later push starts a paid Claude run before Copilot can review it (a head Copilot doesn't review gets the
// label back from the #175 fallback). Copilot's review of an older head, a quota note or a lookalike takes nothing off.
test("#217: takes review:claude off once Copilot has reviewed the head, and only then", async () => {
  const labels = labelled(CLAUDE_LABEL);
  for (const prEvent of [false, true]) {
    const reviewed = await evaluate(copilotOnly({ labels }), [], { prEvent });
    const why = `${prEvent ? "PR event" : "PAT's job"}\n${reviewed.logs.join("\n")}`;
    assert.deepEqual(reviewed.removedLabels.map(({ name }) => name), [CLAUDE_LABEL], why);
    assert.ok(reviewed.logs.some((line) => line.startsWith(`Copilot reviewed ${HEAD} on PR #7: removed ${CLAUDE_LABEL}`)), why);

    for (const [name, review] of [
      ["an older head", copilotReview("one")],
      ["a quota note", copilotReview(HEAD, { body: COPILOT_QUOTA_NOTE })],
      ["a user's lookalike", copilotReview(HEAD, { author: { __typename: "User", login: COPILOT } })]
    ]) {
      const kept = await evaluate(copilotOnly({ labels, copilotReviews: { nodes: [review] } }), [], { prEvent });
      assert.deepEqual(kept.removedLabels, [], `${name}, ${prEvent ? "PR event" : "PAT's job"}\n${kept.logs.join("\n")}`);
    }
  }
});

// Copilot's thread z2YR on #223 (decision Q61 a): Copilot's review counts for the exact head only, so a clean merge from
// main onto the commit Copilot reviewed (graph()'s merge1 onto rev) isn't covered by it, unlike by Claude's: Claude is
// called in, and the PR doesn't merge. docs/PROCESS.md says so.
test("#217 (Q61 a): Copilot's review of the commit under a clean merge from main doesn't cover the merge, so Claude is called in", async () => {
  const merged = copilotOnly({
    headRefOid: "merge1",
    headRef: checksOn("merge1", requiredCheck("Build Solution")),
    copilotReviews: { nodes: [copilotReview(REV)] },
    body: finalApproval(REV)
  });
  const result = await evaluate(merged);
  const why = result.logs.join("\n");

  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels.map(({ labels }) => labels), [[CLAUDE_LABEL]], why);
  assert.ok(!result.logs.some((line) => line.includes("Copilot reviewed it")), why);

  // Claude's review of that commit covers the merge, and the PR merges.
  const claude = await evaluate(readyPr({ headRefOid: "merge1", headRef: checksOn("merge1", requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(REV), body: finalApproval(REV) }));
  assert.equal(claude.merges.length, 1, claude.logs.join("\n"));
});

test("#217: a failed read of the description just before the merge holds it", async () => {
  for (const reviewed of [{}, { claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }]) {
    const failed = await evaluate([readyPr(reviewed), readyPr(reviewed), new Error("Server error")]);
    const why = failed.logs.join("\n");

    assert.deepEqual(failed.merges, [], why);
    assert.ok(failed.logs.some((line) => line.startsWith("warning: Couldn't read PR #7's description again before the merge: Server error")), why);
  }
});

test("#217: a sweep stops when the read of the description just before the merge hits a rate limit", async () => {
  const limited = Object.assign(new Error("Too many requests"), { status: 429 });
  const reads = [readyPr(), readyPr(), limited];
  const thrown = await evaluate(reads, [], { push: true, openPrs: [7] }).then((result) => result, (e) => e);

  assert.equal(thrown, limited, thrown?.logs?.join("\n"));
});

test("#217: with Copilot's review alone, an approval under a clean merge chain covers the head and one under a dirty merge doesn't", async () => {
  // Copilot reviewed each head, so the approval gate is all that can hold either.
  const approved = "fedcba9";
  const commits = graph({
    [approved]: { parents: ["base0"], files: { app: "app1", lib: "lib0" } },
    "0123abc": { parents: [approved, "main1"], files: { app: "app1", lib: "lib1" } },
    "0123abd": { parents: [approved, "main1"], files: { app: "app9", lib: "lib1" } }
  });
  const at = (head, extra = {}) => readyPr({
    headRefOid: head, headRef: checksOn(head, requiredCheck("Build Solution")), claudeReviews: { nodes: [] },
    copilotReviews: { nodes: [copilotReview(head)] }, body: finalApproval(approved), ...extra
  });

  const clean = await evaluate(at("0123abc"), [], { commits });
  assert.equal(clean.merges.length, 1, clean.logs.join("\n"));

  const dirty = await evaluate(at("0123abd"), [], { commits });
  const why = dirty.logs.join("\n");
  assert.deepEqual(dirty.merges, [], why);
  assert.deepEqual(dirty.addedLabels, [], why);
  assert.ok(dirty.logs.some((line) => line.startsWith("Waiting on PR #7: the team's final approval of 0123abd isn't recorded")), why);

  const armed = await evaluate(at("0123abd", { autoMergeRequest: { enabledBy: { login: "octo" } } }), [], { commits, prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(armed), [DISABLE_AUTO_MERGE], armed.logs.join("\n"));
});

test("#217: a malformed or spoofed Review rounds record never approves", async () => {
  const table = (rows, header = "| Round | Reviewer | Finding | Fix commit | Re-review |", delimiter = "| --- | --- | --- | --- | --- |") =>
    `${header}\n${delimiter}\n${rows.join("\n")}\n`;
  const approving = `| Final | River | none | none | Approved at ${HEAD} |`;
  const missing = {
    "two Review rounds sections, one approving": `## Review rounds\n\nNone yet.\n\n## Review rounds\n\n${table([approving])}`,
    "### Review rounds": `### Review rounds\n\n${table([approving])}`,
    "a second table after a blank line": `## Review rounds\n\n${table(["| 1 | Simon | none | none | n/a |"])}\n${table([approving])}`,
    "a swapped header": `## Review rounds\n\n${table([approving], "| Round | Finding | Reviewer | Fix commit | Re-review |")}`,
    "a delimiter that isn't one": `## Review rounds\n\n${table([approving], undefined, "| --- | --- | x | --- | --- |")}`,
    "a Final row of 4 cells": `## Review rounds\n\n${table([`| Final | River | none | Approved at ${HEAD} |`])}`,
    "a Final row of 6 cells": `## Review rounds\n\n${table([`| Final | River | none | none | x | Approved at ${HEAD} |`])}`,
    "a ~~~ fence": `## Review rounds\n\n~~~\n${table([approving])}~~~\n`,
    "a fence never closed": `## Review rounds\n\n\`\`\`\n${table([approving])}`,
    "final in lowercase": `## Review rounds\n\n${table([`| final | River | none | none | Approved at ${HEAD} |`])}`,
    "FINAL in capitals": `## Review rounds\n\n${table([`| FINAL | River | none | none | Approved at ${HEAD} |`])}`,
    "an escaped pipe that makes the Re-review prose": `## Review rounds\n\n${table([`| Final | River | none | none \\| Approved at ${HEAD} | n/a |`])}`,
    // Copilot's thread z2WP on #223: a table row after the record's block is no part of it, and check-pr-description.sh
    // fails it, so it holds here too, whatever it says.
    "a pending Final row in a second block": `## Review rounds\n\n${table([approving])}\n| Final | Mal | F3: a gap | 3c4d5e6 | pending |\n`,
    "a rejected Final row after prose": `## Review rounds\n\n${table([approving])}\nMal's review:\n| Final | Mal | F3 | none | Rejected at ${HEAD} |\n`,
    "an indented row after the block": `## Review rounds\n\n${table([approving])}\n   | 2 | Simon | F4 | none | pending |\n`,
    // Thread z2W4: every row's cells have the forms check-pr-description.sh checks, not just the Final rows' count.
    "an empty Reviewer": `## Review rounds\n\n${table([`| Final |  | none | none | Approved at ${HEAD} |`])}`,
    "an empty Finding": `## Review rounds\n\n${table([`| Final | River |  | none | Approved at ${HEAD} |`])}`,
    "an earlier row's Fix commit that isn't one": `## Review rounds\n\n${table([`| 1 | Simon | F1 | the fix | Approved at ${HEAD} |`, approving])}`,
    "an earlier row's Re-review that isn't one": `## Review rounds\n\n${table(["| 1 | Simon | F1 | 1a2b3c4 | soon |", approving])}`,
    "an earlier row's Round that isn't one": `## Review rounds\n\n${table([`| R1 | Simon | F1 | 1a2b3c4 | Approved at ${HEAD} |`, approving])}`,
    "a later FINAL row marked pending": `## Review rounds\n\n${table([approving, "| FINAL | Mal | F3 | 3c4d5e6 | pending |"])}`,
    "a later row of 4 cells": `## Review rounds\n\n${table([approving, "| 2 | Simon | F4 | pending |"])}`,
    // Thread 1Tjt: a record in an HTML comment isn't shown, so it's withdrawn.
    "a record in an HTML comment": `## Review rounds\n\n<!--\n${table([approving])}-->\n`,
    "a record in an HTML comment that opens on its own text": `## Review rounds\n\n<!-- withdrawn\n${table([approving])}-->\n`,
    "a record in an HTML comment never closed": `## Review rounds\n\n<!--\n${table([approving])}`,
    // The comment runs on past its first lines: a record on its third line or later, then a blank line, is still hidden.
    "a record deep in a long HTML comment": `## Review rounds\n\n<!--\nwithdrawn\n\n${table([approving])}\n-->\n`,
    "a heading and record in an HTML comment": `<!--\n## Review rounds\n\n${table([approving])}-->\n`,
    "a comment that opens inside the record": `## Review rounds\n\n${table([approving]).replace("| --- | --- | --- | --- | --- |\n", "| --- | --- | --- | --- | --- |\n<!--\n")}-->\n`,
    // #279 (Zoe's decision f58d120f): check-pr-description.sh reads a line the reader doesn't see straight after the
    // table, or before it, as a record line and fails it, so the parser holds too, rather than read the table above it.
    "a one-line comment straight after the table": `## Review rounds\n\n${table([approving])}<!-- claude-session -->\n`,
    "a comment straight after the table, then prose": `## Review rounds\n\n${table([approving])}<!-- note -->\n\nCloses #1\n`,
    "a two-line comment straight after the table": `## Review rounds\n\n${table([approving])}<!-- a\nnote -->\n`,
    "a comment between the heading and the table": `## Review rounds\n\n<!-- note -->\n${table([approving])}`,
    "a comment and a blank line before the table": `## Review rounds\n\n<!-- note -->\n\n${table([approving])}`,
    "a fence straight after the table": `## Review rounds\n\n${table([approving])}\`\`\`\ncode\n\`\`\`\n`,
    "a raw <pre> straight after the table": `## Review rounds\n\n${table([approving])}<pre>x</pre>\n`,
    "indented code straight under the heading": `## Review rounds\n    <!-- x -->\n\n${table([approving])}`
  };
  for (const reviewed of [{}, { claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }]) {
    for (const [name, body] of Object.entries(missing)) {
      const result = await evaluate(readyPr({ ...reviewed, body }));
      const why = `${name}\n${result.logs.join("\n")}`;

      assert.deepEqual(result.merges, [], why);
      assert.ok(result.logs.some((line) => line.startsWith(NO_APPROVAL)), why);
    }
    const aligned = await evaluate(readyPr({ ...reviewed, body: `## Review rounds\n\n${table([approving], undefined, "| :--- | :---: | ---: | --- | --- |")}` }));
    assert.equal(aligned.merges.length, 1, aligned.logs.join("\n"));
    // Every form docs/PROCESS.md's record takes still approves, and so do a comment outside the record and prose after it.
    const approvingRecords = {
      "every Round, Fix commit and Re-review form": `## Review rounds\n\n${table([
        `| 1 | Mal | REJECT at ${HEAD}: W6 untested | 57dff49 (Simon) | Approved at \`${HEAD}\` |`,
        "| 2 | River (security) | the body named the wrong flag | body edit (Simon) | Rejected at 57dff49: still wrong |",
        "| 12 | Kaylee | Approved at 57dff49 (decision 565ad29b) | none | n/a |",
        "| Claude Review | Claude | artifact uploads lack overwrite | a7bc908 | pending |",
        "| Claude Review (2) | Claude | a race | body edit | Approved at a7bc908 |",
        approving
      ])}\nCloses #1\n`,
      "a comment before the section and one after the record": `<!-- a note -->\n\n## Review rounds\n\n${table([approving])}\n<!-- claude-session -->\n`,
      "a one-line comment between sections": `## Why\n\n<!--\nhidden\n-->\n\n## Review rounds\n\n${table([approving])}`,
      // #279: a fence after the record's block is code, which the check skips too, rows and all; so is a comment there.
      "a fenced row after the record": `## Review rounds\n\n${table([approving])}\n\`\`\`\n| Final | Mal | F3 | 3c4d5e6 | pending |\n\`\`\`\n`,
      "a two-line comment after a blank line under the record": `## Review rounds\n\n${table([approving])}\n<!-- a\nnote -->\n`
    };
    for (const [name, body] of Object.entries(approvingRecords)) {
      const result = await evaluate(readyPr({ ...reviewed, body }));
      assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
    }
  }
});

test("#217: an exhausted Claude loop still waits for a person when Copilot reviewed the PR after it (the owner's call)", async () => {
  // The exhausted-loop hold comes before Copilot's review: what ended the loop is left for a person. Pinned until the
  // owner decides otherwise.
  const result = await evaluate(readyPr({ claudeReviews: exhaustedRounds(), copilotReviews: { nodes: [copilotReview(HEAD)] } }));
  const why = result.logs.join("\n");

  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels, [], why);
  assert.ok(result.logs.some((line) => line.startsWith(EXHAUSTED_NOTICE)), why);
});

// Copilot's thread 0WoK on #223: native auto-merge merges on the required checks alone, so the exhausted-loop hold (Q65 a)
// must turn a person's auto-merge off too, or GitHub merges a PR that waits for a person. So must a loop that can't be read,
// which mergeIfReady waits on. Both disarming runs: arming, and a push to a PR already armed.
test("#217: an exhausted or unreadable Claude loop turns a person's auto-merge off when only Copilot reviewed the head", async () => {
  const copilotOnly = { claudeReviews: exhaustedRounds(), copilotReviews: { nodes: [copilotReview(HEAD)] } };
  for (const action of ["synchronize", "auto_merge_enabled"]) {
    const exhausted = await evaluate(personArmed(copilotOnly), [], { prEvent: true, action });
    assert.deepEqual(disarms(exhausted), [DISABLE_AUTO_MERGE], `${action}\n${exhausted.logs.join("\n")}`);
    assert.ok((exhausted.disarmPosts[0]?.body ?? "").includes("review loop is exhausted"), exhausted.logs.join("\n"));

    const unreadable = await evaluate(personArmed(copilotOnly), [], { prEvent: true, action, eventsError: new Error("HTTP 502") });
    assert.deepEqual(disarms(unreadable), [DISABLE_AUTO_MERGE], `${action}\n${unreadable.logs.join("\n")}`);

    // A loop that isn't exhausted leaves Copilot's review standing in, so auto-merge stays on.
    const fresh = await evaluate(personArmed({ claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } }), [], { prEvent: true, action });
    assert.deepEqual(disarms(fresh), [], `${action}\n${fresh.logs.join("\n")}`);
  }
  // merge-when-ready's own turn-off (a sweep) holds it the same way.
  const swept = await evaluate(personArmed(copilotOnly));
  assert.deepEqual(disarms(swept), [DISABLE_AUTO_MERGE], swept.logs.join("\n"));
  assert.deepEqual(swept.merges, [], swept.logs.join("\n"));
});

test("#217: the auto-merge notice names Copilot's review and the final approval, and a Copilot quota note disarms", async () => {
  const unapproved = await evaluate(personArmed({ claudeReviews: claudeReviewsOf(HEAD), body: finalApproval(HEAD, { reReview: "pending" }) }), [], { prEvent: true, action: "synchronize" });
  const body = unapproved.disarmPosts[0]?.body ?? "";
  assert.ok(body.includes(`The team's final approval of the head \`${HEAD}\` isn't recorded`), body);
  assert.ok(body.includes("Claude's review covers its head or Copilot has reviewed it, the team's final approval is recorded"), body);

  const quota = await evaluate(personArmed({ copilotReviews: { nodes: [copilotReview(HEAD, { body: COPILOT_QUOTA_NOTE })] } }), [], { prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(quota), [DISABLE_AUTO_MERGE], quota.logs.join("\n"));
  assert.ok((quota.disarmPosts[0]?.body ?? "").includes("Copilot hasn't reviewed it"), quota.logs.join("\n"));
});

// ── #223 (decision Q79 a): a Copilot-only PR with a file Claude's review would hold never auto-merges ──
// Claude Review holds a PR for a person when it changes a file nobody's review reads: one Copilot code review
// excludes, a binary, a submodule, a symlink or an LFS pointer (claude-review.yml, "Write the PR's diff"). Copilot's
// review stands in for Claude's, so pr-automerge classifies the changed files itself, with the same classes, and a
// PR only Copilot reviewed that has one waits for a person.

const CLAUDE_REVIEW = new URL("../../workflows/claude-review.yml", import.meta.url);
const LFS_POINTER = `version https://git-lfs.github.com/spec/v1\noid sha256:${"a".repeat(64)}\nsize 12`;
// A patch that adds the given lines as a new file.
const added = (...lines) => `@@ -0,0 +1,${lines.length} @@\n${lines.map((line) => `+${line}`).join("\n")}`;
// HEAD's tree with these files beside graph()'s app and lib; a file is a blob sha or { sha, mode, size }.
const headWith = (files) => graph({ [HEAD]: { parents: [REV], files: { app: "app2", lib: "lib0", ...files } } });
const HELD_WAIT = "so a person merges it";

test("#223 (Q79 a): the held-file lists match Claude Review's, entry for entry", () => {
  const python = readFileSync(CLAUDE_REVIEW, "utf8");
  const script = inlineScript();
  const pyList = (name) => {
    const match = new RegExp(`^\\s*${name} = (?:frozenset\\()?\\(([^)]*)\\)`, "m").exec(python);
    assert.ok(match, `${name} in claude-review.yml`);
    return [...match[1].matchAll(/"([^"]*)"/g)].map((found) => found[1]);
  };
  const jsList = (name) => {
    const match = new RegExp(`const ${name} = (?:new Set\\()?\\[([^\\]]*)\\]`).exec(script);
    assert.ok(match, `${name} in pr-automerge.yml`);
    return [...match[1].matchAll(/"([^"]*)"/g)].map((found) => found[1]);
  };
  for (const name of ["COPILOT_EXCLUDED_NAMES", "COPILOT_EXCLUDED_GLOBS", "COPILOT_INCLUDED_GLOBS", "DATA_GLOBS", "MEDIA"]) {
    const expected = pyList(name);
    assert.ok(expected.length > 0, name);
    assert.deepEqual(jsList(name), expected, name);
  }
  // The pointer patterns: Python's raw strings (joined, without the closing \Z) as the script's String.raw sources.
  for (const name of ["LFS_OID", "LFS_LINE", "LFS_VERSION"]) {
    const match = new RegExp(`^\\s*${name} = re\\.compile\\(((?:\\s*r"[^"]*")+)`, "m").exec(python);
    assert.ok(match, `${name} in claude-review.yml`);
    const source = [...match[1].matchAll(/r"([^"]*)"/g)].map((found) => found[1]).join("").replace(/\\Z$/, "");
    const js = new RegExp(`const ${name}_SOURCE = String\\.raw\`([^\`]*)\``).exec(script);
    assert.ok(js, `${name}_SOURCE in pr-automerge.yml`);
    assert.equal(js[1], source, name);
  }
});

test("#223 (Q79 a): a Copilot-only PR waits for a person on each class Claude's review holds", async () => {
  const lfs = "@@ -0,0 +1,3 @@\n" + LFS_POINTER.split("\n").map((line) => `+${line}`).join("\n");
  const cases = {
    "an excluded lockfile": { files: [{ filename: "package-lock.json", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }], tree: { "package-lock.json": "pl" }, reason: "excluded" },
    "an excluded glob under dist": { files: [{ filename: "web/dist/app.js", status: "added", patch: added("x") }], tree: { "web/dist/app.js": "d" }, reason: "excluded" },
    "a binary": { files: [{ filename: "tools/x.dll", status: "added" }], tree: { "tools/x.dll": { sha: "b", size: 4096 } }, reason: "binary" },
    "a submodule": { files: [{ filename: "deps/lib", status: "added", patch: added("Subproject commit abc") }], tree: { "deps/lib": { sha: "s", mode: "160000" } }, reason: "submodule" },
    "a symlink": { files: [{ filename: "run.sh", status: "added", patch: added("app") }], tree: { "run.sh": { sha: "l", mode: "120000" } }, reason: "symlink" },
    "a symlink at an excluded path": { files: [{ filename: "deps/x.map", status: "added", patch: added("app") }], tree: { "deps/x.map": { sha: "l", mode: "120000" } }, reason: "symlink" },
    "an LFS pointer": { files: [{ filename: "assets/big.zip", status: "added", patch: lfs }], tree: { "assets/big.zip": "p" }, reason: "lfs" },
    "a deleted lockfile": { files: [{ filename: "yarn.lock", status: "removed", patch: "@@ -1 +0,0 @@\n-a" }], tree: {}, reason: "excluded" },
    "a deleted log under .github": { files: [{ filename: ".github/run.log", status: "removed", patch: "@@ -1 +0,0 @@\n-a" }], tree: {}, reason: "excluded" },
    "a lockfile renamed away": { files: [{ filename: "notes.txt", previous_filename: "Cargo.lock", status: "renamed", patch: "@@ -1 +1 @@\n-a\n+b" }], tree: { "notes.txt": "n" }, reason: "excluded" },
    "a file renamed to a lockfile": { files: [{ filename: "go.sum", previous_filename: "notes.txt", status: "renamed", patch: "@@ -1 +1 @@\n-a\n+b" }], tree: { "go.sum": "g" }, reason: "excluded" },
    "a file under bin": { files: [{ filename: "src/bin/tool", status: "added", patch: added("x") }], tree: { "src/bin/tool": "t" }, reason: "excluded" },
    "a minified file at the root": { files: [{ filename: "app.min.js", status: "added", patch: added("x") }], tree: { "app.min.js": "m" }, reason: "excluded" }
  };
  for (const [name, { files, tree, reason }] of Object.entries(cases)) {
    const result = await evaluate(copilotOnly(), [], { prFiles: [...files], commits: headWith(tree) });
    const why = `${name}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes(HELD_WAIT) && line.includes(`${reason}: 1`)), why);
    assert.deepEqual(result.addedLabels, [], why);
  }
});

test("#223 (Q79 a): a Copilot-only PR merges with files Claude's review doesn't hold", async () => {
  const cases = {
    "a text change": { files: [{ filename: "src/a.cs", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }], tree: { "src/a.cs": "a" } },
    "media": { files: [{ filename: "docs/logo.PNG", status: "added" }], tree: { "docs/logo.PNG": { sha: "m", size: 900 } } },
    "an LFS-tracked image": { files: [{ filename: "docs/big.png", status: "added", patch: added(...LFS_POINTER.split("\n")) }], tree: { "docs/big.png": "m" } },
    "an empty new file": { files: [{ filename: "src/.keep", status: "added" }], tree: { "src/.keep": { sha: "e", size: 0 } } },
    "a deleted log": { files: [{ filename: "logs/run.log", status: "removed", patch: "@@ -1 +0,0 @@\n-a" }], tree: {} },
    "a deleted coverage report": { files: [{ filename: "coverage/lcov.info", status: "removed" }], tree: {} },
    "a deleted binary": { files: [{ filename: "tools/x.dll", status: "removed" }], tree: {} },
    "a Rust file under bin": { files: [{ filename: "src/bin/main.rs", status: "added", patch: added("fn main() {}") }], tree: { "src/bin/main.rs": "r" } },
    "a doc quoting a pointer": { files: [{ filename: "docs/lfs.md", status: "added", patch: added("A pointer:", ...LFS_POINTER.split("\n")) }], tree: { "docs/lfs.md": "d" } },
    "a pointer's version after a line": { files: [{ filename: "notes", status: "modified", patch: `@@ -2,0 +3,1 @@\n+version https://git-lfs.github.com/spec/v1` }], tree: { notes: "n" } },
    "a log renamed to text": { files: [{ filename: "notes.txt", previous_filename: "old.log", status: "renamed", patch: "@@ -1 +1 @@\n-a\n+b" }], tree: { "notes.txt": "n" } }
  };
  for (const [name, { files, tree }] of Object.entries(cases)) {
    const result = await evaluate(copilotOnly(), [], { prFiles: files, commits: headWith(tree) });
    assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
  }
});

test("#223 (Q79 a): a Copilot-only PR waits when its files can't all be classified", async () => {
  const cases = {
    "the file list fails": { prFilesError: new Error("HTTP 502") },
    // Every file is in the head's tree, so only the cap holds it.
    "the list hits GitHub's 3000-file cap": {
      prFiles: Array.from({ length: 3000 }, (_, index) => ({ filename: `f${index}`, status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" })),
      commits: headWith(Object.fromEntries(Array.from({ length: 3000 }, (_, index) => [`f${index}`, "f"])))
    },
    "the tree is truncated": { commits: graph({ [HEAD]: { parents: [REV], files: { app: "app2", lib: "lib0" }, truncated: true } }) },
    "a changed file isn't in the head's tree": { prFiles: [{ filename: "gone", status: "added", patch: added("x") }] }
  };
  for (const [name, options] of Object.entries(cases)) {
    const result = await evaluate(copilotOnly(), [], options);
    const why = `${name}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes("Couldn't classify")), why);
  }
});

// A changed file as pulls.listFiles and the head's tree show a new file of this content: a string is text, which GitHub
// patches line by line (a last newline ends a line, not one of its own); { binary } is a binary of that size, which it
// doesn't patch.
function newFile(filename, content) {
  if (typeof content !== "string") {
    return { file: { filename, status: "added" }, entry: { sha: `blob-${filename}`, size: content.binary } };
  }
  const lines = content.split("\n");
  if (content.endsWith("\n")) {
    lines.pop();
  }
  const patch = content === "" ? undefined : added(...lines);
  return { file: { filename, status: "added", ...(patch === undefined ? {} : { patch }) }, entry: { sha: `blob-${filename}`, size: Buffer.byteLength(content) } };
}

// What a Copilot-only PR adding just this file does: the reason it waits for a person, or null when it merges.
async function heldAs(filename, content) {
  const { file, entry } = newFile(filename, content);
  const result = await evaluate(copilotOnly(), [], { prFiles: [file], commits: headWith({ [filename]: entry }) });
  const held = result.logs.find((line) => line.includes(HELD_WAIT));
  if (result.merges.length === 1 && !held) {
    return null;
  }
  const reason = /\b(excluded|binary|submodule|symlink|lfs): 1\b/.exec(held ?? "");
  assert.ok(reason, `${filename}: neither merged nor held for a person\n${result.logs.join("\n")}`);
  return reason[1];
}

// Python's str.strip() (and re's \s) whitespace: str.isspace() over every code point, 29 of them. git-lfs trims
// Unicode whitespace and claude-review.yml's classifier strips with Python, so pr-automerge must strip exactly these.
const PYTHON_SPACES = [
  0x9, 0xa, 0xb, 0xc, 0xd, 0x1c, 0x1d, 0x1e, 0x1f, 0x20, 0x85, 0xa0, 0x1680, 0x2000, 0x2001, 0x2002, 0x2003, 0x2004,
  0x2005, 0x2006, 0x2007, 0x2008, 0x2009, 0x200a, 0x2028, 0x2029, 0x202f, 0x205f, 0x3000
];

test("#223 (Copilot's 4i8A): PYTHON_SPACES is what Python's str.isspace() holds", (t) => {
  const python = spawnSync("python3", ["-I", "-c", "import sys; print(','.join(str(c) for c in range(sys.maxunicode + 1) if chr(c).isspace()))"], { encoding: "utf8" });
  if (python.error || python.status !== 0) {
    t.skip("no python3 to ask");
    return;
  }
  assert.deepEqual(python.stdout.trim().split(",").map(Number), PYTHON_SPACES);
});

test("#223 (Copilot's 4i8A): a Copilot-only PR holds each pointer Claude's classifier holds, DiffParityTests' fixtures", async () => {
  // DiffParityTests.Parity_BinariesMediaAndLfsPointers, file for file: what claude-review.yml's Python held each as.
  const oid = "d".repeat(64);
  const pointer = (char) => `version https://git-lfs.github.com/spec/v1\noid sha256:${char.repeat(64)}\nsize 42\n`;
  const files = {
    "a.png": [{ binary: 5 }, null],
    "c.PNG": [{ binary: 5 }, null],
    "b.dat": [{ binary: 5 }, "binary"],
    "noext": [{ binary: 2 }, "binary"],
    "d.png.bin": [{ binary: 5 }, "binary"],
    "e.bin": [pointer("a"), "lfs"],
    "f.txt": ["version https://hawser.github.com/spec/v1\nsize 3\n", "lfs"],
    "g": ["version http://git-media.io/v/2\nsize 3\n", "lfs"],
    "i.dat": ["\n\n" + pointer("c"), "lfs"],
    "l": [pointer("e").replaceAll("\n", "\r\n"), "lfs"],
    "m": [`\u00a0oid sha256:${oid}\n size 3\n`, "lfs"],
    "o": [`version https://git-lfs.github.com/spec/v1\next-0-foo sha256:${oid}\noid sha256:${"f".repeat(64)}\nsize 1\n`, "lfs"],
    "q": [`version https://example.com/spec/v1\noid sha256:${oid}\nsize 1\n`, "lfs"],
    "s": ["version https://git-lfs.github.com/spec/v1.extra\nsize 1\n", "lfs"],
    "sb": ["version https://git-lfs.github.com/spec/v2\nsize 1\n", "lfs"],
    "u": [`\u001coid sha256:${oid}\n\u2003size 4\u3000\n`, "lfs"],
    "w": [`oid sha256:${oid}xyz\n`, "lfs"],
    "aA9": [`oid sha256:${"aA9".repeat(22).slice(0, 64)}\n`, "lfs"],
    "oe": [`version https://git-lfs.github.com/spec/v1\next-0-caf\u00e9 sha256:${oid}\noid sha256:${oid}\nsize 1\n`, "lfs"],
    "h.md": ["A pointer looks like this:\n" + pointer("b"), null],
    "j": ["size 1\nversion https://git-lfs.github.com/spec/v1\n", null],
    "k": [`version https://git-lfs.github.com/spec/v1\noid sha256:${oid}\nsize x\n`, null],
    "n.png": [pointer("g"), null],
    "p": [`oid sha256:${oid.slice(0, 63)}\nsize 1\n`, null],
    "r": ["version https://example.com/spec/v1\nsize 1\n", null],
    "pa": [`version https://git-lfs.github.com/spec/v1 extra\noid sha256:${oid}\nsize 1\n`, null],
    "t": ["", null],
    "v": ["\n\n", null],
    "x": [`oid sha256:${oid.slice(0, 30)}-${oid.slice(0, 33)}\n`, null],
    // A byte that isn't UTF-8, which Python decodes, and GitHub shows, as U+FFFD.
    "y": [`\ufffdoid sha256:${oid}\n`, null],
    "z": [`OID sha256:${oid}\n`, null],
    // U+001F, which \S doesn't match in Python, and a combining accent, which \w doesn't.
    "ua": [`version https://git-lfs.github.com/spec/v1\u001fx\noid sha256:${oid}\nsize 1\n`, null],
    "oc": [`version https://git-lfs.github.com/spec/v1\next-0-cafe\u0301 sha256:${oid}\noid sha256:${oid}\nsize 1\n`, null]
  };
  for (const [filename, [content, reason]] of Object.entries(files)) {
    assert.equal(await heldAs(filename, content), reason, filename);
  }
});

test("#223 (Copilot's 4i8A): pr-automerge strips, and matches \\S, \\w and \\d, as Python's re and str.strip() do", async () => {
  const oid = "d".repeat(64);
  const hex = (code) => `U+${code.toString(16).toUpperCase().padStart(4, "0")}`;
  // Python's whitespace around a pointer's lines is stripped; inside a version it isn't \S, so the line isn't a pointer's.
  for (const code of PYTHON_SPACES.filter((space) => space !== 0xa)) {
    const space = String.fromCodePoint(code);
    assert.equal(await heldAs("around", `${space}oid sha256:${oid}${space}\n${space}size 1\n`), "lfs", `${hex(code)} around`);
    assert.equal(await heldAs("inside", `version https://git-lfs.github.com/spec/v1${space}x\noid sha256:${oid}\n`), null, `${hex(code)} inside`);
  }
  // JavaScript's whitespace that Python's isn't, and format characters neither strips: kept, so not around a pointer's
  // line, and \S inside one.
  for (const code of [0xfeff, 0x200b, 0x180e]) {
    const other = String.fromCodePoint(code);
    assert.equal(await heldAs("around", `${other}oid sha256:${oid}\nsize 1\n`), null, `${hex(code)} around`);
    assert.equal(await heldAs("inside", `version https://git-lfs.github.com/spec/v1${other}x\noid sha256:${oid}\n`), "lfs", `${hex(code)} inside`);
  }
  // \w is Python's: letters and numbers of any script (Nd, Nl, No) and _, not a combining mark; \d is any decimal digit.
  const ext = (name) => `version https://git-lfs.github.com/spec/v1\next-0-${name} sha256:${oid}\noid sha256:${oid}\nsize 1\n`;
  for (const name of ["caf\u00e9", "\u0436\u0443\u043a", "\u6f22\u5b57", "x\u00b2", "\u216b", "a_b", "\u0661\u0662"]) {
    assert.equal(await heldAs("ext", ext(name)), "lfs", name);
  }
  for (const name of ["e\u0301", "a-b", "a.b"]) {
    assert.equal(await heldAs("ext", ext(name)), null, name);
  }
  assert.equal(await heldAs("ext", `ext-\u0663-foo sha256:${oid}\noid sha256:${oid}\n`), "lfs", "an Arabic-Indic digit in ext-");
  assert.equal(await heldAs("size", `oid sha256:${oid}\nsize \u0664\u0662\n`), "lfs", "Arabic-Indic digits in size");
  assert.equal(await heldAs("size", `oid sha256:${oid}\nsize \u00b2\n`), null, "a superscript isn't a decimal digit");
});

test("#223 (Copilot's 4i82): a renamed or copied pointer is classified from its whole content at the head", async () => {
  // GitHub's patch for the rename shows only the changed size line, which alone isn't a pointer.
  for (const status of ["renamed", "copied"]) {
    const file = { filename: "assets/b.bin", previous_filename: "assets/a.bin", status, patch: "@@ -3 +3 @@\n-size 11\n+size 12" };
    const options = { prFiles: [file], commits: headWith({ "assets/b.bin": { sha: "pb", size: 129 } }), blobs: { pb: `${LFS_POINTER}\n` } };
    const result = await evaluate(copilotOnly(), [], options);
    const why = `${status}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes(HELD_WAIT) && line.includes("lfs: 1")), why);
  }
  // A renamed text file's whole content isn't a pointer, though the patch's one line looks like a pointer's.
  const text = {
    prFiles: [{ filename: "notes/b.txt", previous_filename: "notes/a.txt", status: "renamed", patch: `@@ -3 +3 @@\n-oid sha256:${"b".repeat(64)}\n+oid sha256:${"a".repeat(64)}` }],
    commits: headWith({ "notes/b.txt": { sha: "nb", size: 200 } }),
    blobs: { nb: `A pointer looks like this:\n\n${LFS_POINTER}\n` }
  };
  const merged = await evaluate(copilotOnly(), [], text);
  assert.equal(merged.merges.length, 1, merged.logs.join("\n"));
});

test("#223 (Copilot's 4i82): a renamed file whose content can't be read waits for a person", async () => {
  const file = { filename: "assets/b.bin", previous_filename: "assets/a.bin", status: "renamed", patch: "@@ -3 +3 @@\n-size 11\n+size 12" };
  const result = await evaluate(copilotOnly(), [], { prFiles: [file], commits: headWith({ "assets/b.bin": "pb" }), blobError: new Error("HTTP 502") });
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes("Couldn't classify")), result.logs.join("\n"));
});

test("#223 (Q79 a): a PR Claude's review covers isn't classified here, since Claude's review holds its own files", async () => {
  const result = await evaluate(readyPr(), [], { prFiles: [{ filename: "package-lock.json", status: "modified" }] });
  assert.equal(result.merges.length, 1, result.logs.join("\n"));
  assert.deepEqual(result.fileRequests, [], result.logs.join("\n"));
});

test("#223 (Q79 a): a held file turns a person's auto-merge off when only Copilot reviewed the head", async () => {
  const options = { prFiles: [{ filename: "yarn.lock", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }], commits: headWith({ "yarn.lock": "y" }) };
  const pr = personArmed({ claudeReviews: { nodes: [] }, copilotReviews: { nodes: [copilotReview(HEAD)] } });
  for (const action of DISARM_ACTIONS) {
    const result = await evaluate(pr, [], { ...options, prEvent: true, action });
    assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], `${action}\n${result.logs.join("\n")}`);
    assert.ok((result.disarmPosts[0]?.body ?? "").includes("Claude's review would hold for a person (excluded: 1)"), result.logs.join("\n"));
  }
  const unreadable = await evaluate(pr, [], { prFilesError: new Error("HTTP 502"), prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(unreadable), [DISABLE_AUTO_MERGE], unreadable.logs.join("\n"));
  const plain = await evaluate(pr, [], { prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(plain), [], plain.logs.join("\n"));
});

// ── #223 (decision Q80 b): a change to .github/workflows/ or .github/ci/ needs River's approved final review ──

// A record whose Final rows are the given [reviewer, re-review] pairs, after a first round.
const finalRows = (...rows) => "## Review rounds\n\n" +
  "| Round | Reviewer | Finding | Fix commit | Re-review |\n" +
  "| --- | --- | --- | --- | --- |\n" +
  `| 1 | Simon | F1: a test misses a case | 1a2b3c4 | Approved at ${HEAD} |\n` +
  rows.map(([reviewer, reReview]) => `| Final | ${reviewer} | F2: a name misleads | 2b3c4d5 | ${reReview} |\n`).join("") +
  "\nCloses #1\n";
const NO_RIVER = "River's final review";

test("#223 (Q80 b): a workflow or CI change waits without an approved Final row by River", async () => {
  const workflow = [{ filename: ".github/workflows/ci.yml", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }];
  const cases = {
    "a workflow, Simon's final review": { body: finalApproval(HEAD, { reviewer: "Simon" }), prFiles: workflow },
    "a CI script, no River row": { body: finalApproval(HEAD, { reviewer: "Mal (lead)" }), prFiles: [{ filename: ".github/ci/check.sh", status: "added", patch: added("x") }] },
    "a CI script renamed away": { body: finalApproval(HEAD, { reviewer: "Simon" }), prFiles: [{ filename: "scripts/check.sh", previous_filename: ".github/ci/check.sh", status: "renamed" }] },
    "a reviewer named like River": { body: finalApproval(HEAD, { reviewer: "Riverside" }), prFiles: workflow },
    "River named second": { body: finalApproval(HEAD, { reviewer: "Simon, River" }), prFiles: workflow },
    "River's first round only": { body: finalApproval(HEAD, { reviewer: "Simon" }).replace("| 1 | Simon |", "| 1 | River |"), prFiles: workflow }
  };
  for (const [name, { body, prFiles }] of Object.entries(cases)) {
    for (const pr of [readyPr({ body }), copilotOnly({ body })]) {
      const result = await evaluate(pr, [], { prFiles });
      const why = `${name}\n${result.logs.join("\n")}`;
      assert.deepEqual(result.merges, [], why);
      assert.ok(result.logs.some((line) => line.includes(NO_RIVER)), why);
    }
  }
});

test("#223 (Q80 b): River's pending Final row holds even when a later Final row approves", async () => {
  const body = finalRows(["River", "pending"], ["Simon", `Approved at ${HEAD}`]);
  const result = await evaluate(readyPr({ body }), [], { prFiles: [{ filename: ".github/workflows/ci.yml", status: "modified" }] });
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes(NO_RIVER_OR_APPROVAL)), result.logs.join("\n"));
});
const NO_RIVER_OR_APPROVAL = "isn't recorded";

test("#223 (Q80 b): River's approved Final row lets a workflow change merge, however the cell spells River", async () => {
  const workflow = [{ filename: ".github/workflows/ci.yml", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }];
  for (const reviewer of ["River", "River (security)", "**River**", "river", "River, Simon"]) {
    const result = await evaluate(readyPr({ body: finalApproval(HEAD, { reviewer }) }), [], { prFiles: workflow });
    assert.equal(result.merges.length, 1, `${reviewer}\n${result.logs.join("\n")}`);
  }
  // River's row before another approving one.
  const both = await evaluate(readyPr({ body: finalRows(["River", `Approved at ${HEAD}`], ["Simon", `Approved at ${HEAD}`]) }), [], { prFiles: workflow });
  assert.equal(both.merges.length, 1, both.logs.join("\n"));
});

test("#223 (Q80 b): River's approval of another commit doesn't count once a later Final row approves the head", async () => {
  // River's repro (decision cb7c6694): River approved 1234567, Mal the head; the workflow change River never saw merged.
  const workflow = [{ filename: ".github/workflows/ci.yml", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }];
  const cases = {
    "River's stale row first": finalRows(["River", "Approved at 1234567"], ["Mal", `Approved at ${HEAD}`]),
    "River's stale row in backticks": finalRows(["River (security)", "Approved at `1234567`"], ["Mal", `Approved at ${HEAD}`]),
    "River's stale clean final review": finalRows(["Mal", `Approved at ${HEAD}`]).replace(/(\| Final \| Mal .*\n)/, "| Final | River | Approved at 1234567 | none | n/a |\n$1"),
    "a commit under the head that isn't the head": finalRows(["River", `Approved at ${REV}`], ["Mal", `Approved at ${HEAD}`])
  };
  for (const [name, body] of Object.entries(cases)) {
    for (const pr of [readyPr({ body }), copilotOnly({ body })]) {
      const result = await evaluate(pr, [], { prFiles: workflow });
      const why = `${name}\n${result.logs.join("\n")}`;
      assert.deepEqual(result.merges, [], why);
      assert.ok(result.logs.some((line) => line.includes(NO_RIVER)), why);
    }
  }
});

test("#223 (Q80 b): River's row that covers the head lets a workflow change merge from anywhere in the record", async () => {
  const workflow = [{ filename: ".github/workflows/ci.yml", status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }];
  // River's row first at the head's short SHA, Mal's last at the head's full SHA.
  const full = HEAD + "0".repeat(33);
  const at = (head, body) => readyPr({ headRefOid: head, headRef: checksOn(head, requiredCheck("Build Solution")), claudeReviews: claudeReviewsOf(head), body });
  const first = await evaluate(at(full, finalRows(["River (security)", `Approved at ${HEAD}`], ["Mal", `Approved at ${full}`])), [], {
    prFiles: workflow, commits: graph({ [full]: { parents: [REV], files: { app: "app2", lib: "lib0" } } })
  });
  assert.equal(first.merges.length, 1, first.logs.join("\n"));
  // River's two rows, one of another commit: the one at the head counts, first or second.
  for (const rows of [
    [["River", "Approved at 1234567"], ["River", `Approved at ${HEAD}`], ["Mal", `Approved at ${HEAD}`]],
    [["River", `Approved at ${HEAD}`], ["River", "Approved at 1234567"], ["Mal", `Approved at ${HEAD}`]]
  ]) {
    const twice = await evaluate(readyPr({ body: finalRows(...rows) }), [], { prFiles: workflow });
    assert.equal(twice.merges.length, 1, `${rows.map(([, at]) => at).join(", ")}\n${twice.logs.join("\n")}`);
  }
  // River approved a commit that only a clean merge from main follows, and Mal the merge itself.
  const approved = "fedcba9";
  const commits = graph({
    [approved]: { parents: ["base0"], files: { app: "app1", lib: "lib0" } },
    "0123abc": { parents: [approved, "main1"], files: { app: "app1", lib: "lib1" } }
  });
  const pr = { ...at("0123abc", finalRows(["River", `Approved at ${approved}`], ["Mal", "Approved at 0123abc"])), claudeReviews: claudeReviewsOf(approved) };
  const merged = await evaluate(pr, [], { prFiles: workflow, commits });
  assert.equal(merged.merges.length, 1, merged.logs.join("\n"));
});

test("#223 (Q80 b): a change outside .github/workflows/ and .github/ci/ needs no River row", async () => {
  for (const filename of ["src/a.cs", ".github/scripts/x.mjs", "docs/.github/workflows/x.yml", ".github/workflowsx/a.yml"]) {
    const result = await evaluate(readyPr({ body: finalApproval(HEAD, { reviewer: "Simon" }) }), [], { prFiles: [{ filename, status: "modified", patch: "@@ -1 +1 @@\n-a\n+b" }] });
    assert.equal(result.merges.length, 1, `${filename}\n${result.logs.join("\n")}`);
  }
});

test("#223 (Q80 b): a file list that can't be read holds a PR with no River row", async () => {
  const result = await evaluate(readyPr({ body: finalApproval(HEAD, { reviewer: "Simon" }) }), [], { prFilesError: new Error("HTTP 502") });
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
});

test("#223 (Q80 b): a workflow change without River's row turns a person's auto-merge off", async () => {
  const pr = personArmed({ claudeReviews: claudeReviewsOf(HEAD), body: finalApproval(HEAD, { reviewer: "Simon" }) });
  const result = await evaluate(pr, [], { prFiles: [{ filename: ".github/ci/a.sh", status: "modified" }], prEvent: true, action: "edited" });
  assert.deepEqual(disarms(result), [DISABLE_AUTO_MERGE], result.logs.join("\n"));
  assert.ok((result.disarmPosts[0]?.body ?? "").includes(NO_RIVER), result.logs.join("\n"));
  const unreadable = await evaluate(pr, [], { prFilesError: new Error("HTTP 502"), prEvent: true, action: "edited" });
  assert.deepEqual(disarms(unreadable), [DISABLE_AUTO_MERGE], unreadable.logs.join("\n"));
  const river = await evaluate({ ...pr, body: finalApproval(HEAD) }, [], { prFiles: [{ filename: ".github/ci/a.sh", status: "modified" }], prEvent: true, action: "edited" });
  assert.deepEqual(disarms(river), [], river.logs.join("\n"));
});

// ── #223 (thread 4DR2, decision Q65 a): a documented exhaustion holds a Copilot-only head after a late clean round ──
test("#223: Copilot's review doesn't merge a PR whose exhaustion comment is still the newest word, after a late clean Claude round", async () => {
  // Three dirty rounds, the exhaustion comment, then a clean round of an earlier commit: the loop no longer counts as
  // exhausted, but its comment is the newest word until someone adds review:claude again.
  const pr = copilotOnly({ claudeReviews: claudeRounds("d d d c"), comments: commentsOf(exhaustionComment("2026-01-02T00:03:30Z")) });
  const result = await evaluate(pr);
  const why = result.logs.join("\n");
  assert.deepEqual(result.merges, [], why);
  assert.deepEqual(result.addedLabels, [], why);
  assert.ok(result.logs.some((line) => line.includes("waits for a person")), why);
});

// ── #223 (threads 4DQ7, 4DRa): only a record outside code and raw HTML counts ──
// One pre-pass blanks what GitHub doesn't render as Markdown: fenced code, indented code, a raw <pre> (and <script>,
// <style>, <textarea>) block and an HTML comment. A record inside one is no record; one quoted beside the real record
// doesn't count as a second.
const RECORD = finalApproval(HEAD).replace("## Why\n\nA fix.\n\n", "");
const hidden = {
  "a fence": (text) => `\`\`\`markdown\n${text}\`\`\`\n`,
  "a tilde fence": (text) => `~~~\n${text}~~~\n`,
  "an HTML comment": (text) => `<!--\n${text}-->\n`,
  "a <pre> block": (text) => `<pre>\n${text}</pre>\n`,
  "a <pre> block with a line before the record": (text) => `<pre>\nAn example:\n${text}</pre>\n`,
  "a <PRE> block with attributes": (text) => `<PRE class="x">\n${text}</PRE>\n`,
  "a <script> block": (text) => `<script type="text/plain">\n${text}</script>\n`,
  "a <textarea> block": (text) => `<textarea>\n${text}</textarea>\n`,
  "code indented 4 spaces": (text) => text.replace(/^(?=.)/gm, "    "),
  "code indented by a tab": (text) => text.replace(/^(?=.)/gm, "\t")
};

test("#223: a record inside code or raw HTML isn't the record, so the PR waits", async () => {
  for (const [name, wrap] of Object.entries(hidden)) {
    const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${wrap(RECORD)}` }));
    assert.deepEqual(result.merges, [], `${name}\n${result.logs.join("\n")}`);
  }
});

test("#223: a record quoted in code or raw HTML before the real one doesn't count as a second, so the PR merges", async () => {
  for (const [name, wrap] of Object.entries(hidden)) {
    const quoted = wrap(finalApproval("1111111").replace("## Why\n\nA fix.\n\n", ""));
    const result = await evaluate(readyPr({ body: `## Why\n\nAn example:\n\n${quoted}\n${RECORD}` }));
    assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
  }
});

test("#223: under the heading, a table indented as code, or a row indented 4 or more, isn't the record", async () => {
  const [heading, ...rest] = RECORD.split("\n\n");
  const table = rest[0];
  const cases = {
    "the table indented 4 spaces": `${heading}\n\n${table.replace(/^/gm, "    ")}\n`,
    "the table indented by a tab": `${heading}\n\n${table.replace(/^/gm, "\t")}\n`,
    "the Final row indented 4 spaces": `${heading}\n\n${table.replace(/\n\| Final/, "\n    | Final")}\n`,
    "the Final row indented by a tab": `${heading}\n\n${table.replace(/\n\| Final/, "\n\t| Final")}\n`
  };
  for (const [name, body] of Object.entries(cases)) {
    const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${body}` }));
    assert.deepEqual(result.merges, [], `${name}\n${result.logs.join("\n")}`);
  }
  // Up to 3 spaces is still the table.
  const shallow = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${heading}\n\n${table.replace(/^/gm, "   ")}\n` }));
  assert.equal(shallow.merges.length, 1, shallow.logs.join("\n"));
});

test("#223: a one-line <pre> or comment hides only itself, and the record after it counts", async () => {
  for (const line of ["<pre>an example</pre>", "<!-- a note -->"]) {
    const result = await evaluate(readyPr({ body: `## Why\n\n${line}\n\n${RECORD}` }));
    assert.equal(result.merges.length, 1, `${line}\n${result.logs.join("\n")}`);
  }
});

// ── #223 (thread 32gR): a long Fix commit cell can't stall the run ──
test("#223: a 65,000-character Fix commit cell with an open parenthesis is rejected at once", async () => {
  const cell = `1a2b3c4 (${"x".repeat(65000)}`;
  const body = finalApproval(HEAD).replace("| 2b3c4d5 |", `| ${cell} |`);
  const started = performance.now();
  const result = await evaluate(readyPr({ body }));
  const elapsed = performance.now() - started;
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.ok(elapsed < 250, `took ${Math.round(elapsed)} ms`);
  // A note in parentheses is still read off the SHA; a blank one, or one with a parenthesis in it, isn't a note.
  for (const [fix, merges] of [["2b3c4d5 (Zoe)", 1], ["2b3c4d5 (a) (Zoe)", 0], ["2b3c4d5 ( )", 0], ["2b3c4d5 (a(b)", 0], ["2b3c4d5 (a)b)", 0]]) {
    const result = await evaluate(readyPr({ body: finalApproval(HEAD).replace("| 2b3c4d5 |", `| ${fix} |`) }));
    assert.equal(result.merges.length, merges, `${fix}\n${result.logs.join("\n")}`);
  }
});

test("#223: indented code after the record isn't a stray row, but an indented line continuing a paragraph is", async () => {
  const example = "| 1 | Simon | F9 | none | n/a |";
  const cases = {
    "code after a paragraph and a blank line": [`An example:\n\n    ${example}\n`, 1],
    "code after a heading": [`## Notes\n    ${example}\n`, 1],
    "a paragraph's continuation": [`An example:\n    ${example}\n`, 0]
  };
  for (const [name, [after, merges]] of Object.entries(cases)) {
    const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${RECORD}\n${after}` }));
    assert.equal(result.merges.length, merges, `${name}\n${result.logs.join("\n")}`);
  }
});

// ── #223 round 4 (Copilot's 48XC, decision Q79 a): only a new empty file clears without a patch ──
test("#223 (48XC): a zero-size head blob with no patch clears only for a new file; a modification, rename, copy or mode change waits", async () => {
  const empty = { sha: "e", size: 0 };
  const cases = {
    "a binary emptied": [{ filename: "tools/x.dll", status: "modified" }, "binary"],
    "a binary renamed and emptied": [{ filename: "tools/y.dll", previous_filename: "tools/x.dll", status: "renamed" }, "binary"],
    "an empty file renamed": [{ filename: "src/.keep2", previous_filename: "src/.keep", status: "renamed" }, "binary"],
    "an empty file copied": [{ filename: "src/.keep2", previous_filename: "src/.keep", status: "copied" }, "binary"],
    "an empty file's mode changed": [{ filename: "run.sh", status: "changed" }, "binary"],
    "a new empty file": [{ filename: "src/.keep", status: "added" }, null]
  };
  for (const [name, [file, reason]] of Object.entries(cases)) {
    const result = await evaluate(copilotOnly(), [], { prFiles: [file], commits: headWith({ [file.filename]: empty }) });
    const why = `${name}\n${result.logs.join("\n")}`;
    if (reason === null) {
      assert.equal(result.merges.length, 1, why);
    } else {
      assert.deepEqual(result.merges, [], why);
      assert.ok(result.logs.some((line) => line.includes(HELD_WAIT) && line.includes(`${reason}: 1`)), why);
    }
  }
});

// ── #223 round 4 (Copilot's 48Y1): a pointer's version line far down a file costs nothing ──
test("#223 (48Y1): a version line near line 1,000,000, or past 2^32, is classified at once, without an array of its line number", async () => {
  const version = "version https://git-lfs.github.com/spec/v1";
  for (const at of [1_000_000, 2 ** 32 + 1]) {
    const patch = `@@ -${at - 1},0 +${at},1 @@\n+${version}`;
    const started = performance.now();
    const result = await evaluate(copilotOnly(), [], { prFiles: [{ filename: "notes", status: "modified", patch }], commits: headWith({ notes: "n" }) });
    const elapsed = performance.now() - started;
    assert.equal(result.merges.length, 1, `${at}\n${result.logs.join("\n")}`);
    assert.ok(elapsed < 250, `${at}: took ${Math.round(elapsed)} ms`);
  }
  // The rule itself stands: a version line after only blank lines is a pointer's; after a line of text, or a line
  // the patch doesn't show, it isn't.
  const cases = [
    ["@@ -0,0 +1,3 @@\n+\n+ \n+" + version, "lfs"],
    ["@@ -0,0 +1,1 @@\n+" + version, "lfs"],
    ["@@ -0,0 +1,3 @@\n+\n+x\n+" + version, null],
    ["@@ -1,0 +2,2 @@\n+\n+" + version, null],
    ["@@ -0,0 +1,1 @@\n+\n@@ -2,0 +3,1 @@\n+" + version, null]
  ];
  for (const [patch, reason] of cases) {
    const result = await evaluate(copilotOnly(), [], { prFiles: [{ filename: "notes", status: "modified", patch }], commits: headWith({ notes: "n" }) });
    const held = result.logs.some((line) => line.includes(HELD_WAIT) && line.includes("lfs: 1"));
    assert.equal(held ? "lfs" : null, reason, `${JSON.stringify(patch)}\n${result.logs.join("\n")}`);
    assert.equal(result.merges.length, reason === null ? 1 : 0, `${JSON.stringify(patch)}\n${result.logs.join("\n")}`);
  }
});

// ── #223 round 4 (Copilot's 48YK, decision Q65 a): an exhaustion record that can't be read holds a Copilot-only head ──
// Three dirty rounds, a late clean round of an earlier commit, and an exhaustion comment scrolled off the last 100
// comments that a failed read can't find: whether the loop's exhaustion is still the newest word is unknown.
test("#223 (48YK): a capped loop whose comments can't be read in full holds a Copilot-only head on both paths", async () => {
  const scrolled = { claudeReviews: claudeRounds("d d d c"), comments: { totalCount: 150, nodes: [] } };
  const failed = { allCommentsError: Object.assign(new Error("Server Error"), { status: 500 }) };

  const merged = await evaluate(copilotOnly(scrolled), [], failed);
  assert.deepEqual(merged.merges, [], merged.logs.join("\n"));
  assert.ok(merged.logs.some((line) => line.includes("waits for a person")), merged.logs.join("\n"));

  for (const action of ["synchronize", "auto_merge_enabled"]) {
    const armed = await evaluate(personArmed({ ...scrolled, copilotReviews: { nodes: [copilotReview(HEAD)] } }), [], { ...failed, prEvent: true, action });
    assert.deepEqual(disarms(armed), [DISABLE_AUTO_MERGE], `${action}\n${armed.logs.join("\n")}`);
  }

  // Below the cap there's no exhaustion to document, so comments that can't be read hold nothing.
  const uncapped = await evaluate(copilotOnly({ ...scrolled, claudeReviews: claudeRounds("d c") }), [], failed);
  assert.equal(uncapped.merges.length, 1, uncapped.logs.join("\n"));

  // Read in full and holding no exhaustion comment, the capped loop leaves Copilot's review standing in.
  const filler = Array.from({ length: 150 }, (_, i) => ({ user: { login: "stranger" }, body: `comment ${i}` }));
  const read = await evaluate(copilotOnly(scrolled), [], { comments: filler });
  assert.equal(read.merges.length, 1, read.logs.join("\n"));
  const readArmed = await evaluate(personArmed({ ...scrolled, copilotReviews: { nodes: [copilotReview(HEAD)] } }), [], { comments: filler, prEvent: true, action: "synchronize" });
  assert.deepEqual(disarms(readArmed), [], readArmed.logs.join("\n"));
});

// ── #223 round 4 (Copilot's 48Xj, owner decision Q84 c): an HTML block the pre-pass doesn't handle holds the record ──
// A <div>, <table> or <details> line (CommonMark's HTML block 6) right before the heading, or inside the record, makes
// what follows raw HTML up to the next blank line. The pre-pass handles only blocks 1 and 2, so the PR waits.
for (const tag of ["div", "table", "details"]) {
  test(`#223 (48Xj): a <${tag}> line against the heading or inside the record holds the PR; after a blank line it doesn't`, async () => {
    const [heading, rest] = [RECORD.slice(0, RECORD.indexOf("\n")), RECORD.slice(RECORD.indexOf("\n"))];
    const held = {
      "right before the heading": `<${tag}>\n${RECORD}`,
      "a closing tag right before the heading": `</${tag}>\n${RECORD}`,
      "inside the record": RECORD.replace("\n| Final", `\n<${tag}>\n| Final`),
      "right after the record's last row": RECORD.replace("|\n\nCloses", `|\n<${tag}>\n\nCloses`)
    };
    for (const [name, record] of Object.entries(held)) {
      const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${record}` }));
      assert.deepEqual(result.merges, [], `${name}\n${result.logs.join("\n")}`);
    }
    const apart = {
      "a blank line between it and the heading": `<${tag}>\n\n${heading}${rest}`,
      "a blank line between the record and it": `${RECORD}\n<${tag}>\n`
    };
    for (const [name, record] of Object.entries(apart)) {
      const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${record}` }));
      assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
    }
  });
}

// ── #223 round 5 (River's REJECT at 1614ae8, must-fix 1): the classifier's cost is the patch's size ──
// A text line, half a megabyte of blank lines, then half a megabyte of version lines: every version line asks whether
// every line above it is blank, and none is a pointer's. Walking the blank lines for each answer took seconds; counting
// the blank lines that lead from line 1 once makes each answer O(1).
test("#223 r5: a 1 MB patch of blank lines, then version lines, after a text line classifies in under a second", async () => {
  const version = "version https://git-lfs.github.com/spec/v1";
  const lines = ["+size 1"];
  for (let i = 0; i < 250_000; i++) {
    lines.push("+");
  }
  for (let i = 0; i < Math.ceil(500_000 / (version.length + 2)); i++) {
    lines.push(`+${version}`);
  }
  const patch = `@@ -0,0 +1,${lines.length} @@\n${lines.join("\n")}`;
  assert.ok(patch.length >= 1_000_000, `${patch.length} bytes`);
  const started = performance.now();
  const result = await evaluate(copilotOnly(), [], { prFiles: [{ filename: "notes", status: "modified", patch }], commits: headWith({ notes: "n" }) });
  const elapsed = performance.now() - started;
  assert.equal(result.merges.length, 1, result.logs.join("\n"));
  assert.ok(elapsed < 1000, `took ${Math.round(elapsed)} ms`);
});

// A renamed file's whole blob is read only up to a cap: past it, the run holds the PR before it calls git.getBlob,
// which would serve up to 100 MB to decode in memory.
test("#223 r5: a renamed or copied file whose head blob is over the cap holds the PR without reading the blob", async () => {
  for (const status of ["renamed", "copied"]) {
    const file = { filename: "notes/b.txt", previous_filename: "notes/a.txt", status, patch: "@@ -1 +1 @@\n-a\n+b" };
    const options = { prFiles: [file], commits: headWith({ "notes/b.txt": { sha: "nb", size: 100 * 1024 * 1024 } }), blobs: { nb: "b\n" } };
    const result = await evaluate(copilotOnly(), [], options);
    const why = `${status}\n${result.logs.join("\n")}`;
    assert.deepEqual(result.merges, [], why);
    assert.ok(result.logs.some((line) => line.includes("Couldn't classify")), why);
    assert.ok(!result.calls.some(({ call }) => call === "git.getBlob"), `${status}: ${JSON.stringify(result.calls)}`);
  }
});

// River's advisory at 1614ae8: getBlob's content is base64; any other encoding isn't decoded as UTF-8 but holds, as
// an unreadable blob does.
test("#223 r5: a renamed file's blob in an encoding other than base64 holds the PR", async () => {
  const file = { filename: "notes/b.txt", previous_filename: "notes/a.txt", status: "renamed", patch: "@@ -1 +1 @@\n-a\n+b" };
  const options = { prFiles: [file], commits: headWith({ "notes/b.txt": "nb" }), blobs: { nb: "b\n" } };
  const result = await evaluate(copilotOnly(), [], { ...options, blobEncoding: "utf-8" });
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  assert.ok(result.logs.some((line) => line.includes("Couldn't classify")), result.logs.join("\n"));
  const control = await evaluate(copilotOnly(), [], options);
  assert.equal(control.merges.length, 1, control.logs.join("\n"));
});

// ── #223 round 5 (River's must-fix 2): each part of HTML_OPEN is pinned ──
test("#223 r5 (R6): a declaration (<!DOCTYPE) running into the heading holds the PR", async () => {
  const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n<!DOCTYPE html\n${RECORD}` }));
  assert.deepEqual(result.merges, [], result.logs.join("\n"));
  // CommonMark's kind 4 opens with "<!" and any ASCII letter, so a lowercase one holds across a blank line too.
  const lower = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n<!doctype html\n\n${RECORD}` }));
  assert.deepEqual(lower.merges, [], lower.logs.join("\n"));
  const apart = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n<!DOCTYPE html>\n\n${RECORD}` }));
  assert.equal(apart.merges.length, 1, apart.logs.join("\n"));
});

test("#223 r5 (R7): a tag indented one to three spaces against the heading holds the PR", async () => {
  for (const indent of [" ", "  ", "   "]) {
    const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${indent}<div>\n${RECORD}` }));
    assert.deepEqual(result.merges, [], `${JSON.stringify(indent)}\n${result.logs.join("\n")}`);
  }
});

// ── #223 round 5 (team-lead's call under Q84 c): HTML blocks 3, 4 and 5 run past blank lines to their closers ──
// A record inside one renders as nothing on GitHub, so from the opener to its closer (or the body's end) every line
// is HTML and a heading there holds the PR. A block that closes before the record leaves it standing. Kind 4 is a
// declaration, "<!" and a letter, to the first line holding ">".
for (const [kind, open, close] of [[3, "<?php", "?>"], [4, "<!DOCTYPE html", ">"], [5, "<![CDATA[", "]]>"]]) {
  test(`#223 r5: an HTML block of kind ${kind} (${open} to ${close}) holds a record inside it, and one closed before it doesn't`, async () => {
    const held = {
      "never closed": `${open}\n\n${RECORD}`,
      "indented 3 spaces, never closed": `   ${open}\n\n${RECORD}`,
      "closed after the record": `${open}\n\n${RECORD}\n${close}\n`,
      "opened in a paragraph": `Some text\n${open}\n\n${RECORD}\n${close}\n`,
      // Its lines are HTML, not blanked: against the record's last row it ends the record as no row can.
      "opened against the record's last row": RECORD.replace("|\n\nCloses", `|\n${open}\n\nCloses`),
      // A heading inside is HTML, not blanked away: it holds the PR though the block closes before the record.
      "a heading inside, closed before the record": `${open}\n\n## Review rounds\n\n${close}\n\n${RECORD}`
    };
    for (const [name, record] of Object.entries(held)) {
      const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${record}` }));
      assert.deepEqual(result.merges, [], `${name}\n${result.logs.join("\n")}`);
    }
    const apart = {
      "closed on its opening line": `${open} x ${close}\n\n${RECORD}`,
      "closed before a blank line": `${open}\nx\n${close}\n\n${RECORD}`,
      "closed on the line before the heading": `${open}\nx\n${close}\n${RECORD}`,
      // Once it closes, a fence after it is blanked as code, its quoted heading no second section.
      "closed before a fence quoting the heading": `${open}\nx\n${close}\n\n\u0060\u0060\u0060\n## Review rounds\n\u0060\u0060\u0060\n\n${RECORD}`
    };
    for (const [name, record] of Object.entries(apart)) {
      const result = await evaluate(readyPr({ body: `## Why\n\nA fix.\n\n${record}` }));
      assert.equal(result.merges.length, 1, `${name}\n${result.logs.join("\n")}`);
    }
  });
}

// ── #223 round 5 (Copilot's thread at f7956f6): a moved file its path or mode classifies reads no blob ──
// An excluded path, a symlink or submodule mode, or a media name settles the class before any patch is read, so a bulk
// move makes no git.getBlob call for them, and one over the whole-blob cap still classifies as its path or mode says.
test("#223 r5: a moved file whose path or mode classifies it is classified without reading its blob, at any size", async () => {
  const big = 2 * 1024 * 1024;
  const cases = {
    "an excluded lockfile": ["package-lock.json", { sha: "x", size: big }, "excluded"],
    "a small excluded file": ["dist/app.js", { sha: "x", size: 40 }, "excluded"],
    "a symlink": ["link", { sha: "x", mode: "120000", size: 6 }, "symlink"],
    "a media file": ["doc.pdf", { sha: "x", size: big }, null]
  };
  for (const [name, [path, entry, reason]] of Object.entries(cases)) {
    const file = { filename: path, previous_filename: "notes.txt", status: "renamed", patch: "@@ -1 +1 @@\n-a\n+b" };
    const result = await evaluate(copilotOnly(), [], { prFiles: [file], commits: headWith({ [path]: entry }) });
    const why = `${name}\n${result.logs.join("\n")}`;
    assert.ok(!result.calls.some(({ call }) => call === "git.getBlob"), `${name}: ${JSON.stringify(result.calls)}`);
    if (reason === null) {
      assert.equal(result.merges.length, 1, why);
    } else {
      assert.deepEqual(result.merges, [], why);
      assert.ok(result.logs.some((line) => line.includes(HELD_WAIT) && line.includes(`${reason}: 1`)), why);
    }
  }
});
