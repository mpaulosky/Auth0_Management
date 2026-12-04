namespace Baseline.Tests;

// ReleasePost's forbidden-term helpers (#204, #206) when what they run on fails: TMPDIR they can't make a scratch folder in, and a PATH with
// no bash or git on it. Each says so with a warning and never throws, so WritePost still writes the post, and check-blog-posts.sh, which
// the docs job runs next, still checks it. They set TMPDIR and PATH in the test host's environment, so they run alone, in
// ReleasePostTimingTests' collection, after the parallel tests.
[Collection(nameof(ReleasePostTimingTests))]
public sealed class ReleasePostScratchTests : IDisposable
{
	readonly string tmp = Directory.CreateTempSubdirectory("release-post-scratch.").FullName;

	public void Dispose() => Directory.Delete(tmp, true);

	const string PinsCouldntRun =
			"::warning::config-pins.test.sh --terms-only couldn't run (exit -1), so no line of PR #42's post was removed; check-blog-posts.sh still checks it.\n";

	const string SummaryDropped = "::warning::PR #42's AI summary fails check-blog-posts.sh once written; writing the post without it.\n";

	// Runs act with the variable set to value, and puts it back after.
	static void With(string variable, string value, Action act)
	{
		var before = Environment.GetEnvironmentVariable(variable);
		Environment.SetEnvironmentVariable(variable, value);
		try
		{
			act();
		}
		finally
		{
			Environment.SetEnvironmentVariable(variable, before);
		}
	}

	// TMPDIR a scratch folder can't be made in: a folder that isn't there, and a file.
	string BadTmpDir(string kind)
	{
		var path = Path.Join(tmp, "tmpdir");
		if (kind == "file")
			File.WriteAllText(path, "");
		return path;
	}

	// The pins never run, so nothing is removed, after a warning; the post comes back as given.
	[Theory]
	[InlineData("missing")]
	[InlineData("file")]
	public void RedactTerms_NoScratchFolder_WarnsAndReturnsThePost(string kind)
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var tmpdir = BadTmpDir(kind);
		StringWriter log = new();
		var post = $"# T\n\nNames {ReleasePostTests.Term}.\n";
		string? redacted = null;

		With("TMPDIR", tmpdir, () => redacted = ReleasePost.RedactTerms(post, tmp, 42, log));

		Assert.Equal(post, redacted);
		Assert.Equal(PinsCouldntRun, log.ToString());
	}

	// The summary can't be checked, so it's dropped, after a warning.
	[Theory]
	[InlineData("missing")]
	[InlineData("file")]
	public void SummaryPassesPostChecks_NoScratchFolder_DropsTheSummaryWithAWarning(string kind)
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var tmpdir = BadTmpDir(kind);
		StringWriter log = new();
		var passes = true;

		With("TMPDIR", tmpdir, () => passes = ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));

		Assert.False(passes);
		Assert.Equal(SummaryDropped, log.ToString());
	}

	// The title can't be checked, so it's kept: RedactTerms then warns for the post.
	[Fact]
	public void TitleNamesATerm_NoScratchFolder_IsFalse()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var tmpdir = BadTmpDir("missing");
		var names = true;

		With("TMPDIR", tmpdir, () => names = ReleasePost.TitleNamesATerm($"feat: Add {ReleasePostTests.Term}", "2026-09-24", 42, tmp));

		Assert.False(names);
	}

	// End to end: WritePost still writes the post, without the summary it couldn't check, and says why.
	[Fact]
	public void WritePost_NoScratchFolder_WritesThePostWithWarnings()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var tmpdir = BadTmpDir("missing");
		StringWriter log = new();
		var post = "";

		With("TMPDIR", tmpdir, () => post = ReleasePostTests.WriteTermPost(tmp, "It adds a theme.", log));

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains(SummaryDropped, log.ToString());
		Assert.Contains(PinsCouldntRun, log.ToString());
	}

	// A PATH with no git or bash on it: neither helper can start its process, and each says so instead of throwing.
	[Fact]
	public void RedactTerms_NoProcessCanStart_WarnsAndReturnsThePost()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		StringWriter log = new();
		var post = $"# T\n\nNames {ReleasePostTests.Term}.\n";
		string? redacted = null;

		With("PATH", Path.Join(tmp, "no-bin"), () => redacted = ReleasePost.RedactTerms(post, tmp, 42, log));

		Assert.Equal(post, redacted);
		Assert.Equal(PinsCouldntRun, log.ToString());
	}

	[Fact]
	public void SummaryPassesPostChecks_NoProcessCanStart_DropsTheSummaryWithAWarning()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		StringWriter log = new();
		var passes = true;

		With("PATH", Path.Join(tmp, "no-bin"), () => passes = ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));

		Assert.False(passes);
		Assert.Equal(SummaryDropped, log.ToString());
	}

	// A PATH whose git and bash are found but can't be executed (no ELF header, no #! line), so starting one fails with a Win32Exception,
	// not the FileNotFoundException of a PATH without them.
	string UnrunnableBin()
	{
		var bin = Path.Join(tmp, "bin");
		Directory.CreateDirectory(bin);
		foreach (var name in new[] { "git", "bash" })
		{
			var path = Workflows.Tests.Support.Executables.Write(Path.Join(bin, name), "not a program\n");
			// Without an execute bit the start fails for that reason instead, and the test no longer shows a file that can't be run.
			if (!OperatingSystem.IsWindows())
				Assert.True(File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserExecute), $"{path} has no execute bit");
		}
		return bin;
	}

	[Fact]
	public void RedactTerms_AProgramThatCantStart_WarnsAndReturnsThePost()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var bin = UnrunnableBin();
		StringWriter log = new();
		var post = $"# T\n\nNames {ReleasePostTests.Term}.\n";
		string? redacted = null;

		With("PATH", bin, () => redacted = ReleasePost.RedactTerms(post, tmp, 42, log));

		Assert.Equal(post, redacted);
		Assert.Equal(PinsCouldntRun, log.ToString());
	}

	[Fact]
	public void SummaryPassesPostChecks_AProgramThatCantStart_DropsTheSummaryWithAWarning()
	{
		ReleasePostTests.MakeTermRepo(tmp);
		var bin = UnrunnableBin();
		StringWriter log = new();
		var passes = true;

		With("PATH", bin, () => passes = ReleasePost.SummaryPassesPostChecks("It adds a theme.", tmp, 42, log));

		Assert.False(passes);
		Assert.Equal(SummaryDropped, log.ToString());
	}
}
