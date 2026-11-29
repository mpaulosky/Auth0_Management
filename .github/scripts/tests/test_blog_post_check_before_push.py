"""The release docs job and the backfill job run check-blog-posts.sh on the posts they wrote before they push them (#32).

Both jobs rebuild every post main doesn't have and force-push the result to one branch, docs/release-notes or
docs/backfill-blog-posts, whose PR has auto-merge armed. A post that fails check-blog-posts.sh fails that PR's required
markdownlint job, and the next run's rebuild wipes any hand-fix to it, so the PR stays stuck and holds back every later post.
Running the check between writing the posts and pushing them fails the run instead, before anything reaches the branch.

The contract:

- Each job has one step that runs `bash .github/ci/check-blog-posts.sh`, after the step that writes the posts and before the
  step that force-pushes them, run when the posts changed, as the push is, and never with continue-on-error.
- The step's run fails on a post check-blog-posts.sh fails, and passes on one it passes.
"""

import json
import shutil
import subprocess
from pathlib import Path

import pytest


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


REPO = Path(__file__).resolve().parents[3]
WORKFLOWS = REPO / ".github" / "workflows"
CHECK = "bash .github/ci/check-blog-posts.sh"

# (workflow, job, the id of the step that writes the posts)
JOBS = [("release.yml", "docs", "docs"), ("backfill-blog-posts.yml", "backfill", "docs")]


def steps(workflow, job):
    jobs = load(WORKFLOWS / workflow)["jobs"]
    assert job in jobs, f"{workflow} has no {job} job: {list(jobs)}"
    return jobs[job]["steps"]


def check_step(workflow, job):
    found = [step for step in steps(workflow, job) if CHECK in str(step.get("run", ""))]
    assert len(found) == 1, f"{workflow}'s {job} job should run {CHECK!r} in exactly one step: {found}"
    return found[0]


def push_step(workflow, job):
    found = [step for step in steps(workflow, job) if "git push --force" in str(step.get("run", ""))]
    assert len(found) == 1, f"expected one step in {workflow}'s {job} job that force-pushes the posts: {found}"
    return found[0]


def write_step(workflow, job, step_id):
    found = [step for step in steps(workflow, job) if step.get("id") == step_id]
    assert len(found) == 1, f"expected one step with id {step_id} in {workflow}'s {job} job: {found}"
    return found[0]


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_posts_are_checked_after_they_are_written_and_before_they_are_pushed(workflow, job, step_id):
    order = steps(workflow, job)
    written = order.index(write_step(workflow, job, step_id))
    checked = order.index(check_step(workflow, job))
    pushed = order.index(push_step(workflow, job))
    assert written < checked < pushed, f"{workflow}'s {job} job: write {written}, check {checked}, push {pushed}"


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_check_runs_whenever_the_push_does_and_its_failure_stops_the_job(workflow, job, step_id):
    step = check_step(workflow, job)
    assert step.get("if") == push_step(workflow, job).get("if"), f"{workflow}'s {job} job: the check and the push run on different ifs"
    assert not step.get("continue-on-error"), f"{workflow}'s {job} job: a failed check must fail the job"


def site(tmp_path, body):
    """A root holding the repo's .github/ci scripts, one ADR and one post with the given body."""
    root = tmp_path / "site"
    shutil.copytree(REPO / ".github" / "ci", root / ".github" / "ci")
    (root / "docs" / "adr").mkdir(parents=True)
    (root / "docs" / "adr" / "0004-a-record.md").write_text("# A record\n")
    (root / "docs" / "blogs").mkdir(parents=True)
    post = f'---\npost_title: "A post"\n---\n# A post\n\n{body}\n'
    (root / "docs" / "blogs" / "2026-01-01-pr-1-post.md").write_text(post)
    return root


def run_step(workflow, job, root):
    """The check step's run, as the runner runs it (bash -e -o pipefail), from the root."""
    run = check_step(workflow, job)["run"]
    return subprocess.run(["bash", "--noprofile", "--norc", "-e", "-o", "pipefail", "-c", run],
                          cwd=root, capture_output=True, text=True, check=False)


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_check_fails_the_run_on_a_post_with_a_link_that_does_not_resolve(tmp_path, workflow, job, step_id):
    done = run_step(workflow, job, site(tmp_path, "See [the record](docs/adr/0004-a-record.md)."))
    assert done.returncode != 0, done.stdout + done.stderr
    assert "doesn't resolve from docs/blogs/" in done.stdout, done.stdout + done.stderr


@pytest.mark.parametrize(("workflow", "job", "step_id"), JOBS)
def test_the_check_passes_a_post_that_check_blog_posts_passes(tmp_path, workflow, job, step_id):
    done = run_step(workflow, job, site(tmp_path, "See [the record](../adr/0004-a-record.md)."))
    assert done.returncode == 0, done.stdout + done.stderr
