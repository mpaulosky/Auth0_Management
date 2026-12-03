using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.DiffStep;

namespace Workflows.Tests.ClaudeReview;

// The diff step's edge cases (#7 part C2): runs C1's suite doesn't make, recorded from the unchanged Python into recordings of their own
// (Recorded/diff/Edge_*.jsonl), so they pin the C# once part E removes the Python, as C1's do. C1's recordings stay as they were.
//
// They take the paths that fail or read odd bytes: names under _actions that aren't UTF-8, in each shape a UTF-8 decoder can refuse;
// action folders that loop, can't be read or are reached through a relative link; no GITHUB_WORKSPACE; a temp folder the step can't
// write; git going away partway through the step, which reaches the except around the search for the files near the change and the
// one around each file's read; and a GITHUB_OUTPUT the step can't write, a Python traceback (Q31 a).
public partial class DiffParityTests
{
	// Whether the tests run as root, whom a mode doesn't stop: then a run that needs a folder it can't write or read isn't the recorded one.
	static bool Root(string folder)
	{
		var probe = Path.Combine(folder, "probe");
		Directory.CreateDirectory(probe);
		File.SetUnixFileMode(probe, UnixFileMode.None);
		try
		{
			_ = Directory.GetFileSystemEntries(probe);
			return true;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
		finally
		{
			File.SetUnixFileMode(probe, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			Directory.Delete(probe);
		}
	}

	[Fact]
	public void Edge_NonUtf8Names_EachShapeADecoderRefuses_AreReadWithEachByteEscaped()
	{
		using var repo = new DiffRepo();
		var root = repo.RunnerActions(new() { ["action.yml"] = "runs: {}\n", ["src/token.js"] = "plain\n" });
		// Each name holds token, then bytes that aren't UTF-8, then .js: a lead byte cut short (2 and 3 bytes), overlong forms of NUL
		// (C0 80, E0 80 80), a surrogate's encoding (ED A0 80), a code point past U+10FFFF (F4 90 80 80), bytes UTF-8 never uses (F5,
		// FF), and a valid 2, 3 and 4 byte character each beside a byte that isn't. The folder's name is overlong too.
		string[] shapes = [
			@"\303", @"\342\202", @"\300\200", @"\340\200\200", @"\355\240\200", @"\364\220\200\200", @"\365", @"\377",
			@"\303\251\200", @"\342\202\254\377", @"\360\237\230\200\303",
		];
		repo.Bash($"cd '{root}/src' && "
			+ string.Join(" && ", shapes.Select((shape, i) => $"printf 'n{i}\\n' > \"$(printf 'token{shape}.js')\""))
			+ " && mkdir \"$(printf 'd\\300\\200')\" && printf 'folder\\n' > \"$(printf 'd\\300\\200')/token.js\"");
		var head = repo.Commit(new() { [".github/workflows/ci.yml"] = "jobs:\n  b:\n    steps:\n      - uses: anthropics/act@v1\n" });

		var split = Run(repo, head);

		const string why = " (source of anthropics/act, which .github/workflows/ci.yml pins)";
		var text = ContextText(split);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/token\\udcc3.js{why} <==\n     1\tn0\n", text, StringComparison.Ordinal);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/token\\udced\\udca0\\udc80.js{why} <==\n", text, StringComparison.Ordinal);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/token\u00e9\\udc80.js{why} <==\n", text, StringComparison.Ordinal);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/token\U0001F600\\udcc3.js{why} <==\n", text, StringComparison.Ordinal);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/d\\udcc0\\udc80/token.js{why} <==\n     1\tfolder\n", text, StringComparison.Ordinal);
		Assert.Equal(shapes.Length + 2, Headers(split).Count(header => header.EndsWith(why, StringComparison.Ordinal)
			&& header.Contains("/src/", StringComparison.Ordinal)));
	}

	[Fact]
	public void Edge_ActionFolders_ThatLoopCantBeReadOrAreLinkedThroughDotDot()
	{
		using var repo = new DiffRepo();
		if (Root(repo.Folder("probe")))
		{
			Assert.Skip("a folder of mode 000 can still be read (the tests run as root)");
			return;
		}
		var root = repo.RunnerActions(new()
		{
			["action.yml"] = "runs: {}\n",
			["src/token.ts"] = "t\n",
			["src/locked/token.ts"] = "locked\n",
			["src/open/actor.ts"] = "a\n",
		});
		var owner = Path.Combine(repo.Work, "_actions", "anthropics");
		// A pin whose folder is a link to itself, one of two links to each other, one through a relative link with a .. in it, and one
		// through a link whose target is as long as Linux allows (4095 bytes), which leads nowhere.
		File.CreateSymbolicLink(Path.Combine(owner, "self"), "self");
		File.CreateSymbolicLink(Path.Combine(owner, "ping"), "pong");
		File.CreateSymbolicLink(Path.Combine(owner, "pong"), "ping");
		Directory.CreateDirectory(Path.Combine(owner, "rel"));
		File.CreateSymbolicLink(Path.Combine(owner, "rel", "v1"), "../act/v1");
		Directory.CreateDirectory(Path.Combine(owner, "long"));
		File.CreateSymbolicLink(Path.Combine(owner, "long", "v1"), string.Concat(Enumerable.Repeat("a/", 2047)) + "a");
		// A pin whose ref is a link through the loop.
		Directory.CreateDirectory(Path.Combine(owner, "deep"));
		File.CreateSymbolicLink(Path.Combine(owner, "deep", "v1"), "../self/v1");
		var locked = Path.Combine(root, "src", "locked");
		File.SetUnixFileMode(locked, UnixFileMode.None);
		try
		{
			var head = repo.Commit(new()
			{
				[".github/workflows/ci.yml"] = "jobs:\n  b:\n    steps:\n      - uses: anthropics/act@v1\n      - uses: anthropics/self@v1\n"
					+ "      - uses: anthropics/ping@v1\n      - uses: anthropics/rel@v1\n      - uses: anthropics/long@v1\n"
					+ "      - uses: anthropics/deep@v1\n      - uses: anthropics/act/self@v1\n",
			});

			var split = Run(repo, head);

			var headers = Headers(split);
			Assert.Contains("_actions/anthropics/act/v1/src/token.ts (source of anthropics/act, which .github/workflows/ci.yml pins)", headers);
			Assert.Contains("_actions/anthropics/act/v1/src/open/actor.ts (source of anthropics/act, which .github/workflows/ci.yml pins)", headers);
			Assert.Contains("_actions/anthropics/rel/v1/src/token.ts (source of anthropics/rel, which .github/workflows/ci.yml pins)", headers);
			Assert.DoesNotContain(headers, header => header.Contains("locked", StringComparison.Ordinal));
			Assert.DoesNotContain(headers, header => header.Contains("/self/", StringComparison.Ordinal)
				|| header.Contains("/ping/", StringComparison.Ordinal) || header.Contains("/long/", StringComparison.Ordinal)
				|| header.Contains("/deep/", StringComparison.Ordinal));
		}
		finally
		{
			File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}
	}

	[Fact]
	public void Edge_NoGithubWorkspace_FollowsNoAction()
	{
		using var repo = new DiffRepo();
		repo.RunnerActions(new() { ["action.yml"] = "runs: {}\n", ["src/token.ts"] = "t\n" });
		repo.Workspace = null;
		var head = repo.Commit(new() { [".github/workflows/ci.yml"] = "jobs:\n  b:\n    steps:\n      - uses: anthropics/act@v1\n" });

		var split = Run(repo, head);

		Assert.Equal([".github/workflows/ci.yml (changed in this PR)"], Headers(split));
	}

	[Fact]
	public void Edge_TheUsersGrep_TakesTheFirstTempFolderItCanWrite()
	{
		using var repo = new DiffRepo();
		if (Root(repo.Folder("probe")))
		{
			Assert.Skip("a folder of mode 555 can still be written (the tests run as root)");
			return;
		}
		repo.Base = repo.Commit(new()
		{
			["src/helpers.py"] = "def helper():\n    return 1\n",
			["src/main.py"] = "import helpers\n",
		});
		var head = repo.Commit(new() { ["src/helpers.py"] = "def helper():\n    return 2\n" });
		var readOnly = repo.Folder("read-only");
		File.SetUnixFileMode(readOnly, UnixFileMode.UserRead | UnixFileMode.UserExecute);
		var writable = repo.Folder("writable");
		try
		{
			// TMPDIR exists but can't be written, so tempfile moves on to TEMP; then TEMP doesn't exist, so it moves on to TMP.
			var first = Run(repo, head, extra: new Dictionary<string, string> { ["TMPDIR"] = readOnly, ["TEMP"] = writable });
			var second = Run(repo, head, extra: new Dictionary<string, string>
			{
				["TEMP"] = Path.Combine(writable, "missing"),
				["TMP"] = writable,
			});

			foreach (var split in (DiffSplit[])[first, second])
			{
				Assert.Contains("src/main.py (names src/helpers.py)", Headers(split));
				Assert.DoesNotContain("::warning::", split.Log, StringComparison.Ordinal);
			}
			Assert.Empty(Directory.GetFileSystemEntries(writable));
		}
		finally
		{
			File.SetUnixFileMode(readOnly, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}
	}

	/// <summary>
	/// A PATH of the tools the step runs, with a git that runs the real one until git diff --name-only has run and then can't start (its
	/// interpreter is missing, so starting it fails with ENOENT), as when git goes away partway through the step. The git is kept in a
	/// folder of its own, named by GIT_STATE, so the run's files are put back between the Python's run and the C#'s.
	/// </summary>
	static Dictionary<string, string> GitThatGoesAway(DiffRepo repo)
	{
		var bin = repo.Folder("bin");
		var state = repo.Folder("git-state");
		foreach (var tool in (string[])["bash", "python3", "dotnet", "mkdir"])
			File.CreateSymbolicLink(Path.Combine(bin, tool), RequiredTools.Require(tool));
		var env = new Dictionary<string, string> { ["PATH"] = bin, ["GIT_STATE"] = state, ["REAL_GIT"] = RequiredTools.Require("git") };
		Rearm(env);
		File.SetUnixFileMode(Path.Combine(state, "git"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		File.CreateSymbolicLink(Path.Combine(bin, "git"), Path.Combine(state, "git"));
		return env;
	}

	/// <summary>Puts back GitThatGoesAway's git as it starts, before a run: the last run's files, its git gone, are left as they ended.</summary>
	static void Rearm(Dictionary<string, string> env) =>
		File.WriteAllText(Path.Combine(env["GIT_STATE"], "git"), "#!/usr/bin/env bash\n\"$REAL_GIT\" \"$@\"\ncode=$?\n"
			+ "case \" $* \" in *\" --name-only \"*) printf '#!/nonexistent/interpreter\\n' > \"$GIT_STATE/git\"; exit \"$code\" ;; esac\n"
			+ "exit \"$code\"\n");

	[Fact]
	public void Edge_GitGoingAwayPartway_WarnsAndLeavesOutWhatItCantRead()
	{
		using var repo = new DiffRepo();
		var env = GitThatGoesAway(repo);
		// A changed source file: reading it to find what it names fails, so the step warns that it reads the changed files only, and
		// can't read those either.
		var code = repo.Commit(new() { ["src/app.py"] = "a = 1\n", ["docs/guide.md"] = "g\n" });
		var first = Run(repo, code, extra: env);
		// Only docs changed: nothing is searched, and each read fails, so each file is left out without a warning.
		repo.Base = code;
		Rearm(env);
		var docs = repo.Commit(new() { ["docs/guide.md"] = "g2\n" });
		var second = Run(repo, docs, extra: env);

		Assert.Contains("::warning::Couldn't find the files around the change (FileNotFoundError), so the review reads the changed files only.",
			first.Log, StringComparison.Ordinal);
		Assert.Equal((0, 2), (ContextLog(first).Context, ContextLog(first).LeftOut));
		Assert.DoesNotContain("::warning::", second.Log, StringComparison.Ordinal);
		Assert.Equal((0, 1), (ContextLog(second).Context, ContextLog(second).LeftOut));
	}

	[Fact]
	public void Edge_AGithubOutputItCantWrite_FailsWithATraceback()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/app.py"] = "a = 1\n" });
		var step = WithLimits(Step);
		// GITHUB_OUTPUT a folder (IsADirectoryError), then not set (KeyError): the step writes its pieces, then fails.
		foreach (var output in (string?[])[repo.Folder("output-folder"), null])
		{
			var env = new Dictionary<string, string>
			{
				["RUNNER_TEMP"] = repo.Folder(output is null ? "unset" : "folder"),
				["BASE_SHA"] = repo.Base,
				["HEAD_SHA"] = head,
			};
			if (output is not null)
				env["GITHUB_OUTPUT"] = output;

			var result = Steps.RunStepWithATraceback(step, env, workingDirectory: repo.Path);

			Assert.Equal(1, result.ExitCode);
			Assert.True(File.Exists(Path.Combine(env["RUNNER_TEMP"], "claude-review", "diff", "INDEX")), result.Stdout + result.Stderr);
		}
	}
}
