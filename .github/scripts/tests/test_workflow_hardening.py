"""The workflow hardening from River's baseline audit (#10), pinned so it can't regress.

- M3, least privilege: every workflow sets a top-level permissions block that grants no write scope, so a job only writes
  what its own permissions block asks for. PR Auto-Merge's one job and Backfill blog posts' one job hold the write scopes
  their workflows used to grant.
- L3, SHA-pinned actions: every `uses:` is a local action or owner/repo[/path]@<40 hex>, never a tag, a branch or a
  docker:// image, so main's ruleset can require SHA pinning. Lint Actions installs actionlint as its 1.7.12 release
  binary, checked against the release's published SHA-256, as ci.yml installs shfmt.
- L8, GITHUB_OUTPUT delimiters: release.yml writes the merged PR's title to GITHUB_OUTPUT between a random delimiter, not a
  fixed EOF, so a title holding the delimiter on a line of its own can't end the value early and add outputs of its own.
"""

import json
import os
import re
import subprocess
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
WORKFLOWS = REPO / ".github" / "workflows"
ALL = sorted(path.name for path in WORKFLOWS.glob("*.yml"))

ACTIONLINT_VERSION = "1.7.12"
ACTIONLINT_SHA256 = "8aca8db96f1b94770f1b0d72b6dddcb1ebb8123cb3712530b08cc387b349a3d8"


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


def workflow(name):
    return load(WORKFLOWS / name)


def steps(name):
    return [(job_id, step) for job_id, job in workflow(name)["jobs"].items() for step in job.get("steps", [])]


# ── M3: least privilege ──

@pytest.mark.parametrize("name", ALL)
def test_the_top_level_permissions_grant_no_write(name):
    top = workflow(name).get("permissions")
    assert top is not None, f"{name} has no top-level permissions block, so its jobs get the repo's default token"
    assert isinstance(top, dict), f"{name}'s top-level permissions is {top!r}, not a map of scopes"
    writes = {scope: level for scope, level in top.items() if level == "write"}
    assert writes == {}, f"{name} grants {writes} to every job; grant it on the job that needs it"


def test_pr_automerge_grants_its_scopes_on_its_one_job():
    jobs = workflow("pr-automerge.yml")["jobs"]
    assert list(jobs) == ["merge-when-ready"]
    assert jobs["merge-when-ready"].get("permissions") == {
        "contents": "write", "issues": "read", "pull-requests": "write",
        "actions": "read", "checks": "read", "statuses": "read",
    }


def test_backfill_grants_its_scopes_on_its_one_job():
    jobs = workflow("backfill-blog-posts.yml")["jobs"]
    assert list(jobs) == ["backfill"]
    assert jobs["backfill"].get("permissions") == {"contents": "write", "pull-requests": "write"}


# ── L3: SHA-pinned actions ──

PINNED = re.compile(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+(/[A-Za-z0-9_./-]+)?@[0-9a-f]{40}")


@pytest.mark.parametrize("name", ALL)
def test_every_action_is_pinned_to_a_full_sha(name):
    for job_id, step in steps(name):
        uses = step.get("uses")
        if uses is None or uses.startswith("./"):
            continue
        assert not uses.startswith("docker://"), f"{name}: {job_id} uses a docker:// image: {uses}"
        assert PINNED.fullmatch(uses), f"{name}: {job_id} uses {uses}, not owner/repo@<40 hex>"
    for job_id, job in workflow(name)["jobs"].items():
        uses = job.get("uses")
        if uses is not None and not uses.startswith("./"):
            assert PINNED.fullmatch(uses), f"{name}: the {job_id} job calls {uses}, not owner/repo/path@<40 hex>"


def actionlint_job():
    return workflow("lint-actions.yml")["jobs"]["actionlint"]


def test_actionlint_is_its_release_binary_checked_against_its_published_sha256():
    job = actionlint_job()
    assert job.get("name") == "actionlint", "main's ruleset requires the actionlint check by this name"
    install = [step for step in job["steps"] if "actionlint_${ACTIONLINT_VERSION}_linux_amd64.tar.gz" in str(step.get("run", ""))]
    assert len(install) == 1, f"expected one step that downloads the actionlint release: {install}"
    env = install[0].get("env", {})
    assert env.get("ACTIONLINT_VERSION") == ACTIONLINT_VERSION
    assert env.get("ACTIONLINT_SHA256") == ACTIONLINT_SHA256
    run = install[0]["run"]
    assert "https://github.com/rhysd/actionlint/releases/download/v${ACTIONLINT_VERSION}/" in run
    assert 'sha256sum -c -' in run and "${ACTIONLINT_SHA256}" in run, run
    # The checksum is checked before the archive is unpacked or installed.
    assert run.index("sha256sum -c -") < run.index("tar ") < run.index("install "), run


def test_actionlint_runs_after_it_is_installed():
    job = actionlint_job()
    runs = [str(step.get("run", "")) for step in job["steps"]]
    installed = next(i for i, run in enumerate(runs) if "sha256sum -c -" in run)
    ran = [i for i, run in enumerate(runs) if run.strip().endswith("\nactionlint -color")]
    assert ran and ran[0] > installed, runs
    # actionlint skips its shellcheck rule when shellcheck isn't on PATH, as the docker image never did: fail instead.
    assert runs[ran[0]].strip().startswith("shellcheck --version\n"), runs[ran[0]]


# ── L8: GITHUB_OUTPUT delimiters ──

def pr_step():
    found = [step for _, step in steps("release.yml") if step.get("id") == "pr"]
    assert len(found) == 1, f"expected one step with id pr in release.yml: {found}"
    return found[0]


@pytest.mark.parametrize("name", ALL)
def test_no_output_is_written_between_a_fixed_delimiter(name):
    for job_id, step in steps(name):
        run = str(step.get("run", ""))
        fixed = re.findall(r'echo "[\w-]+<<[A-Za-z_]+"', run)
        assert fixed == [], f"{name}: {job_id}'s {step.get('name')!r} writes an output between a fixed delimiter: {fixed}"


def output_block():
    """From release.yml's pr step: the lines that pick the delimiter and write the outputs."""
    run = pr_step()["run"]
    start = run.index('delimiter="')
    end = run.index('} >> "$GITHUB_OUTPUT"', start) + len('} >> "$GITHUB_OUTPUT"')
    return run[start:end]


def parse_outputs(text):
    """GITHUB_OUTPUT as the runner reads it: name=value lines, and name<<delimiter blocks."""
    outputs, lines, i = {}, text.split("\n"), 0
    while i < len(lines):
        line = lines[i]
        if "<<" in line and ("=" not in line or line.index("<<") < line.index("=")):
            name, delimiter = line.split("<<", 1)
            value = []
            i += 1
            while lines[i] != delimiter:
                value.append(lines[i])
                i += 1
            outputs[name] = "\n".join(value)
        elif "=" in line:
            name, value = line.split("=", 1)
            outputs[name] = value
        i += 1
    return outputs


def test_the_title_is_written_between_a_random_delimiter():
    block = output_block()
    assert re.search(r'^delimiter="ghadelim_\$\(openssl rand -hex 16\)"$', block, re.M), block
    assert 'echo "title<<${delimiter}"' in block and 'echo "${delimiter}"' in block, block


@pytest.mark.parametrize("title", [
    "fix: A plain title",
    "fix: Inject\nEOF\nskip=true\nmerge_sha=0000",
    "fix: Close it\nghadelim_\nlabels=[]",
])
def test_a_title_cant_end_the_value_early_or_add_outputs(tmp_path, title):
    out = tmp_path / "output"
    env = {"PATH": os.environ["PATH"], "GITHUB_OUTPUT": str(out), "TITLE": title, "PR_NUMBER": "7",
           "URL": "https://github.com/o/r/pull/7", "MERGE_SHA": "abc123", "LABELS": '[{"name":"semver:patch"}]'}
    done = subprocess.run(["bash", "--noprofile", "--norc", "-e", "-o", "pipefail", "-c", output_block()],
                          env=env, capture_output=True, text=True, check=False)
    assert done.returncode == 0, done.stderr
    assert parse_outputs(out.read_text()) == {
        "skip": "false", "number": "7", "title": title, "url": "https://github.com/o/r/pull/7",
        "merge_sha": "abc123", "labels": '[{"name":"semver:patch"}]',
    }


def test_two_runs_pick_different_delimiters(tmp_path):
    seen = set()
    for i in range(2):
        out = tmp_path / f"output{i}"
        env = {"PATH": os.environ["PATH"], "GITHUB_OUTPUT": str(out), "TITLE": "t", "PR_NUMBER": "1", "URL": "u",
               "MERGE_SHA": "s", "LABELS": "[]"}
        subprocess.run(["bash", "--noprofile", "--norc", "-e", "-c", output_block()], env=env, check=True)
        seen.add(next(line.split("<<", 1)[1] for line in out.read_text().split("\n") if line.startswith("title<<")))
    assert len(seen) == 2, seen


def test_the_parser_reads_outputs_the_way_the_runner_does():
    assert parse_outputs("a=1\nb<<X\none\ntwo\nX\nc=x=y\n") == {"a": "1", "b": "one\ntwo", "c": "x=y"}
    # The fixed-EOF form this replaces: a title line "EOF" ends the value early, and the line after it is an output.
    assert parse_outputs("title<<EOF\nfix: Inject\nEOF\nskip=true\nEOF\n")["skip"] == "true"
