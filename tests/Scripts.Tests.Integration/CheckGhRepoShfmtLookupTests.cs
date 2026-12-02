using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// Which shfmt check_gh_repo runs (River's H1 on #165). .NET's Process.Start looks for a bare program name in the host's folder and then
// in the current directory before PATH, and the gh-repo job runs the checker from the PR's checkout, so a PR could plant an executable
// ./shfmt that answers for the pinned one. The checker must run only a shfmt it finds in an absolute PATH folder, as Python's
// subprocess.run did. Each test runs the built checker as a child process with a cwd and PATH of its own, so the test host's cwd
// never changes under the parallel tests. A planted shfmt prints a marker and leaves a file behind, and neither may appear.
public sealed class CheckGhRepoShfmtLookupTests : IDisposable
{
	const string Marker = "PLANTED-SHFMT-RAN";
	static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

	readonly string tmp = Directory.CreateTempSubdirectory("check-gh-repo-shfmt-lookup.").FullName;
	string Cwd => Path.Join(tmp, "cwd");
	string Repository => Path.Join(tmp, "repo");
	string RanFile => Path.Join(tmp, "planted-ran");

	public CheckGhRepoShfmtLookupTests()
	{
		Directory.CreateDirectory(Cwd);
		Directory.CreateDirectory(Path.Join(Repository, "scripts"));
		File.WriteAllText(Path.Join(Repository, "scripts", "x.sh"), "export GH_REPO=o/r\ngh pr view 1\n");
		// So dotnet picks the SDK that built the checker, though the run is outside the repository.
		File.Copy(Repo.Path("global.json"), Path.Join(tmp, "global.json"));
	}

	public void Dispose() => Directory.Delete(tmp, recursive: true);

	[Fact(Timeout = 300_000)]
	public async Task CheckGhRepo_AShfmtPlantedInItsCwd_IsNeverRun()
	{
		Plant(Path.Join(Cwd, "shfmt"));

		var ran = await RunCheckerAsync(string.Join(':', RealShfmtFolder(), "/usr/bin", "/bin"), TestContext.Current.CancellationToken);

		AssertPlantedNeverRan(ran);
		Assert.Equal(0, ran.Code);
	}

	[Fact(Timeout = 300_000)]
	public async Task CheckGhRepo_AnEmptyAndARelativePathEntryBeforeTheRealShfmt_AreSkipped()
	{
		Plant(Path.Join(Cwd, "shfmt"));
		Plant(Path.Join(Cwd, "rel", "shfmt"));

		var ran = await RunCheckerAsync(string.Join(':', "", "rel", "./rel", RealShfmtFolder(), "/usr/bin", "/bin"), TestContext.Current.CancellationToken);

		AssertPlantedNeverRan(ran);
		Assert.Equal(0, ran.Code);
	}

	[Fact(Timeout = 300_000)]
	public async Task CheckGhRepo_NoShfmtInAnAbsolutePathFolder_FailsAsItCantRunShfmt()
	{
		Plant(Path.Join(Cwd, "shfmt"));
		Plant(Path.Join(Cwd, "rel", "shfmt"));
		var empty = Directory.CreateDirectory(Path.Join(tmp, "empty-bin")).FullName;

		var ran = await RunCheckerAsync(string.Join(':', "", "rel", empty), TestContext.Current.CancellationToken);

		AssertPlantedNeverRan(ran);
		Assert.Equal(2, ran.Code);
		Assert.Contains("check_gh_repo.cs: can't run shfmt (", ran.StderrText, StringComparison.Ordinal);
		Assert.Contains("on PATH (https://github.com/mvdan/sh/releases, or your package manager)", ran.StderrText, StringComparison.Ordinal);
	}

	// A planted shfmt at path: a link to the checked-in fake shfmt, which sources path + ".sh" (written, never run, so no ETXTBSY). It
	// answers like the pinned release, so a checker that ran it would pass, and the marker and the file it leaves are the only trace.
	void Plant(string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path + ".sh",
			$"echo {Marker} >&2\n: > '{RanFile}'\nif [ \"$1\" = --version ]; then echo v3.14.1; else cat > /dev/null; echo '{{}}'; fi\n");
		File.CreateSymbolicLink(path, Repo.Path("tests", "Scripts.Tests.Unit", "CheckGhRepo", "FakeShfmt", "shfmt"));
	}

	static string RealShfmtFolder() =>
		Path.GetDirectoryName(Tool.Which("shfmt") ?? throw new InvalidOperationException("shfmt isn't on PATH: install shfmt v3.14 or a later v3"))!;

	async Task<Ran> RunCheckerAsync(string path, CancellationToken cancellation)
	{
		var entry = await ScriptBuilds.EntryAsync("check_gh_repo");
		var environment = ScriptBuilds.BuildEnvironment();
		environment["PATH"] = path;
		var ran = await Tool.RunAsync(ScriptBuilds.Dotnet, ["run", "--no-build", "--file", entry, "--", "--repo", Repository], Cwd, environment,
			timeout: Limit, cancellation: cancellation);
		Assert.False(ran.TimedOut, $"the checker didn't exit in {Limit}");
		return ran;
	}

	void AssertPlantedNeverRan(Ran ran)
	{
		Assert.DoesNotContain(Marker, ran.StdoutText + ran.StderrText, StringComparison.Ordinal);
		Assert.False(File.Exists(RanFile), $"a planted shfmt ran; stderr:\n{ran.StderrText}");
	}
}
