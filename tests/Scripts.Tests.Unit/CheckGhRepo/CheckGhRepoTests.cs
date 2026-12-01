using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Baseline.GhRepo;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/check_gh_repo.cs, ported from .github/scripts/tests/test_check_gh_repo.py (#5), one method per
// pytest function (named Method_Scenario_Expected) and one Theory row per parametrized case: docs/migration/pytest-map-check-gh-repo.tsv
// maps each. They run on throwaway folders, with shfmt v3.14 or a later v3 on PATH, as the Python did. Where a Python test monkeypatched
// the module (Path.read_bytes, Path.resolve, subprocess.run, run_shfmt, told, untold, SHFMT, COMMENT_PASSES), the test gives the checker
// that seam instead (GhRepoChecker's init properties); a new GhRepoChecker is the Python's _checked_shfmt = []. Messages say
// check_gh_repo.cs where the Python's said check_gh_repo.py. The tests that time the checker are in CheckGhRepoTimingTests.cs, which runs
// them alone; running the file as a script is CheckGhRepoParityTests' case 204.
public sealed partial class CheckGhRepoTests : CheckGhRepoFixture;

// The Python tests' helpers, for CheckGhRepoTests and CheckGhRepoTimingTests.
public abstract partial class CheckGhRepoFixture : IDisposable
{
	protected const string UntoldScript = "gh pr view 1\n";
	protected const string ToldScript = "export GH_REPO=o/r\ngh pr view 1\n";

	// The longest backslash chain the old line scanner read back: the tests still cover chains around it, which shfmt reads whole.
	protected const int LongChain = 100;

	// A jq program longer than AFTER_CHARS, of words gh never reads as a repository.
	protected static readonly string Jq = "'" + R(".[] | select(.name == \"x\") | .id, ", 150) + ".id'";

	// The test's own folder (tmp_path), resolved as the checker resolves a root (a temp folder may be under a symlink, /tmp on macOS).
	protected readonly string tmp = PyPath.Resolve(Directory.CreateTempSubdirectory("check-gh-repo.").FullName);

	public void Dispose()
	{
		Directory.Delete(tmp, true);
		GC.SuppressFinalize(this);
	}

	// text repeated count times (Python's text * count).
	protected static string R(string text, int count) => count <= 0 ? "" : new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

	// The bytes of a Python bytes literal: each char of text is one byte (Latin-1).
	protected static byte[] B(string text) => Encoding.Latin1.GetBytes(text);

	protected static string Write(string path, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
		return path;
	}

	protected string WriteBytes(string name, byte[] data)
	{
		var path = Path.Join(tmp, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllBytes(path, data);
		return path;
	}

	// untold(tmp_path, text, name): text written to tmp/name and checked.
	protected IReadOnlyList<string> Untold(string text, string name = "script.sh", GhRepoChecker? checker = null) =>
		(checker ?? new GhRepoChecker()).Untold(Write(Path.Join(tmp, name), text));

	protected IReadOnlyList<string> UntoldBytes(byte[] data, string name = "script.sh") => new GhRepoChecker().Untold(WriteBytes(name, data));

	protected IReadOnlyList<string> UntoldMd(string text, string name = "SKILL.md") => new GhRepoChecker().UntoldMarkdown(Write(Path.Join(tmp, name), text));

	// make_repo(root, files): each repo-relative path's text (a string) or bytes (a byte[]) written under root.
	protected static string MakeRepo(string root, Dictionary<string, object> files)
	{
		Directory.CreateDirectory(root);
		foreach (var (name, content) in files)
		{
			var path = Path.Join(root, name);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			if (content is byte[] data)
				File.WriteAllBytes(path, data);
			else
				File.WriteAllText(path, (string)content);
		}
		return root;
	}

	protected IReadOnlyList<string> RepoCheck(Dictionary<string, object> files) => Check(MakeRepo(tmp, files));

	protected static IReadOnlyList<string> Check(string root) => new GhRepoChecker().CheckRepo(root);

	// A symlink at path to target, which may be relative to path's folder.
	protected static void Link(string path, string target, bool directory = false)
	{
		if (directory)
			Directory.CreateSymbolicLink(path, target);
		else
			File.CreateSymbolicLink(path, target);
	}

	// main(args): its exit code, stdout and stderr.
	protected static (int Code, string Out, string Err) Run(params string[] args) => Run(new GhRepoChecker(), args);

	protected static (int Code, string Out, string Err) Run(GhRepoChecker checker, params string[] args)
	{
		using var stdout = new StringWriter { NewLine = "\n" };
		using var stderr = new StringWriter { NewLine = "\n" };
		var code = checker.Main(args, stdout, stderr);
		return (code, stdout.ToString(), stderr.ToString());
	}

	// The line numbers of found, whose entries are path:line: text.
	protected static int[] LinesOf(IEnumerable<string> found) =>
		[.. found.Select(entry => int.Parse(Regex.Match(entry, "^.*?:([0-9]+): ", RegexOptions.Singleline).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))];

	// found is exactly one refusal, of the given line of text, with that line's text as its message.
	protected static void AssertRefusedAt(IReadOnlyList<string> found, string text, int line)
	{
		Assert.Equal([line], LinesOf(found));
		Assert.Equal(text.Split('\n')[line - 1], found[0].Split($":{line}: ", 2)[1]);
	}

	// The paths found reports, sorted.
	protected static List<string> RefusedNames(IEnumerable<string> found) => [.. found.Select(entry => entry.Split(':')[0]).Order(StringComparer.Ordinal)];

	protected static int CountOf(string text, string part) => (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;

	// A script whose NUL comes after its first 100 bytes, as bash needs to run it.
	protected static byte[] NulScript(byte[] tail) =>
		[.. B("#!/usr/bin/env bash\n" + R("# padding ", 12) + "\necho start\0\n"), .. tail];

	// A shfmt on PATH-free terms: tmp/bin/shfmt, running the given body.
	protected string FakeShfmt(string body) => LinkFakeShfmt(Path.Join(tmp, "bin", "shfmt"), body);

	// A fake shfmt at path that runs body: a link to the checked-in FakeShfmt/shfmt, which sources body from path + ".sh". Writing an
	// executable and running it would race: a process forked for a parallel test, in the window before its exec, holds the write
	// handle the write had open, and running the file then fails with ETXTBSY ("Text file busy"). The test host writes only the .sh,
	// which is read rather than run, and never opens the file it runs for writing.
	protected static string LinkFakeShfmt(string path, string body)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "a fake shfmt is a sh script");
		Write(path + ".sh", body);
		File.CreateSymbolicLink(path, Repo.Path("tests", "Scripts.Tests.Unit", "CheckGhRepo", "FakeShfmt", "shfmt"));
		return path;
	}

	// The full path of tool on PATH, as command -v finds it.
	protected static string OnPath(string tool) =>
		(Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
			.Select(folder => Path.Join(folder, tool)).FirstOrDefault(File.Exists)
		?? throw new InvalidOperationException($"{tool} isn't on PATH: install shfmt v3.14 or a later v3 (https://github.com/mvdan/sh/releases)");

	// A run_shfmt that answers parse() with the given (comment offsets, error line) results in turn instead of running shfmt.
	protected static Func<byte[], Parsed> FakeTrees(params (int[] Offsets, int? Error)[] results)
	{
		var next = 0;
		return _ =>
		{
			var (offsets, error) = results[next++];
			if (error is not null)
				return new Parsed(null, error);
			var comments = new JsonArray([.. offsets.Select(offset => (JsonNode)new JsonObject
			{
				["Hash"] = new JsonObject { ["Offset"] = offset, ["Line"] = 1, ["Col"] = 1 },
				["Text"] = "",
			})]);
			return new Parsed(new JsonObject { ["Comments"] = comments }, null);
		};
	}
}
