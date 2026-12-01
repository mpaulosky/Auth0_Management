# pytest to xUnit parity maps

Each `pytest-map-<area>.tsv` records where every pytest case of an area went when it moved to xUnit v3 (#2). It has one row per pytest
node ID, as `python -m pytest .github/scripts/tests --collect-only -q` printed them at the commit the PR names, and no header row.

The columns, tab-separated:

1. The pytest node ID.
2. The xUnit class, with its namespace.
3. The xUnit method.
4. For a Theory, the row's arguments, comma-separated. Empty for a Fact.
5. Only where the port changed the case's input: a note saying how. A row without one has four columns.

A case that was dropped has `DROPPED` in the class column and its reason in the method column.

| Map | Area | Issue |
| --- | --- | --- |
| `pytest-map-workflows.tsv` | The workflow-structure suites, in `tests/Workflows.Tests` | #3, #117 |
| `pytest-map-claude-review.tsv` | The `test_claude_review_*.py` step suites, in `tests/Workflows.Tests/ClaudeReview` | #4 |
| `pytest-map-check-gh-repo.tsv` | `check_gh_repo.py` and ci.yml's gh-repo job, in `tests/Scripts.Tests.Unit/CheckGhRepo`, `tests/Scripts.Tests.Integration` and `tests/Workflows.Tests` | #5 |
