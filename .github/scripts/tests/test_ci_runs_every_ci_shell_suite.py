"""CI runs every .github/ci/tests/*.test.sh suite, the same list the pre-push hook runs (#28).

Before #28, ci.yml ran only check-coverage.test.sh. prepare.test.sh, expose-dnx.test.sh and the rest ran only in the hook's
10-repo-tests step, so a PR pushed without the hook, or merged by hand, could break the scripts they test unnoticed.

The contract:

- ci.yml's Hook tests job runs `bash .github/hooks/pre-push.d/10-repo-tests.sh`, the hook's own step. CI and the hook read one
  glob, so they can't drift, and a new suite runs in CI with no edit to ci.yml.
- No other step names a .github/ci/tests/ suite, so none runs twice.
- The job runs on every PR: no `if`, no `needs`, and the pull_request trigger has no path filter. That covers every PR that
  touches .github/ci/**, prepare.sh or the suites.
- The guard: run from a root holding a stub of each suite in the repo, plus a new one, the job's step runs every stub.
"""

import json
import shutil
import subprocess
from pathlib import Path

REPO = Path(__file__).resolve().parents[3]
CI = REPO / ".github" / "workflows" / "ci.yml"
STEP = "bash .github/hooks/pre-push.d/10-repo-tests.sh"
SUITES = REPO / ".github" / "ci" / "tests"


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


def workflow():
    return load(CI)


def hook_tests():
    jobs = workflow()["jobs"]
    assert "hook-tests" in jobs, f"ci.yml has no hook-tests job: {list(jobs)}"
    return jobs["hook-tests"]


def suites_step():
    found = [step for step in hook_tests()["steps"] if str(step.get("run", "")).strip() == STEP]
    assert len(found) == 1, f"the hook-tests job should have exactly one step whose run is {STEP!r}: {found}"
    return found[0]


def test_the_hook_tests_job_runs_the_hooks_repo_tests_step():
    step = suites_step()
    assert not step.get("continue-on-error"), "a failing suite must fail the job"
    assert not step.get("if"), "the step runs on every run of the job"


def test_no_other_step_runs_a_ci_suite_by_name():
    for name, job in workflow()["jobs"].items():
        for step in job.get("steps", []):
            run = str(step.get("run", ""))
            assert ".github/ci/tests/" not in run, f"{name}: {step.get('name')!r} runs a suite by name, so it would run twice: {run}"


def test_the_job_runs_on_every_pr():
    job = hook_tests()
    assert "if" not in job, f"the hook-tests job is conditional: {job['if']}"
    assert "needs" not in job, f"the hook-tests job waits on {job['needs']}, which can skip it"
    # PyYAML reads the bare key on as True.
    triggers = workflow().get("on", workflow().get(True))
    pull_request = triggers["pull_request"] or {}
    assert not {"paths", "paths-ignore"} & set(pull_request), f"ci.yml's pull_request trigger has a path filter: {pull_request}"


def test_the_step_runs_every_suite_in_the_repo_and_a_new_one(tmp_path):
    names = sorted(path.name for path in SUITES.glob("*.test.sh"))
    assert names, f"no suites in {SUITES}"
    names.append("zz-added-later.test.sh")

    root = tmp_path / "repo"
    shutil.copytree(REPO / ".github" / "hooks" / "pre-push.d", root / ".github" / "hooks" / "pre-push.d")
    tests = root / ".github" / "ci" / "tests"
    tests.mkdir(parents=True)
    for name in names:
        (tests / name).write_text(f'echo "ran {name}" >> "$RAN"\n')
    (tests / "helper.sh").write_text('echo "ran helper.sh" >> "$RAN"\n')
    ran = tmp_path / "ran.txt"

    run = suites_step()["run"]
    done = subprocess.run(["bash", "--noprofile", "--norc", "-e", "-o", "pipefail", "-c", run], cwd=root,
                          env={"PATH": "/usr/bin:/bin", "RAN": str(ran)}, capture_output=True, text=True, check=False)
    assert done.returncode == 0, done.stdout + done.stderr
    assert sorted(ran.read_text().split("\n")[:-1]) == sorted(f"ran {name}" for name in names), done.stdout


def test_a_failing_suite_fails_the_step(tmp_path):
    root = tmp_path / "repo"
    shutil.copytree(REPO / ".github" / "hooks" / "pre-push.d", root / ".github" / "hooks" / "pre-push.d")
    tests = root / ".github" / "ci" / "tests"
    tests.mkdir(parents=True)
    (tests / "a.test.sh").write_text("exit 1\n")
    (tests / "b.test.sh").write_text("exit 0\n")

    done = subprocess.run(["bash", "--noprofile", "--norc", "-e", "-o", "pipefail", "-c", suites_step()["run"]], cwd=root,
                          env={"PATH": "/usr/bin:/bin"}, capture_output=True, text=True, check=False)
    assert done.returncode != 0, done.stdout + done.stderr
    assert "a.test.sh" in done.stderr, done.stdout + done.stderr
