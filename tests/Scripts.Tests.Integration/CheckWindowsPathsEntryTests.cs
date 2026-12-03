using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// check_windows_paths.cs's exit code, from the built entry file, as Hook tests runs it (#229, #271). CI fails the step on the exit code
// alone: an ::error:: line is an annotation and fails nothing, so an entry that printed its findings and exited 0 would pass the step
// (River's finding on #249, decision 64ffba9b). Scripts.Tests.Unit's CheckWindowsPathsTests checks the logic's findings; these check that
// the entry passes its code on, for a finding, a clean tree, a git that fails and a usage error.
//
// Each runs on a throwaway repo in a temporary folder, with a copy of this repository's global.json beside it. The paths go into its index
// only, never onto the disk, as CheckWindowsPathsTests' do: git ls-files reads the index, and a name Windows can't hold can't be a file
// there. Every git, the fixture's and the entry's, runs under EntryScripts.GitIsolated.
public sealed class CheckWindowsPathsEntryTests : IDisposable
{
	const string Rules = "tests/Architecture.Tests/Rules/WindowsPathRule.cs";

	readonly string tmp = Directory.CreateTempSubdirectory("check-windows-paths-entry.").FullName;

	readonly Dictionary<string, string> environment;

	public CheckWindowsPathsEntryTests()
	{
		EntryScripts.CopyGlobalJson(tmp);
		environment = EntryScripts.GitIsolated(tmp);
	}

	public void Dispose() => Directory.Delete(tmp, recursive: true);

	// Runs git in cwd and returns its stdout; a failure fails the test with git's stderr.
	async Task<string> GitAsync(string cwd, string[] args, CancellationToken cancellation, string? stdin = null)
	{
		var ran = await Tool.RunAsync("git", ["-c", "user.name=Test", "-c", "user.email=test@example.test", .. args], cwd, environment,
			stdin is null ? null : System.Text.Encoding.UTF8.GetBytes(stdin), TimeSpan.FromSeconds(60), cancellation);
		Assert.True(ran.Code == 0, $"git {string.Join(" ", args)} exited {ran.Code?.ToString() ?? "(timed out)"}: {ran.StderrText}");
		return ran.StdoutText;
	}

	// A repo, tmp/repo, whose index holds docs/guide.md and the paths given, each an entry for one blob. core.protectNTFS off lets a name
	// Windows forbids in; core.ignoreCase off keeps a case twin its own entry.
	async Task<string> RepoAsync(CancellationToken cancellation, params string[] paths)
	{
		var repo = Path.Join(tmp, "repo");
		Directory.CreateDirectory(repo);
		await GitAsync(repo, ["init", "-q", "-b", "main"], cancellation);
		var blob = (await GitAsync(repo, ["hash-object", "-w", "--stdin"], cancellation, "x\n")).Trim();
		string[] tracked = ["docs/guide.md", .. paths];
		foreach (var path in tracked)
			await GitAsync(repo, ["-c", "core.protectNTFS=false", "-c", "core.ignoreCase=false", "update-index", "--add", "--cacheinfo", $"100644,{blob},{path}"], cancellation);
		Assert.Equal(tracked.Order(StringComparer.Ordinal), (await GitAsync(repo, ["ls-files", "-z"], cancellation)).Split('\0', StringSplitOptions.RemoveEmptyEntries));
		return repo;
	}

	Task<Ran> RunAsync(CancellationToken cancellation, params string[] args) =>
		EntryScripts.RunAsync("check_windows_paths", args, tmp, cancellation, environment);

	[Fact(Timeout = 300_000)]
	public async Task Entry_EveryPathCanBeCheckedOut_ExitsZero()
	{
		await RepoAsync(TestContext.Current.CancellationToken, "docs/notes.md");

		var ran = await RunAsync(TestContext.Current.CancellationToken, "--root", "repo");

		Assert.Equal(0, ran.Code);
		Assert.Equal("All 2 tracked paths can be checked out on Windows.\n", ran.StdoutText);
		Assert.Equal("", ran.StderrText);
	}

	// The issue's case: a name Windows can't hold is a finding, and the entry exits 1 with it, not only prints it.
	[Fact(Timeout = 300_000)]
	public async Task Entry_APathWindowsCantHold_ExitsOne()
	{
		await RepoAsync(TestContext.Current.CancellationToken, "docs/a:b.md");

		var ran = await RunAsync(TestContext.Current.CancellationToken, "--root", "repo");

		Assert.Equal(1, ran.Code);
		Assert.Equal(
			"::error::docs/a:b.md: 'a:b.md' holds ':', which Windows forbids in a name\n" +
			$"::error::Windows can't check out this tree: 1 finding among 2 tracked paths. {Rules} has the rules.\n",
			ran.StdoutText);
	}

	// The gate failing to run holds too: a --root git can't read is exit 1, not a pass on no paths.
	[Fact(Timeout = 300_000)]
	public async Task Entry_ARootThatIsntARepository_ExitsOne()
	{
		Directory.CreateDirectory(Path.Join(tmp, "empty"));

		var ran = await RunAsync(TestContext.Current.CancellationToken, "--root", "empty");

		Assert.Equal(1, ran.Code);
		Assert.Contains("git", ran.StderrText, StringComparison.Ordinal);
		Assert.DoesNotContain("can be checked out", ran.StdoutText, StringComparison.Ordinal);
	}

	// A usage error is argparse's exit 2, passed on as it is.
	[Fact(Timeout = 300_000)]
	public async Task Entry_NoRoot_ExitsTwo()
	{
		var ran = await RunAsync(TestContext.Current.CancellationToken);

		Assert.Equal(2, ran.Code);
		Assert.Contains("--root", ran.StderrText, StringComparison.Ordinal);
	}
}
