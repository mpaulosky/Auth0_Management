# pytest to xUnit parity maps

Each `pytest-map-<area>.tsv` records where every pytest case of an area went when it moved to xUnit v3 (#2). It has one row per pytest
node ID, as `python -m pytest .github/scripts/tests --collect-only -q` printed them at the commit the PR names, and no header row.

The columns, tab-separated:

1. The pytest node ID.
2. The xUnit class, with its namespace.
3. The xUnit method.
4. For a Theory, the row's arguments, comma-separated. Empty for a Fact.

A case that was dropped has `DROPPED` in the class column and its reason in the method column.

| Map | Area | Issue |
| --- | --- | --- |
| `pytest-map-workflows.tsv` | The workflow-structure suites, in `tests/Workflows.Tests` | #3 |
| `pytest-map-claude-review.tsv` | The `test_claude_review_*.py` step suites, in `tests/Workflows.Tests/ClaudeReview` | #4 |
