"""CodeQL analyzes every pull request, docs-only ones included.

main-rules' code_scanning rule needs CodeQL's results for a PR's head before the PR can merge. A path filter on the pull_request
trigger leaves a docs-only PR (such as release.yml's blog PR) with no CodeQL run, so no results, and the PR stays BLOCKED with every
required check green. Both languages use build-mode none, so a run on a docs PR is cheap.
"""

import json
import subprocess
from pathlib import Path

WORKFLOW = Path(__file__).resolve().parents[2] / "workflows" / "codeql-analysis.yml"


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


def pull_request_trigger():
    workflow = load(WORKFLOW)
    # YAML 1.1 reads an unquoted `on` key as true.
    on = workflow.get("on", workflow.get(True, workflow.get("true")))
    assert isinstance(on, dict) and "pull_request" in on, "CodeQL must run on pull_request"
    return on["pull_request"] or {}


def test_codeql_runs_on_every_pull_request_whatever_it_changes():
    trigger = pull_request_trigger()
    assert "paths" not in trigger and "paths-ignore" not in trigger, f"a path filter skips docs-only PRs: {trigger}"


def test_codeql_runs_on_pull_requests_to_any_branch():
    branches = pull_request_trigger().get("branches")
    assert branches in (None, ["**"]), branches
    assert "branches-ignore" not in pull_request_trigger()


def test_codeql_runs_on_every_kind_of_pull_request_update():
    # The default types (opened, synchronize, reopened) give every new head an analysis.
    types = pull_request_trigger().get("types")
    assert types is None or {"opened", "synchronize", "reopened"} <= set(types), types
