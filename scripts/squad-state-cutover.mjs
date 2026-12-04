#!/usr/bin/env node
// The one-off cutover (#316; design revision 3, §5; ADR 0019): lifts the working-tree Squad state onto a new, local
// squad-state orphan branch with the reviewed Squad CLI 2.0.0's own code, then proves the lift changed nothing else.
// It pushes nothing: scripts/squad-state-sync.sh publishes afterwards. Run once, by hand, from the main checkout, during
// the freeze, as the cutover runbook in ADR 0019 says. Every step refuses rather than guessing:
//
//   1. Preconditions: the main worktree, on main; no uncommitted change but to the state files; no squad-state here or
//      on origin; and hooksProblem (N1), the Node port of scripts/lib/squad-hooks-guard.sh's hooks_problem.
//   2. Pre-scan: the sync script's patterns, in a UTF-8 locale, and its byte home scan, in the C locale, over the exact
//      files the lift takes, plus a NUL check.
//   3. Pins (N5): which squad (refusing SQUAD_CLI, NODE_OPTIONS and NODE_PATH), which file, which package, its version,
//      and the sha256 of the three files the lift runs.
//   4. Snapshot: every file under .github, .gitignore and .squad/config.json, and a mode-700 backup of the state files,
//      each of which must still be the content the pre-scan read.
//   5. Lift: import the pinned migrate-backend.js, hash the three files again, then ensureOrphanBranch and
//      liftInitMutableStateOntoOrphan. The list returned must be the pre-scanned one, and each file on squad-state must
//      be the backup's.
//   6. Post-checks (A3, mandatory): the snapshot is unchanged, the index matches HEAD there (git diff --cached), hooksProblem passes again,
//      squad-state-sync.sh --scan-only passes, and, last, no lifted file is back in the working tree. On a failure in
//      step 5's two calls or in these checks, it names each lifted file in the working tree whose content isn't the
//      backup's, then prints how to undo the lift, with squad-state's current commit (and no update-ref when there is
//      no squad-state to name).
//   7. Restore: git restore .squad, then copy what's left of the gitignored inbox into the backup's inbox-left and
//      remove it, naming each entry (A4). A restore or a copy that fails stops the run with squad-state's commit, the
//      backup and what is left to do by hand; the lift stays.
//
// Usage: node scripts/squad-state-cutover.mjs
// Importing this file runs nothing: scripts/tests/squad-hooks-guard.test.sh imports hooksProblem from it.

import { execFileSync, spawnSync } from 'node:child_process';
import crypto from 'node:crypto';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// S2: a replace ref would show these reads an object other than the one git stores.
process.env.GIT_NO_REPLACE_OBJECTS = '1';
// The variables that would point git at another repository, index, object store or namespace: dropped, as
// scripts/squad-state-sync.sh drops them, so every git call here, and every one Squad's code makes, is about the
// repository the cutover is run in.
for (const name of [
  'GIT_DIR',
  'GIT_WORK_TREE',
  'GIT_INDEX_FILE',
  'GIT_COMMON_DIR',
  'GIT_PREFIX',
  'GIT_OBJECT_DIRECTORY',
  'GIT_ALTERNATE_OBJECT_DIRECTORIES',
  'GIT_NAMESPACE',
  'GIT_SHALLOW_FILE',
]) {
  delete process.env[name];
}

// The reviewed build. Upgrading Squad is a reviewed change of these values (ADR 0019). The tests swap this block for a
// fixture's, between the two marker lines.
// PINS: begin
export const PINS = {
  version: '2.0.0',
  cli: {
    'dist/cli/commands/migrate-backend.js': '07b1cbe5acbc3f192165e33b175837df68dcd67d1e47336a99f6972ce80b54e4',
    'dist/cli/commands/install-hooks.js': '22a79b2a4b5da178aa844c9f93d193f42ac1a9e3d212f16554e39b579ea76357',
  },
  sdk: { 'dist/state-backend.js': '7669df95c3d1bba3f07d889c53c282c98cd8977fab032335dd4e8e60a054a453' },
};
// PINS: end

const CLI_PKG = '@bradygaster/squad-cli';
const SDK_PKG = '@bradygaster/squad-sdk';
// Two parts (A1), as in the guard library.
const MARK = '# --- squad-' + 'sync-hook ---';
// The same text as scripts/squad-state-sync.sh's, which scripts/tests/squad-state-cutover.test.sh checks.
const TOKEN_RE = String.raw`(?:gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{22,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----|sk-ant-[A-Za-z0-9_-]{20,}|xox[abprs]-[A-Za-z0-9-]{10,}|eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}|(?i:bearer)\s+[A-Za-z0-9._~+/-]{20,}|(?i:basic)\s+[A-Za-z0-9+/]{16,})`;
const SECRET_RE = String.raw`(?i)(?:client[_ -]?secret|api[_ -]?key|password|passwd|secret[_ -]?key|access[_ -]?key|private[_ -]?key|(?:access|auth|refresh|bearer|api)[_ -]?token|connection[_ -]?string|(?-i:_(?:TOKEN|SECRET)))[\x22\x27]?\s*[:=]\s*[\x22\x27]?\S{8,}`;
// A home directory name holding a byte that isn't valid UTF-8, which no pattern matches in the UTF-8 locale: /home/,
// any ASCII name characters, then a byte above 0x7f. Run in the C locale, where the pattern reads bytes.
const HOME_BYTE_RE = String.raw`/home/\w*[\x80-\xff]`;

const HERE = path.dirname(fileURLToPath(import.meta.url));

export class Refusal extends Error {}
const refuse = (why) => {
  throw new Refusal(why);
};

const git = (cwd, args, opts = {}) =>
  execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['pipe', 'pipe', 'pipe'], ...opts });
const gitLine = (cwd, args) => git(cwd, args).replace(/\n$/, '');
const sha256 = (file) => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
const realOrNull = (p) => {
  try {
    return fs.realpathSync(p);
  } catch {
    return null;
  }
};

// ── hooksProblem: the Node port of hooks_problem ────────────────────────────

// walk <dir> <rel> <depth>: what scripts/lib/squad-hooks-guard.sh's _squad_hooks_walk does. statSync follows links,
// as git does when it runs a hook; anything that isn't a file or directory it can read is unread, not skipped.
function walk(dir, rel, depth, found, unread) {
  let names;
  try {
    names = fs.readdirSync(dir);
  } catch {
    unread.push(rel || '.');
    return;
  }
  const plain = names.filter((n) => !n.startsWith('.')).sort();
  const dotted = names.filter((n) => n.startsWith('.')).sort();
  for (const name of [...plain, ...dotted]) {
    const full = path.join(dir, name);
    const shown = rel ? `${rel}/${name}` : name;
    let st;
    try {
      st = fs.statSync(full);
    } catch {
      unread.push(shown);
      continue;
    }
    if (st.isDirectory()) {
      if (depth >= 8) unread.push(shown);
      else walk(full, shown, depth + 1, found, unread);
    } else if (st.isFile()) {
      try {
        if (fs.readFileSync(full, 'latin1').includes(MARK)) found.push(shown);
      } catch {
        unread.push(shown);
      }
    } else {
      unread.push(shown);
    }
  }
}

// hookMarkers(cwd): squad_hook_markers. The hooks directory git runs, and <common-dir>/hooks, scanned for the marker.
export function hookMarkers(cwd) {
  const out = [];
  let used;
  let common;
  try {
    used = gitLine(cwd, ['rev-parse', '--path-format=absolute', '--git-path', 'hooks']);
  } catch {
    return ["git can't resolve the hooks directory it runs (this takes git 2.31 or later: rev-parse --path-format=absolute)"];
  }
  try {
    common = `${gitLine(cwd, ['rev-parse', '--path-format=absolute', '--git-common-dir'])}/hooks`;
  } catch {
    return ["git can't resolve the common git directory (this takes git 2.31 or later: rev-parse --path-format=absolute)"];
  }
  const dirs = [used];
  // A5: with core.hooksPath unset they are the same directory; scan it once.
  const ru = realOrNull(used);
  if (ru === null || ru !== realOrNull(common)) dirs.push(common);
  for (const d of dirs) {
    try {
      fs.lstatSync(d);
    } catch {
      continue;
    }
    const found = [];
    const unread = [];
    walk(d, '', 0, found, unread);
    if (unread.length) {
      out.push(`the hook marker check couldn't read everything in ${d} (${unread.join(' ')}): fix the permissions or the links there`);
    }
    if (found.length) out.push(`Squad sync hook found in ${d}: ${found.join(' ')} (remove it: it runs squad sync)`);
  }
  return out;
}

// hooksProblem(cwd): hooks_problem. One line per problem; none means git runs .github/hooks and no Squad hook can run.
export function hooksProblem(cwd) {
  let top;
  try {
    top = gitLine(cwd, ['rev-parse', '--show-toplevel']);
  } catch {
    top = '';
  }
  if (!top) return ['not in a git work tree, or git is missing'];
  const out = [];
  const want = realOrNull(path.join(top, '.github/hooks'));
  if (want !== null && fs.statSync(want).isDirectory()) {
    let used = '';
    try {
      used = gitLine(cwd, ['rev-parse', '--path-format=absolute', '--git-path', 'hooks']);
    } catch {
      used = '';
    }
    if (!used || realOrNull(used) !== want) {
      out.push(`git runs hooks from ${used || 'nowhere'}, not .github/hooks: run git config core.hooksPath .github/hooks`);
    }
  } else {
    out.push(`${top}/.github/hooks is missing`);
  }
  return [...out, ...hookMarkers(cwd)];
}

// ── The state files, as 2.0.0's collectWorktreeState takes them ────────────

// stateFiles(top): decisions.md, agents/*/history.md, and everything under memory/ and decisions/inbox/, relative to
// .squad/, sorted. Like collectWorktreeState, a link or a special file under memory/ or the inbox refuses.
export function stateFiles(top) {
  const sq = path.join(top, '.squad');
  const files = [];
  const isFile = (p) => fs.existsSync(p) && fs.statSync(p).isFile();
  if (isFile(path.join(sq, 'decisions.md'))) files.push('decisions.md');
  const agents = path.join(sq, 'agents');
  if (fs.existsSync(agents) && fs.statSync(agents).isDirectory()) {
    for (const a of fs.readdirSync(agents)) {
      if (isFile(path.join(agents, a, 'history.md'))) files.push(`agents/${a}/history.md`);
    }
  }
  const tree = (rel) => {
    const full = path.join(sq, rel);
    if (!fs.existsSync(full) && !fs.lstatSync(full, { throwIfNoEntry: false })) return;
    const st = fs.lstatSync(full);
    if (!st.isDirectory()) refuse(`.squad/${rel} isn't a regular file or directory: the lift would refuse it`);
    for (const e of fs.readdirSync(full, { withFileTypes: true })) {
      const r = `${rel}/${e.name}`;
      if (e.isDirectory()) tree(r);
      else if (e.isFile()) files.push(r);
      else refuse(`.squad/${r} isn't a regular file: the lift would refuse it`);
    }
  };
  tree('memory');
  tree('decisions/inbox');
  return files.sort();
}

// ── 1. Preconditions ─────────────────────────────────────────────────────────

function preconditions(cwd) {
  let top;
  try {
    top = gitLine(cwd, ['rev-parse', '--show-toplevel']);
  } catch {
    refuse('not in a git work tree');
  }
  const gitDir = realOrNull(path.resolve(top, gitLine(top, ['rev-parse', '--git-dir'])));
  const common = realOrNull(path.resolve(top, gitLine(top, ['rev-parse', '--git-common-dir'])));
  if (gitDir !== common) refuse('run it from the main worktree, not a linked one');
  let branch = '';
  try {
    branch = gitLine(top, ['symbolic-ref', '--short', 'HEAD']);
  } catch {
    branch = '';
  }
  if (branch !== 'main') refuse(`run it on main, not ${branch || 'a detached HEAD'}`);
  const hooks = hooksProblem(top);
  if (hooks.length) refuse(`hooks: ${hooks.join('; ')}`);
  const files = stateFiles(top);
  const allowed = new Set(files.map((f) => `.squad/${f}`));
  const status = git(top, ['status', '--porcelain=v1', '-z', '--untracked-files=all']).split('\0').filter(Boolean);
  const other = status.map((l) => l.slice(3)).filter((p) => !allowed.has(p));
  if (other.length) refuse(`uncommitted changes outside the state files: ${other.join(' ')}`);
  try {
    git(top, ['rev-parse', '--verify', '-q', 'refs/heads/squad-state']);
    refuse('squad-state already exists here: the cutover makes it, once');
  } catch (err) {
    if (err instanceof Refusal) throw err;
  }
  // ls-remote matches its pattern as a path tail, so only a line naming refs/heads/squad-state itself counts.
  const remote = spawnSync('git', ['ls-remote', 'origin', 'refs/heads/squad-state'], { cwd: top, encoding: 'utf8' });
  if (remote.status !== 0) refuse(`git ls-remote origin failed (${remote.status}): ${remote.stderr.trim()}`);
  if (remote.stdout.split('\n').some((l) => l.split('\t')[1] === 'refs/heads/squad-state')) {
    refuse('squad-state already exists on origin');
  }
  return { top, files };
}

// ── 2. Pre-scan ─────────────────────────────────────────────────────────────

// pinPattern(name): the pattern in <name>'s one assignment line in config-pins.test.sh, as the sync script reads it.
function pinPattern(name) {
  const pins = path.join(HERE, '..', '.github', 'ci', 'tests', 'config-pins.test.sh');
  let text = '';
  try {
    text = fs.readFileSync(pins, 'utf8');
  } catch {
    text = '';
  }
  const lines = text.split('\n').filter((l) => l.startsWith(`${name}='`) && l.endsWith("'"));
  if (lines.length !== 1) refuse(`can't read exactly one ${name} from ${pins}`);
  return lines[0].slice(name.length + 2, -1);
}

// scanLocale(work): the first UTF-8 locale in which git grep -P itself reads a non-ASCII letter as \w, as the sync
// script picks it: in the caller's C locale, \w in the home pattern is ASCII only.
function scanLocale(work) {
  const probe = path.join(work, 'probe');
  fs.mkdirSync(probe);
  fs.writeFileSync(path.join(probe, 'probe'), Buffer.from([0xc3, 0x89, 0x0a]));
  for (const loc of ['C.UTF-8', 'C.utf8', 'en_US.UTF-8', 'en_US.utf8']) {
    const r = spawnSync('git', ['grep', '--no-index', '-q', '-P', '-e', String.raw`^\w$`, '--', 'probe'], {
      cwd: probe,
      env: { ...process.env, LC_ALL: loc },
    });
    if (r.status === 0) return loc;
  }
  refuse('no UTF-8 locale here in which git grep -P reads \\w as Unicode: install C.UTF-8');
}

// preScan(top, files, work): scans a copy of each file the lift takes, and returns each copy's sha256: what the backup
// and the lift must hold.
function preScan(top, files, work) {
  const stage = path.join(work, 'stage');
  const scanned = {};
  for (const f of files) {
    fs.mkdirSync(path.dirname(path.join(stage, f)), { recursive: true });
    fs.copyFileSync(path.join(top, '.squad', f), path.join(stage, f));
    scanned[f] = sha256(path.join(stage, f));
  }
  if (!files.length) return scanned;
  const env = { ...process.env, LC_ALL: scanLocale(work) };
  const bytes = { ...process.env, LC_ALL: 'C' };
  const patterns = [
    ['home', pinPattern('HOME_PATH_PATTERN'), env],
    ['home', HOME_BYTE_RE, bytes],
    ['email', pinPattern('EMAIL_OUTSIDE_ALLOWLIST'), env],
    ['token', TOKEN_RE, env],
    ['secret', SECRET_RE, env],
    ['NUL', String.raw`\x00`, env],
  ];
  // -a, never -I, so no attributes file makes git grep skip a file; exit 1 passes, anything else refuses; names,
  // never the text.
  for (const [label, re, lc] of patterns) {
    const r = spawnSync('git', ['grep', '--no-index', '-l', '-a', '-P', '-e', re, '--', '.'], {
      cwd: stage,
      encoding: 'utf8',
      env: lc,
    });
    if (r.status === 0) {
      const where = r.stdout.trim().split('\n').map((f) => `.squad/${f}`).join(' ');
      refuse(label === 'NUL' ? `pre-scan: a NUL byte in ${where}` : `pre-scan: the ${label} pattern matches in ${where}`);
    }
    if (r.status !== 1) refuse(`pre-scan: git grep failed (${r.status}) scanning for ${label}`);
  }
  return scanned;
}

// ── 3. Pins (N5) ─────────────────────────────────────────────────────────────

// resolveCli(top, env): the squad-cli package to pin, and the entry file.
//
// The order is the plugin launcher's (scripts/squad.mjs, resolveCli) but stricter than the plugin's, on purpose (A6):
// it refuses where the plugin would fall back. There is no recentEnough fallthrough to a later PATH entry, and no
// ~/.squad/cli.json. A squad that isn't executable is skipped, where the plugin would accept it. Don't "fix" this
// toward the plugin's order: any CLI the plugin could pick that this one wouldn't makes the cutover refuse, never pick
// another.
export function resolveCli(top, env) {
  if (env.SQUAD_CLI) refuse('SQUAD_CLI is set: the plugin would run that CLI, not the pinned one');
  // Node's own variables can load code no pin covers, into this process and into the --version child.
  for (const v of ['NODE_OPTIONS', 'NODE_PATH']) {
    if (env[v]) refuse(`${v} is set: Node would load code no pin covers. Unset it and run again`);
  }
  if (fs.existsSync(path.join(top, 'node_modules', CLI_PKG))) {
    refuse(`the project's own node_modules holds ${CLI_PKG}: the plugin would run that copy`);
  }
  const candidates = (env.PATH ?? '')
    .split(path.delimiter)
    .filter(Boolean)
    .map((d) => path.join(d, 'squad'))
    .filter((f) => {
      try {
        fs.accessSync(f, fs.constants.X_OK);
        return fs.statSync(f).isFile();
      } catch {
        return false;
      }
    })
    // The plugin's own bin/squad, with ../scripts/squad.mjs beside it, is the launcher, not a CLI.
    .filter((f) => !fs.existsSync(path.join(path.dirname(fs.realpathSync(f)), '..', 'scripts', 'squad.mjs')));
  if (!candidates.length) refuse('no squad on PATH');
  const bin = candidates[0];
  let entry;
  if (fs.lstatSync(bin).isSymbolicLink()) {
    // npm's global link.
    entry = fs.realpathSync(bin);
  } else {
    const text = fs.readFileSync(bin, 'utf8');
    const target = text.match(/^# cmd-shim-target=(\/.+)$/m);
    if (target) {
      // pnpm's shell shim. A7: every exec line must run the file its cmd-shim-target names.
      entry = realOrNull(target[1]);
      if (entry === null) refuse(`${bin}'s cmd-shim-target, ${target[1]}, is missing`);
      const basedir = path.dirname(fs.realpathSync(bin));
      // Each exec line names the script after the interpreter, which may be "$basedir/node" or "$basedir/node.exe".
      const execs = text
        .split('\n')
        .filter((l) => /^\s*exec\s/.test(l))
        .map((l) => [...l.matchAll(/"\$basedir(?:_win)?\/([^"]+)"/g)].map((m) => m[1]).filter((r) => !/^node(\.exe)?$/.test(r)));
      if (!execs.length) refuse(`${bin} has a cmd-shim-target but no exec line to check it against`);
      for (const scripts of execs) {
        if (scripts.length !== 1 || realOrNull(path.resolve(basedir, scripts[0])) !== entry) {
          refuse(`${bin}'s exec line runs ${scripts.join(' ') || 'no script'}, not its cmd-shim-target ${target[1]}`);
        }
      }
    } else if (/^#!.*\bnode\b/.test(text)) {
      entry = fs.realpathSync(bin);
    } else {
      refuse(`${bin} is neither a link, a pnpm shim nor a node script`);
    }
  }
  let pkgDir = null;
  for (let d = path.dirname(entry); ; d = path.dirname(d)) {
    const pj = path.join(d, 'package.json');
    if (fs.existsSync(pj) && JSON.parse(fs.readFileSync(pj, 'utf8')).name === CLI_PKG) {
      pkgDir = d;
      break;
    }
    if (path.dirname(d) === d) refuse(`no ${CLI_PKG} package above ${entry}`);
  }
  return { bin, entry, pkgDir };
}

// verifyPins({entry, pkgDir}, pins): the version, from package.json and from running the entry, and every hash. Returns
// the absolute paths of the pinned files and the SDK's directory.
export function verifyPins({ entry, pkgDir }, pins) {
  const version = JSON.parse(fs.readFileSync(path.join(pkgDir, 'package.json'), 'utf8')).version;
  if (version !== pins.version) refuse(`${pkgDir} is version ${version}, pinned ${pins.version}`);
  const files = {};
  for (const [rel, want] of Object.entries(pins.cli)) {
    const f = path.join(pkgDir, rel);
    if (!fs.existsSync(f) || sha256(f) !== want) refuse(`${rel} in ${pkgDir} isn't the reviewed one (sha256 differs)`);
    files[f] = want;
  }
  // Node's bare-specifier lookup, from the directory of the file that imports the SDK upward: a node_modules
  // under dist/ comes before the package's own.
  const from = path.dirname(path.join(pkgDir, 'dist/cli/commands/migrate-backend.js'));
  let sdkDir = null;
  for (let d = from; ; d = path.dirname(d)) {
    const c = path.join(d, 'node_modules', SDK_PKG);
    if (fs.existsSync(path.join(c, 'package.json'))) {
      sdkDir = fs.realpathSync(c);
      break;
    }
    if (path.dirname(d) === d) refuse(`${SDK_PKG} doesn't resolve from ${from}`);
  }
  for (const [rel, want] of Object.entries(pins.sdk)) {
    const f = path.join(sdkDir, rel);
    if (!fs.existsSync(f) || sha256(f) !== want) refuse(`the SDK's ${rel} in ${sdkDir} isn't the reviewed one`);
    files[f] = want;
  }
  // The entry itself, not whatever squad PATH reaches.
  const printed = spawnSync(process.execPath, [entry, '--version'], { encoding: 'utf8' });
  if (printed.status !== 0 || printed.stdout.trim() !== pins.version) {
    refuse(`node ${entry} --version printed ${JSON.stringify(printed.stdout.trim())}, pinned ${pins.version}`);
  }
  return { files, sdkDir };
}

// ── 4. Snapshot ─────────────────────────────────────────────────────────────

// snapshot(top): sha256 of every file under .github (links by their target text), .gitignore and .squad/config.json.
function snapshot(top) {
  const out = new Map();
  const add = (rel) => {
    const full = path.join(top, rel);
    const st = fs.lstatSync(full, { throwIfNoEntry: false });
    if (!st) out.set(rel, 'absent');
    else if (st.isSymbolicLink()) out.set(rel, `link ${fs.readlinkSync(full)}`);
    else if (st.isDirectory()) {
      for (const n of fs.readdirSync(full).sort()) add(`${rel}/${n}`);
    } else if (st.isFile()) out.set(rel, `${st.mode & 0o777} ${sha256(full)}`);
    else out.set(rel, 'special');
  };
  add('.github');
  add('.gitignore');
  add('.squad/config.json');
  return out;
}

function backup(top, files, scanned, before) {
  const stamp = new Date().toISOString().replace(/[-:]/g, '').replace(/\..*/, 'Z');
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), `squad-state-backup-${stamp}-`));
  fs.chmodSync(dir, 0o700);
  const manifest = {};
  for (const f of files) {
    const to = path.join(dir, 'state', f);
    fs.mkdirSync(path.dirname(to), { recursive: true });
    fs.copyFileSync(path.join(top, '.squad', f), to);
    manifest[f] = sha256(to);
    if (manifest[f] !== scanned[f]) refuse(`.squad/${f} changed after the pre-scan: run the cutover again`);
  }
  fs.writeFileSync(
    path.join(dir, 'manifest.json'),
    `${JSON.stringify({ files: manifest, snapshot: Object.fromEntries(before) }, null, 2)}\n`,
  );
  return { dir, manifest };
}

// ── 5 to 7. Lift, post-checks, restore ──────────────────────────────────────

function postChecks(top, files, returned, manifest, before) {
  const got = [...returned].sort();
  if (got.length !== files.length || got.some((f, i) => f !== files[i])) {
    refuse(`the lift returned ${got.length} files (${got.join(' ')}), not the ${files.length} pre-scanned`);
  }
  for (const f of files) {
    const r = spawnSync('git', ['cat-file', 'blob', `refs/heads/squad-state:${f}`], { cwd: top, maxBuffer: Infinity });
    const sum = r.status === 0 ? crypto.createHash('sha256').update(r.stdout).digest('hex') : null;
    if (sum !== manifest[f]) refuse(`the content of ${f} on squad-state isn't the backup's`);
  }
  const after = snapshot(top);
  const changed = [...new Set([...before.keys(), ...after.keys()])].filter((k) => before.get(k) !== after.get(k));
  if (changed.length) refuse(`the lift changed, added or removed ${changed.join(' ')} (.github, .gitignore or config.json)`);
  // The snapshot reads the work tree; a lift that stages a change and leaves the work tree as it was shows only here, in
  // the index against HEAD, and the next commit would take it.
  const diff = spawnSync(
    'git',
    ['diff', '--cached', '--exit-code', '--quiet', 'HEAD', '--', '.github', '.gitignore', '.squad/config.json'],
    { cwd: top },
  );
  if (diff.status !== 0) refuse('git diff --cached shows changes under .github, .gitignore or .squad/config.json');
  const hooks = hooksProblem(top);
  if (hooks.length) refuse(`hooks, after the lift: ${hooks.join('; ')}`);
  const scan = spawnSync('bash', [path.join(HERE, 'squad-state-sync.sh'), '--scan-only'], { cwd: top, encoding: 'utf8' });
  if (scan.status !== 0) {
    refuse(`squad-state-sync.sh --scan-only refused the new branch: ${(scan.stderr || scan.stdout).trim()}`);
  }
  // Last, after the slow checks above: the lift removed each file it took. One there now was written after it, isn't
  // on squad-state, and the restore that follows would discard it.
  for (const f of files) {
    if (fs.lstatSync(path.join(top, '.squad', f), { throwIfNoEntry: false })) {
      refuse(`.squad/${f} was written after the lift: it isn't on squad-state. Copy it aside before you undo`);
    }
  }
}

// notBackedUp(top, files, manifest): each lifted file now in the work tree whose content isn't the backup's (one that
// can't be read, or isn't a regular file, counts too). The lift removes every file it takes. It runs inside main's catch,
// so it never throws: a stat that fails for any reason but ENOENT (a parent turned into a file, or unreadable) counts.
function notBackedUp(top, files, manifest) {
  return files.filter((f) => {
    const full = path.join(top, '.squad', f);
    try {
      const st = fs.lstatSync(full, { throwIfNoEntry: false });
      if (!st) return false;
      return !st.isFile() || sha256(full) !== manifest[f];
    } catch (err) {
      return err?.code !== 'ENOENT';
    }
  });
}

// onlyInBackup(top, files, manifest): each lifted file whose backed-up content HEAD doesn't hold: one that was untracked
// (an inbox entry, a new memory file) or had an uncommitted change when the cutover ran. After the undo, git restore brings
// back HEAD's content and no untracked file, so the backup is its only copy. It runs inside main's catch, so it never
// throws: a file git can't read counts.
function onlyInBackup(top, files, manifest) {
  return files.filter((f) => {
    try {
      const r = spawnSync('git', ['cat-file', 'blob', `HEAD:.squad/${f}`], { cwd: top, maxBuffer: Infinity });
      return r.status !== 0 || crypto.createHash('sha256').update(r.stdout).digest('hex') !== manifest[f];
    } catch {
      return true;
    }
  });
}

export async function main(cwd = process.cwd(), env = process.env) {
  const say = (s) => console.log(`squad-state-cutover: ${s}`);
  const { top, files } = preconditions(cwd);
  const work = fs.mkdtempSync(path.join(os.tmpdir(), 'squad-state-cutover-'));
  let scanned;
  try {
    scanned = preScan(top, files, work);
  } finally {
    fs.rmSync(work, { recursive: true, force: true });
  }
  say(`pre-scan clean: ${files.length} state files`);
  const cli = resolveCli(top, env);
  const { files: pinned } = verifyPins(cli, PINS);
  say(`pinned ${cli.pkgDir} (entry ${cli.entry}, from ${cli.bin})`);
  const before = snapshot(top);
  const { dir, manifest } = backup(top, files, scanned, before);
  say(`backup in ${dir}`);

  const migrate = path.join(cli.pkgDir, 'dist/cli/commands/migrate-backend.js');
  const mod = await import(pathToFileURL(migrate).href);
  // A3: the rest of the SDK loads unhashed; these three must still be the reviewed ones once it has.
  for (const [f, want] of Object.entries(pinned)) {
    if (sha256(f) !== want) refuse(`${f} changed after the import: stop, and check the store`);
  }
  let sha = '';
  // From here on Squad's code runs, and any failure prints the undo. ensureOrphanBranch is inside: it can make the
  // branch and then throw or return false, and a squad-state left behind makes the next run refuse.
  try {
    if (mod.ensureOrphanBranch(top) !== true) refuse("2.0.0's ensureOrphanBranch couldn't make squad-state");
    sha = gitLine(top, ['rev-parse', '--verify', 'refs/heads/squad-state']);
    const returned = mod.liftInitMutableStateOntoOrphan(top);
    sha = gitLine(top, ['rev-parse', '--verify', 'refs/heads/squad-state']);
    postChecks(top, files, returned, manifest, before);
  } catch (err) {
    const why = err instanceof Error ? err.message : String(err);
    // ensureOrphanBranch may have made the ref, and the lift may have moved it, before either failed; the undo must
    // name where it is now.
    try {
      sha = gitLine(top, ['rev-parse', '--verify', 'refs/heads/squad-state']);
    } catch {
      // Never made, or gone: the update-ref below then changes nothing.
    }
    // Whichever check refused, a state file written after the lift took it is on neither squad-state nor the backup,
    // and the git restore below would discard it: name each one first.
    const late = notBackedUp(top, files, manifest).filter((f) => !why.includes(`.squad/${f} was written after the lift`));
    const keep = late.length
      ? `\nNot on squad-state or in the backup: ${late.map((f) => `.squad/${f}`).join(' ')}; ` +
        'copy it aside before git restore .squad.'
      : '';
    const lost = onlyInBackup(top, files, manifest);
    const back = lost.length
      ? `\nand copy back from ${dir}/state what git restore can't bring back ` +
        `(untracked or uncommitted when the cutover ran): ${lost.join(' ')}`
      : '';
    // The update-ref names the commit it expects, so it deletes that branch and no other. With no commit to name there
    // is no line to print: a bare `git update-ref -d refs/heads/squad-state` deletes whatever the ref is when it is run.
    const undo = sha
      ? `To undo the lift:\n  git update-ref -d refs/heads/squad-state ${sha}\n  git restore .squad`
      : 'No squad-state branch is here (git rev-parse found none; check that before anything else), so there is no ' +
        'ref to delete. To put the state files back:\n  git restore .squad';
    refuse(`${why}${keep}\nNothing was pushed. ${undo}${back}`);
  }

  // The lift is done and checked, so a restore that fails (another git process holds the index lock, a file it can't
  // write) is no reason to undo it: say where things are and what to run again, as a refusal.
  try {
    git(top, ['restore', '.squad']);
  } catch (err) {
    const why = (err?.stderr || (err instanceof Error ? err.message : String(err))).toString().trim().split('\n')[0];
    refuse(
      `squad-state is ${sha} and the lift is done, but git restore .squad failed: ${why}\n` +
        `Nothing was pushed, and nothing needs undoing. The backup is in ${dir}. Fix what stopped it, then run:\n` +
        '  git restore .squad\n' +
        `and move anything left in .squad/decisions/inbox to ${path.join(dir, 'inbox-left')} by hand.`,
    );
  }
  // A4: the gitignored inbox entries are on squad-state and in the backup; none may stay to trip the tripwire.
  const inbox = path.join(top, '.squad', 'decisions', 'inbox');
  // Copy, then remove: the backup can be on another filesystem, where a rename fails.
  const moved = [];
  if (fs.existsSync(inbox)) {
    const left = path.join(dir, 'inbox-left');
    try {
      for (const e of fs.readdirSync(inbox)) {
        fs.mkdirSync(left, { recursive: true });
        fs.cpSync(path.join(inbox, e), path.join(left, e), { recursive: true, errorOnExist: true, force: false });
        fs.rmSync(path.join(inbox, e), { recursive: true });
        moved.push(e);
      }
    } catch (err) {
      refuse(
        `squad-state is ${sha} and the lift is done, but moving the inbox entries the lift didn't take failed: ` +
          `${err instanceof Error ? err.message : String(err)}\nMoved so far, to ${left}: ${moved.join(' ') || 'none'}. ` +
          'Move the rest of .squad/decisions/inbox there by hand before anything else.',
      );
    }
  }
  if (moved.length) say(`inbox entries the lift didn't take: ${moved.join(' ')}, moved to ${path.join(dir, 'inbox-left')}`);
  say(`squad-state is ${sha}, local only. Next: merge the flip PR, then publish with scripts/squad-state-sync.sh.`);
}

const invoked = process.argv[1] && realOrNull(process.argv[1]) === realOrNull(fileURLToPath(import.meta.url));
if (invoked) {
  try {
    await main();
  } catch (err) {
    if (!(err instanceof Refusal)) throw err;
    console.error(`squad-state-cutover: ${err.message}`);
    process.exitCode = 1;
  }
}
