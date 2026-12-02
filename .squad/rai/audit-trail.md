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
