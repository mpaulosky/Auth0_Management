using System.Numerics;
using System.Text;

namespace Baseline.Tests;

// ReadSummaries (#52): the docs and backfill jobs read the summarize job's artifact as untrusted data. Only a regular file named
// <PR number>.md, for a PR the prompts job listed, of at most 16 KiB of valid UTF-8, is kept. Anything else is left out with a warning
// that names no file, and that PR's post goes out without a summary.
public sealed partial class ReleasePostTests
{
	// A summaries folder under tmp, outside the tree the post is written to.
	string Summaries(params (string Name, string Text)[] files)
	{
		var folder = Path.Join(tmp, "summaries");
		Directory.CreateDirectory(folder);
		foreach (var (name, text) in files)
			File.WriteAllText(Path.Join(folder, name), text);
		return folder;
	}

	static HashSet<BigInteger> Prs(params long[] numbers) => [.. numbers.Select(n => (BigInteger)n)];

	static (Dictionary<long, string>? Read, string Log) ReadSummaries(string? folder, ISet<BigInteger>? prs = null)
	{
		StringWriter log = new();
		var read = ReleasePost.ReadSummaries(folder, prs, log);
		return (read, log.ToString());
	}

	[Fact]
	public void ReadSummaries_NoFolderGiven_IsNull()
	{
		var (read, log) = ReadSummaries(null);

		Assert.Null(read);
		Assert.Equal("", log);
	}

	[Fact]
	public void ReadSummaries_AValidFile_IsKeptStripped()
	{
		var (read, log) = ReadSummaries(Summaries(("42.md", "\n  Adds a theme.\r\nIt's dark.  \n")), Prs(42));

		Assert.Equal("Adds a theme.\nIt's dark.", Assert.Single(read!, pair => pair.Key == 42).Value);
		Assert.DoesNotContain("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_MissingFolder_IsEmpty()
	{
		var (read, log) = ReadSummaries(Path.Join(tmp, "nowhere"), Prs(42));

		Assert.Empty(read!);
		Assert.Contains("::notice::", log);
	}

	public static TheoryData<string> BadNames => ["42.md.sh", "42.txt", "042.md", "-42.md", "42.MD", ".42.md", "4 2.md", "99999999999999999999.md", "４２.md"];

	[Theory]
	[MemberData(nameof(BadNames))]
	public void ReadSummaries_ANameThatIsntAPrNumberDotMd_IsLeftOut_AndNotLogged(string name)
	{
		var (read, log) = ReadSummaries(Summaries((name, "A summary."), ("7.md", "Kept.")), Prs(7, 42));

		Assert.Equal([7L], read!.Keys);
		Assert.Contains("::warning::", log);
		Assert.DoesNotContain(name, log);
	}

	[Fact]
	public void ReadSummaries_APrNotListed_IsLeftOut()
	{
		var (read, log) = ReadSummaries(Summaries(("42.md", "A summary."), ("7.md", "Kept.")), Prs(7));

		Assert.Equal([7L], read!.Keys);
		Assert.Contains("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_AnEmptyList_KeepsNothing()
	{
		var (read, _) = ReadSummaries(Summaries(("42.md", "A summary.")), Prs());

		Assert.Empty(read!);
	}

	[Fact]
	public void ReadSummaries_NoList_KeepsAnyNumber()
	{
		var (read, _) = ReadSummaries(Summaries(("42.md", "A summary.")));

		Assert.Equal([42L], read!.Keys);
	}

	[Fact]
	public void ReadSummaries_ASymlinkedFile_IsLeftOut()
	{
		var outside = Path.Join(tmp, "outside.md");
		File.WriteAllText(outside, "Not from the artifact.");
		var folder = Summaries();
		File.CreateSymbolicLink(Path.Join(folder, "42.md"), outside);

		var (read, log) = ReadSummaries(folder, Prs(42));

		Assert.Empty(read!);
		Assert.Contains("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_ASymlinkedFolder_IsLeftOutWhole()
	{
		var real = Path.Join(tmp, "real");
		Directory.CreateDirectory(real);
		File.WriteAllText(Path.Join(real, "42.md"), "A summary.");
		var link = Path.Join(tmp, "linked");
		Directory.CreateSymbolicLink(link, real);

		var (read, log) = ReadSummaries(link, Prs(42));

		Assert.Empty(read!);
		Assert.Contains("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_AFolderNamedLikeASummary_IsLeftOut()
	{
		var folder = Summaries();
		Directory.CreateDirectory(Path.Join(folder, "42.md"));

		var (read, log) = ReadSummaries(folder, Prs(42));

		Assert.Empty(read!);
		Assert.Contains("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_AFileOutsideTheFolder_IsNeverRead()
	{
		File.WriteAllText(Path.Join(tmp, "42.md"), "Beside the folder.");

		var (read, _) = ReadSummaries(Summaries(), Prs(42));

		Assert.Empty(read!);
	}

	[Theory]
	[InlineData(ReleasePost.SummaryLimit, true)]
	[InlineData(ReleasePost.SummaryLimit + 1, false)]
	public void ReadSummaries_AFileOverTheCap_IsLeftOut(int size, bool kept)
	{
		var (read, _) = ReadSummaries(Summaries(("42.md", new string('a', size))), Prs(42));

		Assert.Equal(kept, read!.ContainsKey(42));
	}

	[Fact]
	public void ReadSummaries_InvalidUtf8_IsLeftOut()
	{
		var folder = Summaries();
		File.WriteAllBytes(Path.Join(folder, "42.md"), [.. Encoding.UTF8.GetBytes("Adds "), 0xff, 0xfe, .. Encoding.UTF8.GetBytes(" a theme.")]);

		var (read, log) = ReadSummaries(folder, Prs(42));

		Assert.Empty(read!);
		Assert.Contains("::warning::", log);
	}

	[Fact]
	public void ReadSummaries_ABlankFile_IsLeftOut()
	{
		var (read, _) = ReadSummaries(Summaries(("42.md", " \n\t\n")), Prs(42));

		Assert.Empty(read!);
	}

	// The post itself: a summary that was left out means a post without one, never a failed run.
	[Fact]
	public void Run_ARejectedSummary_WritesThePostWithoutOne()
	{
		MakeRepo(tmp);
		StringWriter log = new();
		var summaries = ReleasePost.ReadSummaries(Summaries(("42.md", new string('a', ReleasePost.SummaryLimit + 1))), Prs(42), log);

		ReleasePost.Run(Repo, 42, "v0.0.3", new FakeGitHub(), tmp, summaries, log: log);

		Assert.DoesNotContain("## Summary", PostText(tmp));
		Assert.Contains("No AI summary.", PostText(tmp));
	}
}
