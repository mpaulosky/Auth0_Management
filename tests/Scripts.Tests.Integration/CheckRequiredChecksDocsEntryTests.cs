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

	// This repository's Required checks bullet, its first line through its last continuation line.
	static (string Process, string Bullet) RepoBullet()
	{
		var process = RepoProcess();
		var start = process.IndexOf("- **Required checks:**", StringComparison.Ordinal);
		Assert.True(start >= 0, "docs/PROCESS.md has no Required checks bullet");
		var end = start;
		while ((end = process.IndexOf('\n', end) + 1) > 0 && process[end..].StartsWith("  ", StringComparison.Ordinal))
		{
		}

		Assert.True(end > start, "docs/PROCESS.md's Required checks bullet has no end");
		return (process, process[start..end]);
	}

	// The probes of Mal's F3 and River's F2b on #249, on this repository's doc. P3: its bullet only in a comment. Each other probe keeps the
	// right bullet and adds a wrong one, PR size left out, with the label respelled: below the right one in a comment, or after it.
	public static TheoryData<string, string> Probes()
	{
		TheoryData<string, string> probes = new() { { "P3", "" } };
		foreach (var label in new[] { "P4 **Required Checks:**", "**Required checks**:", "**R\u0435quired checks:**", "**Required\u00A0checks:**",
			"**Requ\u200Bired checks:**", "__Required checks:__" })
		{
			probes.Add("comment", label);
			probes.Add("second", label);
		}

		// Mal's F4 and River's F1-F4 on #249 at d9ded10: spellings GitHub renders as the label, each a second, visible bullet.
		foreach (var label in new[]
		{
			"**Required checks&colon;**", "**Required checks\\:**", "**Req<!-- -->uired checks:**", "**Re<!-- -->quired checks:**",
			"**Required** **checks:**", "**Required _checks_:**", "**Req**uired checks:", "**[Required](https://example.com) checks:**",
			"**`Required` checks:**", "[Required checks](#x):", "**Required ![x](x.png) checks:**",
			"**Required <span title=\"x\">checks</span>:**", "**Required <span class=\"x\">checks:</span>**",
			"**Required checks<b id=\"x\">:</b>**",
		})
			probes.Add("second", label);

		// Mal's F7 and F8 on #249 at 115a44d: a wrong list, PR size left out, after the right bullet in a shape that isn't a "- " bullet.
		// Each counts under Q93 1: any "required checks" a reader sees is a label.
		const string List = "Build Solution, Test Suite, Hook tests and PR watcher script tests.";
		foreach (var block in new[]
		{
			$"| Setting | Value |\n| --- | --- |\n| Merge method | squash |\n| Required checks | {List} |",
			$"| Branch | Required checks |\n| --- | --- |\n| main | {List} |",
			$"| Setting | Value |\n| --- | --- |\n| **Required checks** | {List} |",
			$"Settings for main.\\\n**Required checks** - {List}",
			$"Settings for main.  \n**Required checks** -- {List}",
			$"Settings for main.<br>\n**Required checks** = {List}",
			$"The branch whose **Required checks** - {List} - run.",
			$"Some text.\n## Required checks\n{List}",
			$"Some text.\n> Required checks {List}",
			$"See the **Required checks&#0058;** {List}",
			$"See the **Re&#0113;uired checks:** {List}",
			$"See the **Required<?x?> checks:** {List}",
			// River's M21 on #249 at 115a44d: a declaration GitHub hides.
			$"- **Req<!X y>uired checks:** {List}",
			$"See the **Required ![x][img] checks:** {List}\n\n[img]: x.png",
			$"See the **[Required](#a\n  \"t\") checks:** {List}",
		})
			probes.Add("block", block);

		return probes;
	}

	[Theory(Timeout = 300_000)]
	[MemberData(nameof(Probes))]
	public async Task Entry_AProbe_ExitsOne(string form, string label)
	{
		var (process, bullet) = RepoBullet();
		Assert.Contains(" PR size,", bullet, StringComparison.Ordinal);
		var wrong = bullet.Replace(" PR size,", "", StringComparison.Ordinal)
			.Replace("**Required checks:**", label.Replace("P4 ", "", StringComparison.Ordinal), StringComparison.Ordinal);
		var probe = form switch
		{
			"P3" => process.Replace(bullet, $"<!--\n{bullet}-->\n", StringComparison.Ordinal),
			"comment" => process.Replace(bullet, $"<!--\n{bullet}-->\n\n{wrong}", StringComparison.Ordinal),
			"block" => process.Replace(bullet, $"{bullet}\n{label}\n\n", StringComparison.Ordinal),
			_ => process.Replace(bullet, $"{bullet}\n{wrong}", StringComparison.Ordinal),
		};
		Assert.NotEqual(process, probe);

		var ran = await RunAsync(probe, TestContext.Current.CancellationToken);

		Assert.Equal(1, ran.Code);
		Assert.Contains("::error::", ran.StdoutText, StringComparison.Ordinal);
	}
}
