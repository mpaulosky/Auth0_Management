using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.DiffStep;

namespace Workflows.Tests.ClaudeReview;

// Which git the diff step runs (#7 part C2, Copilot's 40WU on #237). The Python's subprocess.run(["git", ...]) tries each folder of
// PATH in turn (CPython's Modules/_posixsubprocess.c, child_exec): it goes on past a git that fails to start, whatever the error, and
// when none starts it raises the first error that isn't ENOENT or ENOTDIR, or else the last one. The C# does the same, but only for
// absolute folders: a relative one names a folder of the pull request's checkout, where the step runs, so its git is the PR's.
//
// The Edge_ runs are recorded from the unchanged Python, as the other Edge_ runs are. The step's own first git, the bash line that
// writes pr.diff, runs the real git through a bash function exported in the environment, which bash finds before PATH and which
// neither the Python nor the C# sees: so each run gets to the git calls the step makes itself, however its PATH's gits fail.
//
// A git that can't start from the outset fails the step at its first git call, which nothing catches: a traceback, whose error the
// recordings don't hold (Q31 a). So where no git starts, the first one starts until git diff --name-only has run and only then
// becomes the git that can't, as GitThatGoesAway's does. The step then warns that it couldn't find the files around the change,
// naming the error, which the recording holds. The bash function puts that git back as it starts, before every run, and the folders
// on PATH are no env value's, so the recording holds none of their files.
public partial class DiffParityTests
{
	/// <summary>A git on PATH, by how starting it goes.</summary>
	internal enum PathGit
	{
		/// <summary>The real git, linked.</summary>
		Real,

		/// <summary>A script whose interpreter is missing: ENOENT.</summary>
		NoInterpreter,

		/// <summary>A script with no execute bits: EACCES.</summary>
		NotExecutable,

		/// <summary>An executable file that is no program and has no #!: ENOEXEC.</summary>
		NotAProgram,

		/// <summary>A PATH entry that is a file, not a folder: ENOTDIR.</summary>
		AFile,

		/// <summary>A PATH entry that doesn't exist: ENOENT.</summary>
		Missing,
	}

	static int pathRuns;

	/// <summary>
	/// The environment for a run whose PATH is the tools the step and its gits run (bash, python3, dotnet, mkdir, rm, cp, chmod), then a folder for each of gits,
	/// in order, then after; with the step's own bash line's git run through an exported function (see the file's comment). With
	/// firstGoesAway, the first folder's git runs the real one until git diff --name-only has run, and then becomes gits[0].
	/// </summary>
	internal static Dictionary<string, string> GitsOnPath(DiffRepo repo, PathGit[] gits, bool firstGoesAway = false, params string[] after)
	{
		var run = Interlocked.Increment(ref pathRuns);
		var bin = repo.Folder($"tools{run}");
		foreach (var tool in (string[])["bash", "python3", "dotnet", "mkdir", "rm", "cp", "chmod"])
			File.CreateSymbolicLink(Path.Combine(bin, tool), RequiredTools.Require(tool));
		var real = RequiredTools.Require("git");
		var root = repo.Folder($"path{run}");
		var folders = new List<string> { bin };
		folders.AddRange(gits.Select((git, i) => Path.Combine(root, $"{i}-{git}")));
		for (var i = firstGoesAway ? 1 : 0; i < gits.Length; i++)
			Lay(folders[i + 1], gits[i], real);
		var function = $"'{real}' \"$@\"; }}";
		if (firstGoesAway)
		{
			// The first git, as it starts: the real one, until --name-only has run; then the one that can't start.
			var first = folders[1];
			var armed = Path.Combine(repo.Folder($"armed{run}"), "git");
			File.WriteAllText(armed, $"#!/bin/sh\n'{real}' \"$@\"\ncode=$?\ncase \" $* \" in *\" --name-only \"*) {Break(first, gits[0])}; "
				+ "exit \"$code\" ;; esac\nexit \"$code\"\n");
			File.SetUnixFileMode(armed, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			function = $"rm -rf '{first}'; mkdir '{first}'; cp '{armed}' '{first}/git'; " + function;
		}
		folders.AddRange(after);
		return new Dictionary<string, string>
		{
			["PATH"] = string.Join(':', folders),
			["BASH_FUNC_git%%"] = "() { " + function,
		};
	}

	/// <summary>Lays out folder, a folder of PATH, as git makes it.</summary>
	static void Lay(string folder, PathGit git, string real)
	{
		if (git == PathGit.Missing)
			return;
		if (git == PathGit.AFile)
		{
			File.WriteAllText(folder, "a file\n");
			return;
		}
		var path = Path.Combine(Directory.CreateDirectory(folder).FullName, "git");
		var executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
		switch (git)
		{
			case PathGit.Real:
				File.CreateSymbolicLink(path, real);
				return;
			case PathGit.NoInterpreter:
				File.WriteAllText(path, "#!/nonexistent/interpreter\n");
				break;
			case PathGit.NotExecutable:
				File.WriteAllText(path, $"#!/bin/sh\nexec '{real}' \"$@\"\n");
				executable = UnixFileMode.UserRead | UnixFileMode.UserWrite;
				break;
			case PathGit.NotAProgram:
				File.WriteAllBytes(path, [0x01, 0x02, 0x03, (byte)'\n']);
				break;
		}
		File.SetUnixFileMode(path, executable);
	}

	/// <summary>The shell commands that turn folder's working git into git, from the git itself as it runs.</summary>
	static string Break(string folder, PathGit git) => git switch
	{
		PathGit.NoInterpreter => $"printf '#!/nonexistent/interpreter\\n' > '{folder}/git'",
		PathGit.NotExecutable => $"chmod a-x '{folder}/git'",
		PathGit.NotAProgram => $"printf '\\001\\002\\003\\n' > '{folder}/git'",
		PathGit.AFile => $"rm -rf '{folder}' && printf 'a file\\n' > '{folder}'",
		PathGit.Missing => $"rm -rf '{folder}'",
		_ => throw new ArgumentOutOfRangeException(nameof(git), git, "a git that starts doesn't go away"),
	};

	/// <summary>A changed file that another file names, so the step's git calls find the other one when git starts.</summary>
	static string HelperAndItsUser(DiffRepo repo)
	{
		repo.Base = repo.Commit(new()
		{
			["src/helpers.py"] = "def helper():\n    return 1\n",
			["src/main.py"] = "import helpers\n",
		});
		return repo.Commit(new() { ["src/helpers.py"] = "def helper():\n    return 2\n" });
	}

	[Fact]
	public void Edge_AGitOnPathThatCantStart_IsPassedForTheNextOne()
	{
		using var repo = new DiffRepo();
		var head = HelperAndItsUser(repo);
		// Each git that can't start, then the real one: subprocess goes on past each error, whichever it is (Copilot's first case is the
		// first: a git whose interpreter is missing).
		PathGit[] failing = [PathGit.NoInterpreter, PathGit.NotExecutable, PathGit.NotAProgram, PathGit.AFile, PathGit.Missing];

		foreach (var git in failing)
		{
			var split = Run(repo, head, extra: GitsOnPath(repo, [git, PathGit.Real]));

			Assert.Contains("src/main.py (names src/helpers.py)", Headers(split));
			Assert.DoesNotContain("::warning::", split.Log, StringComparison.Ordinal);
		}
	}

	[Fact]
	public void Edge_NoGitOnPathStarts_WarnsWithTheErrorSubprocessPicks()
	{
		using var repo = new DiffRepo();
		var head = HelperAndItsUser(repo);
		// The first error that isn't ENOENT or ENOTDIR, or else the last. Copilot's second case is the first: one git, with no execute bits.
		(PathGit[] Gits, string Error)[] runs = [
			([PathGit.NotExecutable], "PermissionError"),
			([PathGit.NotExecutable, PathGit.NoInterpreter], "PermissionError"),
			([PathGit.NoInterpreter, PathGit.NotExecutable], "PermissionError"),
			([PathGit.NotAProgram, PathGit.NotExecutable], "OSError"),
			([PathGit.NoInterpreter], "FileNotFoundError"),
			([PathGit.Missing, PathGit.AFile], "NotADirectoryError"),
			([PathGit.AFile, PathGit.NoInterpreter], "FileNotFoundError"),
		];

		foreach (var (gits, error) in runs)
		{
			var split = Run(repo, head, extra: GitsOnPath(repo, gits, firstGoesAway: true));

			Assert.Contains($"::warning::Couldn't find the files around the change ({error}), so the review reads the changed files only.",
				split.Log, StringComparison.Ordinal);
			Assert.DoesNotContain(Headers(split), header => header.Contains("(names ", StringComparison.Ordinal));
		}
	}

	[Fact]
	public void DiffStep_AGitInARelativePathFolder_TheCSharpNeverRuns()
	{
		using var repo = new DiffRepo();
		var head = HelperAndItsUser(repo);
		var real = RequiredTools.Require("git");
		var marker = Path.Combine(repo.Folder("marker"), "ran");
		// The PR's git, at the checkout's top and in a folder of it: it marks that it ran, then runs the real one.
		foreach (var folder in (string[])["", "relative"])
		{
			var git = Path.Combine(Directory.CreateDirectory(Path.Combine(repo.Path, folder)).FullName, "git");
			File.WriteAllText(git, $"#!/bin/sh\nprintf '%s\\n' \"$*\" >> '{marker}'\nexec '{real}' \"$@\"\n");
			File.SetUnixFileMode(git, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		}
		var output = Path.Combine(repo.Folder("output"), "output");
		File.WriteAllText(output, "");
		// Each relative form of a folder: empty, ".", and a name; then the real git, which the C# runs.
		foreach (var relative in (string[])["", ".", "relative"])
		{
			var env = GitsOnPath(repo, [], false, relative, Path.GetDirectoryName(real)!);
			env["GITHUB_OUTPUT"] = output;
			env["BASE_SHA"] = repo.Base;
			env["HEAD_SHA"] = head;

			Steps.RunEach(WithLimits(Step), env, (which, result) =>
			{
				Assert.True(result.ExitCode == 0, which + ": " + result.Stdout + result.Stderr);
				Assert.DoesNotContain("::warning::", result.Stdout, StringComparison.Ordinal);
				// The Python runs the PR's git, as subprocess searches every folder; the C# must not.
				Assert.Equal(which == "Python", File.Exists(marker));
				File.Delete(marker);
			}, workingDirectory: repo.Path);
		}
	}

	[Fact]
	public void DiffStep_NoAbsoluteGitStarts_TheCSharpRunsNoGitByItsBareName()
	{
		using var repo = new DiffRepo();
		var head = HelperAndItsUser(repo);
		var marker = Path.Combine(repo.Folder("marker"), "ran");
		PrPrograms.Plant(repo.Path, "git", RequiredTools.Require("git"), marker);
		var output = Path.Combine(repo.Folder("output"), "output");
		File.WriteAllText(output, "");
		// Every absolute folder fails once git diff --name-only has run: the tools, which have no git, and the one whose git goes away.
		// No relative folder, so neither run looks in the checkout unless it falls back to the bare name (River's M6 on #237).
		var env = GitsOnPath(repo, [PathGit.NoInterpreter], firstGoesAway: true);
		env["GITHUB_OUTPUT"] = output;
		env["BASE_SHA"] = repo.Base;
		env["HEAD_SHA"] = head;

		Steps.RunEach(WithLimits(Step), env, (which, result) =>
		{
			Assert.False(File.Exists(marker), $"{which} ran the PR's git: {(File.Exists(marker) ? File.ReadAllText(marker) : "")}");
			Assert.True(result.ExitCode == 0, which + ": " + result.Stdout + result.Stderr);
			Assert.Contains("::warning::Couldn't find the files around the change (FileNotFoundError), so the review reads the changed files only.",
				result.Stdout, StringComparison.Ordinal);
		}, workingDirectory: repo.Path);
	}
}
