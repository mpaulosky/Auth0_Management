"""The release docs job and the backfill job run Lint Markdown's markdownlint check before they push (#43).

#42 runs check-blog-posts.sh in both jobs before the force-push. Lint Markdown's required markdownlint job also runs
markdownlint-cli2 over **/*.md under .markdownlint-cli2.jsonc, and these jobs rewrite README.md and docs/README.md (the
release tables) as well as writing posts, so a file that breaks a rule would still open a PR that never passes. That config
ignores docs/blogs/**, so for a post the check is check-blog-posts.sh; for the tables it is markdownlint.

The contract:

- Each job has one step that uses DavidAnson/markdownlint-cli2-action at the full SHA Lint Markdown's markdownlint step pins,
  with the same inputs (globs "**/*.md", no config of its own, so .markdownlint-cli2.jsonc applies), so the two check the
  same files under the same rules and the same markdownlint-cli2. Neither workflow runs npx.
- The step runs after the step that writes the files and before the step that force-pushes them, on the push's if, with no
  continue-on-error.
- Run as the step runs it (markdownlint-cli2 over its globs, from the root), a README.md that breaks a markdownlint rule
  fails and a clean one passes. This case needs markdownlint-cli2 on PATH and skips without it.
"""

import json
import shutil
import subprocess
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
WORKFLOWS = REPO / ".github" / "workflows"
ACTION = "DavidAnson/markdownlint-cli2-action@"

# (workflow, job, the id of the step that writes the files)
JOBS = [("release.yml", "docs", "docs"), ("backfill-blog-posts.yml", "backfill", "docs")]


def load(path):
    try:
        import yaml
    except ImportError:
        # pytest may run through uvx, which has no PyYAML: read the file with it in a one-off environment.
        script = "import json, sys, yaml; print(json.dumps(yaml.safe_load(open(sys.argv[1])), default=str))"
        done = subprocess.run(["uvx", "--with", "pyyaml", "python", "-I", "-c", script, str(path)],
                              check=True, capture_output=True, text=True)
        return json.loads(done.stdout)
    return yaml.safe_load(path.read_text())


def steps(workflow, job):
    jobs = load(WORKFLOWS / workflow)["jobs"]
    assert job in jobs, f"{workflow} has no {job} job: {list(jobs)}"
    return jobs[job]["steps"]


def lint_steps(workflow, job):
    return [step for step in steps(workflow, job) if str(step.get("uses", "")).startswith(ACTION)]


def lint_step(workflow, job):
    found = lint_steps(workflow, job)
    assert len(found) == 1, f"{workflow}'s {job} job should use {ACTION} in exactly one step: {found}"
    return found[0]


def required_step():
    found = lint_steps("lint-markdown.yml", "markdownlint")
    assert len(found) == 1, f"Lint Markdown's markdownlint job should use {ACTION} once: {found}"
    return found[0]


def one(workflow, job, matches, what):
    found = [step for step in steps(workflow, job) if matches(step)]
    assert len(found) == 1, f"expected one step that {what} in {workflow}'s {job} job: {found}"
    return found[0]


def push_step(workflow, job):
    return one(workflow, job, lambda step: "git push --force" in str(step.get("run", "")), "force-pushes")


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_step_is_lint_markdowns_check_at_the_same_pin_and_inputs(workflow, job, step_id):
    step, required = lint_step(workflow, job), required_step()
    assert step["uses"] == required["uses"], f"{workflow}: {step['uses']} isn't Lint Markdown's {required['uses']}"
    assert step.get("with") == required.get("with") == {"globs": "**/*.md"}, step.get("with")


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_step_runs_after_the_write_and_before_the_push(workflow, job, step_id):
    order = steps(workflow, job)
    written = order.index(one(workflow, job, lambda step: step.get("id") == step_id, f"has id {step_id}"))
    linted = order.index(lint_step(workflow, job))
    pushed = order.index(push_step(workflow, job))
    assert written < linted < pushed, f"{workflow}'s {job} job: write {written}, lint {linted}, push {pushed}"


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_step_runs_whenever_the_push_does_and_its_failure_stops_the_job(workflow, job, step_id):
    step = lint_step(workflow, job)
    assert step.get("if") == push_step(workflow, job).get("if"), f"{workflow}: the lint and the push run on different ifs"
    assert not step.get("continue-on-error"), f"{workflow}: a failed lint must fail the job"


@pytest.mark.parametrize("workflow", sorted({workflow for workflow, _, _ in JOBS}))
def test_no_unpinned_npx(workflow):
    assert "npx" not in (WORKFLOWS / workflow).read_text(), f"{workflow} runs npx"


def lint(workflow, job, root):
    """markdownlint-cli2 over the job's lint step's globs, from the root, as the action runs it."""
    globs = lint_step(workflow, job)["with"]["globs"]
    return subprocess.run(["markdownlint-cli2", globs], cwd=root, capture_output=True, text=True, check=False)


def site(tmp_path, readme):
    root = tmp_path / "site"
    root.mkdir(parents=True)
    shutil.copy(REPO / ".markdownlint-cli2.jsonc", root / ".markdownlint-cli2.jsonc")
    (root / "README.md").write_text(readme)
    return root


@pytest.mark.skipif(shutil.which("markdownlint-cli2") is None, reason="needs markdownlint-cli2 on PATH")
@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_a_readme_that_breaks_a_rule_fails_and_a_clean_one_passes(tmp_path, workflow, job, step_id):
    bad = lint(workflow, job, site(tmp_path / "bad", "# Releases\n\n#No space after the hash\n"))
    assert bad.returncode != 0, bad.stdout + bad.stderr
    assert "MD018" in bad.stdout + bad.stderr, bad.stdout + bad.stderr
    good = lint(workflow, job, site(tmp_path / "good", "# Releases\n\n| Release | Post |\n| --- | --- |\n| v1.0.0 | A post |\n"))
    assert good.returncode == 0, good.stdout + good.stderr
