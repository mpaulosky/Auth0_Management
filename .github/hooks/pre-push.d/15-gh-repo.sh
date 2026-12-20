#!/usr/bin/env bash
# The check CI's gh-repo job runs ("GitHub commands told their repository"): every gh command in the tree's scripts and
# skills is told its repository (#401). Done as that job does it:
# - The tree is judged by the base's copy of .github/scripts/check_gh_repo.cs, never the branch's, so a branch can't
#   weaken the check that judges it. Here the base is origin/main, which the hook fetches before the steps and which the
#   branch isn't behind. This step fetches nothing.
# - Only an origin/main that git can read and that has no checker has nothing to check against: the step skips (exit 78)
#   and says so. An origin/main that is missing, isn't a commit, or whose tree, checker or global.json git can't read
#   fails the step.
# - The checker is built alone in a new folder under PREPUSH_OUT, outside the repo (the step fails when PREPUSH_OUT is
#   inside it): the script, origin/main's global.json to pin its SDK, and empty Directory.* files that stop MSBuild
#   looking further up. The build's data and package folders are in that folder too, so nothing of the build is left
#   when the hook removes PREPUSH_OUT, and nothing is cached from one push to the next.
# - It runs as a dll from that folder, not the repo: .NET looks for a bare program name in the working folder before
#   PATH, so run from the repo, a ./shfmt the branch holds would run in place of the one on PATH.
# The checker reads shell through shfmt's syntax tree, so it needs shfmt v3.14 or a later v3; it checks the release
# itself and says so. It reads the files on disk under the repo's root, ignored ones too, where CI reads a checkout.
#
# Exit 0 when the checker passes, 78 when origin/main has no checker, and 1 for anything else: an untold gh command (the
# checker's own lines and hint are shown), a checker that couldn't check (its exit code is named), one that didn't
# build, a missing shfmt or dotnet, an origin/main that can't be read, or a PREPUSH_OUT that isn't a folder outside the repo.
set -uo pipefail
# shellcheck source=SCRIPTDIR/lib.sh
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

checker=.github/scripts/check_gh_repo.cs

need_out
base="$(git rev-parse --verify --quiet 'refs/remotes/origin/main^{commit}' 2> /dev/null)" \
  || step_fail "Can't read origin/main's commit, so its rules can't be checked. Fetch it (git fetch origin main), then push again."
listed="$(git ls-tree --name-only "$base" -- "$checker")" \
  || step_fail "Can't read the tree of origin/main's commit $base, so its rules can't be checked."
[[ "$listed" == "$checker" ]] || step_skip "origin/main ($base) has no $checker: nothing to check against."

need_tool shfmt "Install shfmt v3.14 or a later v3, which $checker needs (CI pins v3.14.1): https://github.com/mvdan/sh/releases"
need_dotnet

root="$(pwd -P)" || step_fail "Can't read the repo's folder."
out="$(cd -P -- "$PREPUSH_OUT" && pwd -P)" || step_fail "Can't enter PREPUSH_OUT ($PREPUSH_OUT)."
[[ "$out/" != "$root/"* ]] \
  || step_fail "PREPUSH_OUT ($out) is inside the repo ($root), so origin/main's checker would build among the branch's files. Run the steps through .github/hooks/pre-push, with TMPDIR outside the repo."
work="$(mktemp -d "$out/gh-repo.XXXXXX")" || step_fail "Can't make a folder in PREPUSH_OUT ($out)."
mkdir "$work/data" || step_fail "Can't make $work/data."

git show "$base:$checker" > "$work/check_gh_repo.cs" || step_fail "Can't read origin/main's $checker at $base."
git show "$base:global.json" > "$work/global.json" \
  || step_fail "origin/main has $checker but no global.json git can read at $base to pin its SDK, so it can't be built."
for file in Directory.Build.props Directory.Build.targets Directory.Packages.props; do
  printf '<Project />\n' > "$work/$file" || step_fail "Can't write $work/$file."
done

if ! (cd "$work" && MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 XDG_DATA_HOME="$work/data" NUGET_PACKAGES="$work/nuget" \
  dotnet build check_gh_repo.cs -o "$work/out" -p:UseSharedCompilation=false > "$work/build.log" 2>&1); then
  cat "$work/build.log"
  step_fail "origin/main's $checker at $base didn't build (shown above), so its rules can't be checked."
fi

status=0
(cd "$work" && dotnet "$work/out/check_gh_repo.dll" --repo "$root") || status=$?
case "$status" in
  0) echo "✅ Every gh command is told its repository, by origin/main's $checker at $base." ;;
  1) step_fail "A gh command isn't told its repository (shown above): CI's gh-repo job would fail this tree." ;;
  *) step_fail "origin/main's $checker couldn't check the tree (exit $status; what it said is above)." ;;
esac
