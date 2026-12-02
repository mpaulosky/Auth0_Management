using System.Text;

namespace Scripts.Tests.Integration.Parity;

// Runs one case against its script and lists how the run differs from what the case recorded.
//
// Each run gets a temporary folder of its own, deleted afterwards, holding:
//
//   global.json   a copy of the repo's, so dotnet picks the SDK that built the script even though the run is outside the repo
//   bin/gh        the fake gh, first on PATH
//   ghconfig/     an empty GH_CONFIG_DIR
//   calls         the fake gh's log
//   run/cwd/      the folder the script runs in: the case's tree/ and setup.sh, else empty
//   run/scratch/  PARITY_SCRATCH, for what setup.sh must keep outside the run's folder (a bare origin)
//   run/expected/ with an expected.setup.sh, the folder the run is compared with: expected.tree/, then that script run in it
//   run/expected-scratch/  PARITY_SCRATCH for expected.setup.sh
//
// The script's environment is the caller's without anything that names a repository, a token, a git config or a CI run
// (GH_*, GITHUB_*, GIT_*, ANTHROPIC_*, ACTIONS_*, RUNNER_*, and FINDINGS, REDACTED and the colour and terminal-size variables),
// with NO_COLOR=1, TERM=dumb, LC_ALL=C.UTF-8, TZ=UTC, git's global and system config off, and a PATH of the fake gh's folder,
// dotnet's, and the system's (so a user's own gh, or tools in their home, are never found). A case's env and env.d/ then go on top.
static class ParityRun
{
	public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

	static readonly string[] DroppedPrefixes = ["GH_", "GITHUB_", "GIT_", "ANTHROPIC_", "ACTIONS_", "RUNNER_"];

	static readonly string[] DroppedNames =
		["FORCE_COLOR", "CLICOLOR_FORCE", "PYTHON_COLORS", "COLUMNS", "LINES", "REPOSITORY", "FINDINGS", "REDACTED", "OLDPWD"];

	// What git sees in the setup and in the run: no config, no repository above the run's folder, SHA-1 object names (the gh fixtures
	// name the setup's commits by hash).
	static Dictionary<string, string> GitEnvironment(string runRoot) => new(StringComparer.Ordinal)
	{
		["GIT_CONFIG_GLOBAL"] = "/dev/null",
		["GIT_CONFIG_NOSYSTEM"] = "1",
		["GIT_CEILING_DIRECTORIES"] = runRoot,
		["GIT_TERMINAL_PROMPT"] = "0",
		["GIT_DEFAULT_HASH"] = "sha1",
	};

	// The setup's commits: the same identity and dates everywhere, so their hashes are too.
	static readonly Dictionary<string, string> GitIdentity = new(StringComparer.Ordinal)
	{
		["GIT_AUTHOR_NAME"] = "Parity",
		["GIT_AUTHOR_EMAIL"] = "parity@example.com",
		["GIT_AUTHOR_DATE"] = "2026-01-01T00:00:00Z",
		["GIT_COMMITTER_NAME"] = "Parity",
		["GIT_COMMITTER_EMAIL"] = "parity@example.com",
		["GIT_COMMITTER_DATE"] = "2026-01-01T00:00:00Z",
	};

	// The caller's environment without the names above.
	static Dictionary<string, string> Isolated()
	{
		var environment = Tool.CleanEnvironment();
		foreach (var name in environment.Keys.ToList())
		{
			if (DroppedPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)) || DroppedNames.Contains(name))
				environment.Remove(name);
		}
		return environment;
	}

	// The fake gh's folder, dotnet's, the folders git, jq, bash and shfmt (check_gh_repo's parser) are in (Homebrew's on macOS), and the
	// system's.
	static string SearchPath(string bin)
	{
		IEnumerable<string?> folders =
		[
			bin,
			Path.GetDirectoryName(ScriptBuilds.Dotnet),
			.. new[] { "git", "jq", "bash", "shfmt" }.Select(tool => Tool.Which(tool) is { } found ? Path.GetDirectoryName(found) : null),
			"/usr/local/bin", "/usr/bin", "/bin",
		];
		return string.Join(':', folders.OfType<string>().Distinct(StringComparer.Ordinal));
	}

	public static async Task<List<string>> ProblemsAsync(ParityCase @case, CancellationToken cancellation)
	{
		var entry = await ScriptBuilds.EntryAsync(@case.Script);
		var tmp = Directory.CreateTempSubdirectory($"scripts-parity-{@case.Script}.").FullName;
		try
		{
			return await RunAsync(@case, entry, tmp, cancellation);
		}
		finally
		{
			Directory.Delete(tmp, recursive: true);
		}
	}

	static async Task<List<string>> RunAsync(ParityCase @case, string entry, string tmp, CancellationToken cancellation)
	{
		string bin = Path.Join(tmp, "bin"), ghConfig = Path.Join(tmp, "ghconfig"), calls = Path.Join(tmp, "calls");
		string runRoot = Path.Join(tmp, "run"), cwd = Path.Join(runRoot, "cwd"), scratch = Path.Join(runRoot, "scratch");
		foreach (var folder in new[] { bin, ghConfig, cwd, scratch })
			Directory.CreateDirectory(folder);
		File.Copy(Repo.Path("global.json"), Path.Join(tmp, "global.json"));
		File.CreateSymbolicLink(Path.Join(bin, "gh"), Repo.Project("FakeGh", "gh"));
		File.WriteAllBytes(calls, []);

		if (Directory.Exists(@case.Path("tree")))
			await Must(Tool.RunAsync("cp", ["-R", "--", @case.Path("tree") + "/.", cwd + "/"], tmp, cancellation: cancellation), $"copying {@case.Name}/tree");

		var git = GitEnvironment(runRoot);
		if (File.Exists(@case.Path("setup.sh")))
			await SetupAsync(@case, "setup.sh", cwd, scratch, bin, git, cancellation);

		// The folder the run is compared with: expected.tree/ itself, or a copy that expected.setup.sh finishes.
		string? expected = Directory.Exists(@case.Path("expected.tree")) ? @case.Path("expected.tree") : null;
		if (File.Exists(@case.Path("expected.setup.sh")))
		{
			string built = Path.Join(runRoot, "expected"), builtScratch = Path.Join(runRoot, "expected-scratch");
			Directory.CreateDirectory(built);
			Directory.CreateDirectory(builtScratch);
			if (expected is not null)
				await Must(Tool.RunAsync("cp", ["-R", "--", expected + "/.", built + "/"], tmp, cancellation: cancellation), $"copying {@case.Name}/expected.tree");
			await SetupAsync(@case, "expected.setup.sh", built, builtScratch, bin, git, cancellation);
			expected = built;
		}

		var environment = Isolated();
		foreach (var (name, value) in git)
			environment[name] = value;
		environment["NO_COLOR"] = "1";
		environment["TERM"] = "dumb";
		environment["PATH"] = SearchPath(bin);
		environment["GH_CONFIG_DIR"] = ghConfig;
		environment["LC_ALL"] = "C.UTF-8";
		environment["PYTHONUTF8"] = "1";
		environment["PYTHONDONTWRITEBYTECODE"] = "1";
		environment["TZ"] = "UTC";
		environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
		environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
		environment["DOTNET_NOLOGO"] = "1";
		environment["FAKE_GH_DIR"] = @case.Path("gh");
		environment["FAKE_GH_LOG"] = calls;
		foreach (var (name, value) in @case.Environment())
			environment[name] = value;

		var ran = await Tool.RunAsync(ScriptBuilds.Dotnet, ["run", "--no-build", "--file", entry, "--", .. @case.Args], cwd, environment, @case.Stdin, Timeout,
			cancellation);

		// A FIFO a setup.sh made (a case of a script that must not wait on one) can't be stored in expected.tree/, so it is left out of both.
		await Must(Tool.RunAsync("find", [cwd, "-name", ".git", "-prune", "-o", "-type", "p", "-exec", "rm", "-f", "--", "{}", "+"], tmp, cancellation: cancellation),
			"dropping the run's FIFOs");

		List<string> problems = [];
		if (ran.TimedOut)
			problems.Add($"timed out after {Timeout.TotalSeconds} seconds");
		var logged = await File.ReadAllBytesAsync(calls, cancellation);
		var log = Encoding.UTF8.GetString(logged);
		var unmatched = StderrPatterns.Lines(log).Where(line => line.StartsWith("UNMATCHED ", StringComparison.Ordinal)).Take(3).ToList();
		if (unmatched.Count > 0)
			problems.Add($"a gh call the fake couldn't answer (no fixture, an argument it doesn't know or an unreadable fixture): {string.Join("; ", unmatched)}");
		if (ran.Code is { } code && code != @case.ExpectedCode)
			problems.Add($"exit {code}, expected {@case.ExpectedCode}");
		var expectedStdout = await File.ReadAllBytesAsync(@case.Path("expected.stdout"), cancellation);
		if (!ran.Stdout.SequenceEqual(expectedStdout))
			problems.Add($"stdout differs:\n{await DiffAsync(@case.Path("expected.stdout"), ran.Stdout, tmp, cancellation)}");
		var expectedCalls = await File.ReadAllBytesAsync(@case.Path("expected.calls"), cancellation);
		if (!logged.SequenceEqual(expectedCalls))
			problems.Add($"gh calls differ:\n{await DiffAsync(@case.Path("expected.calls"), logged, tmp, cancellation)}");
		problems.AddRange(StderrPatterns.Problems(@case.ExpectedStderr, ran.StderrText));
		problems.AddRange(await TreeProblemsAsync(expected, cwd, tmp, cancellation));
		return problems;
	}

	// Runs one of the case's setup scripts in folder, with the setup's git identity and scratch as its PARITY_SCRATCH.
	static async Task SetupAsync(ParityCase @case, string script, string folder, string scratch, string bin, Dictionary<string, string> git,
			CancellationToken cancellation)
	{
		var setup = Isolated();
		foreach (var (name, value) in git.Concat(GitIdentity))
			setup[name] = value;
		setup["PATH"] = SearchPath(bin);
		setup["PARITY_SCRATCH"] = scratch;
		await Must(Tool.RunAsync("bash", [@case.Path(script)], folder, setup, timeout: Timeout, cancellation: cancellation), $"{@case.Name}/{script}");
	}

	// How the run's folder differs from the expected one (a .git anywhere left out, a symlink compared by its target and not followed),
	// or, with none, the files it left.
	static async Task<List<string>> TreeProblemsAsync(string? expected, string cwd, string tmp, CancellationToken cancellation)
	{
		if (expected is not null)
		{
			var diff = await Tool.RunAsync("diff", ["-r", "--no-dereference", "-x", ".git", "--", expected, cwd], tmp, cancellation: cancellation);
			return diff.Code == 0 ? [] : [$"the files differ:\n{diff.StdoutText}{diff.StderrText}"];
		}
		var left = new DirectoryInfo(cwd).EnumerateFileSystemInfos().Where(entry => entry.Name != ".git").Select(entry => entry.Name).Order(StringComparer.Ordinal).ToList();
		return left.Count == 0 ? [] : [$"the run left files, and the case has no expected.tree/:\n{string.Join('\n', left)}"];
	}

	static async Task<string> DiffAsync(string expected, byte[] actual, string tmp, CancellationToken cancellation)
	{
		var file = Path.Join(tmp, "actual");
		await File.WriteAllBytesAsync(file, actual, cancellation);
		var diff = await Tool.RunAsync("diff", ["-u", "--", expected, file], tmp, cancellation: cancellation);
		return diff.StdoutText;
	}

	static async Task Must(Task<Ran> running, string what)
	{
		var ran = await running;
		if (ran.Code != 0)
			throw new InvalidOperationException($"{what} failed (exit {ran.Code?.ToString() ?? "timed out"}):\n{ran.StdoutText}{ran.StderrText}");
	}
}
