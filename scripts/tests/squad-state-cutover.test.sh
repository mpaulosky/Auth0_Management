#!/usr/bin/env bash
# Tests for scripts/squad-state-cutover.mjs, the one-off move of the working-tree state onto squad-state (#316; design
# revision 3, §5; ADR 0019).
#
# Each case runs a copy of the script against a fresh clone (W) with a bare origin (O), and a fixture Squad CLI first
# on PATH. The fixture is a package laid out as pnpm and npm lay out the real one, with a fake migrate-backend.js that
# does what 2.0.0's does (an orphan branch, then the state files lifted onto it and removed from the working tree).
# FAKE_LIFT makes the fake misbehave in one way, so a case can reach a post-check a faithful lift never trips. The copy
# is the script with its PINS block swapped for the fixture's version and hashes, the same way a mutant is made: the
# script has no test-only flag.
#
# The mutants each case is there to kill are named beside it (N1, N5, M-*: design §5 and River's review 3). The pnpm
# shim case is A7's, and the PATH case is M-plugin-skip's.
#
# What a case plants (a home path, a token) is built from parts here, so this file never holds one.
# Usage: scripts/tests/squad-state-cutover.test.sh
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
SCRIPT="$ROOT/scripts/squad-state-cutover.mjs"

PASSED=0
FAILED=0

# Two checked steps, and the trap only after both (#105): a failed mktemp -d or cd stops the suite before it writes anywhere.
tmp="$(mktemp -d)" || {
  echo "::error::could not make a scratch directory"
  exit 1
}
WORK="$(cd -P -- "$tmp" && pwd -P)" || {
  echo "::error::could not enter the scratch directory $tmp"
  rm -rf "$tmp"
  exit 1
}
trap 'rm -rf "$WORK"' EXIT

export HOME="$WORK" GIT_CONFIG_NOSYSTEM=1 GIT_CONFIG_GLOBAL="$WORK/gitconfig" GIT_CEILING_DIRECTORIES="$WORK"
printf '[init]\n\tdefaultBranch = main\n[advice]\n\tdetachedHead = false\n' > "$GIT_CONFIG_GLOBAL"
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_PREFIX GIT_COMMON_DIR SQUAD_CLI FAKE_LIFT FAKE_VERSION FAKE_TOUCH \
  NODE_OPTIONS NODE_PATH
NOREPLY='1+k@users.noreply.github.com'
export GIT_AUTHOR_NAME=k GIT_COMMITTER_NAME=k GIT_AUTHOR_EMAIL="$NOREPLY" GIT_COMMITTER_EMAIL="$NOREPLY"
mkdir -p "$WORK/tmp"
export TMPDIR="$WORK/tmp"

HOME_PLANT="see /home""/alice/notes"
TOKEN_PLANT="ghp_$(printf 'a%.0s' {1..36})"
MARK='# --- squad-'"sync-hook ---"

# PATH without any squad on it, so the fixture's is the only one a case sees. A squad can share a directory with git or
# node (/usr/bin, pnpm's bin), so BASE_PATH is one directory linking every command on PATH but squad, the first of
# each name winning as it would on PATH.
BASE_PATH="$WORK/base-bin"
mkdir -p "$BASE_PATH"
IFS=: read -r -a path_dirs <<< "$PATH"
for d in "${path_dirs[@]}"; do
  [[ -n $d && -d $d ]] || continue
  for f in "$d"/*; do
    name="${f##*/}"
    [[ $name != squad && -x $f && ! -d $f && ! -e "$BASE_PATH/$name" ]] || continue
    ln -s "$f" "$BASE_PATH/$name"
  done
done

pass() {
  PASSED=$((PASSED + 1))
  echo "ok   - $1"
}

fail() {
  FAILED=$((FAILED + 1))
  echo "FAIL - $1"
  shift
  local line
  for line in "$@"; do echo "       | $line"; done
}

# ── The fixture CLI ──────────────────────────────────────────────────────────

# make_cli <dir> <kind>: a fixture squad-cli 2.0.0 and squad-sdk in <dir>/store, and <dir>/bin/squad of <kind>:
# pnpm (a shell shim with # cmd-shim-target=), link (npm's symlink) or shebang (a node script inside the package).
# Sets CLI_BIN (the directory to put on PATH) and PKG.
make_cli() {
  local dir="$1" kind="$2" sdk
  PKG="$dir/store/node_modules/@bradygaster/squad-cli"
  sdk="$dir/store/node_modules/@bradygaster/squad-sdk"
  mkdir -p "$PKG/dist/cli/commands" "$sdk/dist" "$dir/bin"
  printf '{ "name": "@bradygaster/squad-cli", "version": "2.0.0", "type": "module" }\n' > "$PKG/package.json"
  printf '{ "name": "@bradygaster/squad-sdk", "version": "2.0.0", "type": "module" }\n' > "$sdk/package.json"
  printf 'export const backend = "fixture";\n' > "$sdk/dist/state-backend.js"
  printf 'export function installGitHooks() {}\n' > "$PKG/dist/cli/commands/install-hooks.js"
  cat > "$PKG/dist/cli-entry.js" << 'EOF'
#!/usr/bin/env node
import fs from 'node:fs';
// FAKE_TOUCH: a state file that changes while the cutover runs the entry's --version, after the pre-scan.
if (process.env.FAKE_TOUCH) fs.appendFileSync(process.env.FAKE_TOUCH, 'changed after the pre-scan\n');
if (process.argv.includes('--version')) console.log(process.env.FAKE_VERSION || '2.0.0');
EOF
  cp "$WORK/fake-migrate-backend.js" "$PKG/dist/cli/commands/migrate-backend.js"
  case $kind in
    pnpm)
      cat > "$dir/bin/squad" << EOF
#!/bin/sh
basedir=\$(dirname "\$0")
if [ -x "\$basedir/node" ]; then
  exec "\$basedir/node"  "\$basedir/../store/node_modules/@bradygaster/squad-cli/dist/cli-entry.js" "\$@"
else
  exec node  "\$basedir/../store/node_modules/@bradygaster/squad-cli/dist/cli-entry.js" "\$@"
fi
# cmd-shim-target=$PKG/dist/cli-entry.js
EOF
      chmod +x "$dir/bin/squad"
      CLI_BIN="$dir/bin"
      ;;
    link)
      chmod +x "$PKG/dist/cli-entry.js"
      ln -s "$PKG/dist/cli-entry.js" "$dir/bin/squad"
      CLI_BIN="$dir/bin"
      ;;
    shebang)
      mkdir -p "$PKG/bin"
      cp "$PKG/dist/cli-entry.js" "$PKG/bin/squad"
      chmod +x "$PKG/bin/squad"
      CLI_BIN="$PKG/bin"
      ;;
  esac
}

# The fake lift: 2.0.0's ensureOrphanBranch and liftInitMutableStateOntoOrphan in small, with FAKE_LIFT's faults.
cat > "$WORK/fake-migrate-backend.js" << 'EOF'
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
const knob = process.env.FAKE_LIFT ?? '';
if (knob === 'rehash') fs.appendFileSync(new URL('./install-hooks.js', import.meta.url), '// changed on import\n');
const git = (dest, args, input, env) =>
  execFileSync('git', args, { cwd: dest, encoding: 'utf8', input, env: { ...process.env, ...env } }).trim();
export function ensureOrphanBranch(dest) {
  if (knob === 'nobranch') return false;
  const blob = git(dest, ['hash-object', '-w', '--stdin'], '# Squad State\n');
  const tree = git(dest, ['mktree'], `100644 blob ${blob}\tREADME.md\n`);
  const c = git(dest, ['commit-tree', tree, '-m', 'init: squad-state orphan branch']);
  git(dest, ['update-ref', 'refs/heads/squad-state', c, '0'.repeat(40)]);
  // G4: two failures after the ref is made, so a squad-state branch is left behind for the next run to refuse.
  if (knob === 'branch-throw') throw new Error('fixture: ensureOrphanBranch threw after it made the branch');
  if (knob === 'branch-false') return false;
  return true;
}
export function liftInitMutableStateOntoOrphan(dest) {
  const sq = path.join(dest, '.squad');
  const files = [];
  if (fs.existsSync(path.join(sq, 'decisions.md'))) files.push('decisions.md');
  for (const a of fs.existsSync(path.join(sq, 'agents')) ? fs.readdirSync(path.join(sq, 'agents')) : []) {
    if (fs.existsSync(path.join(sq, 'agents', a, 'history.md'))) files.push(`agents/${a}/history.md`);
  }
  const walk = (rel) => {
    if (!fs.existsSync(path.join(sq, rel))) return;
    for (const e of fs.readdirSync(path.join(sq, rel), { withFileTypes: true })) {
      if (e.isDirectory()) walk(`${rel}/${e.name}`); else files.push(`${rel}/${e.name}`);
    }
  };
  walk('memory');
  walk('decisions/inbox');
  const env = { GIT_INDEX_FILE: path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'fake-lift-')), 'index') };
  if (knob === 'identity') Object.assign(env, { GIT_AUTHOR_EMAIL: 'k@corp' + '.io' });
  const parent = git(dest, ['rev-parse', 'refs/heads/squad-state']);
  git(dest, ['read-tree', parent], undefined, env);
  files.forEach((f, i) => {
    let content = fs.readFileSync(path.join(sq, f));
    const taken = content;
    if ((knob === 'content' || knob === 'content-replaced') && i === 0) content = Buffer.concat([content, Buffer.from('x')]);
    const blob = git(dest, ['hash-object', '-w', '--stdin'], content, env);
    // S2: a replace ref that shows the changed blob as the one the lift should have written. A read that honours
    // replace refs sees the right content; the push would send the changed blob.
    if (knob === 'content-replaced' && i === 0) {
      git(dest, ['replace', blob, git(dest, ['hash-object', '-w', '--stdin'], taken, env)]);
    }
    git(dest, ['update-index', '--add', '--cacheinfo', `100644,${blob},${f}`], undefined, env);
  });
  const tree = git(dest, ['write-tree'], undefined, env);
  const c = git(dest, ['commit-tree', tree, '-p', parent, '-m', 'migrate: import working-tree state'], undefined, env);
  git(dest, ['update-ref', 'refs/heads/squad-state', c, parent]);
  for (const f of files) fs.unlinkSync(path.join(sq, f));
  // Any throw after the ref has moved. 2.0.0 itself catches its per-file "Source changed after import" and returns a
  // shorter list (the 'short' knob); a throw here stands for a failure in a later step.
  if (knob === 'throw') throw new Error('Source changed after import: fixture');
  // The content the lift took, back in place: the backup holds it, so nothing is lost.
  if (knob === 'throw-putback') {
    fs.writeFileSync(path.join(sq, 'decisions.md'), execFileSync('git', ['cat-file', 'blob', `${c}:decisions.md`], { cwd: dest }));
    throw new Error('Source changed after import: fixture');
  }
  if (knob === 'throw-rewrite') {
    fs.writeFileSync(path.join(sq, 'decisions.md'), 'written after the lift\n');
    throw new Error('Source changed after import: fixture');
  }
  // A tracked state file written again after the lift took it.
  if (knob === 'rewrite') fs.writeFileSync(path.join(sq, 'decisions.md'), 'written after the lift\n');
  if (knob === 'short') files.pop();
  if (knob === 'hook') fs.writeFileSync(path.join(dest, '.github/hooks/extra'), '#!/bin/sh\n');
  if (knob === 'gitignore') fs.appendFileSync(path.join(dest, '.gitignore'), '.squad/\n');
  if (knob === 'config') fs.writeFileSync(path.join(sq, 'config.json'), '{ "version": 1, "stateBackend": "orphan" }\n');
  // What the snapshot holds besides content: a file's mode, that it is a file and not a link, a link's target text,
  // and that it is a file and not a FIFO. Each knob changes that one thing and leaves the content a reader sees.
  const hook = path.join(dest, '.github/hooks/pre-push');
  if (knob === 'mode-only') fs.chmodSync(hook, 0o700);
  if (knob === 'relink') {
    fs.renameSync(hook, path.join(dest, '.git/pre-push.moved'));
    fs.symlinkSync(path.join(dest, '.git/pre-push.moved'), hook);
  }
  if (knob === 'retarget') {
    fs.copyFileSync(hook, path.join(dest, '.git/pre-push.copy'));
    fs.chmodSync(path.join(dest, '.git/pre-push.copy'), 0o755);
    fs.unlinkSync(path.join(dest, '.github/hooks/alias'));
    fs.symlinkSync(path.join(dest, '.git/pre-push.copy'), path.join(dest, '.github/hooks/alias'));
  }
  if (knob === 'fifo') {
    fs.unlinkSync(hook);
    execFileSync('mkfifo', [hook]);
  }
  // An inbox entry written while the lift ran (an agent ignoring the freeze): the lift never saw it.
  if (knob === 'straggler') fs.writeFileSync(path.join(sq, 'decisions/inbox/late.md'), 'late\n');
  // The same, holding a file nobody can read, so copying it to the backup fails.
  if (knob === 'straggler-locked') {
    fs.mkdirSync(path.join(sq, 'decisions/inbox/late'));
    fs.writeFileSync(path.join(sq, 'decisions/inbox/late/entry.md'), 'late\n', { mode: 0o000 });
  }
  // Index-only changes: the work tree stays as it was, so only the index against HEAD shows them.
  if (knob === 'index-modify') {
    const other = git(dest, ['hash-object', '-w', '--stdin'], '.squad/\n');
    git(dest, ['update-index', '--cacheinfo', `100644,${other},.gitignore`]);
  }
  if (knob === 'index-remove') git(dest, ['update-index', '--force-remove', '.squad/config.json']);
  // A lifted file's parent directory turned into a file, so a stat under it fails with ENOTDIR, not ENOENT.
  if (knob === 'parent-file') {
    fs.rmSync(path.join(sq, 'memory'), { recursive: true });
    fs.writeFileSync(path.join(sq, 'memory'), 'not a directory\n');
  }
  if (knob === 'marker') fs.writeFileSync(path.join(dest, '.git/hooks/post-commit'), `#!/bin/sh\n${'# --- squad-' + 'sync-hook ---'}\n`);
  // Another git process holds the index lock when the lift returns: every post-check reads, and only the restore after
  // them needs the lock.
  if (knob === 'index-lock') fs.writeFileSync(path.join(dest, '.git/index.lock'), '');
  return files;
}
EOF

# The copy under test: the script with the fixture's pins, beside the sync script, the guard library and the pins file
# it reads its patterns from. copy_cutover <dir> [<sed program for the pins file>]. Sets CUTOVER.
make_cli "$WORK/pinsource" pnpm
sha() { sha256sum "$1" | cut -d' ' -f1; }
FIXTURE_PINS="export const PINS = {
  version: '2.0.0',
  cli: {
    'dist/cli/commands/migrate-backend.js': '$(sha "$PKG/dist/cli/commands/migrate-backend.js")',
    'dist/cli/commands/install-hooks.js': '$(sha "$PKG/dist/cli/commands/install-hooks.js")',
  },
  sdk: { 'dist/state-backend.js': '$(sha "$WORK/pinsource/store/node_modules/@bradygaster/squad-sdk/dist/state-backend.js")' },
};"
copy_cutover() {
  local dir="$1"
  mkdir -p "$dir/scripts/lib" "$dir/.github/ci/tests"
  # shellcheck disable=SC2016 # the JavaScript is meant literally
  FIXTURE_PINS="$FIXTURE_PINS" node -e '
    const fs = require("fs");
    const [src, dst] = process.argv.slice(1);
    const text = fs.readFileSync(src, "utf8");
    const out = text.replace(/^\/\/ PINS: begin\n[\s\S]*?\n\/\/ PINS: end$/m, `// PINS: begin\n${process.env.FIXTURE_PINS}\n// PINS: end`);
    if (out === text) { console.error("no PINS block in " + src); process.exit(1); }
    fs.writeFileSync(dst, out);
  ' "$SCRIPT" "$dir/scripts/squad-state-cutover.mjs" || return 1
  cp "$ROOT/scripts/squad-state-sync.sh" "$dir/scripts/"
  cp "$ROOT/scripts/lib/squad-hooks-guard.sh" "$dir/scripts/lib/"
  sed "${2:-}" "$ROOT/.github/ci/tests/config-pins.test.sh" > "$dir/.github/ci/tests/config-pins.test.sh"
  CUTOVER="$dir/scripts/squad-state-cutover.mjs"
}
if [[ -f $SCRIPT ]] && copy_cutover "$WORK/copy"; then
  PINNED="$CUTOVER"
else
  PINNED="$WORK/copy/scripts/squad-state-cutover.mjs"
fi

# ── The repository fixture ───────────────────────────────────────────────────

# fresh <name> [<cli kind>]: a clone W of a bare origin O, on main, with .github/hooks as core.hooksPath, tracked
# state (decisions.md, a history, a memory file) and a gitignored inbox file; and a fixture CLI (default pnpm).
N=0
fresh() {
  N=$((N + 1))
  D="$WORK/$N-$1" W="$WORK/$N-$1/w" O="$WORK/$N-$1/o.git"
  git init -q --bare "$O"
  git init -q "$W"
  mkdir -p "$W/.github/hooks" "$W/.squad/agents/zoe" "$W/.squad/memory" "$W/.squad/decisions/inbox"
  printf '#!/bin/sh\nexit 0\n' > "$W/.github/hooks/pre-push"
  chmod +x "$W/.github/hooks/pre-push"
  printf '.squad/decisions/inbox/\n' > "$W/.gitignore"
  printf '{ "version": 1 }\n' > "$W/.squad/config.json"
  printf '# Decisions\n\nclean\n' > "$W/.squad/decisions.md"
  printf '# Zoe\n\nclean\n' > "$W/.squad/agents/zoe/history.md"
  printf 'a memory\n' > "$W/.squad/memory/a.md"
  git -C "$W" add -A
  git -C "$W" -c core.hooksPath=/dev/null commit -qm init
  printf 'an inbox entry\n' > "$W/.squad/decisions/inbox/zoe-x.md"
  git -C "$W" remote add origin "$O"
  git -C "$W" -c core.hooksPath=/dev/null push -q origin main
  git -C "$W" config core.hooksPath .github/hooks
  make_cli "$D/cli" "${2:-pnpm}"
  RUN_PATH="$CLI_BIN:$BASE_PATH"
  CUTOVER="$PINNED"
}

# cutover: runs the copy from W (or RUN_DIR). Sets OUT and STATUS. CUTOVER_ENV holds NAME=value pairs for the cutover's
# environment alone, so the checks a case makes afterwards run without them.
CUTOVER_ENV=()
# With CUTOVER_DEADLINE set (seconds), the run is given that long and then killed: STATUS is 124 and OUT says so. A
# case whose regression is a run that never ends (a FIFO opened for reading) then fails by name, where the suite would
# hang until the CI job's limit. The wait is a poll, since macOS has no timeout(1).
CUTOVER_DEADLINE=
cutover() {
  if [[ -z $CUTOVER_DEADLINE ]]; then
    OUT="$(cd "${RUN_DIR:-$W}" && PATH="$RUN_PATH" env "${CUTOVER_ENV[@]}" node "$CUTOVER" 2>&1)"
    STATUS=$?
    return
  fi
  local pid ticks=$((CUTOVER_DEADLINE * 10))
  (cd "${RUN_DIR:-$W}" && PATH="$RUN_PATH" exec env "${CUTOVER_ENV[@]}" node "$CUTOVER" > "$WORK/cutover.out" 2>&1) &
  pid=$!
  while ((ticks > 0)) && kill -0 "$pid" 2> /dev/null; do
    sleep 0.1
    ticks=$((ticks - 1))
  done
  if kill -0 "$pid" 2> /dev/null; then
    kill -9 "$pid" 2> /dev/null
    wait "$pid" 2> /dev/null
    STATUS=124
    OUT="$(cat "$WORK/cutover.out")
the cutover was still running after ${CUTOVER_DEADLINE}s and was killed"
    return
  fi
  wait "$pid"
  STATUS=$?
  OUT="$(cat "$WORK/cutover.out")"
}

local_branch() { git -C "$W" rev-parse -q --verify refs/heads/squad-state; }

# refused <label> <text>: the run fails, says <text>, and changed nothing: no squad-state, the state files in place.
# It refused before Squad's code ran, so there is nothing to undo, and it prints no undo: a person told to run
# git update-ref -d or git restore .squad after a refusal that changed nothing would discard their uncommitted state.
refused() {
  local label="$1" text="$2"
  cutover
  local problems=()
  [[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
  [[ $OUT == *"$text"* ]] || problems+=("output lacks: $text")
  [[ $OUT != *"update-ref"* && $OUT != *"To undo the lift"* && $OUT != *"git restore"* ]] \
    || problems+=("prints an undo, though nothing was changed")
  [[ -z "$(local_branch)" || -n ${KEEP_BRANCH:-} ]] || problems+=("a squad-state branch was made")
  [[ -f "$W/.squad/decisions.md" && -f "$W/.squad/decisions/inbox/zoe-x.md" ]] || problems+=("state files were moved")
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
}

# undone <label> <text>: a post-check fails after the lift: the run fails, says <text>, prints how to undo it, and
# pushes nothing.
undone() {
  local label="$1" text="$2"
  cutover
  local problems=()
  [[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
  [[ $OUT == *"$text"* ]] || problems+=("output lacks: $text")
  # The update-ref names the commit it expects, so it deletes that commit's branch and no other: a bare
  # `git update-ref -d refs/heads/squad-state` would delete whatever the ref is when the person runs it.
  [[ $OUT =~ "git update-ref -d refs/heads/squad-state "[0-9a-f]{40}($'\n'|$) && $OUT == *"git restore .squad"* ]] \
    || problems+=("no undo commands, or an update-ref -d without the commit it expects")
  [[ -z "$(git -C "$O" rev-parse -q --verify refs/heads/squad-state)" ]] || problems+=("squad-state reached origin")
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
}

# done_ok <label>: the run succeeds, squad-state holds every state file with its content, main's tree is clean, the
# inbox entry is gone from the work tree and kept in the backup, and nothing was pushed.
done_ok() {
  local label="$1" f problems=() backup
  local -A want=(
    ["decisions.md"]="$(cat "$W/.squad/decisions.md")"
    ["agents/zoe/history.md"]="$(cat "$W/.squad/agents/zoe/history.md")"
    ["memory/a.md"]="$(cat "$W/.squad/memory/a.md")"
    ["decisions/inbox/zoe-x.md"]="$(cat "$W/.squad/decisions/inbox/zoe-x.md")"
  )
  cutover
  [[ $STATUS -eq 0 ]] || problems+=("exit $STATUS")
  for f in "${!want[@]}"; do
    [[ "$(git -C "$W" cat-file blob "squad-state:$f" 2> /dev/null)" == "${want[$f]}" ]] \
      || problems+=("squad-state:$f isn't the work tree's")
  done
  [[ -z "$(git -C "$W" status --porcelain)" ]] || problems+=("main isn't clean: $(git -C "$W" status --porcelain)")
  [[ ! -e "$W/.squad/decisions/inbox/zoe-x.md" ]] || problems+=("the inbox entry is still in the work tree")
  backup="$(find "$TMPDIR" -maxdepth 1 -name 'squad-state-backup-*' -newer "$W/.git/HEAD" | head -1)"
  [[ -n $backup && "$(stat -c %a "$backup")" == 700 ]] || problems+=("no mode-700 backup in $TMPDIR")
  [[ -n $backup ]] && [[ -n "$(find "$backup" -name zoe-x.md)" ]] || problems+=("the inbox entry isn't in the backup")
  [[ -z "$(git -C "$O" rev-parse -q --verify refs/heads/squad-state)" ]] || problems+=("squad-state reached origin")
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
}

# ── The happy paths, one per kind of squad on PATH (N5) ─────────────────────

fresh pnpm pnpm
done_ok "a pnpm shim with # cmd-shim-target= resolves, and the lift completes"
if [[ $OUT == *"$D/cli/store/node_modules/@bradygaster/squad-cli"* ]]; then
  pass "... and it pinned the fixture package"
else
  fail "... and it pinned the fixture package" "output: $OUT"
fi

fresh link link
done_ok "an npm-style symlink resolves, and the lift completes"

fresh shebang shebang
done_ok "a node script inside the package resolves, and the lift completes"

fresh plugin-first # M-plugin-skip
mkdir -p "$D/plugin/bin" "$D/plugin/scripts"
printf '#!/usr/bin/env node\nconsole.log("9.9.9")\n' > "$D/plugin/bin/squad"
chmod +x "$D/plugin/bin/squad"
: > "$D/plugin/scripts/squad.mjs"
RUN_PATH="$D/plugin/bin:$RUN_PATH"
done_ok "the plugin's own bin/squad first on PATH is skipped (M-plugin-skip)"

fresh not-executable
mkdir -p "$D/noexec"
printf '#!/usr/bin/env node\n' > "$D/noexec/squad"
RUN_PATH="$D/noexec:$RUN_PATH"
done_ok "a squad on PATH that isn't executable is skipped"

# ── N5: which CLI, which file, which package ─────────────────────────────────

fresh squad-cli-env
SQUAD_CLI="$PKG/dist/cli-entry.js" refused "SQUAD_CLI set refuses: the plugin would run that CLI" "SQUAD_CLI"
fresh local-copy # M-local-copy
mkdir -p "$W/node_modules/@bradygaster/squad-cli"
refused "a project-local node_modules CLI refuses (M-local-copy)" "node_modules"
fresh no-squad
RUN_PATH="$BASE_PATH"
refused "no squad on PATH refuses" "no squad"
fresh shim-gone
rm "$PKG/dist/cli-entry.js"
refused "a shim whose target is gone refuses" "cmd-shim-target"
fresh shim-exec # A7
sed -i 's|/store/node_modules/@bradygaster/squad-cli/dist/cli-entry.js" "\$@"|/elsewhere/cli-entry.js" "$@"|' "$D/cli/bin/squad"
refused "a shim whose exec line runs another file than its cmd-shim-target refuses (A7)" "exec"
fresh neither
printf '#!/bin/sh\necho 2.0.0\n' > "$D/cli/bin/squad"
refused "a squad that's no link, pnpm shim or node script refuses" "neither"
fresh no-package
mkdir -p "$D/loose"
printf '#!/usr/bin/env node\n' > "$D/loose/squad"
chmod +x "$D/loose/squad"
RUN_PATH="$D/loose:$RUN_PATH"
refused "an entry with no squad-cli package above it refuses" "no @bradygaster/squad-cli package"
# shellcheck disable=SC2016 # sed programs, meant literally
{
  fresh shim-exec-second # A7: each exec line, not only the first
  sed -i '/exec node /s|/store/node_modules/@bradygaster/squad-cli/dist/cli-entry.js"|/elsewhere/cli-entry.js"|' \
    "$D/cli/bin/squad"
  refused "a shim whose second exec line alone runs another file refuses (A7)" "exec line runs"
  fresh shim-no-exec # A7
  sed -i '/^ *exec /d' "$D/cli/bin/squad"
  refused "a shim with a cmd-shim-target and no exec line refuses (A7)" "no exec line"
  fresh shim-two-scripts # A7
  sed -i '/exec "\$basedir\/node"/s|"\$@"|"$basedir/other.js" "$@"|' "$D/cli/bin/squad"
  refused "a shim exec line naming two scripts refuses (A7)" "exec line runs"
}

# A6: no fallthrough. The first squad on PATH is the one pinned, and it refuses; a pinned one later on PATH doesn't
# rescue it, and ~/.squad/cli.json is never read.
fresh two-squads
make_cli "$D/other" pnpm
sed -i 's/"2.0.0"/"2.0.1"/' "$D/other/store/node_modules/@bradygaster/squad-cli/package.json"
RUN_PATH="$D/other/bin:$RUN_PATH"
refused "a first squad on PATH that isn't the pinned one refuses, though a pinned one follows (A6)" "version 2.0.1"
fresh cli-json # A6
mkdir -p "$D/fake-home/.squad"
printf '{ "cliPath": "%s" }\n' "$PKG/dist/cli-entry.js" > "$D/fake-home/.squad/cli.json"
RUN_PATH="$BASE_PATH"
HOME="$D/fake-home" refused "a .squad/cli.json in HOME isn't a way to name the CLI: with no squad on PATH it refuses (A6)" \
  "no squad"

# Node's own environment can preload code into the cutover and into the --version child.
fresh node-options
NODE_OPTIONS="--no-warnings" refused "NODE_OPTIONS set refuses" "NODE_OPTIONS"
fresh node-path
NODE_PATH="$D" refused "NODE_PATH set refuses" "NODE_PATH"

# The SDK resolves as Node resolves it from migrate-backend.js, whose directory comes before the package's.
fresh sdk-nearer
sdk="$D/cli/store/node_modules/@bradygaster/squad-sdk"
mkdir -p "$PKG/dist/cli/node_modules/@bradygaster"
cp -r "$sdk" "$PKG/dist/cli/node_modules/@bradygaster/"
echo '// a nearer copy' >> "$PKG/dist/cli/node_modules/@bradygaster/squad-sdk/dist/state-backend.js"
refused "an SDK nearer to migrate-backend.js than the package's is the one checked" "state-backend.js in"

# ── N5: version and hashes ───────────────────────────────────────────────────

fresh version
sed -i 's/"2.0.0"/"2.0.1"/' "$PKG/package.json"
refused "a package.json version other than the pin refuses" "version 2.0.1"
fresh version-run # M-version-run
FAKE_VERSION=2.0.1 refused "an entry whose --version prints another version refuses (M-version-run)" "--version"
fresh hash-migrate
echo '// edited' >> "$PKG/dist/cli/commands/migrate-backend.js"
# The check before the import, not the re-hash after it, must be what refuses.
refused "a changed migrate-backend.js refuses" "migrate-backend.js in"
fresh hash-install
echo '// edited' >> "$PKG/dist/cli/commands/install-hooks.js"
refused "a changed install-hooks.js refuses" "install-hooks.js in"
fresh hash-sdk
echo '// edited' >> "$D/cli/store/node_modules/@bradygaster/squad-sdk/dist/state-backend.js"
refused "a changed SDK state-backend.js refuses" "state-backend.js in"
fresh no-sdk
rm -rf "$D/cli/store/node_modules/@bradygaster/squad-sdk"
refused "an SDK that doesn't resolve from the package refuses" "squad-sdk"
fresh rehash
FAKE_LIFT=rehash refused "a pinned file that changes while the module loads refuses before the lift" "after the import"
fresh changed-after-scan # The backup, and so the lift, must hold what the pre-scan read.
FAKE_TOUCH="$W/.squad/agents/zoe/history.md" refused "a state file that changes after the pre-scan refuses" \
  "agents/zoe/history.md changed after the pre-scan"

# ── Preconditions ────────────────────────────────────────────────────────────

fresh linked
git -C "$W" worktree add -q "$D/linked" -b other
RUN_DIR="$D/linked" refused "a linked worktree refuses: only the main checkout" "main worktree"
fresh branch
git -C "$W" checkout -q -b other
refused "a branch other than main refuses" "on main"
fresh dirty
echo changed >> "$W/.gitignore"
refused "an uncommitted change outside the state files refuses" "uncommitted"
fresh dirty-state
echo more >> "$W/.squad/decisions.md"
done_ok "an uncommitted change to a state file is what the lift takes"
# Untracked files count as uncommitted changes, each by its own name (git status --untracked-files=all): one that isn't
# a state file refuses, and a state file in a new directory is taken, where the directory's name alone would refuse.
fresh untracked-other
printf 'not state\n' > "$W/.squad/other.md"
refused "an untracked file under .squad that isn't a state file refuses" \
  "uncommitted changes outside the state files: .squad/other.md"
fresh untracked-root
printf 'not state\n' > "$W/notes.txt"
refused "an untracked file outside .squad refuses" "uncommitted changes outside the state files: notes.txt"
fresh untracked-state-dir
mkdir -p "$W/.squad/memory/new"
printf 'a new memory\n' > "$W/.squad/memory/new/b.md"
done_ok "an untracked state file in a new directory under memory/ is what the lift takes"
if [[ "$(git -C "$W" cat-file blob squad-state:memory/new/b.md 2> /dev/null)" == "a new memory" ]]; then
  pass "... and it is on squad-state"
else
  fail "... and it is on squad-state" "output: $OUT"
fi
fresh detached
git -C "$W" checkout -q --detach
refused "a detached HEAD refuses" "run it on main, not a detached HEAD"
fresh exists-local
git -C "$W" branch squad-state
KEEP_BRANCH=1 refused "a local squad-state refuses" "already exists here"
fresh exists-origin
git -C "$W" -c core.hooksPath=/dev/null push -q origin main:refs/heads/squad-state
refused "a squad-state on origin refuses" "already exists on origin"

# The cutover reads and writes the repository it is run in, whatever git variables its caller holds (a hook, an alias,
# a wrapper): the same ones the sync drops. Each case sets one for the cutover's run alone.
fresh env-git-dir
git clone -q --bare "$W" "$D/other.git"
CUTOVER_ENV=(GIT_DIR="$D/other.git")
done_ok "an inherited GIT_DIR doesn't point the cutover at another repository"
if [[ -z "$(git -C "$D/other.git" rev-parse -q --verify refs/heads/squad-state)" ]]; then
  pass "... and the other repository gets no squad-state"
else
  fail "... and the other repository gets no squad-state" "output: $OUT"
fi
fresh env-work-tree
mkdir -p "$D/elsewhere"
CUTOVER_ENV=(GIT_WORK_TREE="$D/elsewhere")
done_ok "an inherited GIT_WORK_TREE doesn't move the cutover's work tree"
fresh env-index-file
printf 'not an index\n' > "$D/index"
CUTOVER_ENV=(GIT_INDEX_FILE="$D/index")
done_ok "an inherited GIT_INDEX_FILE doesn't change the index the cutover reads"
fresh env-common-dir
git init -q --bare "$D/other.git"
CUTOVER_ENV=(GIT_COMMON_DIR="$D/other.git")
done_ok "an inherited GIT_COMMON_DIR doesn't redirect the cutover's refs"
if [[ -z "$(git -C "$D/other.git" for-each-ref)" ]]; then
  pass "... and the other repository gets no ref"
else
  fail "... and the other repository gets no ref" "refs: $(git -C "$D/other.git" for-each-ref)"
fi
fresh env-object-dir
mkdir -p "$D/empty-objects/info" "$D/empty-objects/pack"
CUTOVER_ENV=(GIT_OBJECT_DIRECTORY="$D/empty-objects")
done_ok "an inherited GIT_OBJECT_DIRECTORY doesn't redirect the cutover's objects"
if [[ -z "$(find "$D/empty-objects" -type f)" ]]; then
  pass "... and nothing is written to the other object store"
else
  fail "... and nothing is written to the other object store" "$(find "$D/empty-objects" -type f | head -3)"
fi
fresh env-shallow-file
git -C "$W" rev-parse HEAD > "$D/shallow"
git -C "$W" -c core.hooksPath=/dev/null commit -q --allow-empty -m "a second commit"
git -C "$W" -c core.hooksPath=/dev/null push -q origin main
CUTOVER_ENV=(GIT_SHALLOW_FILE="$D/shallow")
done_ok "an inherited GIT_SHALLOW_FILE changes nothing"
# A namespace reaches the remote's side of a local transport, which then shows only the refs under it: the squad-state
# on origin would go unseen.
fresh env-namespace
git -C "$W" push -q --no-verify "$O" "$(git -C "$W" rev-parse main):refs/heads/squad-state"
CUTOVER_ENV=(GIT_NAMESPACE=elsewhere)
refused "an inherited GIT_NAMESPACE doesn't hide a squad-state on origin" "already exists on origin"
fresh env-alternates
git init -q --bare "$D/alt.git"
CUTOVER_ENV=(GIT_ALTERNATE_OBJECT_DIRECTORIES="$D/alt.git/objects")
done_ok "an inherited GIT_ALTERNATE_OBJECT_DIRECTORIES changes nothing"
fresh env-prefix
CUTOVER_ENV=(GIT_PREFIX=sub/)
done_ok "an inherited GIT_PREFIX changes nothing"
CUTOVER_ENV=()
# ls-remote matches its pattern as a path tail: refs/heads/a/refs/heads/squad-state isn't origin's squad-state.
fresh tail-ref
git -C "$W" -c core.hooksPath=/dev/null push -q origin main:refs/heads/a/refs/heads/squad-state
done_ok "an origin ref that only ends in refs/heads/squad-state isn't taken for it"
fresh unreachable
git -C "$W" remote set-url origin "$D/no-such.git"
refused "an origin that can't be reached refuses" "ls-remote"
fresh hooks-off # N1
git -C "$W" config --unset core.hooksPath
refused "core.hooksPath unset refuses, before any Squad hook exists (N1)" "git runs hooks from"
fresh hooks-stale # N1
printf '#!/bin/sh\n%s\n' "$MARK" > "$W/.git/hooks/pre-push"
refused "a marker in .git/hooks while core.hooksPath is set refuses (N1)" "Squad sync hook found"
fresh hooks-installed # N1
git -C "$W" config --unset core.hooksPath
for h in pre-commit pre-push post-checkout post-commit post-merge post-rewrite; do
  printf '#!/bin/sh\n%s\nsquad sync\n' "$MARK" > "$W/.git/hooks/$h"
done
refused "a clone with the installer's fresh hooks refuses (N1)" "Squad sync hook found"

# ── Pre-scan, over the files the lift takes ─────────────────────────────────

fresh scan-home
printf '%s\n' "$HOME_PLANT" >> "$W/.squad/agents/zoe/history.md"
refused "a home path in a history refuses" "home pattern"
if [[ $OUT != *"/alice/notes"* ]]; then
  pass "... and the refusal names the file, not the text"
else
  fail "... and the refusal names the file, not the text" "output: $OUT"
fi
fresh scan-inbox
printf 'token %s\n' "$TOKEN_PLANT" >> "$W/.squad/decisions/inbox/zoe-x.md"
refused "a token in a gitignored inbox entry refuses" "token pattern"
fresh scan-nul
printf 'a\0b' > "$W/.squad/memory/a.md"
refused "a memory file with a NUL byte refuses" "NUL"
fresh scan-link
ln -s ../decisions.md "$W/.squad/memory/link.md"
refused "a symbolic link in memory/ refuses" "isn't a regular file"
fresh no-pattern
copy_cutover "$D/copy" '/^HOME_PATH_PATTERN=/d'
refused "a HOME_PATH_PATTERN that can't be read refuses" "HOME_PATH_PATTERN"
fresh bad-pattern
copy_cutover "$D/copy" "s/^HOME_PATH_PATTERN='.*'\$/HOME_PATH_PATTERN='(unclosed'/"
refused "a pattern git grep can't run refuses in the pre-scan" "pre-scan: git grep failed"
fresh scan-email
printf 'ask %s\n' "k@""corp.io" >> "$W/.squad/decisions.md"
refused "an address outside the allowlist refuses" "email pattern"
fresh scan-secret
printf '%s\n' "client_""secret = s3cr3tvalue99" >> "$W/.squad/memory/a.md"
refused "a secret refuses" "secret pattern"
# The pre-scan's patterns are the sync's (the sameness check below), whose suite has every alternative; one of each
# kind here shows the pre-scan runs them.
fresh scan-web-token
printf 'token %s.%s.%s\n' "ey""Jaaaaaaaaaa" "ey""Jaaaaaaaaaa" "aaaaaaaaaa" >> "$W/.squad/memory/a.md"
refused "a signed web token refuses" "token pattern"
fresh scan-bearer
printf 'Authorization: %s %s\n' "Bear""er" "aaaaaaaaaaaaaaaaaaaa" >> "$W/.squad/decisions.md"
refused "a bearer credential refuses" "token pattern"
fresh scan-connection-string
printf '%s = %s\n' "connection_string" "aaaaaaaa" >> "$W/.squad/agents/zoe/history.md"
refused "a connection string refuses" "secret pattern"
fresh scan-env-name
printf '%s=%s\n' "AUTH0_MGMT_TOK""EN" "aaaaaaaa" >> "$W/.squad/memory/a.md"
refused "an environment name ending in _TOKEN, with a value, refuses" "secret pattern"
fresh scan-basic
printf 'Authorization: %s %s\n' "Bas""ic" "aaaaaaaaaaaaaaaa" >> "$W/.squad/decisions.md"
refused "a Basic credential refuses" "token pattern"
fresh scan-binary-attr # N2: -a, so no attribute makes git grep skip a file
printf '* binary\n' > "$D/attributes"
printf 'token %s\n' "$TOKEN_PLANT" >> "$W/.squad/decisions.md"
GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.attributesFile GIT_CONFIG_VALUE_0="$D/attributes" \
  refused "a token in a file an attributes file calls binary refuses (N2)" "token pattern"
fresh scan-non-ascii # The scan's locale is UTF-8, whatever the caller's
printf 'see %s\n' "/home""/"$'\xc3\x89'"mile/x" >> "$W/.squad/decisions.md"
LC_ALL=C refused "a non-ASCII home path refuses under LC_ALL=C" "home pattern"
fresh scan-invalid-line
printf 'caf\xe9 %s\n' "$HOME_PLANT" >> "$W/.squad/decisions.md"
refused "a home path on the same line as an invalid UTF-8 byte refuses" "home pattern"
# In the UTF-8 locale an invalid byte matches nothing; the byte scan, in the C locale, takes it.
fresh scan-invalid-name
printf 'see %s\n' "/home""/"$'\xe9'"mile/x" >> "$W/.squad/decisions.md"
refused "a home directory whose name starts with an invalid UTF-8 byte refuses" "home pattern"
# The byte range's two ends: 0x80, the first byte that isn't ASCII, and 0xff, the last.
for b in 80 ff; do
  fresh "scan-invalid-x$b"
  printf 'see /home/%bmile/x\n' "\\x$b" >> "$W/.squad/decisions.md"
  refused "a home directory whose name starts with byte 0x$b refuses" "home pattern"
done
# An exempt name followed at once by an invalid byte: the home pattern takes it for the exempt name; the byte scan
# reads past the ASCII name characters.
for name in u user username runner; do
  fresh "scan-invalid-after-$name"
  printf 'see /home/%s\xe9/x\n' "$name" >> "$W/.squad/decisions.md"
  refused "/home/$name followed by an invalid UTF-8 byte refuses" "home pattern"
done
fresh scan-invalid-exempt
printf 'see /home/runner/caf\xe9 and /home/u/\xe9x\n' >> "$W/.squad/decisions.md"
done_ok "/home/runner/ and /home/u/ followed by a non-ASCII byte pass the pre-scan"
fresh scan-x7f # 0x7f, the last ASCII byte, is no name character, and the byte scan starts at 0x80.
printf 'see /home/\x7fx\n' >> "$W/.squad/decisions.md"
done_ok "/home/ followed by 0x7f passes the pre-scan"
# No UTF-8 locale in which \w is Unicode: a git first on PATH whose grep -q (the probe) finds nothing.
fresh no-locale
mkdir -p "$D/probe-miss"
# shellcheck disable=SC2016 # the stub's script is meant literally
printf '#!/usr/bin/env bash\n[[ $1 == grep && " $* " == *" -q "* ]] && exit 1\nexec %q "$@"\n' "$(command -v git)" \
  > "$D/probe-miss/git"
chmod +x "$D/probe-miss/git"
RUN_PATH="$D/probe-miss:$RUN_PATH"
refused "no UTF-8 locale the probe accepts refuses" "no UTF-8 locale"
fresh empty-state
git -C "$W" rm -q -r .squad/decisions.md .squad/agents .squad/memory
git -C "$W" -c core.hooksPath=/dev/null commit -qm "no state"
rm -rf "$W/.squad/decisions"
cutover
if [[ $STATUS -eq 0 && $OUT == *"pre-scan clean: 0 state files"* && -n "$(local_branch)" ]]; then
  pass "with no state files the pre-scan passes and the lift makes an empty squad-state"
else
  fail "with no state files the pre-scan passes and the lift makes an empty squad-state" "exit $STATUS" "output: $OUT"
fi

# ── The lift and the post-checks ────────────────────────────────────────────

# G4: the undo prints on any failure from ensureOrphanBranch on, not only from the lift on. When it fails after it made
# the branch, the branch it left behind would make the next run refuse ("a local squad-state refuses"), and the undo
# names it, with its commit. When it fails before it made the branch there is no commit to name: an update-ref -d with
# no commit would delete whatever squad-state is when the person runs it, so the undo prints none, says there is no
# branch, and still prints the restore.
fresh no-branch
FAKE_LIFT=nobranch cutover
problems=()
[[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
[[ $OUT == *"ensureOrphanBranch"* ]] || problems+=("output lacks: ensureOrphanBranch")
[[ -z "$(local_branch)" ]] || problems+=("a squad-state branch was made")
[[ -f "$W/.squad/decisions.md" && -f "$W/.squad/decisions/inbox/zoe-x.md" ]] || problems+=("state files were moved")
label="ensureOrphanBranch failing before it made a branch refuses"
if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
if [[ $OUT != *"update-ref"* && $OUT == *"No squad-state branch is here"* && $OUT == *$'\n'"  git restore .squad"* ]]; then
  pass "... and, with no branch made, prints the restore and no update-ref -d (G4)"
else
  fail "... and, with no branch made, prints the restore and no update-ref -d (G4)" "output: $OUT"
fi
# run_undo <label>: runs each printed undo command as printed. squad-state must be gone and every state file in place
# with its content, so the next run starts from where this one did.
run_undo() {
  local label="$1" undo=() cmd argv ran=0
  mapfile -t undo < <(sed -n 's/^  \(git .*\)$/\1/p' <<< "$OUT")
  for cmd in "${undo[@]}"; do
    read -r -a argv <<< "$cmd"
    (cd "$W" && "${argv[@]}") && ran=$((ran + 1))
  done
  if [[ ${#undo[@]} -eq 2 && $ran -eq 2 && -z "$(local_branch)" && -z "$(git -C "$W" status --porcelain)" &&
  "$(cat "$W/.squad/decisions.md")" == *clean && -f "$W/.squad/decisions/inbox/zoe-x.md" ]]; then
    pass "$label"
  else
    fail "$label" "commands: ${undo[*]}" "ran: $ran" "branch: $(local_branch)" "status: $(git -C "$W" status --porcelain)"
  fi
}
fresh branch-throw
FAKE_LIFT=branch-throw undone "ensureOrphanBranch throwing after it made squad-state prints the undo (G4)" \
  "fixture: ensureOrphanBranch threw after it made the branch"
if [[ -n "$(local_branch)" && $OUT == *"git update-ref -d refs/heads/squad-state $(local_branch)"* && $OUT != *"    at "* ]]; then
  pass "... and the undo names the branch it left, with no stack trace"
else
  fail "... and the undo names the branch it left, with no stack trace" "branch: $(local_branch)" "output: $OUT"
fi
run_undo "... and the printed undo commands remove that branch and leave the state as it was"
fresh branch-false
FAKE_LIFT=branch-false undone "ensureOrphanBranch returning false after it made squad-state prints the undo (G4)" \
  "ensureOrphanBranch couldn't make squad-state"
if [[ -n "$(local_branch)" && $OUT == *"git update-ref -d refs/heads/squad-state $(local_branch)"* ]]; then
  pass "... and the undo names the branch it left"
else
  fail "... and the undo names the branch it left" "branch: $(local_branch)" "output: $OUT"
fi
run_undo "... and the printed undo commands remove that branch and leave the state as it was"
fresh lift-short
FAKE_LIFT=short undone "a lift that returns fewer files than it was given fails" "returned 3 files"
fresh lift-content
FAKE_LIFT=content undone "a file whose squad-state content isn't the backup's fails" "the content of decisions.md"
fresh lift-hook
FAKE_LIFT=hook undone "a lift that adds a file under .github fails" "removed .github/hooks/extra ("
fresh lift-gitignore
FAKE_LIFT=gitignore undone "a lift that edits .gitignore fails" "removed .gitignore ("
fresh lift-config
FAKE_LIFT=config undone "a lift that edits .squad/config.json fails" "removed .squad/config.json ("
# The snapshot holds more than content. Each of these lifts leaves every file under .github reading as it did.
fresh lift-chmod
FAKE_LIFT=mode-only undone "a lift that only changes a file's mode under .github fails" "removed .github/hooks/pre-push ("
fresh lift-relink
FAKE_LIFT=relink undone "a lift that swaps a file under .github for a link to the same content fails" \
  "removed .github/hooks/pre-push ("
fresh lift-retarget
ln -s pre-push "$W/.github/hooks/alias"
git -C "$W" add .github/hooks/alias
git -C "$W" -c core.hooksPath=/dev/null commit -qm "a link under .github"
git -C "$W" -c core.hooksPath=/dev/null push -q origin main
FAKE_LIFT=retarget undone "a lift that points a link under .github at another file with the same content fails" \
  "removed .github/hooks/alias ("
# A cutover that opened the FIFO would wait for a writer that never comes, so this run has a deadline (R40). No
# mutant of the snapshot's label kills this case: labelled as a file or as special, a FIFO in a file's place differs
# from the snapshot either way. What the case pins is that the run ends, and how. The deadline is a hang guard, not a
# speed limit: this case and the next each take about 0.3s, fixture included (three runs on a Linux desktop held to
# four cores, 2026-12-04), so 60s is some 200 times that, and well over ten times it on a slower CI runner.
fresh lift-fifo
CUTOVER_DEADLINE=60
FAKE_LIFT=fifo undone "a lift that swaps a file under .github for a FIFO fails, read without blocking" \
  "removed .github/hooks/pre-push ("
# A FIFO that is under .github before the lift, ignored so that the clean-tree check lets the run reach the snapshot:
# both snapshots meet it, and neither opens it.
fresh pre-fifo
printf '.github/pipe\n' >> "$W/.git/info/exclude"
mkfifo "$W/.github/pipe"
cutover
if [[ $STATUS -eq 0 && $OUT == *"squad-state is "*"local only"* ]]; then
  pass "a FIFO under .github before the lift, left as it was, is read by neither snapshot and the run goes through"
else
  fail "a FIFO under .github before the lift, left as it was, is read by neither snapshot and the run goes through" \
    "exit $STATUS" "output: $OUT"
fi
CUTOVER_DEADLINE=
# S2: the post-check reads squad-state as git stores it, not through a replace ref. The lift wrote a changed blob and a
# replace ref that shows it as the right one.
fresh lift-content-replaced
FAKE_LIFT=content-replaced undone "a changed file on squad-state fails, though a replace ref shows it as the backup's (S2)" \
  "the content of decisions.md"
seen="$(env -u GIT_NO_REPLACE_OBJECTS git -C "$W" cat-file blob squad-state:decisions.md 2> /dev/null)"
if [[ -n "$(git -C "$W" replace -l)" && $seen == *clean ]]; then
  pass "... and a read that honours the replace ref does see the backup's content, so the case can tell"
else
  fail "... and a read that honours the replace ref does see the backup's content, so the case can tell" \
    "replace refs: $(git -C "$W" replace -l)" "seen: $seen"
fi
fresh lift-index-modify # F3: a change in the index alone
FAKE_LIFT=index-modify undone "a lift that stages a change to .gitignore alone fails" "git diff --cached shows changes"
fresh lift-index-remove
FAKE_LIFT=index-remove undone "a lift that stages the removal of .squad/config.json alone fails" "git diff --cached shows changes"
fresh lift-parent-file # F4 (R78): the undo commands still print when a stat throws ENOTDIR
FAKE_LIFT=parent-file undone "a lifted file's parent turned into a file still prints the undo" \
  "Not on squad-state or in the backup: .squad/memory/a.md"
fresh lift-marker # N1: the cutover's own check, not the sync script's, which would refuse the same marker later.
FAKE_LIFT=marker undone "a lift that leaves a Squad hook fails (N1, again after the lift)" "hooks, after the lift"
fresh lift-identity
FAKE_LIFT=identity undone "a lift whose commit squad-state-sync.sh --scan-only refuses fails" "scan-only"
fresh straggler # A4
FAKE_LIFT=straggler cutover
backup="$(find "$TMPDIR" -maxdepth 1 -name 'squad-state-backup-*' -newer "$W/.git/HEAD" | head -1)"
if [[ $STATUS -eq 0 && ! -e "$W/.squad/decisions/inbox/late.md" && -f "$backup/inbox-left/late.md" ]]; then
  pass "an inbox entry the lift left behind moves to the backup's inbox-left (A4)"
else
  fail "an inbox entry the lift left behind moves to the backup's inbox-left (A4)" "exit $STATUS" \
    "work tree: $(ls "$W/.squad/decisions/inbox" 2>&1)" "backup: $backup" "output: $OUT"
fi
if [[ $OUT == *"late.md"*"inbox-left"* ]]; then
  pass "... and the run names the entry the lift didn't take"
else
  fail "... and the run names the entry the lift didn't take" "output: $OUT"
fi

# The backup can be on another filesystem than the checkout; a rename can't cross one.
shm=/dev/shm
if [[ -d $shm && -w $shm && "$(stat -c %d "$shm")" != "$(stat -c %d "$WORK")" ]]; then
  fresh straggler-xdev
  xdev="$(mktemp -d "$shm/cutover-test.XXXXXX")"
  FAKE_LIFT=straggler TMPDIR="$xdev" cutover
  backup="$(find "$xdev" -maxdepth 1 -name 'squad-state-backup-*' | head -1)"
  if [[ $STATUS -eq 0 && ! -e "$W/.squad/decisions/inbox/late.md" && -f "$backup/inbox-left/late.md" ]]; then
    pass "an inbox entry moves to a backup on another filesystem"
  else
    fail "an inbox entry moves to a backup on another filesystem" "exit $STATUS" "output: $OUT"
  fi
  rm -rf "$xdev"
else
  echo "skip - no writable /dev/shm on another filesystem than $WORK: the cross-device case needs one"
fi

# Copying an inbox entry to the backup fails after the lift: the run stops, says where squad-state is, what moved and
# what's left to move by hand. Root reads the locked file, so the case runs only where chmod 000 locks it.
fresh straggler-locked
mkdir -p "$D/lock-probe"
printf x > "$D/lock-probe/f"
chmod 000 "$D/lock-probe/f"
if [[ -r "$D/lock-probe/f" ]]; then
  echo "skip - running as root: chmod 000 locks no file, so the failed inbox move can't be made"
else
  FAKE_LIFT=straggler-locked cutover
  problems=()
  [[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
  [[ $OUT == *"squad-state is $(local_branch) and the lift is done"* ]] || problems+=("doesn't name squad-state's commit")
  [[ $OUT == *"moving the inbox entries the lift didn't take failed"* && $OUT == *"Moved so far"*": none"* ]] \
    || problems+=("doesn't say what moved")
  [[ $OUT == *"by hand"* ]] || problems+=("no instruction to move the rest")
  [[ -e "$W/.squad/decisions/inbox/late/entry.md" ]] || problems+=("the entry left the work tree")
  [[ -z "$(git -C "$O" rev-parse -q --verify refs/heads/squad-state)" ]] || problems+=("squad-state reached origin")
  label="an inbox entry that can't be copied to the backup stops the run with what to do by hand"
  if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
fi
chmod -R u+rwx "$D/lock-probe" "$W/.squad/decisions/inbox" 2> /dev/null

# git restore .squad fails after the lift and its checks passed (another git process holds the index lock). The lift is
# done and checked, so there is nothing to undo: the run stops as a refusal, not a stack trace, and says where
# squad-state is, where the backup is, and what to run again.
fresh restore-fails
FAKE_LIFT=index-lock cutover
backup="$(find "$TMPDIR" -maxdepth 1 -name 'squad-state-backup-*' -newer "$W/.git/HEAD" | head -1)"
problems=()
[[ $STATUS -ne 0 ]] || problems+=("exit 0, want a refusal")
[[ -n "$(local_branch)" && $OUT == *"squad-state is $(local_branch) and the lift is done"* ]] \
  || problems+=("doesn't name squad-state's commit, or that the lift is done")
[[ $OUT == *"git restore .squad failed"* && $OUT == *"index.lock"* ]] || problems+=("doesn't say the restore failed, with git's reason")
[[ -n $backup && $OUT == *"The backup is in $backup."* ]] || problems+=("the refusal doesn't name the backup: $backup")
[[ $OUT == *$'\n'"  git restore .squad"* ]] || problems+=("doesn't print the command to run again")
[[ $OUT != *"update-ref"* ]] || problems+=("prints an undo, though the lift is done and checked")
[[ $OUT != *"    at "* && $OUT != *"node:internal"* ]] || problems+=("prints a stack trace")
[[ $OUT == *"squad-state-cutover: "* ]] || problems+=("isn't a refusal in the script's own voice")
[[ -z "$(git -C "$O" rev-parse -q --verify refs/heads/squad-state)" ]] || problems+=("squad-state reached origin")
label="a git restore that fails after the lift stops the run with squad-state's commit, the backup and what to run again"
if [[ ${#problems[@]} -eq 0 ]]; then pass "$label"; else fail "$label" "${problems[@]}" "output: $OUT"; fi
# What it printed works as printed, once the lock is gone.
rm -f "$W/.git/index.lock"
mapfile -t again < <(sed -n 's/^  \(git .*\)$/\1/p' <<< "$OUT")
ran=0
for cmd in "${again[@]}"; do
  read -r -a argv <<< "$cmd"
  (cd "$W" && "${argv[@]}") && ran=$((ran + 1))
done
back="$(cat "$W/.squad/decisions.md" 2> /dev/null)"
if [[ ${#again[@]} -eq 1 && $ran -eq 1 && -n "$(local_branch)" && -z "$(git -C "$W" status --porcelain)" && $back == *clean ]]; then
  pass "... and the one command it prints brings the tracked state back and leaves squad-state"
else
  fail "... and the one command it prints brings the tracked state back and leaves squad-state" "commands: ${again[*]}" \
    "ran: $ran" "status: $(git -C "$W" status --porcelain)"
fi

# A state file written during the post-checks (the --scan-only run is the slow one) is no more on squad-state than one
# written during the lift, and git restore would discard it just the same: the check comes last.
fresh rewrite-late
copy_cutover "$D/copy"
printf '#!/usr/bin/env bash\nprintf %q > %q\n' 'written during the post-checks\n' "$W/.squad/decisions.md" \
  > "$D/copy/scripts/squad-state-sync.sh"
undone "a tracked state file written during the post-checks fails" ".squad/decisions.md was written after the lift"
if [[ "$(cat "$W/.squad/decisions.md")" == "written during the post-checks" ]]; then
  pass "... and that write is still in the work tree"
else
  fail "... and that write is still in the work tree" "decisions.md: $(cat "$W/.squad/decisions.md" 2>&1)"
fi

# The same write, when a post-check before the last one refuses: the refusal still names it, before the undo whose git
# restore would discard it. late_named <label>: the last run's output names .squad/decisions.md as one to copy aside.
late_named() {
  if [[ $OUT == *".squad/decisions.md"*"copy it aside before git restore .squad"* ]]; then
    pass "$1"
  else
    fail "$1" "output: $OUT"
  fi
}
fresh rewrite-refused
copy_cutover "$D/copy"
printf '#!/usr/bin/env bash\nprintf %q > %q\nexit 1\n' 'written during the post-checks\n' "$W/.squad/decisions.md" \
  > "$D/copy/scripts/squad-state-sync.sh"
undone "a state file written during a post-check that refuses fails" "scan-only"
late_named "... and the refusal names the write to copy aside"
# The lift itself can throw after a write: the file isn't the backup's, so it's named too.
fresh throw-rewrite
FAKE_LIFT=throw-rewrite undone "a lift that throws after a state file is written again fails" "Source changed after import"
late_named "... and the refusal names the write to copy aside"
# A state file back with the content the lift took is in the backup, so the refusal doesn't name it.
fresh throw-putback
FAKE_LIFT=throw-putback undone "a lift that throws with a state file put back as it was fails" "Source changed after import"
if [[ $OUT != *"copy it aside"* ]]; then
  pass "... and names nothing to copy aside: the backup holds that content"
else
  fail "... and names nothing to copy aside: the backup holds that content" "output: $OUT"
fi

# A tracked state file written after the lift took it isn't on squad-state, and git restore would discard it.
fresh rewrite
FAKE_LIFT=rewrite undone "a tracked state file written again after the lift fails" ".squad/decisions.md was written after the lift"
if [[ "$(cat "$W/.squad/decisions.md")" == "written after the lift" ]]; then
  pass "... and the late write is still in the work tree"
else
  fail "... and the late write is still in the work tree" "decisions.md: $(cat "$W/.squad/decisions.md" 2>&1)"
fi

# The post-check reads each blob back whole, past spawnSync's default 1 MiB maxBuffer too. Node enforces that cap
# only at its 64 KiB reads, so 1 MiB + 1 still fits under it and 2 MiB + 1 is what overflows it.
for size in 1048576 1048577 2097153; do
  fresh "big-$size"
  head -c "$size" /dev/zero | tr '\0' 'a' > "$W/.squad/memory/big.md"
  cutover
  if [[ $STATUS -eq 0 && "$(git -C "$W" cat-file -s squad-state:memory/big.md 2> /dev/null)" == "$size" ]]; then
    pass "a $size-byte state file lifts and checks"
  else
    fail "a $size-byte state file lifts and checks" "exit $STATUS" "output: ${OUT:0:400}"
  fi
done

# The lift throws after it has moved the ref. The undo the run prints must work as printed.
fresh throw
FAKE_LIFT=throw undone "a lift that throws after moving squad-state fails" "Source changed after import"
if [[ $OUT != *"copy it aside"* ]]; then
  pass "... and, with no state file written after the lift, names none to copy aside"
else
  fail "... and, with no state file written after the lift, names none to copy aside" "output: $OUT"
fi
mapfile -t undo < <(sed -n 's/^  \(git .*\)$/\1/p' <<< "$OUT")
ran=0
for cmd in "${undo[@]}"; do
  read -r -a argv <<< "$cmd"
  (cd "$W" && "${argv[@]}") && ran=$((ran + 1))
done
if [[ ${#undo[@]} -eq 2 && $ran -eq 2 && -z "$(local_branch)" && -f "$W/.squad/decisions.md" ]]; then
  pass "... and the printed undo commands remove squad-state and bring the state back"
else
  fail "... and the printed undo commands remove squad-state and bring the state back" \
    "commands: ${undo[*]}" "ran: $ran" "branch: $(local_branch)"
fi

# Claude Review on PR 334: a state file that was uncommitted or untracked when the cutover ran is, once the printed undo
# has run, only in the backup. git restore brings back the committed content of a tracked file and no untracked file.
fresh throw-dirty
echo more >> "$W/.squad/decisions.md"
printf 'new memory\n' > "$W/.squad/memory/new.md"
FAKE_LIFT=throw undone "a lift that throws with uncommitted and untracked state files fails" "Source changed after import"
back="${OUT##*"can't bring back"}"
if [[ $OUT == *"can't bring back"* && $back == *" decisions.md"* && $back == *" memory/new.md"* && $back == *" decisions/inbox/zoe-x.md"* &&
  $back != *"agents/zoe/history.md"* && $back != *"memory/a.md"* ]]; then
  pass "... and the undo names each one to copy back from the backup, and no file git restore brings back whole"
else
  fail "... and the undo names each one to copy back from the backup, and no file git restore brings back whole" "output: $OUT"
fi
state="$(sed -n 's/^and copy back from \(.*\/state\) what .*/\1/p' <<< "$OUT")"
if [[ -n $state && "$(cat "$state/decisions.md" 2> /dev/null)" == *more && "$(cat "$state/memory/new.md" 2> /dev/null)" == "new memory" ]]; then
  pass "... and the folder it names holds both as they were"
else
  fail "... and the folder it names holds both as they were" "state: $state" "output: $OUT"
fi

# ── The script itself ───────────────────────────────────────────────────────

# shellcheck disable=SC2016 # the JavaScript is meant literally
# The path goes in through the environment, and the run is in $WORK: the cutover runs its main when it is node's script
# argument, which with -e is the first argument after the code, and main would then work on the directory it is run in.
if (cd "$WORK" && CUTOVER="$SCRIPT" node --input-type=module -e '
  const m = await import(process.env.CUTOVER);
  const p = m.PINS;
  const ok = p.version === "2.0.0"
    && p.cli["dist/cli/commands/migrate-backend.js"] === "07b1cbe5acbc3f192165e33b175837df68dcd67d1e47336a99f6972ce80b54e4"
    && p.cli["dist/cli/commands/install-hooks.js"] === "22a79b2a4b5da178aa844c9f93d193f42ac1a9e3d212f16554e39b579ea76357"
    && p.sdk["dist/state-backend.js"] === "7669df95c3d1bba3f07d889c53c282c98cd8977fab032335dd4e8e60a054a453"
    && Object.keys(p.cli).length === 2 && Object.keys(p.sdk).length === 1;
  process.exit(ok ? 0 : 1);
' 2> /dev/null); then
  pass "PINS holds 2.0.0 and the three reviewed hashes, and nothing else"
else
  fail "PINS holds 2.0.0 and the three reviewed hashes, and nothing else"
fi

# No case may hand the script to node -e as an argument (Claude Review on PR 334): that import would run the real cutover.
if ! grep -nE "^' +\"\\\$(SCRIPT|CUTOVER|PINNED)\"" "${BASH_SOURCE[0]}" > /dev/null; then
  pass "no node -e case takes the cutover as its script argument"
else
  fail "no node -e case takes the cutover as its script argument" "$(grep -nE "^' +\"\\\$(SCRIPT|CUTOVER|PINNED)\"" "${BASH_SOURCE[0]}")"
fi

# Importing it runs nothing: squad-hooks-guard.test.sh imports hooksProblem from it.
out="$(cd "$WORK" && CUTOVER="$SCRIPT" node --input-type=module -e '
  const m = await import(process.env.CUTOVER);
  console.log(typeof m.hooksProblem);
' 2>&1)"
if [[ $out == function ]]; then
  pass "importing the script exports hooksProblem and runs nothing"
else
  fail "importing the script exports hooksProblem and runs nothing" "$out"
fi

# The patterns the sync script hard-codes are the cutover's too, character for character.
same=1
for name in TOKEN_RE SECRET_RE HOME_BYTE_RE; do
  sync_re="$(sed -n "s/^$name='\(.*\)'\$/\1/p" "$ROOT/scripts/squad-state-sync.sh")"
  cut_re="$(sed -n "s/^const $name = String.raw\`\(.*\)\`;\$/\1/p" "$SCRIPT")"
  [[ -n $sync_re && $sync_re == "$cut_re" ]] || same=0
done
if [[ $same == 1 ]]; then
  pass "TOKEN_RE, SECRET_RE and HOME_BYTE_RE are the same in the sync script and the cutover"
else
  fail "TOKEN_RE, SECRET_RE and HOME_BYTE_RE are the same in the sync script and the cutover"
fi

# The cutover imports one of Squad's modules and calls two of its functions, and nothing else of Squad's: not the migrate
# command, which installs Squad's hooks, and not the installer (ADR 0019). The post-checks' hooksProblem and snapshot
# are what refuse a hook that appears anyway (the lift-marker and lift-hook cases); this holds the calls themselves.
used="$(grep -o '\bmod\b[.[][A-Za-z_]*' "$SCRIPT" | sort -u | tr '\n' ' ')"
named="$(grep -c '\bmod\b' "$SCRIPT")"
imports="$(grep -c 'import(' "$SCRIPT")"
if [[ $used == "mod.ensureOrphanBranch mod.liftInitMutableStateOntoOrphan " && $named == 3 && $imports == 1 ]] \
  && ! grep -q 'installGitHooks' "$SCRIPT"; then
  pass "the cutover calls Squad's ensureOrphanBranch and liftInitMutableStateOntoOrphan, and nothing else of Squad's"
else
  fail "the cutover calls Squad's ensureOrphanBranch and liftInitMutableStateOntoOrphan, and nothing else of Squad's" \
    "uses of the imported module: $used" "lines naming it: $named" "import( calls: $imports"
fi

# The git variables the cutover drops are the ones the sync unsets: three of them (GIT_SHALLOW_FILE,
# GIT_ALTERNATE_OBJECT_DIRECTORIES, GIT_PREFIX) change nothing a case above can see, so this holds the list itself.
sync_drops="$(grep -A1 '^unset GIT_DIR ' "$ROOT/scripts/squad-state-sync.sh" | grep -o 'GIT_[A-Z_]*' | sort | tr '\n' ' ')"
cutover_drops="$(sed -n '/^for (const name of \[$/,/^\]) {$/p' "$SCRIPT" | grep -o 'GIT_[A-Z_]*' | sort | tr '\n' ' ')"
if [[ -n $sync_drops && $cutover_drops == "$sync_drops" ]] && grep -q '^  delete process.env\[name\];$' "$SCRIPT"; then
  pass "the cutover drops the git variables the sync unsets"
else
  fail "the cutover drops the git variables the sync unsets" "sync: $sync_drops" "cutover: $cutover_drops"
fi

if grep -q "^process.env.GIT_NO_REPLACE_OBJECTS = '1';$" "$SCRIPT"; then
  pass "the cutover sets GIT_NO_REPLACE_OBJECTS=1 (S2)"
else
  fail "the cutover sets GIT_NO_REPLACE_OBJECTS=1 (S2)"
fi
if grep -q 'stricter than the plugin' "$SCRIPT"; then
  pass "the cutover says its CLI order is stricter than the plugin's (A6)"
else
  fail "the cutover says its CLI order is stricter than the plugin's (A6)"
fi

echo
echo "$PASSED passed, $FAILED failed"
[[ $FAILED -eq 0 ]]
