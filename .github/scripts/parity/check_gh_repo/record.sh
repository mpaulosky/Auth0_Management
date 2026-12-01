#!/usr/bin/env bash
# Records each check_gh_repo case's expected.* from the Python checker, as CheckGhRepoParityTests then holds the C# one to them:
#
#   git show d294677:.github/scripts/check_gh_repo.py > /tmp/check_gh_repo.py
#   bash .github/scripts/parity/check_gh_repo/record.sh /tmp/check_gh_repo.py [case...]
#
# With no case named, it records every case in this folder. Each case runs as the parity harness runs it
# (tests/Scripts.Tests.Integration/Parity/ParityRun.cs): its setup.sh in an empty run/cwd with PARITY_SCRATCH set to run/scratch,
# then the checker in run/cwd with the case's args, from an environment of PATH (python3's, shfmt's and the system's folders),
# LC_ALL=C.UTF-8, PYTHONUTF8=1, TZ=UTC and NO_COLOR=1 alone. It writes:
#
#   expected.code    the exit code
#   expected.stdout  stdout, byte for byte; python.stdout instead in a case with a diverges file, which says why the port's output
#                    differs from the Python's there on purpose (case 206: a line that would be a workflow command)
#   expected.stderr  a pattern per stderr line: the line escaped and anchored, check_gh_repo.py matched as check_gh_repo.(py|cs), and an
#                    OSError's [Errno n] text in parentheses matched as any text, since .NET words it otherwise
#   expected.calls   empty: the checker runs no gh
#
# It needs python3 3.12 (the version CI ran check_gh_repo.py with: 3.14 reads a suffix otherwise, see case 205) and shfmt v3.14 or a
# later v3 on PATH; it says which versions it recorded with.
set -euo pipefail

checker="${1:?usage: record.sh <check_gh_repo.py> [case...]}"
shift
checker="$(cd "$(dirname "$checker")" && pwd)/$(basename "$checker")"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
python="$(command -v python3)"
shfmt="$(command -v shfmt)"
search="$(dirname "$python"):$(dirname "$shfmt"):/usr/local/bin:/usr/bin:/bin"
echo "recording with $("$python" --version) and shfmt $("$shfmt" --version)" >&2

# A stderr line as an anchored extended regular expression that matches it alone.
pattern() {
	local escaped
	escaped="$(printf '%s' "$1" | sed -e 's/[][\\.^$*+?(){}|]/\\&/g')"
	escaped="${escaped//check_gh_repo\\.py/check_gh_repo\\.(py|cs)}"
	escaped="$(printf '%s' "$escaped" | sed -E 's/\\\(\\\[Errno [0-9]+\\\] [^)]*\\\)/\\(.*\\)/g')"
	if [[ -z "$escaped" ]]; then
		printf '^$\n'
	else
		printf '^%s$\n' "$escaped"
	fi
}

if (($# == 0)); then
	mapfile -t cases < <(find "$here" -mindepth 1 -maxdepth 1 -type d -name '[0-9]*' -printf '%f\n' | LC_ALL=C sort)
else
	cases=("$@")
fi

for name in "${cases[@]}"; do
	case_folder="$here/$name"
	run="$(mktemp -d)"
	mkdir "$run/cwd" "$run/scratch"
	if [[ -f "$case_folder/setup.sh" ]]; then
		(cd "$run/cwd" && PARITY_SCRATCH="$run/scratch" bash "$case_folder/setup.sh")
	fi
	args=()
	if [[ -s "$case_folder/args" ]]; then
		mapfile -t args < "$case_folder/args"
	fi
	code=0
	(cd "$run/cwd" && env -i PATH="$search" LC_ALL=C.UTF-8 PYTHONUTF8=1 TZ=UTC NO_COLOR=1 \
		"$python" -I "$checker" "${args[@]}" > "$run/stdout" 2> "$run/stderr") || code=$?
	printf '%s\n' "$code" > "$case_folder/expected.code"
	# A case with a diverges file is one where the port departs from the Python on purpose: its expected.stdout is written by hand, and
	# the Python's stdout is kept beside it as python.stdout.
	if [[ -f "$case_folder/diverges" ]]; then
		cp -- "$run/stdout" "$case_folder/python.stdout"
	else
		cp -- "$run/stdout" "$case_folder/expected.stdout"
	fi
	: > "$case_folder/expected.calls"
	: > "$case_folder/expected.stderr"
	while IFS= read -r line || [[ -n "$line" ]]; do
		pattern "$line" >> "$case_folder/expected.stderr"
	done < "$run/stderr"
	mkdir -p "$case_folder/gh"
	[[ -n "$(ls -A "$case_folder/gh")" ]] || : > "$case_folder/gh/.gitkeep"
	if [[ -n "$(ls -A "$run/cwd")" ]]; then
		echo "$name: the checker left files in its folder" >&2
		exit 1
	fi
	rm -rf -- "$run"
	echo "$name: exit $code" >&2
done
