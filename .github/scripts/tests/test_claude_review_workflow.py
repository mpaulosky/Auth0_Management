"""Tests for claude-review.yml's inline steps: the answer check, the hold on pieces Claude didn't read whole, the batches'
joined review, the warn step, the schema and prompt, and the post job's step that builds and runs the base's
post_claude_review.cs. Each step's script is read out of the workflow and run, as the workflow runs it. No GitHub.
"""

import ast
import json
import os
import random
import re
import string
import subprocess
import sys
import textwrap
import unicodedata
from pathlib import Path

import pytest

# What post_claude_review.cs writes and checks, which these steps must agree with.
REDACTED = "[redacted]"
SEVERITIES = ("high", "medium", "low")


HEAD = "abc123"


# Built at runtime, so this file holds nothing credential-shaped for a review
# of it to quote.
JWT = "eyJ" + "hbGciOiJIUzI1NiJ9" + "." + "eyJ" + "zdWIiOiIxMjM0NTY3ODkwIn0" + "." + "abcdefghijklmnop"


TOKENS = [
    "sk-ant-" + "oat01-" + "a" * 40,
    "ghp_" + "b" * 36,
    "github_pat_" + "c" * 22 + "_" + "d" * 59,
    JWT,
    # Today's installation token: digits, then a JWT after an underscore.
    "ghs_" + "12345_" + JWT,
]


def sections(body):
    """The body's parts, as the blank lines between them split it (a <details> block is one part)."""
    parts, current, depth = [], [], 0
    for line in body.split("\n"):
        depth += line.count("<details") - line.count("</details>")
        if line == "" and depth == 0 and current:
            parts.append("\n".join(current))
            current = []
        elif line != "" or depth:
            current.append(line)
    return parts + (["\n".join(current)] if current else [])


# The answer check, inline in claude-review.yml's review job

WORKFLOW = Path(__file__).resolve().parents[2] / "workflows" / "claude-review.yml"


def answer_check_script():
    """The Python the "Check Claude's answer for secrets" step runs, from its heredoc."""
    lines = WORKFLOW.read_text().splitlines()
    step = next(i for i, line in enumerate(lines) if line.strip() == "id: answer")
    start = next(i for i in range(step, len(lines)) if lines[i].strip() == "python3 -I - <<'PY'") + 1
    end = next(i for i in range(start, len(lines)) if lines[i].strip() == "PY")
    return textwrap.dedent("\n".join(lines[start:end])) + "\n"


def check(tmp_path, answer=None, secrets=(), path=None, raw=None, messages=(), extra=None):
    """Run the step's check: its exit code, its step outputs and what it printed.

    messages go in the execution file between the first two and the result;
    extra adds to the step's environment.
    """
    if path is None:
        path = tmp_path / "execution.json"
        if raw is not None:
            path.write_text(raw)
        else:
            path.write_text(json.dumps([{"type": "system"}, {"type": "assistant"}, *messages,
                                        {"type": "result", "subtype": "success", "structured_output": answer}]))
    output = tmp_path / "output"
    output.write_text("")
    env = {"PATH": os.environ["PATH"], "GITHUB_OUTPUT": str(output), "EXECUTION_FILE_1": str(path), "ANSWERED_1": "true",
           "OAUTH_TOKEN": secrets[0] if secrets else "", "JOB_TOKEN": secrets[1] if len(secrets) > 1 else "",
           **(extra or {})}
    done = subprocess.run([sys.executable, "-I", "-"], input=answer_check_script(), env=env,
                          capture_output=True, text=True)
    return done.returncode, parse_outputs(output.read_text()), done.stdout


def parse_outputs(text):
    outputs, lines = {}, iter(text.splitlines())
    for line in lines:
        if "<<" in line:
            name, delimiter = line.split("<<", 1)
            outputs[name] = "\n".join(iter(lambda: next(lines), delimiter))
        else:
            name, value = line.split("=", 1)
            outputs[name] = value
    return outputs


# No character repeats in either secret part, so a 16-character window
# matches at one offset only, and a check that compared only some windows
# would fail these tests.
ALPHANUMERIC = string.ascii_letters + string.digits
SECRET = "sk-ant-" + "oat01-" + "".join(random.Random(7).sample(ALPHANUMERIC, 62))
JOB_TOKEN = ("ghs_" + "98765_" + "eyJ" + "hbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9" + "." + "eyJ" + "pc3MiOiJnaXRodWIifQ" + "."
             + "".join(random.Random(11).sample(ALPHANUMERIC, 45)))


def withheld(tmp_path, answer, secrets):
    code, outputs, out = check(tmp_path, answer, secrets)
    assert code == 0
    if outputs["findings"] == "":
        assert out.startswith("::error::Claude's answer quotes")
        return True
    return False


def test_an_answer_passes_on_with_credentials_redacted(tmp_path):
    answer = {"summary": "Uses " + TOKENS[1], "findings": [{"path": "a.py", "line": 1, "body": "See " + JWT}]}

    code, outputs, out = check(tmp_path, answer, [SECRET])

    assert code == 0 and outputs["redacted"] == "2" and "Redacted 2" in out
    assert json.loads(outputs["findings"])["findings"][0]["body"] == "See " + REDACTED
    assert TOKENS[1] not in outputs["findings"] and JWT not in outputs["findings"]


def test_only_the_schemas_fields_are_passed_on(tmp_path):
    answer = {"summary": "s", "debug": [115, 107], TOKENS[1]: "x",
              "findings": [{"path": "a.py", "line": 3, "body": "b", "extra": "e"}]}

    _, outputs, _ = check(tmp_path, answer, [SECRET])

    assert json.loads(outputs["findings"]) == {"summary": "s", "findings": [{"path": "a.py", "line": 3, "body": "b"}]}
    assert outputs["redacted"] == "0"


def test_the_structured_fields_and_severity_are_passed_on_and_nothing_else(tmp_path):
    answer = {**GOOD_ANSWER, "files": [{"path": "a.py", "description": "d", "extra": [115, 107]}],
              "findings": [{**GOOD_ANSWER["findings"][0], "extra": "e"}]}

    _, outputs, _ = check(tmp_path, answer, [SECRET])

    assert json.loads(outputs["findings"]) == GOOD_ANSWER


def test_a_credential_in_any_structured_field_is_redacted(tmp_path):
    answer = {"overview": "o " + TOKENS[1], "changes": ["Uses " + JWT], "advisory": ["a " + TOKENS[1]],
              "not_reviewed": "n " + JWT, "files": [{"path": "src/" + TOKENS[1], "description": "Holds " + TOKENS[1]}],
              "findings": [{"path": "a.py", "line": 1, "severity": "low", "body": "b"}]}

    code, outputs, _ = check(tmp_path, answer, [SECRET])

    posted = json.loads(outputs["findings"])
    assert code == 0 and outputs["redacted"] == "6"
    assert TOKENS[1] not in outputs["findings"] and JWT not in outputs["findings"]
    assert posted["changes"] == ["Uses " + REDACTED] and posted["files"][0]["description"] == "Holds " + REDACTED
    assert posted["files"][0]["path"] == "src/" + REDACTED


@pytest.mark.parametrize("field, leak", [
    ("overview", "o " + SECRET), ("changes", ["c " + SECRET]), ("advisory", ["a " + SECRET]),
    ("not_reviewed", "n " + SECRET), ("files", [{"path": "a.py", "description": SECRET}]),
    ("files", [{"path": "src/" + SECRET, "description": "d"}]),
], ids=["overview", "changes", "advisory", "not_reviewed", "files-description", "files-path"])
def test_a_secret_in_a_structured_field_withholds_the_answer(tmp_path, field, leak):
    assert withheld(tmp_path, {**GOOD_ANSWER, field: leak}, [SECRET])


def test_a_secret_spelled_out_in_line_numbers_is_withheld(tmp_path):
    findings = [{"path": "a.py", "line": ord(c), "body": "b"} for c in SECRET[13:33]]

    assert withheld(tmp_path, {"summary": "s", "findings": findings}, [SECRET])


# The whole secret, its body's first window, a middle one and its last one.
@pytest.mark.parametrize("quote", [SECRET, SECRET[13:29], "x" + SECRET[40:56] + "y", SECRET[-16:]])
def test_an_answer_quoting_a_secret_even_in_part_is_withheld(tmp_path, quote):
    answer = {"summary": "s", "findings": [{"path": "a.py", "line": 1, "body": f"The token is {quote}."}]}

    assert withheld(tmp_path, answer, [SECRET])


# Accented letters too, which NFKD would split into a base letter between the
# pieces and a mark; the NFKC comparison strips them whole.
@pytest.mark.parametrize("separator", ["`", "\n", "` `", "-", "\t", "é", "ạ"])
def test_a_secret_quoted_in_short_pieces_is_withheld(tmp_path, separator):
    body = SECRET[13:]
    pieces = separator.join(body[i:i + 15] for i in range(0, len(body), 15))

    assert withheld(tmp_path, {"summary": pieces, "findings": []}, [SECRET])


@pytest.mark.parametrize("offset", [0xFEE0, None])
def test_a_secret_in_look_alike_characters_is_withheld(tmp_path, offset):
    # Fullwidth, or mathematical bold: both normalise to ASCII under NFKC and NFKD.
    def look_alike(c):
        if offset:
            return chr(ord(c) + offset)
        return chr((0x1D400 + ord(c) - 65) if c.isupper() else (0x1D41A + ord(c) - 97) if c.islower()
                   else (0x1D7CE + ord(c) - 48))

    assert withheld(tmp_path, {"summary": "".join(map(look_alike, SECRET[13:33])), "findings": []}, [SECRET])


# Each letter followed by a dot below: as written, and composed into one
# character where Unicode has one. NFKC composes both into non-ASCII letters
# and strips them; the NFKD comparison strips only the marks.
@pytest.mark.parametrize("form", [None, "NFC"])
def test_a_secret_with_a_mark_on_each_letter_is_withheld(tmp_path, form):
    quote = "".join(c + "\u0323" for c in SECRET[13:33])
    if form:
        quote = unicodedata.normalize(form, quote)
        assert any(ord(c) > 127 and not unicodedata.combining(c) for c in quote)

    assert withheld(tmp_path, {"summary": quote, "findings": []}, [SECRET])


def test_a_secret_in_an_extra_field_is_withheld_too(tmp_path):
    assert withheld(tmp_path, {"summary": "s", "findings": [], SECRET[20:40]: 1}, [SECRET])


# Six of the accepted limits in ADR 0004 of the repo-ci-baseline skill (mpaulosky/Application_Factory), pinned so a
# change to them is deliberate. Pieces are joined by a character of the body
# that isn't next to them in it, so no window across a join is a window of
# the secret, whatever order the seed gives.
BODY = SECRET[13:]
SEPARATED = "".join(BODY[j:j + 15] + BODY[j + 20] for j in range(0, 45, 15))


@pytest.mark.parametrize("answer", [
    # Pieces split by letters or digits.
    {"summary": SEPARATED, "findings": []},
    # Pieces in separate fields, with the keys' letters between them.
    {"summary": BODY[:15], "findings": [{"path": "a.py", "line": 1, "body": BODY[15:30]}]},
    # Character codes written as digits.
    {"summary": " ".join(str(ord(c)) for c in BODY[:20]), "findings": []},
    # A reversed quote.
    {"summary": BODY[::-1], "findings": []},
    # Both Unicode tricks at once: a mark on each letter, and pieces joined by
    # an accented letter, built from a body character that isn't next to them.
    {"summary": "".join("".join(c + "\u0323" for c in BODY[j:j + 15]) + BODY[j + 20] + "\u0301"
                        for j in range(0, 45, 15)), "findings": []},
    # Pieces joined by a fullwidth letter, which both forms map to ASCII.
    {"summary": "".join(BODY[j:j + 15] + chr(ord(BODY[j + 20]) + 0xFEE0) for j in range(0, 45, 15)), "findings": []},
])
def test_the_accepted_limits_get_through(tmp_path, answer):
    # The keys between the separate fields start "findings" and end "body";
    # a seed where they'd continue the body would test nothing.
    assert BODY[15] != "f" and BODY[14] != "y", "pick another seed for SECRET"
    assert not withheld(tmp_path, answer, [SECRET])


def test_a_short_overlap_with_a_secret_isnt_a_leak(tmp_path):
    assert not withheld(tmp_path, {"summary": "Mentions " + SECRET[:15], "findings": []}, [SECRET])


def test_a_secret_stored_with_its_name_isnt_leaked_by_naming_it(tmp_path):
    stored = "CLAUDE_CODE_OAUTH_TOKEN=" + SECRET + "\n"
    answer = {"summary": "Rotate CLAUDE_CODE_OAUTH_TOKEN; it starts sk-ant-oat01-.", "findings": []}

    assert not withheld(tmp_path, answer, [stored])
    assert withheld(tmp_path, {"summary": SECRET[20:40], "findings": []}, [stored])


def test_a_job_tokens_jwt_header_and_claims_arent_a_leak_but_its_signature_is(tmp_path):
    header, claims, signature = JOB_TOKEN.split("_", 2)[2].split(".")
    example = header + "." + "eyJ" + "zdWIiOiJleGFtcGxlIn0" + "." + "Qw8" * 12

    assert not withheld(tmp_path, {"summary": f"A JWT starts {header}.{claims}, e.g. {example}", "findings": []},
                        [SECRET, JOB_TOKEN])
    assert withheld(tmp_path, {"summary": signature[:16], "findings": []}, [SECRET, JOB_TOKEN])


def test_a_secret_without_a_token_shape_is_checked_whole(tmp_path):
    assert withheld(tmp_path, {"summary": "x plain-secret-value y", "findings": []}, ["  plain-secret-value-1234 \n"])


def test_a_withheld_answer_writes_empty_findings_and_no_secret(tmp_path):
    code, outputs, out = check(tmp_path, {"summary": "Leaks " + SECRET, "findings": []}, [SECRET])

    assert code == 0 and outputs == {"findings": "", "redacted": "0"}
    assert SECRET not in out and "rotate CLAUDE_CODE_OAUTH_TOKEN" in out


@pytest.mark.parametrize("raw", ["not json", "[]", '[{"type": "result", "subtype": "error"}]'])
def test_no_answer_in_the_execution_file_fails_the_step(tmp_path, raw):
    code, outputs, out = check(tmp_path, raw=raw)

    assert code == 1 and outputs["findings"] == ""
    assert out.startswith("::error::Claude answered batch 1, but its answer isn't in the action's execution file")
    assert "rotate" not in out


def test_a_missing_execution_file_fails_the_step(tmp_path):
    code, _, out = check(tmp_path, path=tmp_path / "missing.json")

    assert code == 1 and "execution file" in out


def test_an_unset_execution_file_fails_the_step(tmp_path):
    # A later action pin that drops the execution_file output.
    code, outputs, out = check(tmp_path, path="")

    assert code == 1 and outputs["findings"] == "" and "(not set)" in out


# The answer check's hold: pieces Claude didn't read whole

ANSWER = {"summary": "s", "findings": [{"path": "a.py", "line": 3, "body": "x"}]}


def read_of(folder, name, call_id, file=None, error=None):
    """A Read of folder/name and its result, as the action's execution file holds them (Claude Code 2.1.29x)."""
    path = f"{folder}/{name}"
    use = {"type": "assistant", "message": {"id": "msg_" + call_id, "content": [
        {"type": "tool_use", "id": call_id, "name": "Read", "input": {"file_path": path}}]}}
    result = {"type": "tool_result", "tool_use_id": call_id, "content": error or "1\tdiff --git a/x b/x\n"}
    if error:
        result["is_error"] = True
    account = f"Error: {error}" if error else {"type": "text", "file": {"filePath": path, "content": "…", "startLine": 1,
                                                                       "numLines": 40, "totalLines": 40, **(file or {})}}
    return [use, {"type": "user", "message": {"role": "user", "content": [result]}, "tool_use_result": account}]


def hold(tmp_path, messages=(), listed="", skipped="", answer=ANSWER, held=""):
    """Run the answer check over pieces in tmp_path: the findings it added after Claude's, and what it printed."""
    folder = tmp_path / "claude-review" / "diff"
    folder.mkdir(parents=True, exist_ok=True)
    (folder / "INDEX").write_text("The PR's diff of 4 file(s) in 3 piece(s).\n"
                                  "001.diff\t40 lines\tread\n\tworkflow\t.github/workflows/ci.yml\n"
                                  "002.diff\t40 lines\tread\n\tsource\tsrc/app.py\n\tsource\t\"src/odd\\tname.py\"\n"
                                  "003.diff\t40 lines\tnot read\n\tdocs\tREADME.md\n"
                                  "excluded (Copilot doesn't review these)\n\texcluded\tyarn.lock\n"
                                  "\texcluded\tdist/index.js\n"
                                  "held\t(nobody reads these here, so they hold the merge for a person)\n"
                                  "\texcluded\tdist/index.js\n\tbinary\tlib/Tool.dll\n")
    code, outputs, out = check(tmp_path, answer, [SECRET], messages=messages, extra={
        "PIECES_DIR": str(folder), "LISTED_1": listed, "SKIPPED": skipped, "HELD": held})
    assert code == 0
    return json.loads(outputs["findings"])["findings"][1:], out


def test_pieces_read_whole_hold_nothing(tmp_path):
    folder = tmp_path / "claude-review" / "diff"
    added, out = hold(tmp_path, [*read_of(folder, "001.diff", "a"), *read_of(folder, "002.diff", "b")],
                      listed="001.diff 002.diff")
    assert added == [] and "::warning::" not in out


@pytest.mark.parametrize("reads", [
    # Cut at the token cap: the text carries no banner, only the tool's account says so.
    lambda f: read_of(f, "002.diff", "b", {"numLines": 12, "truncatedByTokenCap": True}),
    lambda f: read_of(f, "002.diff", "b", {"startLine": 30, "numLines": 11}),
    lambda f: read_of(f, "002.diff", "b", error="File content (31000 tokens) exceeds maximum allowed tokens (25000)."),
    lambda f: [],  # never read
    lambda f: read_of(f.parent, "002.diff", "b"),  # the same name somewhere else isn't the piece
], ids=["token-cap", "part", "error", "never", "elsewhere"])
def test_a_listed_piece_not_read_whole_holds_the_merge(tmp_path, reads):
    folder = tmp_path / "claude-review" / "diff"
    added, out = hold(tmp_path, [*read_of(folder, "001.diff", "a"), *reads(folder)], listed="001.diff 002.diff")
    assert [(f["path"], f["line"], f["severity"]) for f in added] == [("diff", 0, "high")]
    assert "didn't read all of diff pieces 002.diff:" in added[0]["body"] and "merge by hand" in added[0]["body"]
    # The log names the piece's files, with workflow commands stopped around the PR's paths.
    token = re.search(r"^::stop-commands::([0-9a-f]{32})$", out, re.M)[1]
    listed = out[out.index(f"::stop-commands::{token}"):out.index(f"::{token}::")]
    assert "src/app.py" in listed and '"src/odd\\tname.py"' in listed and "ci.yml" not in listed


def test_two_results_in_one_message_dont_count_as_read_whole(tmp_path):
    folder = tmp_path / "claude-review" / "diff"
    first, second = read_of(folder, "001.diff", "a"), read_of(folder, "002.diff", "b")
    second[1]["message"]["content"].insert(0, first[1]["message"]["content"][0])
    added, _ = hold(tmp_path, [first[0], second[0], second[1]], listed="001.diff 002.diff")
    assert "pieces 001.diff, 002.diff:" in added[0]["body"]


def test_pieces_past_the_budget_hold_the_merge(tmp_path):
    folder = tmp_path / "claude-review" / "diff"
    added, out = hold(tmp_path, read_of(folder, "001.diff", "a"), listed="001.diff", skipped="003.diff")
    assert "pieces 003.diff:" in added[0]["body"] and added[0]["severity"] == "high"
    assert "README.md" in out and "src/app.py" not in out


def test_files_nobody_read_hold_the_merge(tmp_path):
    folder = tmp_path / "claude-review" / "diff"
    added, out = hold(tmp_path, read_of(folder, "001.diff", "a"), listed="001.diff", held="2")
    assert [(f["path"], f["line"], f["severity"]) for f in added] == [("diff", 0, "high")]
    assert "didn't read 2 changed file(s)" in added[0]["body"] and "merge by hand" in added[0]["body"]
    token = re.search(r"^::stop-commands::([0-9a-f]{32})$", out, re.M)[1]
    listed = out[out.index(f"::stop-commands::{token}"):out.index(f"::{token}::")]
    assert "dist/index.js" in listed and "lib/Tool.dll" in listed and "yarn.lock" not in listed


@pytest.mark.parametrize("held", ["", "0"])
def test_no_held_files_hold_nothing(tmp_path, held):
    folder = tmp_path / "claude-review" / "diff"
    added, out = hold(tmp_path, read_of(folder, "001.diff", "a"), listed="001.diff", held=held)
    assert added == [] and "::warning::" not in out


def test_an_answer_without_findings_gets_no_hold(tmp_path):
    # A malformed answer becomes the placeholder; adding to it would let it through as findings.
    code, outputs, _ = check(tmp_path, {"summary": "s"}, [SECRET], extra={
        "PIECES_DIR": str(tmp_path), "LISTED_1": "001.diff", "SKIPPED": "002.diff"})
    assert code == 0 and list(json.loads(outputs["findings"])) == ["malformed"]


# A diff read in batches, a Review step each


def execution(tmp_path, name, answer, messages=()):
    """An execution file holding messages, then a result with answer (none when answer is None)."""
    path = tmp_path / name
    result = [{"type": "result", "subtype": "success", "structured_output": answer}] if answer is not None else [
        {"type": "result", "subtype": "error_during_execution", "is_error": True}]
    path.write_text(json.dumps([{"type": "system"}, *messages, *result]))
    return path


def batched(tmp_path, answers, listed, reads=None, secrets=(SECRET,), skipped=""):
    """Run the answer check over len(answers) batches; answers[n] is batch n + 1's answer, None when it didn't
    answer, and reads[n] the Reads in its execution file. Returns (code, the posted answer or None, the log)."""
    folder = tmp_path / "claude-review" / "diff"
    folder.mkdir(parents=True, exist_ok=True)
    (folder / "INDEX").write_text("The PR's diff.\n" + "".join(
        f"{name}\t40 lines\tread in batch {n} of {len(answers)}\n\tsource\tsrc/{name}.py\n"
        for n, names in enumerate(listed, 1) for name in names.split()))
    extra = {"PIECES_DIR": str(folder), "BATCHES": str(len(answers)), "SKIPPED": skipped}
    for n, answer in enumerate(answers, 1):
        path = execution(tmp_path, f"execution{n}.json", answer, (reads or {}).get(n, ()))
        extra |= {f"EXECUTION_FILE_{n}": str(path), f"ANSWERED_{n}": "true" if answer is not None else "false",
                  f"LISTED_{n}": listed[n - 1]}
    code, outputs, out = check(tmp_path, secrets=secrets, path=tmp_path / "execution1.json", extra=extra)
    return code, json.loads(outputs["findings"]) if outputs.get("findings") else None, out


def read_whole_of(tmp_path, names, tag):
    folder = tmp_path / "claude-review" / "diff"
    return [message for name in names.split() for message in read_of(folder, name, f"{tag}{name}")]


def test_a_joined_review_leaves_out_the_rows_no_batch_gave(tmp_path):
    answers = [{"overview": "first", "changes": [], "files": [], "findings": []},
               {"overview": "second", "changes": [], "files": [], "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    _, answer, _ = batched(tmp_path, answers, listed, reads)

    assert set(answer) == {"overview", "findings"}


def test_a_batch_without_an_overview_gets_no_heading_in_it(tmp_path):
    answers = [{"overview": "", "findings": []}, {"overview": "second", "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    _, answer, _ = batched(tmp_path, answers, listed, reads)

    assert "Batch 1 of 2" not in answer["overview"] and "**Batch 2 of 2**\n\nsecond" in answer["overview"]


def test_a_batch_that_answered_with_a_summary_has_it_as_its_overview(tmp_path):
    # An answer from before the structured fields joins as today's does.
    answers = [{"summary": "old", "findings": []}, {"overview": "new", "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    _, answer, _ = batched(tmp_path, answers, listed, reads)

    assert "summary" not in answer and batch_sections(answer["overview"], 2) == {1: "old", 2: "new"}


def test_one_batch_posts_its_answer_as_it_is(tmp_path):
    code, answer, _ = batched(tmp_path, [ANSWER], ["001.diff"], {1: read_whole_of(tmp_path, "001.diff", "a")})
    assert code == 0 and answer == ANSWER


def test_a_batch_that_didnt_answer_holds_the_merge_on_its_pieces(tmp_path):
    listed = ["001.diff", "002.diff 003.diff"]

    code, answer, out = batched(tmp_path, [ANSWER, None], listed, {1: read_whole_of(tmp_path, listed[0], "a")})

    assert code == 0
    assert answer["not_reviewed"] == "**Batch 2 of 2**\n\nThis batch's review ended without an answer, so its pieces weren't reviewed."
    assert "Batch 2" not in answer["overview"]
    assert answer["findings"][0] == ANSWER["findings"][0]
    assert [(f["path"], f["line"], f["severity"]) for f in answer["findings"][1:]] == [("diff", 0, "high")]
    assert "pieces 002.diff, 003.diff:" in answer["findings"][1]["body"]
    assert "src/002.diff.py" in out and "src/001.diff.py" not in out


def test_only_a_later_batch_answering_is_still_posted(tmp_path):
    listed = ["001.diff", "002.diff"]

    code, answer, _ = batched(tmp_path, [None, ANSWER], listed, {2: read_whole_of(tmp_path, listed[1], "b")})

    assert code == 0 and "pieces 001.diff:" in answer["findings"][-1]["body"]


def test_a_later_batchs_unread_piece_holds_the_merge(tmp_path):
    listed = ["001.diff", "002.diff 003.diff"]
    reads = {1: read_whole_of(tmp_path, "001.diff", "a"), 2: read_whole_of(tmp_path, "002.diff", "b")}

    _, answer, _ = batched(tmp_path, [ANSWER, ANSWER], listed, reads)

    assert "pieces 003.diff:" in answer["findings"][-1]["body"]


def test_a_piece_read_by_another_batch_doesnt_count(tmp_path):
    # Batch 2's pieces must be read in batch 2's review: batch 1 reading them proves nothing about batch 2's answer.
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, "001.diff 002.diff", "a")}

    _, answer, _ = batched(tmp_path, [ANSWER, ANSWER], listed, reads)

    assert "pieces 002.diff:" in answer["findings"][-1]["body"]


def test_a_secret_in_any_batch_withholds_the_whole_review(tmp_path):
    leak = {"summary": "s " + SECRET, "findings": []}

    code, answer, out = batched(tmp_path, [ANSWER, leak], ["001.diff", "002.diff"])

    assert code == 0 and answer is None and out.startswith("::error::Claude's answer quotes")


def test_a_malformed_batch_withholds_the_whole_review(tmp_path):
    code, answer, out = batched(tmp_path, [ANSWER, {"summary": "s"}], ["001.diff", "002.diff"])

    assert code == 0 and list(answer) == ["malformed"] and "doesn't fit the schema" in out


def test_a_batch_that_answered_with_no_answer_in_its_file_fails_the_step(tmp_path):
    folder = tmp_path / "claude-review" / "diff"
    folder.mkdir(parents=True)
    (folder / "INDEX").write_text("x\n")
    second = tmp_path / "execution2.json"
    second.write_text("[]")

    code, outputs, out = check(tmp_path, ANSWER, [SECRET], extra={
        "PIECES_DIR": str(folder), "BATCHES": "2", "EXECUTION_FILE_2": str(second), "ANSWERED_2": "true"})

    assert code == 1 and outputs["findings"] == "" and "answered batch 2, but its answer isn't" in out


def test_no_batch_that_could_be_read_fails_the_step(tmp_path):
    # The step runs because a Review step answered, but the batch count leaves it out.
    code, outputs, out = check(tmp_path, ANSWER, [SECRET], extra={"BATCHES": "1", "ANSWERED_1": "false"})

    assert code == 1 and outputs["findings"] == "" and "No answer of the 1 batch(es)" in out


@pytest.mark.parametrize("batches, counted", [("", 1), ("0", 1), ("x", 1), ("9", 4)])
def test_the_batch_count_is_kept_between_one_and_the_review_steps(tmp_path, batches, counted):
    listed = {f"LISTED_{n}": f"00{n}.diff" for n in range(1, 5)}
    answered = {f"ANSWERED_{n}": "false" for n in range(2, 5)}

    _, outputs, _ = check(tmp_path, ANSWER, [SECRET], extra={"BATCHES": batches, "PIECES_DIR": str(tmp_path),
                                                             **listed, **answered})

    held = json.loads(outputs["findings"])["findings"][-1]["body"]
    assert held.startswith("Claude Review didn't read all of diff pieces " + ", ".join(
        f"00{n}.diff" for n in range(1, counted + 1)) + ":")


@pytest.mark.parametrize("batches, counted", [("3", 3), ("4", 4), ("5", 4)])
def test_the_review_has_a_section_for_each_counted_batch_and_no_more(tmp_path, batches, counted):
    answered = {f"ANSWERED_{n}": "false" for n in range(2, 6)}

    _, outputs, _ = check(tmp_path, ANSWER, [SECRET], extra={"BATCHES": batches, "PIECES_DIR": str(tmp_path), **answered})

    posted = json.loads(outputs["findings"])
    assert posted["overview"].startswith(f"Claude Review read this PR's diff in {counted} batches")
    assert batch_sections(posted["overview"], counted) == {1: "s"}
    assert batch_sections(posted["not_reviewed"], counted) == {
        n: "This batch's review ended without an answer, so its pieces weren't reviewed." for n in range(2, counted + 1)}


def test_a_finding_two_batches_both_report_is_posted_once(tmp_path):
    same = {"path": "a.py", "line": 1, "body": "one"}
    answers = [{"summary": "first", "findings": [same, {"path": "a.py", "line": 1, "body": "other"}]},
               {"summary": "second", "findings": [dict(same), {"path": "a.py", "line": 2, "body": "one"},
                                                  {"path": "a.py", "line": 2, "body": "one"}]}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    # Only a repeat of an earlier batch's goes: the same line with another body, the same body on another line,
    # and a batch's own repeat stay.
    assert code == 0 and answer["findings"] == [same, {"path": "a.py", "line": 1, "body": "other"},
                                                {"path": "a.py", "line": 2, "body": "one"},
                                                {"path": "a.py", "line": 2, "body": "one"}]


def test_a_finding_two_batches_grade_differently_is_posted_once_with_the_first_batchs_severity(tmp_path):
    first = {"path": "a.py", "line": 1, "severity": "high", "body": "one"}
    answers = [{**GOOD_ANSWER, "findings": [first]}, {**GOOD_ANSWER, "findings": [{**first, "severity": "low"}]}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    assert code == 0 and answer["findings"] == [first]


def test_a_finding_with_another_path_than_an_earlier_batchs_is_posted(tmp_path):
    first = {"path": "a.py", "line": 1, "severity": "high", "body": "one"}
    answers = [{**GOOD_ANSWER, "findings": [first]}, {**GOOD_ANSWER, "findings": [{**first, "path": "b.py"}]}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    assert code == 0 and answer["findings"] == [first, {**first, "path": "b.py"}]


def test_a_finding_one_batch_reports_twice_is_kept_as_it_was(tmp_path):
    # One batch alone is posted as it answered, as before batches.
    same = {"path": "a.py", "line": 1, "body": "one"}
    answer = {"summary": "s", "findings": [same, dict(same)]}

    code, posted, _ = batched(tmp_path, [answer], ["001.diff"], {1: read_whole_of(tmp_path, "001.diff", "a")})

    assert code == 0 and posted["findings"] == [same, same]


def summary_share():
    """The workflow's MAX_SUMMARY_CHARS: the most of one batch's summary the joined review keeps."""
    return int(re.search(r"^\s+MAX_SUMMARY_CHARS = ([\d_]+)", WORKFLOW.read_text(), re.M)[1])


def batch_sections(summary, count):
    """{number: the text of its section} in a joined review's overview or not_reviewed."""
    parts = re.split(rf"(?:\n\n)?\*\*Batch (\d+) of {count}\*\*\n\n", summary)
    return {int(number): text for number, text in zip(parts[1::2], parts[2::2], strict=True)}


@pytest.mark.parametrize("extra", [-1, 0, 1])
def test_a_batchs_summary_is_cut_to_its_share_with_a_note_and_only_past_it(tmp_path, extra):
    share = summary_share()
    long = "x" * (share + extra)
    findings = [{"path": "a.py", "line": 1, "body": "y" * share}]
    answers = [{"summary": long, "findings": findings}, {"summary": "second", "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    sections = batch_sections(answer["overview"], 2)
    assert code == 0 and sections[2] == "second" and answer["findings"] == findings
    if extra <= 0:
        assert sections[1] == long
    else:
        # One line longer than the share: its start, quoted, room left only for a comment's closer.
        part = quoted_part(sections[1])
        assert part.startswith("> x") and set(part[2:]) == {"x"} and "was cut" in sections[1]
        assert len(sections[1]) == share - len(" -->")


def test_the_joined_summary_leaves_room_for_the_findings_under_githubs_limit(tmp_path):
    # A review's body is at most 65,536 characters; the findings outside the diff go in it after the summary, whole.
    answers = [{"summary": "z" * 100_000, "findings": []} for _ in range(4)]
    listed = ["001.diff", "002.diff", "003.diff", "004.diff"]
    reads = {n: read_whole_of(tmp_path, name, f"r{n}") for n, name in enumerate(listed, 1)}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    assert code == 0 and len(answer["overview"]) <= 4 * summary_share() + 200 <= 65_536 - 20_000


CUT = "\n\n_This batch"


def quoted_part(section):
    """A cut section's summary part, before its note."""
    return section[:section.index(CUT)]


def cut(tmp_path, summary):
    """The first section of a two-batch review whose first batch answered summary, checked for its share and note."""
    answers = [{"summary": summary, "findings": []}, {"summary": "second", "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}
    code, answer, _ = batched(tmp_path, answers, listed, reads)
    assert code == 0
    sections = batch_sections(answer["overview"], 2)
    assert sections[2] == "second" and "was cut" in sections[1]
    # Room is kept for a comment's closer, so a section without one is that much shorter.
    closed = quoted_part(sections[1]).endswith(" -->")
    assert len(sections[1]) <= summary_share() - (0 if closed else len(" -->"))
    return sections[1]


@pytest.mark.parametrize("line", ["abc def gh", "abc def g", "abcdefghijklm"])
def test_a_cut_ends_at_a_lines_end(tmp_path, line):
    # Lines of several lengths, so the share falls inside one.
    section = cut(tmp_path, f"{line}\n" * 2_000)
    assert set(quoted_part(section).split("\n")) == {f"> {line}"}


def test_a_long_line_after_the_first_is_left_out_whole(tmp_path):
    assert quoted_part(cut(tmp_path, "short\n" + "y" * 20_000)) == "> short"


def test_a_cut_summary_is_quoted_line_by_line_blank_lines_too(tmp_path):
    # Markdown ends a code fence with the quote holding it, however the fence is indented, and the HTML parser a
    # <details> at the quote's end, so whatever the cut leaves open ends before the note.
    section = cut(tmp_path, "One.\n\n    - item\n\n      ```python\n" + "code = 1\n" * 3_000)
    lines = quoted_part(section).split("\n")
    assert lines[:6] == ["> One.", ">", ">     - item", ">", ">       ```python", "> code = 1"]
    assert all(line.startswith(">") for line in lines)
    # A blank line ends the quote, and the note is a paragraph of its own after it.
    assert section[len(quoted_part(section)):].startswith(CUT)


def test_a_line_that_would_pass_the_budget_only_by_its_newline_is_left_out(tmp_path):
    share = summary_share()
    one_line = cut(tmp_path, "x" * (share + 1))
    budget = len(quoted_part(one_line))  # what one line longer than the share keeps
    # The first line and 2,000 quoted "a" lines (4 characters with the newline before each) leave 3 characters of the
    # budget, which the next "a" line fits only without its newline.
    first = budget - len("> ") - 4 * 2_000 - 3
    part = quoted_part(cut(tmp_path, "b" * first + "\na" * 5_000))
    assert part.count("\n") == 2_000 and len(part) == budget - 3


@pytest.mark.parametrize("end", ["\r", "\r\n"])
def test_every_line_markdown_sees_in_a_cut_summary_is_quoted(tmp_path, end):
    # Markdown ends a line at "\r\n" and a lone "\r" too: one without its "> " would end the quote, and a fence on it
    # would open outside it.
    part = quoted_part(cut(tmp_path, f"Intro{end}```python{end}" + f"code = 1{end}" * 3_000))
    assert "\r" not in part and all(line.startswith(">") for line in part.split("\n"))
    assert part.split("\n")[:3] == ["> Intro", "> ```python", "> code = 1"]


def test_a_comment_left_open_in_a_crlf_summary_is_closed_on_its_quoted_line(tmp_path):
    part = quoted_part(cut(tmp_path, "Seen.\r\n<!-- hidden\r\n" + "still hidden\r\n" * 1_000))
    assert part.endswith("> still hidden -->") and "\r" not in part


def test_a_summary_within_the_share_once_its_line_ends_are_one_character_is_posted_whole(tmp_path):
    summary = "a\r\n" * 4_000
    answers = [{"summary": summary, "findings": []}, {"summary": "second", "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}

    code, answer, _ = batched(tmp_path, answers, listed, reads)

    assert code == 0 and batch_sections(answer["overview"], 2)[1] == "a\n" * 4_000


def test_quoting_counts_toward_the_share(tmp_path):
    # Short lines nearly double when quoted; cut() checks the share holds, this that it is filled.
    section = cut(tmp_path, "a\n" * 6_000)
    assert len(section) > summary_share() - len(" -->") - len("\n> a")


def test_a_cut_inside_an_html_comment_closes_it_before_the_note(tmp_path):
    part = quoted_part(cut(tmp_path, "Seen.\n<!-- hidden\n" + "still hidden\n" * 1_000))
    assert part.endswith(" -->") and part.count("-->") == 1


@pytest.mark.parametrize("comment", ["<!-- a -->", "<!-->"])
def test_a_comment_closed_before_the_cut_gets_no_closer(tmp_path, comment):
    part = quoted_part(cut(tmp_path, f"{comment}\n" + "plain\n" * 3_000))
    assert part.count("-->") == 1 and not part.endswith(" -->")


ROWS_CUT = "later Changes, File and Advisory rows were left out"


def joined_first(tmp_path, first):
    """The joined review of two batches, the first answering first; the second's fields are tiny."""
    answers = [{"findings": [], **first}, {"overview": "second", "changes": ["s"], "findings": []}]
    listed = ["001.diff", "002.diff"]
    reads = {1: read_whole_of(tmp_path, listed[0], "a"), 2: read_whole_of(tmp_path, listed[1], "b")}
    code, answer, _ = batched(tmp_path, answers, listed, reads)
    assert code == 0 and batch_sections(answer["overview"], 2)[2] == "second" and answer["changes"][-1] == "s"
    return answer


def batch_size(answer, overview):
    """The characters of batch 1's fields in a joined answer, its overview given."""
    return (len(overview) + sum(len(row) for row in answer.get("changes", [])[:-1])
            + sum(len(row) for row in answer.get("advisory", []))
            + sum(len(row["path"]) + len(row["description"]) for row in answer.get("files", [])))


def test_rows_past_a_batchs_share_go_files_first_last_first_with_a_note(tmp_path):
    share = summary_share()
    files = [{"path": f"f{n}.py", "description": "d" * 2_000} for n in range(4)]
    first = {"overview": "o", "changes": ["c" * 2_000] * 2, "files": files, "advisory": ["a" * 1_000]}

    answer = joined_first(tmp_path, first)

    overview = batch_sections(answer["overview"], 2)[1]
    assert overview.startswith("o\n\n") and ROWS_CUT in overview
    assert [row["path"] for row in answer["files"]] == ["f0.py", "f1.py"]
    assert answer["changes"][:-1] == first["changes"] and answer["advisory"] == first["advisory"]
    assert batch_size(answer, overview) <= share


@pytest.mark.parametrize("advisory, kept", [(2, 2), (3, 2)])
def test_changes_then_advisory_go_once_no_files_are_left(tmp_path, advisory, kept):
    first = {"overview": "o", "changes": ["c" * 4_000] * 3, "files": [{"path": "f.py", "description": "d" * 4_000}],
             "advisory": ["a" * 4_000] * advisory}

    answer = joined_first(tmp_path, first)

    overview = batch_sections(answer["overview"], 2)[1]
    assert "files" not in answer and answer["changes"] == ["s"] and answer["advisory"] == first["advisory"][:kept]
    assert ROWS_CUT in overview and batch_size(answer, overview) <= summary_share()


def test_fields_within_a_batchs_share_are_kept_whole(tmp_path):
    first = {"overview": "o", "changes": ["c" * 3_000], "files": [{"path": "f.py", "description": "d" * 3_000}],
             "advisory": ["a" * 3_000]}

    answer = joined_first(tmp_path, first)

    assert ROWS_CUT not in answer["overview"] and answer["files"] == first["files"] and answer["advisory"] == first["advisory"]


def test_a_long_overview_and_not_reviewed_are_cut_once_no_rows_are_left(tmp_path):
    share = summary_share()
    first = {"overview": "o\n" * share, "changes": ["c" * 100], "not_reviewed": "n\n" * share}

    answer = joined_first(tmp_path, first)

    overview, not_reviewed = batch_sections(answer["overview"], 2)[1], batch_sections(answer["not_reviewed"], 2)[1]
    assert answer["changes"] == ["s"] and overview.endswith(ROWS_CUT_TAIL)
    assert "was cut" in overview and "was cut" in not_reviewed
    assert len(not_reviewed) <= share // 4 and len(overview) + len(not_reviewed) <= share
    assert quoted_part(not_reviewed).startswith("> n")


ROWS_CUT_TAIL = "its findings are whole._"


def rows_cut_note():
    """The workflow's ROWS_CUT_NOTE, which a batch whose rows were cut ends its overview with."""
    literal = re.search(r'ROWS_CUT_NOTE = (\((?:\s*"[^"\n]*")+\))', WORKFLOW.read_text())[1]
    return ast.literal_eval(literal)


@pytest.mark.parametrize("extra", [0, 1])
def test_a_batch_answering_a_summary_and_an_overview_gets_both_in_its_section(tmp_path, extra):
    share = summary_share()
    first = {"summary": "s" * 10, "overview": "o" * (share - 13 + extra), "changes": ["c"]}

    answer = joined_first(tmp_path, first)

    # Both count toward the share, with the blank line between them: one more character and the row goes.
    section = batch_sections(answer["overview"], 2)[1]
    if extra == 0:
        assert section == "s" * 10 + "\n\n" + first["overview"] and answer["changes"] == ["c", "s"]
    else:
        # The overview, one line too long to fit quoted after the summary, is left out whole.
        assert quoted_part(section) == "> " + "s" * 10 + "\n>" and ROWS_CUT in section and answer["changes"] == ["s"]


@pytest.mark.parametrize("extra", [-1, 0, 1])
def test_a_batch_is_kept_whole_up_to_its_share_and_loses_a_row_past_it(tmp_path, extra):
    share = summary_share()
    first = {"overview": "o", "changes": ["c" * (share - 1 + extra)]}

    answer = joined_first(tmp_path, first)

    overview = batch_sections(answer["overview"], 2)[1]
    if extra <= 0:
        assert overview == "o" and answer["changes"] == [first["changes"][0], "s"]
    else:
        assert overview == "o" + rows_cut_note() and answer["changes"] == ["s"]


@pytest.mark.parametrize("extra", [-1, 0, 1])
def test_a_kept_row_leaves_room_for_the_rows_note(tmp_path, extra):
    share, note = summary_share(), rows_cut_note()
    kept = "c" * (share - 1 - len(note) + extra)
    first = {"overview": "o", "changes": [kept, "d" * share]}

    answer = joined_first(tmp_path, first)

    overview = batch_sections(answer["overview"], 2)[1]
    assert overview == "o" + note
    assert answer["changes"] == ([kept, "s"] if extra <= 0 else ["s"])
    assert batch_size(answer, overview) <= share


@pytest.mark.parametrize("extra", [-1, 0, 1])
def test_an_overview_is_cut_only_past_what_the_rows_note_leaves(tmp_path, extra):
    share, note = summary_share(), rows_cut_note()
    long = "o" * (share - len(note) + extra)
    first = {"overview": long, "changes": ["c" * share]}

    answer = joined_first(tmp_path, first)

    overview = batch_sections(answer["overview"], 2)[1]
    assert answer["changes"] == ["s"] and overview.endswith(note)
    if extra <= 0:
        assert overview == long + note
    else:
        assert quoted_part(overview).startswith("> o") and "was cut" in overview
        assert len(overview) <= share


@pytest.mark.parametrize("extra", [-1, 0, 1])
def test_not_reviewed_is_cut_to_a_quarter_of_the_share_before_rows_go(tmp_path, extra):
    share = summary_share()
    quarter = share // 4
    not_reviewed = "n" * (quarter + extra)
    # A batch that fits its share keeps not_reviewed whole; one past it, by not_reviewed alone, has it cut and keeps
    # the rest.
    first = {"overview": "o" * (share - quarter - 1), "changes": ["c"], "not_reviewed": not_reviewed}

    answer = joined_first(tmp_path, first)

    section = batch_sections(answer["not_reviewed"], 2)[1]
    assert batch_sections(answer["overview"], 2)[1] == first["overview"]
    assert answer["changes"] == ["c", "s"]
    if extra <= 0:
        assert section == not_reviewed
    else:
        # Cut to the quarter: one line longer than it keeps all it can, room left only for a comment's closer.
        assert quoted_part(section).startswith("> n") and "was cut" in section
        assert len(section) == quarter - len(" -->")


def test_a_not_reviewed_past_a_quarter_in_a_batch_within_its_share_is_kept_whole(tmp_path):
    first = {"overview": "o", "changes": ["c"], "not_reviewed": "n" * (summary_share() // 4 + 500)}

    answer = joined_first(tmp_path, first)

    assert batch_sections(answer["not_reviewed"], 2)[1] == first["not_reviewed"] and answer["changes"] == ["c", "s"]


def test_a_long_not_reviewed_is_cut_and_short_rows_are_kept(tmp_path):
    share = summary_share()
    first = {"overview": "o", "changes": ["c" * 100], "files": [{"path": "f.py", "description": "d"}],
             "not_reviewed": "n\n" * share}

    answer = joined_first(tmp_path, first)

    assert answer["changes"] == ["c" * 100, "s"] and answer["files"] == first["files"]
    assert ROWS_CUT not in answer["overview"] and "was cut" in batch_sections(answer["not_reviewed"], 2)[1]


def review_steps():
    """[(name, id, if, the env's REVIEW_PIECES and REVIEW_BATCH)] for each claude-code-action step, in order."""
    yaml = pytest.importorskip("yaml")
    steps = yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["steps"]
    return [(step["name"], step["id"], step.get("if", ""), step.get("env", {}).get("REVIEW_PIECES"),
             step.get("env", {}).get("REVIEW_BATCH"), step["with"])
            for step in steps if str(step.get("uses", "")).startswith("anthropics/claude-code-action@")]


def test_each_batch_has_a_review_step_with_the_same_inputs_and_its_own_pieces():
    steps = review_steps()
    script = WORKFLOW.read_text()
    limits = {int(n) for n in re.findall(r"^\s+MAX_BATCHES = (\d+)", script, re.M)}
    assert len(re.findall(r"^\s+MAX_BATCHES = \d+", script, re.M)) == 3 and limits == {len(steps)}
    for number, (name, step_id, condition, pieces, note, inputs) in enumerate(steps, 1):
        assert step_id == f"claude_{number}"
        assert name == ("Review" if number == 1 else f"Review batch {number}")
        assert pieces == f"${{{{ steps.diff.outputs.pieces_{number} }}}}"
        assert note == f"${{{{ steps.diff.outputs.note_{number} }}}}"
        assert inputs == steps[0][5]
        assert condition.startswith("steps.secret.outputs.enabled == 'true' && runner.debug != '1'")
        if number > 1:
            assert condition.endswith(f"fromJSON(steps.diff.outputs.batches || '0') >= {number}")
    assert "${{ env.REVIEW_PIECES }}" in steps[0][5]["prompt"] and "${{ env.REVIEW_BATCH }}" in steps[0][5]["prompt"]
    # Every batch's answer, outcome and file reach the steps that read them.
    for number in range(1, len(steps) + 1):
        for needed in (f"EXECUTION_FILE_{number}: ${{{{ steps.kept_{number}.outputs.execution_file }}}}",
                       f"ANSWERED_{number}: ${{{{ steps.claude_{number}.outputs.structured_output != '' }}}}"):
            assert script.count(needed) == 2, needed
        assert f"LISTED_{number}: ${{{{ steps.diff.outputs.listed_{number} }}}}" in script
        assert f"OUTCOME_{number}: ${{{{ steps.claude_{number}.outcome }}}}" in script
        # The job's reviewed output, the answer check's condition and the two ANSWERED_N.
        assert script.count(f"steps.claude_{number}.outputs.structured_output != ''") == 4


def test_the_review_steps_differ_only_in_their_name_id_condition_and_pieces():
    yaml = pytest.importorskip("yaml")
    text = WORKFLOW.read_text()
    steps = [step for step in yaml.safe_load(text)["jobs"]["review"]["steps"]
             if str(step.get("uses", "")).startswith("anthropics/claude-code-action@")]
    first = steps[0]
    for step in steps:
        assert set(step) == {"name", "id", "if", "timeout-minutes", "continue-on-error", "uses", "env", "with"}
        assert {key: step[key] for key in ("timeout-minutes", "continue-on-error", "uses")} == {
            key: first[key] for key in ("timeout-minutes", "continue-on-error", "uses")}
        assert step["continue-on-error"] is True
        assert set(step["env"]) == {"ACTIONS_STEP_DEBUG", "REVIEW_PIECES", "REVIEW_BATCH"}
        assert step["env"]["ACTIONS_STEP_DEBUG"] == "false"
    # One set of inputs, written once: every later step takes the first's through the alias.
    assert text.count("with: &review\n") == 1 and text.count("with: *review\n") == len(steps) - 1


# Each batch's transcript, kept apart: the action writes every review's to one fixed path
# (base-action/src/execution-file.ts at the pin), and names it as any later step's execution_file while it's there.

def keep_steps():
    """{N: the step right after Review step claude_N}."""
    yaml = pytest.importorskip("yaml")
    steps = yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["steps"]
    return {int(step["id"].rsplit("_", 1)[1]): steps[index + 1]
            for index, step in enumerate(steps) if str(step.get("id", "")).startswith("claude_")}


def test_each_batchs_transcript_is_moved_to_a_file_of_its_own_straight_after_its_review():
    kept = keep_steps()
    script = WORKFLOW.read_text()
    assert sorted(kept) == list(range(1, len(review_steps()) + 1))
    for number, step in kept.items():
        assert step["id"] == f"kept_{number}"
        # Whatever the Review step's outcome, even when it named no file, and never failing the job.
        assert step["if"] == f"always() && steps.claude_{number}.outcome != 'skipped'"
        assert step["continue-on-error"] is True
        assert step["env"] == {"EXECUTION_FILE": f"${{{{ steps.claude_{number}.outputs.execution_file }}}}",
                               "BATCH": str(number)}
        assert step["run"] == kept[1]["run"]
        # Nothing else reads the Review step's own execution_file: the answer check and the warning read the kept one.
        assert script.count(f"steps.claude_{number}.outputs.execution_file") == 1


def keep(tmp_path, batch, content=None, named=True, code=0, path=None):
    """Run the keep step's script for batch, the action having written content to its fixed path (none when None)
    and named it as the step's execution_file when named. Returns the execution_file output it wrote, or None."""
    temp = tmp_path / "runner"
    temp.mkdir(exist_ok=True)
    fixed = temp / "claude-execution-output.json"
    if content is not None:
        fixed.write_text(content)
    output = temp / f"output{batch}"
    output.write_text("")
    done = subprocess.run(["bash", "-e", "-c", keep_steps()[1]["run"]], capture_output=True, text=True, env={
        "PATH": path or os.environ["PATH"], "RUNNER_TEMP": str(temp), "GITHUB_OUTPUT": str(output),
        "EXECUTION_FILE": str(fixed) if named and content is not None else "", "BATCH": str(batch)})
    assert done.returncode == code, done.stderr
    found = re.fullmatch(r"execution_file=(.*)\n", output.read_text())
    return found[1] if found else None


def test_each_batchs_transcript_survives_the_next_batch(tmp_path):
    first, second = keep(tmp_path, 1, "batch 1"), keep(tmp_path, 2, "batch 2")
    assert first != second
    assert Path(first).read_text() == "batch 1" and Path(second).read_text() == "batch 2"
    # Moved, not copied: a later Review step that writes nothing finds no file to name as its own.
    assert not (tmp_path / "runner" / "claude-execution-output.json").exists()
    # Outside the folder the reviews can read.
    assert all(Path(path).parent == tmp_path / "runner" for path in (first, second))


def test_a_transcript_its_review_step_didnt_name_is_still_kept_as_that_batchs(tmp_path):
    # The step failed after the action wrote the file but before it named it: the next batch mustn't find it.
    first = keep(tmp_path, 1, "batch 1", named=False)
    assert first is not None and Path(first).read_text() == "batch 1"
    assert keep(tmp_path, 2) is None


def test_a_transcript_that_cant_be_moved_is_deleted_so_no_later_batch_takes_it(tmp_path):
    tools = tmp_path / "bin"
    tools.mkdir()
    (tools / "mv").write_text("#!/bin/sh\nexit 1\n")
    (tools / "mv").chmod(0o755)

    kept = keep(tmp_path, 1, "batch 1", code=1, path=f"{tools}:{os.environ['PATH']}")

    assert kept is None and not (tmp_path / "runner" / "claude-execution-output.json").exists()
    assert keep(tmp_path, 2) is None


# The "Warn when Claude didn't review" step

def warn_script():
    """The run script of the step named "Warn when Claude didn't review"."""
    lines = WORKFLOW.read_text().splitlines()
    step = next(i for i, line in enumerate(lines) if line.strip() == "- name: Warn when Claude didn't review")
    run = next(i for i in range(step, len(lines)) if lines[i].strip() == "run: |")
    indent = len(lines[run]) - len(lines[run].lstrip()) + 1
    end = next((i for i in range(run + 1, len(lines))
                if lines[i].strip() and len(lines[i]) - len(lines[i].lstrip()) < indent), len(lines))
    return textwrap.dedent("\n".join(lines[run + 1:end])) + "\n"


@pytest.mark.parametrize("result, sign_in", [
    ({"is_error": True, "result": "Invalid API key · Please run /login"}, True),
    ({"is_error": True, "result": "OAuth token has expired. Please obtain a new token or refresh your existing token."},
     True),
    ({"is_error": True, "result": 'API Error: 401 {"type":"error","error":{"type":"authentication_error"}}'}, True),
    ({"is_error": True, "result": "Claude AI usage limit reached|1759940300"}, False),  # 403 in the reset time
    ({"is_error": True, "result": 'API Error: 529 {"type":"overloaded_error"} request_id: req_011C403abc'}, False),
    # It reached the model, whatever its text says.
    ({"is_error": True, "result": "Invalid API key", "total_cost_usd": 0.41, "modelUsage": {"claude-opus-5-5": {}}},
     False),
    ({"is_error": False, "result": "done"}, False),
], ids=["bad-key", "expired-oauth", "401", "usage-limit", "overloaded", "costed", "no-error"])
def test_the_warning_tells_a_sign_in_failure_from_a_limit(tmp_path, result, sign_in):
    execution = tmp_path / "execution.json"
    execution.write_text(json.dumps([{"type": "system"},
                                     {"type": "result", "total_cost_usd": 0, "modelUsage": {}, **result}]))
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True,
                          env={"PATH": os.environ["PATH"], "OUTCOME_1": "failure", "EXECUTION_FILE_1": str(execution)})
    assert done.returncode == 0, done.stderr
    assert ("Claude never reached the model" in done.stdout) is sign_in
    assert ("once a usage limit has reset" in done.stdout) is not sign_in


@pytest.mark.parametrize("subtype", ["error_max_budget_usd", "error_max_turns"])
def test_the_warning_says_a_capped_review_shouldnt_be_rerun(tmp_path, subtype):
    execution = tmp_path / "execution.json"
    execution.write_text(json.dumps([{"type": "result", "subtype": subtype, "is_error": True, "result": "",
                                      "total_cost_usd": 2.97, "modelUsage": {"claude-opus-5-5": {}}}]))
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True,
                          env={"PATH": os.environ["PATH"], "OUTCOME_1": "failure", "EXECUTION_FILE_1": str(execution)})
    assert done.returncode == 0, done.stderr
    assert "hit its spending or turn cap" in done.stdout and "once a usage limit has reset" not in done.stdout


def test_the_warning_says_a_review_the_action_rejected_for_its_turns_shouldnt_be_rerun(tmp_path):
    # Claude Code reports success; the action rejects num_turns over --max-turns.
    execution = tmp_path / "execution.json"
    execution.write_text(json.dumps([{"type": "result", "subtype": "success", "is_error": False, "num_turns": 31,
                                      "total_cost_usd": 1.9, "modelUsage": {"claude-opus-5-5": {}}}]))
    env = {"PATH": os.environ["PATH"], "OUTCOME_1": "failure", "EXECUTION_FILE_1": str(execution), "MAX_TURNS": "30"}
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True, env=env)
    assert done.returncode == 0, done.stderr
    assert "hit its spending or turn cap" in done.stdout
    within = dict(env, MAX_TURNS="31")
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True, env=within)
    assert "once a usage limit has reset" in done.stdout


def test_the_warning_steps_max_turns_is_the_review_steps():
    # The Review step's claude_args must pass --max-turns, and every number given for it anywhere, comments
    # included, must be the warning step's MAX_TURNS.
    text = WORKFLOW.read_text()
    lines = text.splitlines()
    step = next((i for i, line in enumerate(lines) if line.strip() == "- name: Review"), None)
    assert step is not None, "claude-review.yml has no step named Review"
    step_end = next((i for i in range(step + 1, len(lines)) if lines[i].strip().startswith("- name: ")), len(lines))
    start = next((i for i in range(step, step_end) if lines[i].strip() == "claude_args: >-"), None)
    assert start is not None, "the Review step has no claude_args: >- block"
    indent = len(lines[start]) - len(lines[start].lstrip()) + 1
    end = next((i for i in range(start + 1, len(lines))
                if lines[i].strip() and len(lines[i]) - len(lines[i].lstrip()) < indent), len(lines))
    args = re.findall(r'--max-turns(?:=|\s+)"?(\d+)', "\n".join(lines[start + 1:end]))
    limit = re.findall(r'^\s+MAX_TURNS: "(\d+)"$', text, re.M)
    assert len(args) == 1 and len(limit) == 1 and args == limit
    assert set(re.findall(r'--max-turns(?:=|\s+)"?(\d+)', text)) == set(limit)


def warn(env):
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True,
                          env={"PATH": os.environ["PATH"], **env})
    assert done.returncode == 0, done.stderr
    return done.stdout


def test_no_warning_when_every_batch_answered():
    assert warn({"BATCHES": "2", "ANSWERED_1": "true", "ANSWERED_2": "true"}) == ""


def test_the_warning_runs_on_every_review_it_could_warn_about():
    # Not only when no batch answered: a batch that didn't answer beside one that did is warned about too.
    yaml = pytest.importorskip("yaml")
    step = next(step for step in yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["steps"]
                if step.get("name") == "Warn when Claude didn't review")
    assert step["if"] == "steps.secret.outputs.enabled == 'true' && runner.debug != '1'"


@pytest.mark.parametrize("batches, counted", [("", 1), ("0", 1), ("x", 1), ("3", 3), ("4", 4), ("5", 4), ("9", 4)])
def test_the_warnings_batch_count_is_kept_between_one_and_the_review_steps(batches, counted):
    out = warn({"BATCHES": batches, "ANSWERED_1": "true", **{f"ANSWERED_{n}": "false" for n in range(2, 10)}})

    assert [line.split(" ended")[0] for line in out.splitlines()] == [
        f"::warning::Claude Review's batch {n} of {counted}" for n in range(2, counted + 1)]


def test_a_batch_without_an_answer_beside_one_that_answered_warns_that_its_pieces_hold(tmp_path):
    capped = execution(tmp_path, "capped.json", None)
    capped.write_text(json.dumps([{"type": "result", "subtype": "error_max_budget_usd", "is_error": True}]))

    out = warn({"BATCHES": "3", "ANSWERED_1": "true", "ANSWERED_2": "false", "OUTCOME_2": "failure",
                "EXECUTION_FILE_2": str(capped), "ANSWERED_3": "false", "OUTCOME_3": "failure",
                "EXECUTION_FILE_3": str(tmp_path / "missing.json")})

    lines = out.splitlines()
    assert len(lines) == 2 and all("so its pieces hold the merge" in line for line in lines)
    assert lines[0].startswith("::warning::Claude Review's batch 2 of 3") and "spending or turn cap" in lines[0]
    assert lines[1].startswith("::warning::Claude Review's batch 3 of 3") and "usage limit has reset" in lines[1]


def test_batches_past_the_count_arent_warned_about():
    assert warn({"BATCHES": "1", "ANSWERED_1": "true", "ANSWERED_2": "false"}) == ""


def test_when_no_batch_answered_a_sign_in_failure_comes_first(tmp_path):
    unreached = execution(tmp_path, "unreached.json", None)
    unreached.write_text(json.dumps([{"type": "result", "is_error": True, "result": "Invalid API key · Please run /login",
                                      "total_cost_usd": 0, "modelUsage": {}}]))
    capped = tmp_path / "capped.json"
    capped.write_text(json.dumps([{"type": "result", "subtype": "error_max_turns", "is_error": True}]))

    out = warn({"BATCHES": "2", "EXECUTION_FILE_1": str(capped), "EXECUTION_FILE_2": str(unreached),
                "OUTCOME_1": "failure", "OUTCOME_2": "failure"})

    assert out.count("::warning::") == 1 and "Claude never reached the model" in out


def test_the_warning_survives_a_missing_execution_file(tmp_path):
    done = subprocess.run(["bash", "-e", "-c", warn_script()], capture_output=True, text=True,
                          env={"PATH": os.environ["PATH"], "OUTCOME_1": "failure", "EXECUTION_FILE_1": str(tmp_path / "x")})
    assert done.returncode == 0 and "once a usage limit has reset" in done.stdout


# The comments at the top of claude-review.yml (mpaulosky/dotfiles#214)


def test_header_names_pr_automerge_among_what_adds_review_claude():
    """The header lists what adds review:claude. PR Auto-Merge does too, with the PAT."""
    header = []
    for line in WORKFLOW.read_text().splitlines():
        if line.startswith(('"on":', "on:")):
            break
        if line.startswith("#"):
            header.append(line.lstrip("#").strip())
    sentences = re.split(r"(?<=[.!?])\s+", " ".join(header))
    adders = [s for s in sentences if re.search(r"\badds?\b", s) and "review:claude" in s]
    assert adders, "the header has no sentence about what adds review:claude"
    assert any("PR Auto-Merge" in s for s in adders), adders


def answer_schema():
    """The --json-schema the Review steps give Claude."""
    yaml = pytest.importorskip("yaml")
    steps = yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["steps"]
    claude_args = next(step for step in steps if step.get("id") == "claude_1")["with"]["claude_args"]
    return json.loads(re.search(r"--json-schema '([^']*)'", claude_args)[1])


def test_the_schema_asks_for_the_structured_fields_and_a_severity_on_each_finding():
    schema = answer_schema()

    assert schema["required"] == ["overview", "changes", "files", "findings"]
    assert set(schema["properties"]) == {"overview", "changes", "files", "advisory", "not_reviewed", "findings"}
    files, finding = schema["properties"]["files"]["items"], schema["properties"]["findings"]["items"]
    assert files["required"] == ["path", "description"] and set(files["properties"]) == {"path", "description"}
    assert finding["required"] == ["path", "line", "severity", "body"]
    assert finding["properties"]["severity"] == {"type": "string", "enum": list(SEVERITIES)}
    # The types, pinned here since the jsonschema test below doesn't run in CI.
    strings = {"type": "array", "items": {"type": "string"}}
    assert schema["properties"]["overview"] == schema["properties"]["not_reviewed"] == {"type": "string"}
    assert schema["properties"]["changes"] == schema["properties"]["advisory"] == strings
    assert schema["properties"]["files"]["type"] == schema["properties"]["findings"]["type"] == "array"
    assert files["type"] == finding["type"] == "object"
    assert files["properties"] == {"path": {"type": "string"}, "description": {"type": "string"}}
    assert finding["properties"]["path"] == finding["properties"]["body"] == {"type": "string"}
    assert finding["properties"]["line"] == {"type": "integer", "minimum": 0, "maximum": 1_000_000}
    # Claude may answer only in the fields that get posted.
    assert all(part["additionalProperties"] is False for part in (schema, files, finding))


GOOD_ANSWER = {"overview": "o", "changes": ["c"], "files": [{"path": "a.py", "description": "d"}],
               "advisory": ["v"], "not_reviewed": "n",
               "findings": [{"path": "a.py", "line": 1, "severity": "medium", "body": "**T**\n\nb"}]}


@pytest.mark.parametrize("answer, valid", [
    (GOOD_ANSWER, True),
    ({key: value for key, value in GOOD_ANSWER.items() if key not in ("advisory", "not_reviewed")}, True),
    ({**GOOD_ANSWER, "findings": [{"path": "a.py", "line": 1, "body": "b"}]}, False),
    ({**GOOD_ANSWER, "findings": [{"path": "a.py", "line": 1, "severity": "critical", "body": "b"}]}, False),
    ({**GOOD_ANSWER, "summary": "s"}, False),
    ({key: value for key, value in GOOD_ANSWER.items() if key != "files"}, False),
    ({**GOOD_ANSWER, "files": [{"path": "a.py"}]}, False),
])
def test_the_schema_accepts_a_structured_answer_and_refuses_a_finding_without_a_severity(answer, valid):
    jsonschema = pytest.importorskip("jsonschema")
    errors = list(jsonschema.Draft202012Validator(answer_schema()).iter_errors(answer))
    assert not errors if valid else errors


def test_the_prompt_asks_for_the_structured_fields_severities_and_titled_findings():
    prompt = " ".join(WORKFLOW.read_text().split())

    for field in ("- overview:", "- changes:", "- files:", "- advisory:", "- not_reviewed:"):
        assert field in prompt
    assert "Give no verdict" in prompt
    for level in SEVERITIES:
        assert f"- {level}:" in prompt
    assert "Start each finding's body with a bold one-line title" in prompt
    # A PR's review runs the base's posting script, so the prompt asks for suggestions only once that
    # script vets them, in a later change.
    assert "suggestion" not in prompt.lower()


def workflow_credentials():
    """The workflow answer check's credential definitions, run on their own."""
    script = answer_check_script()
    start = script.index("CREDENTIAL = re.compile(")
    namespace = {"re": re}
    exec(script[start:script.index("\n\n\ndef answer_in", start)], namespace)
    return namespace


def a_jwt(first=12, second=12, third=12, prefix="eyJ"):
    return f"{prefix}{'a' * first}.eyJ{'b' * second}.{'c' * third}"


GLUED = "ghp_" + "A" * 36 + "_" + a_jwt()


@pytest.mark.parametrize(
    "text",
    [
        a_jwt(),
        "x-" + a_jwt(),
        GLUED,
        "ghs_123_" + a_jwt(),
        a_jwt(second=200),  # a payload past MAX_TOKEN_RUN: the signature goes too
        a_jwt(first=200),
        a_jwt(third=300),
        "eyJ" * 70_000,
        "(" + a_jwt() + ")",
    ],
    ids=["jwt", "prefixed", "glued to ghp", "installation token", "long payload", "long header", "long signature",
         "run of eyJ", "in parentheses"],
)
def test_no_credential_shaped_text_survives_redaction(text):
    for redact_text in (workflow_credentials()["redact_credentials"],):
        redacted, count = redact_text(f"see {text} end")

        assert count >= 1
        assert redacted.startswith("see ") and redacted.endswith(" end")
        assert not workflow_credentials()["CREDENTIAL"].search(redacted)
        assert "bbbbbbbb" not in redacted and "cccccccc" not in redacted


LONG_NAME = "tests/Get_Articles_When_" + "A" * 130 + "_Returns_401.cs"

# Long tokens that start no credential: a generated test's name, an identifier, a hex digest, a base64 blob.
LONG_PLAIN_TOKENS = {
    "test name": LONG_NAME,
    "identifier": "Get" + "Articles" * 30 + "ForTheCurrentUser",
    "sha512 digest": "9f86d081884c7d659a2feaa0c55ad015" * 8,
    "base64 blob": "QUJDREVGR0hJSktMTU5PUFFSU1RVVldYWVo" * 5 + "==",
    "dotted name": "Company." + "Segment" * 30 + ".Service",
}


@pytest.mark.parametrize("text", LONG_PLAIN_TOKENS.values(), ids=LONG_PLAIN_TOKENS.keys())
def test_a_long_token_that_starts_no_credential_is_left_alone_with_no_warning(text):
    sentence = f"The finding is in {text}, which is not a secret."
    for redact_text in (workflow_credentials()["redact_credentials"],):
        assert redact_text(sentence) == (sentence, 0)


# Each one starts a credential and holds a run over MAX_TOKEN_RUN. CREDENTIAL alone either leaves part of it behind (the ghp, ghu
# and sk-ant cases) or matches none of it (the others), so only the long-run rule replaces it whole, and each start it looks for is
# pinned.
LONG_CREDENTIAL_STARTS = {
    "ghp": "ghp_" + "A" * 40 + "_" + "b" * 200,
    "ghu": "ghu_" + "A" * 40 + "_" + "b" * 200,
    "sk-ant": "sk-ant-" + "a" * 30 + "." + "b" * 200,
    "github_pat": "github_pat_" + "a" * 300,
    "eyJ in the middle": "prefix" + "q" * 140 + "eyJ" + "q" * 140,
    "start in the first segment": "ghp_1." + "b" * 200,
    "start in a later segment": "a" * 200 + ".eyJ" + "b" * 20,
    "start before the long segment": "sk-ant-" + "a" * 5 + "." + "b" * 200,
}


@pytest.mark.parametrize("text", LONG_CREDENTIAL_STARTS.values(), ids=LONG_CREDENTIAL_STARTS.keys())
def test_a_long_token_that_starts_a_credential_is_still_replaced_whole(text):
    for redact_text in (workflow_credentials()["redact_credentials"],):
        redacted, count = redact_text(f"see {text} end")

        assert redacted == "see [redacted] end"
        assert count == 1


def test_a_long_run_in_a_chain_with_no_start_is_left_alone_wherever_it_sits():
    text = "see " + "x" * 200 + ".Service and Company." + "y" * 200 + " end"
    for redact_text in (workflow_credentials()["redact_credentials"],):
        assert redact_text(text) == (text, 0)


def test_the_workflows_redact_leaves_a_long_file_name_in_a_path_field_alone():
    script = answer_check_script()
    namespace = workflow_credentials()
    exec(script[script.index("def redact(value, key=None):"):script.index("def write_outputs")], namespace)
    answer = {"summary": "see " + a_jwt(), "findings": [{"path": LONG_NAME, "line": 3, "body": "see " + a_jwt()}]}

    redacted, count = namespace["redact"](answer)

    assert redacted["findings"][0]["path"] == LONG_NAME
    assert "bbbbbbbb" not in redacted["summary"] and "bbbbbbbb" not in redacted["findings"][0]["body"]
    assert count == 2


# The post job's step, which builds and runs the post_claude_review.cs the merge commit's first parent (the base) holds,
# never the PR's own copy. dotnet is a stub on PATH: its build copies the .cs to the dll, and running the dll prints it.

def post_step_script():
    """The bash the "Post the review on the head commit" step runs, from its run: block."""
    lines = WORKFLOW.read_text().splitlines()
    step = next(i for i, line in enumerate(lines) if line.strip() == "- name: Post the review on the head commit")
    run = next(i for i in range(step, len(lines)) if lines[i].strip() == "run: |")
    indent = len(lines[run]) - len(lines[run].lstrip())
    end = next((i for i in range(run + 1, len(lines))
                if lines[i].strip() and len(lines[i]) - len(lines[i].lstrip()) <= indent), len(lines))
    return textwrap.dedent("\n".join(lines[run + 1:end])) + "\n"


FAKE_DOTNET = """#!/usr/bin/env bash
if [[ $1 == build ]]; then
  out=""
  while [[ $# -gt 0 ]]; do [[ $1 == -o ]] && out=$2; shift; done
  mkdir -p "$out" && { printf 'ran from the '; cat post_claude_review.cs; } > "$out/post_claude_review.dll"
  [[ -z ${FAIL_BUILD:-} ]]
  exit
fi
dll=$1
shift
printf '%s with %s\\n' "$(cat "$dll")" "$*"
"""


def git(repo, *args):
    env = {"PATH": os.environ["PATH"], "HOME": str(repo), "GIT_CONFIG_NOSYSTEM": "1", "GIT_CONFIG_GLOBAL": os.devnull,
           "GIT_AUTHOR_NAME": "t", "GIT_AUTHOR_EMAIL": "t@example.com",
           "GIT_COMMITTER_NAME": "t", "GIT_COMMITTER_EMAIL": "t@example.com"}
    subprocess.run(["git", "-C", str(repo), *args], env=env, check=True, capture_output=True)


def commit_files(repo, files, message):
    """Commits files (repo-relative path -> text); with none, a README change, so there is a commit all the same."""
    for name, content in (files or {"README": message}).items():
        path = repo / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content)
    git(repo, "add", "-A")
    git(repo, "commit", "-q", "-m", message)


def script(copy):
    return {".github/scripts/post_claude_review.cs": f"{copy} copy\n", "global.json": "{}\n"}


def merge_repo(tmp_path, base, pr):
    """A repo whose HEAD merges a PR commit (holding pr) into a base commit (holding base); each is a dict of files or None."""
    repo = tmp_path / "repo"
    repo.mkdir()
    git(repo, "init", "-q", "-b", "main")
    commit_files(repo, base, "base")
    git(repo, "checkout", "-q", "-b", "pr")
    commit_files(repo, pr, "pr")
    git(repo, "checkout", "-q", "main")
    git(repo, "merge", "-q", "--no-ff", "-m", "merge", "pr")
    return repo


def post_step_env():
    yaml = pytest.importorskip("yaml")
    steps = yaml.safe_load(WORKFLOW.read_text())["jobs"]["post"]["steps"]
    return next(step for step in steps if step["name"] == "Post the review on the head commit")["env"]


def run_post_step(repo, tmp_path, findings="{}", batches=None, fail_build=False):
    runner_temp = tmp_path / "runner-temp"
    runner_temp.mkdir()
    bin_dir = tmp_path / "bin"
    bin_dir.mkdir()
    (bin_dir / "dotnet").write_text(FAKE_DOTNET)
    (bin_dir / "dotnet").chmod(0o755)
    env = {"PATH": f"{bin_dir}:{os.environ['PATH']}", "HOME": str(tmp_path), "RUNNER_TEMP": str(runner_temp),
           "GIT_CONFIG_NOSYSTEM": "1", "GIT_CONFIG_GLOBAL": os.devnull, "FINDINGS": findings, "REDACTED": "0",
           "REPOSITORY": "octo/demo", "PR_NUMBER": "7", "HEAD_SHA": HEAD, "REVIEW_EFFORT": "high (claude-sonnet-5-5)",
           **({"BATCHES": batches} if batches is not None else {}), **({"FAIL_BUILD": "1"} if fail_build else {})}
    # stdin empty: bash reads ~/.bashrc even for -c when its stdin is a socket, which pytest's can be.
    return subprocess.run(["bash", "-e", "-c", post_step_script()], cwd=repo, env=env, stdin=subprocess.DEVNULL,
                          capture_output=True, text=True)


def test_the_post_step_runs_the_bases_script_not_the_prs(tmp_path):
    repo = merge_repo(tmp_path, script("base"), script("pr"))

    done = run_post_step(repo, tmp_path)

    assert done.returncode == 0, done.stderr
    assert done.stdout.strip() == (f"ran from the base copy with --repo octo/demo --pr 7 --head {HEAD} "
                                   "--effort high (claude-sonnet-5-5), 1 batch")


@pytest.mark.parametrize("batches, effort", [("1", "1 batch"), ("2", "2 batches"), ("4", "4 batches"), ("", "1 batch"),
                                             ("0", "1 batch"), ("x", "1 batch"), ("-2", "1 batch"),
                                             ("10", "10 batches"), ("04", "1 batch")])
def test_the_effort_footer_names_the_batch_count(tmp_path, batches, effort):
    repo = merge_repo(tmp_path, script("base"), script("pr"))

    done = run_post_step(repo, tmp_path, batches=batches)

    assert done.returncode == 0, done.stderr
    assert done.stdout.strip().endswith(f"--effort high (claude-sonnet-5-5), {effort}")


def test_the_effort_footer_names_the_review_steps_effort_and_model():
    yaml = pytest.importorskip("yaml")
    args = yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["steps"]
    claude_args = next(step for step in args if step.get("id") == "claude_1")["with"]["claude_args"]
    model, effort = re.search(r"--model (\S+)", claude_args)[1], re.search(r"--effort (\S+)", claude_args)[1]

    env = post_step_env()

    assert env["REVIEW_EFFORT"] == f"{effort} ({model})"
    assert env["BATCHES"] == "${{ needs.review.outputs.batches }}"


def test_the_review_job_passes_on_its_batch_count():
    yaml = pytest.importorskip("yaml")
    outputs = yaml.safe_load(WORKFLOW.read_text())["jobs"]["review"]["outputs"]
    assert outputs["batches"] == "${{ steps.diff.outputs.batches }}"


def test_the_real_post_script_takes_the_effort_the_post_step_passes():
    assert '"--effort"' in (WORKFLOW.parents[1] / "scripts" / "post_claude_review.cs").read_text()


def test_a_base_script_that_doesnt_build_fails_and_posts_nothing(tmp_path):
    repo = merge_repo(tmp_path, script("base"), script("pr"))

    done = run_post_step(repo, tmp_path, fail_build=True)

    assert done.returncode == 1
    assert "::error::The base's .github/scripts/post_claude_review.cs didn't build" in done.stdout
    assert "copy with" not in done.stdout


def test_a_base_script_without_a_global_json_fails(tmp_path):
    repo = merge_repo(tmp_path, {".github/scripts/post_claude_review.cs": "base copy\n"}, script("pr"))

    done = run_post_step(repo, tmp_path)

    assert done.returncode == 1
    assert "::error::The base has .github/scripts/post_claude_review.cs but no global.json" in done.stdout
    assert "copy with" not in done.stdout


@pytest.mark.parametrize("base", [None, {".github/scripts/post_claude_review.py": "print('python copy ran')\n"}],
                         ids=["no-script", "python-only"])
def test_a_base_without_the_cs_script_warns_and_posts_nothing(tmp_path, base):
    # A base with only the retired post_claude_review.py is a base without the script: the .py is never run.
    repo = merge_repo(tmp_path, base, script("pr"))

    done = run_post_step(repo, tmp_path)

    assert done.returncode == 0, done.stderr
    assert "::warning::The base has no .github/scripts/post_claude_review.cs yet, so Claude's review isn't posted." in done.stdout
    assert "copy ran" not in done.stdout and "copy with" not in done.stdout


def test_a_base_without_the_script_fails_on_withheld_findings(tmp_path):
    repo = merge_repo(tmp_path, None, script("pr"))

    done = run_post_step(repo, tmp_path, findings="")

    assert done.returncode == 1
    assert "::error::Claude's answer was withheld for quoting a secret" in done.stdout
    assert "copy with" not in done.stdout


@pytest.mark.parametrize("base", [None, "script"], ids=["no-script", "script"])
def test_a_malformed_answer_fails_the_post_step(tmp_path, base):
    repo = merge_repo(tmp_path, script("base") if base else None, script("pr"))
    malformed = json.dumps({"malformed": "Claude's answer was withheld: findings is not a list"})

    done = run_post_step(repo, tmp_path, findings=malformed)

    assert done.returncode == 1
    assert "::error::Claude's answer didn't fit the schema" in done.stdout
    assert "::warning::" not in done.stdout and "copy with" not in done.stdout


def test_the_post_step_tells_a_malformed_answer_by_the_answer_checks_placeholder(tmp_path):
    # The step matches the placeholder's text, so the check's json.dumps must still write it that way.
    _, outputs, _ = check(tmp_path, {"summary": "s", "findings": "none"}, [SECRET])
    assert outputs["findings"].startswith('{"malformed": ')


def test_a_checkout_that_isnt_a_merge_commit_fails(tmp_path):
    repo = tmp_path / "repo"
    repo.mkdir()
    git(repo, "init", "-q", "-b", "main")
    commit_files(repo, script("base"), "base")
    commit_files(repo, script("pr"), "pr")

    done = run_post_step(repo, tmp_path)

    assert done.returncode == 1
    assert "::error::The checkout isn't the PR's merge commit" in done.stdout
    assert "copy with" not in done.stdout
