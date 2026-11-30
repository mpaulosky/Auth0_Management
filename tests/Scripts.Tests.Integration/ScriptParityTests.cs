using Scripts.Tests.Integration.Parity;

namespace Scripts.Tests.Integration;

// Each script's recorded command-line cases (.github/scripts/parity/<script>/): one test row per case, run as a process of the built script
// against the fake gh. A failure lists every way the run differs from the recording.
public abstract class ScriptParityTests(string script)
{
	protected async Task AssertMatchesTheRecordingAsync(string name)
	{
		var problems = await ParityRun.ProblemsAsync(ParityCase.Load(script, name), TestContext.Current.CancellationToken);

		Assert.True(problems.Count == 0, $"{script}/{name}:\n{string.Join("\n", problems)}");
	}

	protected static TheoryData<string> CasesOf(string script) => new(ParityCase.Names(script));
}

public sealed class BackfillBlogPostsParityTests() : ScriptParityTests("backfill_blog_posts")
{
	public static TheoryData<string> Cases => CasesOf("backfill_blog_posts");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task BackfillBlogPostsCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class CheckCentralPinsParityTests() : ScriptParityTests("check_central_pins")
{
	public static TheoryData<string> Cases => CasesOf("check_central_pins");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task CheckCentralPinsCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class DetectChangesParityTests() : ScriptParityTests("detect_changes")
{
	public static TheoryData<string> Cases => CasesOf("detect_changes");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task DetectChangesCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class DiscoverTestsParityTests() : ScriptParityTests("discover_tests")
{
	public static TheoryData<string> Cases => CasesOf("discover_tests");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task DiscoverTestsCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class DraftReleaseParityTests() : ScriptParityTests("draft_release")
{
	public static TheoryData<string> Cases => CasesOf("draft_release");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task DraftReleaseCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class LoadTestEnvParityTests() : ScriptParityTests("load_test_env")
{
	public static TheoryData<string> Cases => CasesOf("load_test_env");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task LoadTestEnvCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class PostClaudeReviewParityTests() : ScriptParityTests("post_claude_review")
{
	public static TheoryData<string> Cases => CasesOf("post_claude_review");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task PostClaudeReviewCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class ReleasePostParityTests() : ScriptParityTests("release_post")
{
	public static TheoryData<string> Cases => CasesOf("release_post");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task ReleasePostCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

public sealed class ReleaseQueueParityTests() : ScriptParityTests("release_queue")
{
	public static TheoryData<string> Cases => CasesOf("release_queue");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task ReleaseQueueCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}

// security_audit against the fake gh: GhAudit's reads (the HTTP status from gh's stderr, "gh: " and "(HTTP nnn)" stripped from its message,
// --paginate --slurp's pages joined, a 404 that is state and one that is a finding) and GhIssues' calls (the open issue it finds, the body on stdin).
public sealed class SecurityAuditParityTests() : ScriptParityTests("security_audit")
{
	public static TheoryData<string> Cases => CasesOf("security_audit");

	[Theory]
	[MemberData(nameof(Cases))]
	public Task SecurityAuditCli_RecordedCase_MatchesTheRecording(string name) => AssertMatchesTheRecordingAsync(name);
}
