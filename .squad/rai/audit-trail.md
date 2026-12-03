# RAI Audit Trail

> Append-only evidence log. Entries are redacted — never contains raw secrets or harmful content.

<!-- Rai appends findings below -->

## 2026-12-01 Rai review: PR #198 (#7 part A), head fd1c2bd. Verdict: GREEN
Scope: AI trust boundary of claude_review_steps.cs (notes, warn) and the claude-review.yml wiring.
- Steering: notes keeps the Python's gates (author_association OWNER, same-repo head, body read live, fence-aware markers, 8000-byte cap, random nonce, indented lines). No new path for PR text to reach the prompt. Code runs from the base's commit, built with the base's global.json, before any PR read; the PR cannot change the step that holds the OAuth token.
- Claude output: warn reads the execution file only to classify (regex, is_error/cost/usage/turns). It echoes none of Claude's text; warnings are fixed strings plus the step outcome. Injected text can at most change the advice wording. Nothing from Claude is posted by these steps.
- Honesty: warnings still say unreviewed pieces hold the merge for a person; capped/unreached/unknown causes are kept apart; nothing is claimed as reviewed.
- Decisions: none moved to the AI. The author's accepted findings stay a human, owner-only input; the merge hold stays.
- Advisory only: the Python fallback (base without the .cs) stays until part B; ensure it is removed there. Escaping/token safety left to River.

## 2026-12-02: PR #262 (#7 part D, answer check ported to C#): 🟡 Yellow

- Head at the start and the end: a0d5926fcfc6f028edff8f46902a86050b59e109. Read from a worktree under /tmp.
- Checked: findings are written only after the leak and schema checks and redaction. Exceptions, an unread answer and build failures all fail closed. The base's script is built, never the PR's. The three divergences are disclosed and acceptable. The posted review is unchanged (recordings, live parity tests).
- F1 (fail-closed today, advisory): a failed `has answer` probe falls back to the Python without a notice. Part E (#7) must make it fail the step.
- F2 (fail-open, pre-existing): PII in the AI answer isn't redacted. No issue tracks it; one is needed.
- No secrets or harmful content recorded here.
