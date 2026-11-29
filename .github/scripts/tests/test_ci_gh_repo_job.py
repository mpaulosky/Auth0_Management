"""Tests for ci.yml's gh-repo job, which judges a PR's tree by its base branch's check_gh_repo.py (mpaulosky/dotfiles#344,
R46/R61). No GitHub: the job's `run:` steps are read out of the YAML and run in bash against scratch git repos, with a bare
repo as `origin`, as the workflow runs them. They need PyYAML (or uvx) and shfmt v3.14 or a later v3 on PATH; the job's
shfmt install step is not run here, only checked for its pins.

Each job is found by the step that runs its script. A step's `if:` may use only github.head_ref, github.base_ref,
github.event_name, github.repository, github.event.pull_request.head.repo.full_name,
contains(github.event.pull_request.labels.*.name, '<label>'), string literals, ==, !=, &&, ||, ! and parentheses;
anything else can't be evaluated here, so keep the condition that simple, or test it in the script.
"""

import json
import os
import re
import subprocess
from pathlib import Path

import pytest

HERE = Path(__file__).resolve().parent
CI = HERE.parents[1] / "workflows" / "ci.yml"
CHECKER = HERE.parent / "check_gh_repo.py"
CHECKER_PATH = ".github/scripts/check_gh_repo.py"

UNTOLD = "gh pr view 1\n"
TOLD = "export GH_REPO=o/r\ngh pr view 1\n"
REPOSITORY = "acme/widget"
INSTALL_SHFMT = "Install shfmt"
INSTALLS_SHFMT = "sudo install -m 0755 shfmt /usr/local/bin/shfmt"


def load_workflow(path):
    try:
        import yaml
    except ImportError:
        # pytest may run through uvx, which has no PyYAML: read the file with it in a one-off environment.
        script = "import json, sys, yaml; print(json.dumps(yaml.safe_load(open(sys.argv[1]))))"
        done = subprocess.run(["uvx", "--with", "pyyaml", "python", "-I", "-c", script, str(path)],
                              check=True, capture_output=True, text=True)
        return json.loads(done.stdout)
    return yaml.safe_load(path.read_text())


WORKFLOW = load_workflow(CI)


def checker_jobs():
    return {name: job for name, job in WORKFLOW["jobs"].items()
            if any("check_gh_repo.py" in str(step.get("run", "")) for step in job.get("steps", []))}


def the_job():
    jobs = checker_jobs()
    assert len(jobs) == 1, f"ci.yml must have exactly one job that runs check_gh_repo.py, not {sorted(jobs)}"
    return next(iter(jobs.values()))


def job_text(job):
    return json.dumps(job, sort_keys=True)


# The job and its trigger.

def test_ci_yml_has_a_job_that_runs_check_gh_repo_py():
    # Arrange, Act, Assert
    assert the_job()["steps"]


def test_the_job_runs_on_pull_requests_only():
    # Arrange
    job = the_job()

    # Act, Assert: ci.yml also runs on push to main and as a called workflow, where there is no base branch.
    assert re.search(r"github\.event_name\s*==\s*'pull_request'", str(job.get("if", ""))), \
        "the job needs an if: on github.event_name == 'pull_request'"


def test_the_pull_request_trigger_has_no_paths_filter():
    # Arrange
    trigger = WORKFLOW.get("on", WORKFLOW.get(True))["pull_request"] or {}

    # Act, Assert
    assert "paths-ignore" not in trigger
    assert "paths" not in trigger
    assert "branches" not in trigger


def test_ci_yml_does_not_run_on_label_events():
    # Arrange: a label event would start the build and tests again and report skipped required checks on the head.
    types = (WORKFLOW.get("on", WORKFLOW.get(True))["pull_request"] or {}).get("types", [])

    # Act, Assert
    assert "labeled" not in types and "unlabeled" not in types


def test_the_job_takes_its_checker_from_the_base_branch_not_the_pr():
    # Arrange
    job = the_job()
    text = "\n".join(str(step.get("run", "")) for step in job["steps"])

    # Act, Assert
    assert re.search(r"git show[^\n]*BASE_SHA[^\n]*:\.github/scripts/check_gh_repo\.py", text), \
        "the checker must come from `git show $BASE_SHA:.github/scripts/check_gh_repo.py`"
    assert "github.event.pull_request.base.sha" in job_text(job), "BASE_SHA is the base the merge commit was built from"
    assert "origin/" not in text, "the base branch's moving tip must not be read"
    assert "mktemp -d" in text, "the base checker goes to a temp directory outside the checkout"


def test_the_job_runs_the_checker_isolated_against_the_workspace():
    # Arrange
    text = "\n".join(str(step.get("run", "")) for step in the_job()["steps"])

    # Act, Assert
    assert re.search(r'python3 -I "?\$\{?\w+\}?/check_gh_repo\.py"? --repo "?\$\{?GITHUB_WORKSPACE\}?"?', text)
    assert not re.search(r"python3?[^\n]*\s\.?/?\.github/scripts/check_gh_repo\.py", text), \
        "the PR's own copy of the checker must not be run"


def test_the_job_has_no_secrets_and_no_write_permission():
    # Arrange
    job = the_job()

    # Act, Assert
    assert "secrets." not in job_text(job)
    assert job.get("permissions", {"contents": "read"}) in ({}, {"contents": "read"})


def test_the_jobs_checkouts_keep_no_credentials():
    # Arrange
    checkouts = [step for step in the_job()["steps"] if str(step.get("uses", "")).startswith("actions/checkout@")]

    # Act, Assert
    assert checkouts
    assert all(step.get("with", {}).get("persist-credentials") is False for step in checkouts)


# The job's steps, run.

class Job:
    """A PR to run the job on: a bare origin with the base branch, and a clone on the PR's head branch."""

    def __init__(self, tmp_path, base_files, head_files, head_ref="feature/344-x", base_ref="main", labels=(),
                 head_repo=REPOSITORY):
        self.tmp_path = tmp_path
        self.base_ref, self.head_ref = base_ref, head_ref
        self.labels, self.head_repo = list(labels), head_repo
        self.origin, self.work = tmp_path / "origin.git", tmp_path / "work"
        self.git(tmp_path, "init", "-q", "--bare", "-b", base_ref, str(self.origin))
        self.work.mkdir()
        self.git(self.work, "init", "-q", "-b", base_ref)
        self.write(base_files)
        self.commit("base")
        self.git(self.work, "remote", "add", "origin", str(self.origin))
        self.git(self.work, "push", "-q", "origin", base_ref)
        self.git(self.work, "checkout", "-q", "-b", head_ref)
        self.base_sha = self.rev("HEAD")
        self.write(head_files)
        self.commit("head")
        self.head_sha = self.rev("HEAD")

    def rev(self, name):
        return subprocess.run(["git", "rev-parse", name], cwd=self.work, check=True, capture_output=True,
                              text=True).stdout.strip()

    def advance_base(self, files):
        """Lands a commit on the base branch after the head branch was cut: the PR's base.sha stays where it was."""
        self.git(self.work, "checkout", "-q", self.base_ref)
        self.write(files)
        self.commit("base moves on")
        self.git(self.work, "push", "-q", "origin", self.base_ref)
        self.git(self.work, "checkout", "-q", self.head_ref)

    @staticmethod
    def git(cwd, *args):
        subprocess.run(["git", "-c", "user.name=T", "-c", "user.email=t@example.test", "-c", "protocol.file.allow=always",
                        *args], cwd=cwd, check=True, capture_output=True)

    def write(self, files):
        for name, content in files.items():
            path = self.work / name
            if content is None:
                path.unlink()
                continue
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content)

    def commit(self, message):
        self.git(self.work, "add", "-A")
        self.git(self.work, "commit", "-q", "--allow-empty", "-m", message)

    def expression(self, text):
        values = {"github.base_ref": self.base_ref, "github.head_ref": self.head_ref,
                  "github.workspace": str(self.work), "github.event_name": "pull_request",
                  "github.event.pull_request.base.ref": self.base_ref,
                  "github.event.pull_request.base.sha": self.base_sha,
                  "github.event.pull_request.head.ref": self.head_ref,
                  "github.event.pull_request.head.sha": self.head_sha, "github.repository": REPOSITORY,
                  "github.event.pull_request.head.repo.full_name": self.head_repo}

        def value(match):
            name = match.group(1)
            if name not in values:
                pytest.fail(f"the job uses ${{{{ {name} }}}}, which this test can't give: use one of {sorted(values)}")
            return values[name]

        return re.sub(r"\$\{\{\s*([\w.]+)\s*\}\}", value, text)

    def runs(self, step, failed):
        condition = step.get("if")
        always = condition is not None and re.search(r"always\(\)|failure\(\)", str(condition)) is not None
        if failed and not always:
            return False
        if condition is None:
            return True
        text = re.sub(r"^\$\{\{(.*)\}\}$", r"\1", str(condition).strip(), flags=re.S).strip()
        text = re.sub(r"always\(\)|failure\(\)|success\(\)", "true", text)
        text = re.sub(r"contains\(\s*github\.event\.pull_request\.labels\.\*\.name\s*,\s*'([^']*)'\s*\)",
                      lambda match: "true" if match.group(1) in self.labels else "false", text)
        text = re.sub(r"github\.(head_ref|base_ref|event_name|repository|event\.pull_request\.head\.repo\.full_name)\b",
                      lambda match: repr(self.expression("${{ github." + match.group(1) + " }}")), text)
        residue = re.sub(r"'[^']*'|==|!=|&&|\|\||[!() ]|\btrue\b|\bfalse\b", "", text)
        if residue:
            pytest.fail(f"can't evaluate the step's if: {condition!r}; see this file's docstring")
        python = text.replace("&&", " and ").replace("||", " or ").replace("true", "True").replace("false", "False")
        python = re.sub(r"!(?!=)", " not ", python)
        return bool(eval(python, {"__builtins__": {}}))  # noqa: S307 - the expression was checked above

    def run(self):
        """Runs the job's run: steps in order; returns (exit code of the first failing step or 0, all output)."""
        runner = self.tmp_path / "runner"
        runner.mkdir()
        output, code = [], 0
        skipped = []
        failed = False
        for index, step in enumerate(the_job()["steps"]):
            if "run" not in step or not self.runs(step, failed):
                continue
            # It downloads shfmt and installs it with sudo; the test's PATH has shfmt already (the checker needs it), and
            # test_the_job_installs_a_pinned_and_checked_shfmt_before_the_checker_runs checks its pins. Told by what it runs, so a rename can't make the harness run it.
            if INSTALLS_SHFMT in str(step["run"]):
                skipped.append(index)
                continue
            script = self.tmp_path / f"step{index}.sh"
            script.write_text(self.expression(str(step["run"])))
            env = {"PATH": os.environ["PATH"], "HOME": str(self.tmp_path / "home"), "GITHUB_WORKSPACE": str(self.work),
                   "RUNNER_TEMP": str(runner), "GITHUB_BASE_REF": self.base_ref, "GITHUB_HEAD_REF": self.head_ref,
                   "GITHUB_EVENT_NAME": "pull_request", "GITHUB_OUTPUT": str(self.tmp_path / "out"),
                   "GITHUB_STEP_SUMMARY": str(self.tmp_path / "summary"), "GITHUB_ENV": str(self.tmp_path / "env")}
            env.update({name: self.expression(str(value)) for name, value in step.get("env", {}).items()})
            options = "-eo pipefail" if step.get("shell") == "bash" else "-e"
            done = subprocess.run(["bash", "--noprofile", "--norc", *options.split(), str(script)], cwd=self.work,
                                  env=env, capture_output=True, text=True)
            output.append(done.stdout + done.stderr)
            if done.returncode != 0:
                failed = True
                code = code or done.returncode
        assert len(skipped) == 1, f"the harness skipped {len(skipped)} steps, not the one shfmt install"
        return code, "".join(output)


BASE = {CHECKER_PATH: CHECKER.read_text(), "scripts/ok.sh": TOLD}


def test_the_job_installs_a_pinned_and_checked_shfmt_before_the_checker_runs():
    # Arrange: the checker reads each script's syntax tree from shfmt.
    steps = the_job()["steps"]
    names = [step.get("name") for step in steps]
    checker = next(index for index, step in enumerate(steps) if "check_gh_repo.py\" --repo" in str(step.get("run", "")))

    # Act
    install = steps[names.index(INSTALL_SHFMT)]

    # Assert: before the checker, a version and the release's SHA-256 pinned, the download checked against it.
    assert names.index(INSTALL_SHFMT) < checker
    assert re.fullmatch(r"3\.[0-9]+\.[0-9]+", install["env"]["SHFMT_VERSION"])
    assert re.fullmatch(r"[0-9a-f]{64}", install["env"]["SHFMT_SHA256"])
    assert "sha256sum -c -" in install["run"]
    assert "github.com/mvdan/sh/releases/download/" in install["run"]


def run_job(tmp_path, head_files=None, base_files=None, **kwargs):
    return Job(tmp_path, BASE if base_files is None else base_files, head_files or {}, **kwargs).run()


# R46/R61: the base branch's checker judges the PR's tree.

def test_the_job_fails_a_pr_with_an_untold_gh_line(tmp_path):
    # Arrange, Act
    code, output = run_job(tmp_path, {"scripts/new.sh": "echo hi\n" + UNTOLD})

    # Assert
    assert code != 0
    assert "scripts/new.sh:2: gh pr view 1" in output


def test_the_job_fails_a_pr_that_edits_the_checker_to_accept_everything_on_the_same_line(tmp_path):
    # Arrange
    files = {CHECKER_PATH: "import sys\nsys.exit(0)\n", "scripts/new.sh": UNTOLD}

    # Act
    code, output = run_job(tmp_path, files)

    # Assert
    assert code != 0
    assert "scripts/new.sh:1: gh pr view 1" in output


def test_the_job_fails_a_pr_that_deletes_the_checker_and_adds_an_untold_gh_line(tmp_path):
    # Arrange
    files = {CHECKER_PATH: None, "scripts/new.sh": UNTOLD}

    # Act
    code, output = run_job(tmp_path, files)

    # Assert
    assert code != 0
    assert "scripts/new.sh:1: gh pr view 1" in output


def test_the_job_passes_a_pr_with_only_told_gh_lines(tmp_path):
    # Arrange, Act
    code, output = run_job(tmp_path, {"scripts/new.sh": TOLD, ".claude/skills/mine/SKILL.md": "`gh pr view 1 --repo o/r`\n"})

    # Assert
    assert code == 0, output


def test_the_job_judges_a_pr_that_changes_the_checker_by_the_old_one(tmp_path):
    # Arrange: the PR's checker would refuse everything, the base's refuses only what it should.
    files = {CHECKER_PATH: "import sys\nsys.exit(1)\n", "scripts/new.sh": TOLD}

    # Act
    code, output = run_job(tmp_path, files)

    # Assert
    assert code == 0, output


def test_the_job_leaves_the_checkout_as_it_found_it(tmp_path):
    # Arrange
    job = Job(tmp_path, BASE, {"scripts/new.sh": TOLD})

    # Act
    code, output = job.run()
    status = subprocess.run(["git", "status", "--porcelain", "--ignored"], cwd=job.work, check=True,
                            capture_output=True, text=True).stdout

    # Assert: the base checker was written outside the checkout, not beside the PR's files.
    assert code == 0, output
    assert status == ""


def test_the_job_names_the_base_branch_it_takes_the_checker_from(tmp_path):
    # Arrange: develop's checker refuses an untold line, and the head branch's own checker accepts it.
    files = {CHECKER_PATH: "import sys\nsys.exit(0)\n", "scripts/new.sh": UNTOLD}

    # Act
    code, output = run_job(tmp_path, files, base_ref="develop")

    # Assert
    assert code != 0
    assert "scripts/new.sh:1: gh pr view 1" in output


# A reported line or file name can't start a workflow command on its own log line.

def test_the_job_escapes_line_breaks_in_a_file_name_it_reports(tmp_path):
    # Arrange: a name that would start a workflow command on its own log line.
    name = "scripts/x\n::error::spoofed.sh"

    # Act
    code, output = run_job(tmp_path, {name: UNTOLD})

    # Assert
    assert code != 0
    assert "scripts/x\\n::error::spoofed.sh:1: gh pr view 1" in output
    assert not any(line.startswith("::") for line in output.splitlines())


def test_the_job_escapes_a_carriage_return_in_a_reported_line_and_file_name(tmp_path):
    # Arrange
    files = {"scripts/new.sh": "gh pr view 1\r::error::spoofed\n", "scripts/a\r::error::b.sh": UNTOLD}

    # Act
    code, output = run_job(tmp_path, files)

    # Assert
    assert code != 0
    assert "\r" not in output
    assert not any(line.startswith("::") for line in output.splitlines())
    assert "scripts/new.sh:1: gh pr view 1\\r::error::spoofed" in output
    assert "scripts/a\\r::error::b.sh:1: gh pr view 1" in output


# A re-run is judged against the base the merge commit was built from, not the base branch's moving tip.

def test_the_job_ignores_a_checker_the_base_changed_after_the_head_was_cut(tmp_path):
    # Arrange: the base's newer checker would refuse everything.
    job = Job(tmp_path, BASE, {"scripts/new.sh": TOLD})
    job.advance_base({CHECKER_PATH: "import sys\nsys.exit(1)\n"})

    # Act
    code, output = job.run()

    # Assert
    assert code == 0, output


# A base without the checker has nothing to check against; a base git can't read fails the job.

def test_the_job_passes_and_says_so_when_the_base_has_no_checker(tmp_path):
    # Arrange: a base from before the checker was added.
    base = {"README.md": "# hi\n"}

    # Act
    code, output = run_job(tmp_path, {**BASE, "scripts/new.sh": UNTOLD}, base_files=base)

    # Assert
    assert code == 0, output
    assert "main has no .github/scripts/check_gh_repo.py: nothing to check against." in output


def test_a_base_commit_git_cant_read_fails_the_job(tmp_path):
    # Arrange: base.sha names a commit the checkout doesn't have.
    job = Job(tmp_path, BASE, {"scripts/new.sh": TOLD})
    job.base_sha = "1" * 40

    # Act
    code, output = job.run()

    # Assert: it fails with an error annotation, and doesn't pass as a base without the checker.
    assert code != 0
    assert f"::error::can't read the base commit {'1' * 40} of main" in output
    assert "nothing to check against" not in output


def test_a_base_whose_checker_git_cant_read_fails_the_job(tmp_path):
    # Arrange: the base's tree names check_gh_repo.py, but its blob is gone, so the base does have a checker.
    job = Job(tmp_path, BASE, {"scripts/new.sh": TOLD, CHECKER_PATH: CHECKER.read_text() + "# head\n"})
    delete_object(job, f"{job.base_sha}:{CHECKER_PATH}")

    # Act
    code, output = job.run()

    # Assert
    assert code != 0
    assert "::error::can't read main's .github/scripts/check_gh_repo.py at " in output
    assert "nothing to check against" not in output


def delete_object(job, name):
    """Deletes the loose object `name` names in the work repo; the fixture's objects are loose (nothing packs them)."""
    sha = subprocess.run(["git", "rev-parse", name], cwd=job.work, check=True, capture_output=True, text=True).stdout.strip()
    path = job.work / ".git" / "objects" / sha[:2] / sha[2:]
    assert path.is_file(), f"{name} ({sha}) isn't a loose object, so it can't be deleted"
    path.unlink()


def test_a_base_whose_tree_git_cant_read_fails_the_job(tmp_path):
    # Arrange: the base commit is there, so cat-file -e passes, but its root tree is gone, so ls-tree fails.
    job = Job(tmp_path, BASE, {"scripts/new.sh": TOLD})
    delete_object(job, f"{job.base_sha}^{{tree}}")
    subprocess.run(["git", "cat-file", "-e", f"{job.base_sha}^{{commit}}"], cwd=job.work, check=True)

    # Act
    code, output = job.run()

    # Assert
    assert code != 0
    assert f"::error::can't read the tree of main's commit {job.base_sha}" in output
    assert "nothing to check against" not in output
