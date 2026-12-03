namespace Scripts.Tests.Integration;

// check_required_checks_docs.cs's exit code, from the built entry file, as Hook tests runs it (#239). CI fails the step on the exit code
// alone: an ::error:: line is an annotation and fails nothing. Scripts.Tests.Unit's CheckRequiredChecksDocsTests checks the logic's
// findings; these check that the entry passes its code on. Each runs on a copy of this repository's docs/PROCESS.md and ci.yml.
public sealed class CheckRequiredChecksDocsEntryTests : IDisposable
{
	readonly string tmp = Directory.CreateTempSubdirectory("check-required-checks-docs-entry.").FullName;

	public CheckRequiredChecksDocsEntryTests()
	{
		EntryScripts.CopyGlobalJson(tmp);
		Directory.CreateDirectory(Path.Join(tmp, "docs"));
		Directory.CreateDirectory(Path.Join(tmp, ".github", "workflows"));
		File.Copy(Repo.Path(".github", "workflows", "ci.yml"), Path.Join(tmp, ".github", "workflows", "ci.yml"));
	}

	public void Dispose() => Directory.Delete(tmp, recursive: true);

	static string RepoProcess() => File.ReadAllText(Repo.Path("docs", "PROCESS.md"));

	Task<Parity.Ran> RunAsync(string process, CancellationToken cancellation)
	{
		File.WriteAllText(Path.Join(tmp, "docs", "PROCESS.md"), process);
		return EntryScripts.RunAsync("check_required_checks_docs", ["--root", "."], tmp, cancellation);
	}

	[Fact(Timeout = 300_000)]
	public async Task Entry_ThisRepositorysList_ExitsZero()
	{
		var ran = await RunAsync(RepoProcess(), TestContext.Current.CancellationToken);

		Assert.Equal(0, ran.Code);
		Assert.Equal("docs/PROCESS.md names the 15 checks main-rules requires.\n", ran.StdoutText);
	}

	[Fact(Timeout = 300_000)]
	public async Task Entry_AListLeavingACheckOut_ExitsOne()
	{
		var process = RepoProcess();
		Assert.Contains(" PR size,", process, StringComparison.Ordinal);

		var ran = await RunAsync(process.Replace(" PR size,", "", StringComparison.Ordinal), TestContext.Current.CancellationToken);

		Assert.Equal(1, ran.Code);
		Assert.Contains("::error::docs/PROCESS.md's Required checks bullet leaves out PR size, which main-rules requires\n", ran.StdoutText,
			StringComparison.Ordinal);
	}
}
