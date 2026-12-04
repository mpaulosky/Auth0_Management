using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// check_windows_paths.cs's exit code, from the built entry file (#229, #271). Hook tests builds main's copy of this entry and fails its
// step on the program's exit code alone (#256): an ::error:: line is an annotation and fails nothing, so an entry that printed its
// findings and exited 0 would pass the step, on every PR once it merged (River's finding on #249, decision 64ffba9b). Scripts.Tests.Unit's CheckWindowsPathsTests checks the logic's findings; these check that
// the entry passes its code on: for a finding, a clean tree, a git that fails, a git that isn't there and a usage error. One more runs
// the entry under a caller's GIT_DIR, GIT_INDEX_FILE and broken git config. The rest check EntryScripts.GitIsolated and DotnetDataHome
// themselves, and that the entry's run finds its build whether the caller sets XDG_DATA_HOME or not (River's F1 on #335).
//
// Each test has a temporary folder, tmp, the ceiling of every git it runs, holding a copy of this repository's global.json, so dotnet
// picks the SDK that built the entry. The tests that need a repo make a throwaway one in it whose paths go into its index only, never
// onto the disk, as CheckWindowsPathsTests' do: git ls-files reads the index, and a name Windows can't hold can't be a file there. The
// not-a-repository test makes tmp itself a repo. Every git, the fixture's and the entry's, runs under EntryScripts.GitIsolated.
public sealed class CheckWindowsPathsEntryTests : IDisposable
{
	const string Rules = "tests/Architecture.Tests/Rules/WindowsPathRule.cs";

	readonly string tmp;

	readonly Dictionary<string, string> environment;

	public CheckWindowsPathsEntryTests()
	{
		tmp = Directory.CreateTempSubdirectory("check-windows-paths-entry.").FullName;
		try
		{
			EntryScripts.CopyGlobalJson(tmp);
			environment = EntryScripts.GitIsolated(Directory.CreateDirectory(Path.Join(tmp, "home")).FullName, tmp);
		}
		catch
		{
			// xUnit disposes no instance whose constructor threw, so the folder goes here.
			Directory.Delete(tmp, recursive: true);
			throw;
		}
	}

	public void Dispose() => Directory.Delete(tmp, recursive: true);

	// Runs git in cwd and returns its stdout; a failure fails the test with git's stderr.
	async Task<string> GitAsync(string cwd, string[] args, CancellationToken cancellation, string? stdin = null)
	{
		var ran = await Tool.RunAsync("git", args, cwd, environment, stdin is null ? null : System.Text.Encoding.UTF8.GetBytes(stdin),
			TimeSpan.FromSeconds(60), cancellation);
		Assert.True(ran.Code == 0, $"git {string.Join(" ", args)} exited {ran.Code?.ToString() ?? "(timed out)"}: {ran.StderrText}");
		return ran.StdoutText;
	}

	// A repo, tmp/<name>, whose index holds docs/guide.md and the paths given, each an entry for one blob. core.protectNTFS off lets a
	// name Windows forbids in; core.ignoreCase off keeps a case twin its own entry.
	async Task<string> RepoAsync(CancellationToken cancellation, string name, params string[] paths)
	{
		var repo = Directory.CreateDirectory(Path.Join(tmp, name)).FullName;
		await GitAsync(repo, ["init", "-q", "-b", "main"], cancellation);
		var blob = (await GitAsync(repo, ["hash-object", "-w", "--stdin"], cancellation, "x\n")).Trim();
		string[] tracked = ["docs/guide.md", .. paths];
		foreach (var path in tracked)
			await GitAsync(repo, ["-c", "core.protectNTFS=false", "-c", "core.ignoreCase=false", "update-index", "--add", "--cacheinfo", $"100644,{blob},{path}"], cancellation);
		Assert.Equal(tracked.Order(StringComparer.Ordinal), (await GitAsync(repo, ["ls-files", "-z"], cancellation)).Split('\0', StringSplitOptions.RemoveEmptyEntries));
		return repo;
	}

	Task<Ran> RunAsync(CancellationToken cancellation, IReadOnlyDictionary<string, string> env, params string[] args) =>
		EntryScripts.RunAsync("check_windows_paths", args, tmp, cancellation, env);

	[Fact(Timeout = 300_000)]
	public async Task Entry_EveryPathCanBeCheckedOut_ExitsZero()
	{
		var cancellation = TestContext.Current.CancellationToken;
		await RepoAsync(cancellation, "repo", "docs/notes.md");

		var ran = await RunAsync(cancellation, environment, "--root", "repo");

		Assert.Equal(0, ran.Code);
		Assert.Equal("All 2 tracked paths can be checked out on Windows.\n", ran.StdoutText);
		Assert.Equal("", ran.StderrText);
	}

	// The issue's case: a name Windows can't hold is a finding, and the entry exits 1 with it, not only prints it.
	[Fact(Timeout = 300_000)]
	public async Task Entry_APathWindowsCantHold_ExitsOne()
	{
		var cancellation = TestContext.Current.CancellationToken;
		await RepoAsync(cancellation, "repo", "docs/a:b.md");

		var ran = await RunAsync(cancellation, environment, "--root", "repo");

		Assert.Equal(1, ran.Code);
		Assert.Equal(
			"::error::docs/a:b.md: 'a:b.md' holds ':', which Windows forbids in a name\n" +
			$"::error::Windows can't check out this tree: 1 finding among 2 tracked paths. {Rules} has the rules.\n",
			ran.StdoutText);
	}

	// The gate failing to run holds too: a --root git can't read is exit 1 with git's error, not a pass on no paths. tmp, the ceiling, is
	// a repository itself, so a git that ignored the ceiling would find it and list nothing.
	[Fact(Timeout = 300_000)]
	public async Task Entry_ARootThatIsntARepository_ExitsOne()
	{
		var cancellation = TestContext.Current.CancellationToken;
		await GitAsync(tmp, ["init", "-q", "-b", "main"], cancellation);
		Directory.CreateDirectory(Path.Join(tmp, "empty"));

		var ran = await RunAsync(cancellation, environment, "--root", "empty");

		Assert.Equal(1, ran.Code);
		Assert.StartsWith("CalledProcessError: Command 'git -C empty ls-files -z' returned non-zero exit status 128. It said: ", ran.StderrText,
			StringComparison.Ordinal);
		Assert.Equal("", ran.StdoutText);
	}

	// A git that can't start holds as well: with PATH a folder holding only a link to the dotnet host (the
	// host's own folder, such as /usr/bin, can hold git), Script.Which finds no git and the entry exits 1. This is
	// also the environment RunAsync is given reaching the entry: with the caller's own PATH, git is found and the clean tree passes.
	[Fact(Timeout = 300_000)]
	public async Task Entry_NoGitOnPath_ExitsOne()
	{
		var cancellation = TestContext.Current.CancellationToken;
		await RepoAsync(cancellation, "repo");
		var bin = Directory.CreateDirectory(Path.Join(tmp, "bin")).FullName;
		File.CreateSymbolicLink(Path.Join(bin, "dotnet"), ScriptBuilds.Dotnet);
		var noGit = new Dictionary<string, string>(environment, StringComparer.Ordinal) { ["PATH"] = bin };

		var ran = await RunAsync(cancellation, noGit, "--root", "repo");

		Assert.Equal(1, ran.Code);
		Assert.StartsWith("FileNotFoundException: git isn't on PATH", ran.StderrText, StringComparison.Ordinal);
		Assert.Equal("", ran.StdoutText);
	}

	// A usage error is argparse's exit 2, passed on as it is.
	[Fact(Timeout = 300_000)]
	public async Task Entry_NoRoot_ExitsTwo()
	{
		var ran = await RunAsync(TestContext.Current.CancellationToken, environment);

		Assert.Equal(2, ran.Code);
		Assert.Contains("--root", ran.StderrText, StringComparison.Ordinal);
		Assert.Equal("", ran.StdoutText);
	}

	// The caller's GIT_DIR, GIT_INDEX_FILE and a home whose git config git can't read don't reach the entry's git: GitIsolated drops the
	// first two, and its own home and GIT_CONFIG_GLOBAL each keep the config out (GitIsolated_DropsTheCallersGitVariables_AndAddsItsOwn pins both). Both repos are made under the
	// class's environment first; only the entry runs under the caller's. The decoy repo's index holds no finding, so a git that read it
	// would pass the tree, and a git that read the broken config would fail.
	[Fact(Timeout = 300_000)]
	public async Task Entry_UnderTheCallersGitVariablesAndConfig_SeesOnlyTheFixture()
	{
		var cancellation = TestContext.Current.CancellationToken;
		var decoy = await RepoAsync(cancellation, "decoy");
		await RepoAsync(cancellation, "repo", "docs/a:b.md");
		var callersHome = Directory.CreateDirectory(Path.Join(tmp, "callers-home")).FullName;
		File.WriteAllText(Path.Join(callersHome, ".gitconfig"), "[core\n");
		Directory.CreateDirectory(Path.Join(callersHome, ".config", "git"));
		File.WriteAllText(Path.Join(callersHome, ".config", "git", "config"), "[core\n");
		var callers = ScriptBuilds.BuildEnvironment();
		callers["GIT_DIR"] = Path.Join(decoy, ".git");
		callers["GIT_INDEX_FILE"] = Path.Join(decoy, ".git", "index");
		callers["HOME"] = callersHome;
		callers["XDG_CONFIG_HOME"] = Path.Join(callersHome, ".config");

		var ran = await RunAsync(cancellation, EntryScripts.GitIsolated(Path.Join(tmp, "home"), tmp, callers), "--root", "repo");

		Assert.Equal(1, ran.Code);
		Assert.Equal(
			"::error::docs/a:b.md: 'a:b.md' holds ':', which Windows forbids in a name\n" +
			$"::error::Windows can't check out this tree: 1 finding among 2 tracked paths. {Rules} has the rules.\n",
			ran.StdoutText);
	}

	// GitIsolated keeps the caller's other variables and PATH, drops each of its GIT_* variables, and puts GitEnvironment.Isolated's on
	// top, with the ceiling and the build's XDG_DATA_HOME.
	[Fact]
	public void GitIsolated_DropsTheCallersGitVariables_AndAddsItsOwn()
	{
		var home = Path.Join(tmp, "home");
		Dictionary<string, string> callers = new(StringComparer.Ordinal)
		{
			["PATH"] = "/caller/bin",
			["KEEP"] = "kept",
			["HOME"] = "/caller",
			["XDG_CONFIG_HOME"] = "/caller/.config",
			["GIT_DIR"] = "/caller/.git",
			["GIT_INDEX_FILE"] = "/caller/.git/index",
			["GIT_WORK_TREE"] = "/caller",
			["GIT_CONFIG_PARAMETERS"] = "'core.fsmonitor'='touch /tmp/x'",
			["GIT_CONFIG_SYSTEM"] = "/caller/gitconfig",
			["GIT_CONFIG_KEY_1"] = "core.fsmonitor",
		};

		var isolated = EntryScripts.GitIsolated(home, "/ceiling", callers);

		Dictionary<string, string> expected = new(Workflows.Tests.Support.GitEnvironment.Isolated(home), StringComparer.Ordinal)
		{
			["PATH"] = "/caller/bin",
			["KEEP"] = "kept",
			["GIT_CEILING_DIRECTORIES"] = "/ceiling",
			["XDG_DATA_HOME"] = EntryScripts.BuildDataHome(),
		};
		Assert.Equal(expected.OrderBy(pair => pair.Key, StringComparer.Ordinal), isolated.OrderBy(pair => pair.Key, StringComparer.Ordinal));
		Assert.Equal("/dev/null", isolated["GIT_CONFIG_GLOBAL"]);
		Assert.Equal("1", isolated["GIT_CONFIG_NOSYSTEM"]);
		Assert.Equal(home, isolated["HOME"]);
	}

	// `dotnet run --no-build --file` finds the entry's build under the dotnet data folder of its own environment (DotnetDataHome).
	// GitIsolated replaces HOME, so a run that took its data folder from HOME would look under the isolated home and find no build: CI's
	// runner sets no XDG_DATA_HOME (River's F1 on #335). A caller's XDG_DATA_HOME naming another folder would miss it as well. So
	// GitIsolated sets XDG_DATA_HOME to the build's data folder whatever the caller has: none, one dotnet ignores (empty or relative), or
	// another folder. git reads no XDG_DATA_HOME, so the isolation holds.
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("relative/data")]
	[InlineData("/caller/data")]
	public void GitIsolated_SetsTheBuildsDataFolder_WhateverTheCallerHas(string? callersXdgDataHome)
	{
		Dictionary<string, string> callers = new(StringComparer.Ordinal) { ["PATH"] = "/caller/bin", ["HOME"] = "/caller" };
		if (callersXdgDataHome is not null)
			callers["XDG_DATA_HOME"] = callersXdgDataHome;

		var isolated = EntryScripts.GitIsolated(Path.Join(tmp, "home"), "/ceiling", callers);

		Assert.Equal(EntryScripts.BuildDataHome(), isolated["XDG_DATA_HOME"]);
		Assert.Equal(Path.Join(tmp, "home"), isolated["HOME"]);
	}

	// DotnetDataHome follows .NET's LocalApplicationData on Linux: an absolute XDG_DATA_HOME, else HOME/.local/share (an empty or relative
	// XDG_DATA_HOME counts as none). Entry_FindsTheBuild_WhereDotnetDataHomeSays checks that rule against dotnet itself.
	[Theory]
	[InlineData("/caller/data", "/caller/data")]
	[InlineData(null, "/caller/.local/share")]
	[InlineData("", "/caller/.local/share")]
	[InlineData("relative/data", "/caller/.local/share")]
	public void DotnetDataHome_IsAnAbsoluteXdgDataHome_ElseHomesLocalShare(string? xdgDataHome, string expected)
	{
		Dictionary<string, string> environment = new(StringComparer.Ordinal) { ["HOME"] = "/caller" };
		if (xdgDataHome is not null)
			environment["XDG_DATA_HOME"] = xdgDataHome;

		Assert.Equal(expected, EntryScripts.DotnetDataHome(environment));
	}

	// With neither an absolute XDG_DATA_HOME nor a HOME, .NET falls back to the passwd entry, which DotnetDataHome can't read from an
	// environment, so it throws rather than name a folder the build may not be in.
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void DotnetDataHome_WithNoHomeAndNoXdgDataHome_Throws(string? home)
	{
		Dictionary<string, string> environment = new(StringComparer.Ordinal) { ["XDG_DATA_HOME"] = "relative/data" };
		if (home is not null)
			environment["HOME"] = home;

		var thrown = Assert.Throws<ArgumentException>(() => EntryScripts.DotnetDataHome(environment));

		Assert.Contains("XDG_DATA_HOME", thrown.Message, StringComparison.Ordinal);
	}

	// The run finds the build whatever the caller's XDG_DATA_HOME, which each case sets or unsets itself, so the shell's doesn't matter.
	// GitIsolated's HOME is tmp/home, which holds no build. Unset, a run that kept no XDG_DATA_HOME would look under it (CI's case, River's
	// F1 on #335); set, it names an empty folder, which a run that kept the caller's value would look in. Only a run in the build's data
	// folder starts the entry and gets argparse's exit 2.
	[Theory(Timeout = 300_000)]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Entry_WhateverTheCallersXdgDataHome_FindsTheBuild(bool callerSetsXdgDataHome)
	{
		var cancellation = TestContext.Current.CancellationToken;
		var callers = ScriptBuilds.BuildEnvironment();
		if (callerSetsXdgDataHome)
			callers["XDG_DATA_HOME"] = Directory.CreateDirectory(Path.Join(tmp, "callers-data")).FullName;
		else
			callers.Remove("XDG_DATA_HOME");

		var ran = await RunAsync(cancellation, EntryScripts.GitIsolated(Path.Join(tmp, "home"), tmp, callers));

		Assert.Equal(2, ran.Code);
		Assert.Contains("--root", ran.StderrText, StringComparison.Ordinal);
		Assert.Equal("", ran.StdoutText);
	}

	// DotnetDataHome's rule, checked against `dotnet run --no-build --file` itself, with no GitIsolated: each case runs the entry with HOME
	// and XDG_DATA_HOME as given. linked is a HOME whose .local/share is a link to the build's data folder, and empty a folder with nothing
	// in it. The run starts the entry (argparse's exit 2) exactly when DotnetDataHome names the folder the link or the variable points at.
	// An empty or a relative XDG_DATA_HOME counts as none (the relative one would name tmp/relative/data, which is empty); an absolute
	// one wins over HOME either way.
	[Theory(Timeout = 300_000)]
	[InlineData(null, "linked", true)]
	[InlineData("", "linked", true)]
	[InlineData("relative/data", "linked", true)]
	[InlineData("build", "empty", true)]
	[InlineData("empty", "linked", false)]
	public async Task Entry_FindsTheBuild_WhereDotnetDataHomeSays(string? xdgDataHome, string home, bool starts)
	{
		var cancellation = TestContext.Current.CancellationToken;
		var linked = Directory.CreateDirectory(Path.Join(tmp, "linked", ".local")).Parent!.FullName;
		File.CreateSymbolicLink(Path.Join(linked, ".local", "share"), EntryScripts.BuildDataHome());
		var empty = Directory.CreateDirectory(Path.Join(tmp, "empty")).FullName;
		Directory.CreateDirectory(Path.Join(tmp, "relative", "data"));
		var environment = ScriptBuilds.BuildEnvironment();
		environment["HOME"] = home == "linked" ? linked : empty;
		if (xdgDataHome is null)
			environment.Remove("XDG_DATA_HOME");
		else
			environment["XDG_DATA_HOME"] = xdgDataHome switch { "build" => EntryScripts.BuildDataHome(), "empty" => empty, _ => xdgDataHome };

		var ran = await RunAsync(cancellation, environment);

		var named = EntryScripts.DotnetDataHome(environment);
		Assert.Equal(starts, named == Path.Join(linked, ".local", "share") || named == EntryScripts.BuildDataHome());
		Assert.Equal(starts ? 2 : 1, ran.Code);
		if (starts)
			Assert.Contains("--root", ran.StderrText, StringComparison.Ordinal);
		Assert.Equal("", ran.StdoutText);
	}
}
