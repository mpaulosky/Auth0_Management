using System.Text.Json.Nodes;

// The API of .github/scripts/check_gh_repo.cs (#5) that the tests in this folder call, every member throwing until the port lands.
// The port declares these same types in its own file, which this project compiles from .github/scripts/*.cs: the commit that adds
// it deletes this file. See the PR body for the contract each member keeps.
namespace Baseline.GhRepo;

public sealed class ShfmtException : Exception
{
	public ShfmtException() : this("shfmt failed") { }

	public ShfmtException(string message) : this(message, null) { }

	public ShfmtException(string message, Exception? innerException) : base(message, innerException) { }
}

public sealed record ShfmtCall(string Program, IReadOnlyList<string> Arguments, byte[] Input, TimeSpan Timeout, string WorkingDirectory,
	IReadOnlyDictionary<string, string> Environment);

public sealed record ShfmtOutput(int ExitCode, byte[] Stdout, byte[] Stderr);

public sealed record Parsed(JsonObject? Tree, int? ErrorLine);

public sealed class GhRepoChecker
{
	const string NotYet = "check_gh_repo.cs isn't ported yet (#5)";

	public const int DefaultCommentPasses = 10;
	public const int PrefixTries = 5;
	public const int JoinedLines = 100;
	public const int BeforeChars = 4096;
	public const int AfterChars = 4096;
	public static readonly TimeSpan ShfmtTimeout = TimeSpan.FromSeconds(60);
	public static IReadOnlyList<string> Scope => throw new NotImplementedException(NotYet);
	public static string Hint => throw new NotImplementedException(NotYet);
	public static string Usage => throw new NotImplementedException(NotYet);

	public string Shfmt { get; init; } = "shfmt";
	public int CommentPasses { get; init; } = DefaultCommentPasses;
	public Func<string, byte[]> ReadBytes { get; init; } = File.ReadAllBytes;
	public Func<string, string> Resolve { get; init; } = ResolvePath;
	public Func<ShfmtCall, ShfmtOutput> RunProcess { get; init; } = RunProcessDefault;
	public Func<byte[], Parsed>? ShfmtParser { get; init; }
	public Func<string, string, bool, bool>? TellsRepo { get; init; }
	public Func<string, IReadOnlyList<string>>? UntoldFile { get; init; }

	public bool ShfmtChecked => throw new NotImplementedException(NotYet);

	public static string ResolvePath(string path) => throw new NotImplementedException(NotYet);

	public static ShfmtOutput RunProcessDefault(ShfmtCall call) => throw new NotImplementedException(NotYet);

	public int Main(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr) => throw new NotImplementedException(NotYet);

	public IReadOnlyList<string> CheckRepo(string root) => throw new NotImplementedException(NotYet);

	public IReadOnlyList<string> Untold(string path) => throw new NotImplementedException(NotYet);

	public IReadOnlyList<string> UntoldMarkdown(string path) => throw new NotImplementedException(NotYet);

	public Parsed Parse(string text) => throw new NotImplementedException(NotYet);

	public Parsed RunShfmt(byte[] data) => throw new NotImplementedException(NotYet);

	public void ShfmtVersion() => throw new NotImplementedException(NotYet);

	public static string? Kind(string path, bool extensionlessIsShell = false) => throw new NotImplementedException(NotYet);

	public static bool IsStatement(JsonNode? node) => throw new NotImplementedException(NotYet);

	public static IReadOnlyDictionary<(int Start, int End), int> BackslashRuns(byte[] data) => throw new NotImplementedException(NotYet);

	public static bool Told(string before, string after, bool exported) => throw new NotImplementedException(NotYet);
}
