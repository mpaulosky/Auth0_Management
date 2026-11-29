"""ci.yml's shell test suites run in three jobs, each well inside its timeout (#45).

Hook tests ran every shell suite one after another, about 4 minutes against a 5-minute timeout, and a slow runner cancelled it
at 5m14s with no test failing (#42, run 46321796567). The two slowest suites, cleanup.test.sh (1m38s to 2m23s) and
watch-pr.test.sh (about 45s), now run in their own jobs, in parallel with the rest, so each job has about twice its slowest
observed time as headroom, and a slowdown shows in the suite's own job.

The contract:

- Three jobs, by id and stable name: hook-tests "Hook tests", cleanup-tests "Cleanup script tests" and watch-pr-tests
  "PR watcher script tests". A ruleset requires a check by its name, so the names are pinned, and no other ci.yml job has one.
- Each runs on ubuntu-latest with timeout-minutes 5, on every run of the workflow (no if, no needs), with nothing marked
  continue-on-error, so a cancelled or failed suite fails its job and can't be read as a pass.
- Each checks out with a full-SHA-pinned actions/checkout and persist-credentials: false, asks for no permissions of its own
  (the workflow's contents: read applies) and uses no secret.
- Every scripts/tests/*.test.sh and .github/hooks/tests/*.test.sh runs in exactly one step of exactly one of them, and the two
  slow suites run only in their own jobs.
"""

import json
import re
import subprocess
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
CI = REPO / ".github" / "workflows" / "ci.yml"

JOBS = {
    "hook-tests": "Hook tests",
    "cleanup-tests": "Cleanup script tests",
    "watch-pr-tests": "PR watcher script tests",
}
TIMEOUT_MINUTES = 5
OWN_JOB = {
    "scripts/tests/cleanup.test.sh": "cleanup-tests",
    "scripts/tests/watch-pr.test.sh": "watch-pr-tests",
}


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


def jobs():
    return load(CI)["jobs"]


def job(job_id):
    all_jobs = jobs()
    assert job_id in all_jobs, f"ci.yml has no {job_id} job: {list(all_jobs)}"
    return all_jobs[job_id]


def suites():
    return sorted(str(path.relative_to(REPO)) for folder in ("scripts/tests", ".github/hooks/tests")
                  for path in (REPO / folder).glob("*.test.sh"))


def runs_of(suite):
    """(job id, step name) of each step whose run is `bash <suite>`."""
    return [(job_id, step.get("name")) for job_id, body in jobs().items() for step in body.get("steps", [])
            if str(step.get("run", "")).strip() == f"bash {suite}"]


@pytest.mark.parametrize(("job_id", "name"), JOBS.items())
def test_each_job_has_its_stable_name_and_no_other_job_shares_it(job_id, name):
    assert job(job_id).get("name") == name
    others = [other for other, body in jobs().items() if other != job_id and body.get("name") == name]
    assert others == [], f"{name!r} also names {others}"


@pytest.mark.parametrize("job_id", JOBS)
def test_each_job_has_the_timeout_and_runs_on_every_run(job_id):
    body = job(job_id)
    assert body.get("runs-on") == "ubuntu-latest"
    assert body.get("timeout-minutes") == TIMEOUT_MINUTES
    assert "if" not in body, f"{job_id} is conditional: {body.get('if')}"
    assert "needs" not in body, f"{job_id} waits on {body.get('needs')}, which can skip it"
    assert not body.get("continue-on-error"), f"{job_id} can fail and still pass"
    for step in body["steps"]:
        assert not step.get("continue-on-error"), f"{job_id}: {step.get('name')!r} can fail and still pass"
        assert "if" not in step, f"{job_id}: {step.get('name')!r} is conditional: {step.get('if')}"


@pytest.mark.parametrize("job_id", JOBS)
def test_each_job_checks_out_pinned_without_credentials_and_asks_for_nothing(job_id):
    body = job(job_id)
    assert "permissions" not in body, f"{job_id} asks for permissions: {body['permissions']}"
    assert load(CI)["permissions"] == {"contents": "read"}
    checkouts = [step for step in body["steps"] if str(step.get("uses", "")).startswith("actions/checkout@")]
    assert len(checkouts) == 1, f"{job_id}: {checkouts}"
    assert re.fullmatch(r"actions/checkout@[0-9a-f]{40}", checkouts[0]["uses"]), checkouts[0]["uses"]
    assert checkouts[0].get("with", {}).get("persist-credentials") is False
    assert body["steps"][0] is checkouts[0], f"{job_id}: checkout isn't the first step"
    assert "secrets." not in json.dumps(body), f"{job_id} uses a secret"


def test_every_shell_suite_runs_in_exactly_one_of_the_jobs():
    assert suites(), "no suites found"
    for suite in suites():
        found = runs_of(suite)
        assert len(found) == 1, f"{suite} should run in exactly one step: {found}"
        assert found[0][0] in JOBS, f"{suite} runs in {found[0][0]}, not one of {list(JOBS)}"


@pytest.mark.parametrize(("suite", "job_id"), OWN_JOB.items())
def test_the_slow_suites_run_only_in_their_own_jobs(suite, job_id):
    assert [found_job for found_job, _ in runs_of(suite)] == [job_id]
    runs = [str(step.get("run", "")) for step in job(job_id)["steps"] if "run" in step]
    assert runs == [f"bash {suite}"], f"{job_id} should run only {suite}: {runs}"
