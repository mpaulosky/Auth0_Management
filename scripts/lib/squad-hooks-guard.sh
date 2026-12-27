# shellcheck shell=bash
# The check that no Squad hook can run (#316; design revision 3, §3.2). Sourced, not run: it sets no shell options.
#
#   squad_hook_markers  scans the hooks directory git runs, and <common-dir>/hooks, for Squad's marker. The six tracked
#                       hooks in .github/hooks call this: git is already running one of them, so the directory is right.
#   hooks_problem       also checks that the directory git runs is <top>/.github/hooks. squad-state-sync.sh calls this,
#                       and scripts/squad-state-cutover.mjs has a Node port of it (hooksProblem) that the same suite,
#                       scripts/tests/squad-hooks-guard.test.sh, holds to the same cases.
#
# Both print one line per problem, never stopping at the first, so a caller that drops one kind of line never hides
# another, and return 1 when they printed anything. They fail closed: git or a read failing is a problem too.
#
# Why <common-dir>/hooks as well: Squad's installer writes into core.hooksPath, else $GIT_DIR/hooks. Hooks there are
# dormant while core.hooksPath is .github/hooks, and live the moment it's unset, which is how every fresh clone starts.
#
# Why bash reads the files, and not git grep --no-index or grep -R: git runs a hook that is a symlink through the link,
# and Squad's installer writes through one, but git grep reads the link's text (S3), and BSD grep -R follows no links by
# default. Here [[ -f ]] and [[ -d ]] follow links, and $(<file) reads what git would run. Anything that isn't a file or
# a directory this can read (a dangling link, a FIFO, a link loop past the depth cap) is a problem, not a skip.

# Two parts (A1): Squad's own force strip matches the marker at the start of a line, so none of our files may hold it
# there, and the check never matches its own source.
SQUAD_MARK='# --- squad-'"sync-hook ---"

# _squad_hooks_walk <dir> <depth>: prints "+<path>" for each file under <dir> that holds the marker and "?<path>" for
# each entry it can't read. Run in a subshell: it changes nothing, but keeps its recursion out of the caller's way.
_squad_hooks_walk() {
  local dir="$1" depth="$2" f content
  # Globbing as bash starts it: a caller's SHELLOPTS=noglob would keep the patterns literal, so every entry would be
  # skipped and the directory would look clean. The walk runs in a subshell, so this changes nothing outside it.
  set +f
  shopt -u nullglob failglob
  for f in "$dir"/* "$dir"/.[!.]* "$dir"/..?*; do
    # A pattern that matched nothing stays as the literal pattern, which names no entry.
    [[ -e $f || -L $f ]] || continue
    if [[ -d $f ]]; then
      if ((depth >= 8)) || [[ ! -r $f || ! -x $f ]]; then
        echo "?$f"
      else
        _squad_hooks_walk "$f" $((depth + 1))
      fi
    elif [[ -f $f && -r $f ]] && { content="$(< "$f")"; } 2> /dev/null; then
      # $(<) drops NUL bytes (and says so on stderr), so binary files are read as text.
      [[ $content != *"$SQUAD_MARK"* ]] || echo "+$f"
    else
      echo "?$f"
    fi
  done
}

squad_hook_markers() {
  local used common d out line found unread bad=0 dirs=()
  used="$(git rev-parse --path-format=absolute --git-path hooks 2> /dev/null)" && [[ -n $used ]] || {
    echo "git can't resolve the hooks directory it runs (this takes git 2.31 or later: rev-parse --path-format=absolute)"
    return 1
  }
  common="$(git rev-parse --path-format=absolute --git-common-dir 2> /dev/null)" && [[ -n $common ]] || {
    echo "git can't resolve the common git directory (this takes git 2.31 or later: rev-parse --path-format=absolute)"
    return 1
  }
  common+=/hooks
  dirs=("$used")
  # A5: with core.hooksPath unset they are the same directory; scan it once.
  [[ $used -ef $common ]] || dirs+=("$common")
  for d in "${dirs[@]}"; do
    # Nothing there, nothing for git to run.
    [[ -e $d || -L $d ]] || continue
    # From inside, so the names printed are the hooks' own.
    if [[ -d $d && -r $d && -x $d ]]; then
      out="$(cd "$d" && _squad_hooks_walk . 0)" || out="?."
    else
      out="?."
    fi
    found=() unread=()
    while IFS= read -r line; do
      case $line in
        +*) line="${line#+}" && found+=("${line#./}") ;;
        \?*) line="${line#\?}" && unread+=("${line#./}") ;;
      esac
    done <<< "$out"
    if ((${#unread[@]})); then
      echo "the hook marker check couldn't read everything in $d (${unread[*]}): fix the permissions or the links there"
      bad=1
    fi
    if ((${#found[@]})); then
      echo "Squad sync hook found in $d: ${found[*]} (remove it: it runs squad sync)"
      bad=1
    fi
  done
  return "$bad"
}

hooks_problem() {
  local top used want bad=0
  top="$(git rev-parse --show-toplevel 2> /dev/null)" && [[ -n $top ]] || {
    echo "not in a git work tree, or git is missing"
    return 1
  }
  if want="$(cd "$top/.github/hooks" 2> /dev/null && pwd -P)"; then
    used="$(git rev-parse --path-format=absolute --git-path hooks 2> /dev/null)" || used=
    # The directory git runs, not the setting's text: a trailing slash, ./ or an absolute path all pass.
    [[ -n $used && "$(cd "$used" 2> /dev/null && pwd -P)" == "$want" ]] || {
      echo "git runs hooks from ${used:-nowhere}, not .github/hooks: run git config core.hooksPath .github/hooks"
      bad=1
    }
  else
    echo "$top/.github/hooks is missing"
    bad=1
  fi
  squad_hook_markers || bad=1
  return "$bad"
}
