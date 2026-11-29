"""Dependabot Auto-Merge arms auto-merge only on patch and minor updates; a major update waits for a person.

dependabot/fetch-metadata reads the PR's update-type, the highest semver change across every dependency in it, so one major
update in a grouped PR holds the whole PR. Arming is allowed by name (patch, minor), so an empty or unknown update-type holds the
PR too. Aspire's major updates are no longer ignored in .github/dependabot.yml: Aspire 17 is in (ADR 0015), so a future
Aspire major reaches a PR and waits for a person like any other.
"""

import json
import re
import subprocess
from pathlib import Path

GITHUB = Path(__file__).resolve().parents[2]
WORKFLOW = GITHUB / "workflows" / "dependabot-auto-merge.yml"
DEPENDABOT = GITHUB / "dependabot.yml"

ARMED_UPDATE_TYPES = {"version-update:semver-patch", "version-update:semver-minor"}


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


def job():
    jobs = load(WORKFLOW)["jobs"]
    assert list(jobs) == ["enable-auto-merge"], f"expected one job, enable-auto-merge: {list(jobs)}"
    return jobs["enable-auto-merge"]


def steps_using(prefix):
    return [step for step in job()["steps"] if str(step.get("uses", "")).startswith(prefix)]


def metadata_step():
    found = steps_using("dependabot/fetch-metadata@")
    assert len(found) == 1, f"expected one dependabot/fetch-metadata step: {found}"
    assert found[0].get("id"), "the fetch-metadata step needs an id, so a later step can read its update-type"
    return found[0]


def arming_step():
    found = steps_using("actions/github-script@")
    assert len(found) == 1, f"expected one github-script step, the one that arms auto-merge: {found}"
    return found[0]


def test_permissions_are_set_on_the_job_only():
    workflow = load(WORKFLOW)
    assert workflow.get("permissions") == {}, "the workflow grants nothing; the job asks for what it needs"
    assert job().get("permissions") == {"contents": "write", "pull-requests": "write"}


def test_the_job_runs_only_on_dependabots_ready_prs_to_main():
    condition = " ".join(job()["if"].split())
    for part in ("github.event_name == 'pull_request_target'", "github.event.pull_request.user.login == 'dependabot[bot]'",
                 "github.event.pull_request.base.ref == 'main'", "github.event.pull_request.draft == false"):
        assert part in condition, f"{part!r} is missing from the job's if: {condition}"


def test_fetch_metadata_is_pinned_to_a_full_sha_with_its_exact_version():
    lines = [line for line in WORKFLOW.read_text().splitlines() if "dependabot/fetch-metadata@" in line]
    assert len(lines) == 1, lines
    assert re.fullmatch(r"\s*(- )?uses: dependabot/fetch-metadata@[0-9a-f]{40} # v\d+\.\d+\.\d+", lines[0]), lines[0]


def test_metadata_is_read_before_auto_merge_is_armed():
    steps = job()["steps"]
    assert steps.index(metadata_step()) < steps.index(arming_step())


def test_auto_merge_is_armed_only_for_patch_and_minor_updates():
    condition = arming_step().get("if")
    assert isinstance(condition, str), "the arming step must be conditional on the update type"
    output = rf"steps\.{re.escape(metadata_step()['id'])}\.outputs\.update-type"
    comparison = rf"{output} == '([a-z:-]+)'"
    expression = " ".join(condition.split())
    assert re.fullmatch(rf"{comparison}( \|\| {comparison})*", expression), f"expected only update-type comparisons: {expression}"
    assert set(re.findall(comparison, expression)) == ARMED_UPDATE_TYPES


def test_a_major_update_is_never_armed():
    assert "version-update:semver-major" not in ARMED_UPDATE_TYPES
    assert "semver-major" not in arming_step()["if"]


def test_aspire_major_updates_are_not_ignored_now_that_aspire_17_is_in():
    # ADR 0015 (docs/adr/0015-aspire-17-moves-before-the-net-11-retarget.md) moved Aspire to 17 ahead of the net11 retarget,
    # so the ignore that held its majors back is gone. An ignore with no update-types holds every version, majors included.
    nuget = [block for block in load(DEPENDABOT)["updates"] if block["package-ecosystem"] == "nuget"]
    assert len(nuget) == 1, nuget
    holding = [entry for entry in nuget[0].get("ignore") or []
               if str(entry.get("dependency-name", "")).lower().startswith("aspire")
               and ("update-types" not in entry or "version-update:semver-major" in entry["update-types"])]
    assert holding == [], f"Aspire major updates are still ignored: {holding}"
