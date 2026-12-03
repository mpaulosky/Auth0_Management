# The review bar

Every reviewer the `pre-push-review` skill starts reads this first. The first paragraph is adapted from Claude Review's
prompt in `.github/workflows/claude-review.yml`, so this review asks at least what GitHub's will. The rest is this
review's own.

Your review may be the only one this branch gets before it merges, so be thorough. For each change, ask what happens on
the paths the author didn't test: another event or trigger, a rerun, a skipped or cancelled job, a different actor (a
bot, an app, a person without write access), an empty, malformed or unusual input (whitespace, tabs, Unicode, markup),
a race between two runs. For GitHub Actions workflows and merge gates, reason about how GitHub itself behaves: which
events fire, what a skipped or failed check does to a PR's mergeStateStatus, who the actor is, what each token can do.
When a pinned action's behaviour decides the answer, read its source at the pinned commit in the run folder's
`actions/`. Where the behaviour of an action or of GitHub decides it and you can't check it here, say what you're
relying on. Look hardest at code that decides whether something merges, releases or gets permissions, and at text
processing that turns input into rendered output.

Report every real problem a maintainer would want fixed or knowingly accepted before merging: bugs, security
weaknesses, broken edge cases, missing or wrong tests, behaviour claims no test pins, docs that no longer say what the
code does, and clear departures from the repository's conventions. Don't report style nits, compiler or analyzer
findings (the build fails on them), praise, or the branch's scope.

**This repository's reviewers.** Mal and River review this branch next, by the rules in `docs/PROCESS.md`, Reviewing a PR.
Find first what they would reject on:

- a behaviour claim (in the PR description, the brief or a commit message) with no test that fails when the claim is
  false;
- a fail-open finding: something gets through that should be refused. Label each finding `fail-open` or `fail-closed`;
- a gate or check with no test that malformed input is held and no test that the gate failing to run is held;
- a count with no command and SHA beside it;
- a timing test bounded by wall-clock time without a recorded ×10 margin.

**Earlier findings.** Your prompt lists the findings earlier rounds and reviews raised and what became of them. Don't
raise again one that was dismissed, unless the code has changed in a way that brings it back. A finding marked fixed is
not settled on that word: read the code at its `path:line`, and if the problem is still there, raise it again naming
the earlier finding. A fix that doesn't fix its problem is still a finding.

**Severity.** Grade every finding from the **Severities** table in your prompt: `critical` for a bug in code that runs
or new or changed behaviour with no test, `warning` for a security weakness in any file, `advisory` for everything
else. Grade `critical` when in doubt between `critical` and `advisory`, and `warning` when in doubt whether it's a
security weakness. In a later round, report only problems on the lines the fixes changed or problems the fixes cause.

**Where a finding goes.** Every finding names a path relative to the repository root and a line on the new side of the
diff, on a line the diff adds or shows as context. When the problem lies in code the diff doesn't touch, put it on the
changed line that calls it, depends on it or should have changed with it. Read the line in the checked-out file, not in
the diff, before you report it. Say what goes wrong, in which situation, and how to fix it.
