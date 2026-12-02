using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// #175: Claude is the only AI reviewer (decision 9533ce7c). review:claude starts a Claude review of the head whoever adds it,
// and nothing in claude-review.yml waits on Copilot, reads its reviews, its requests or its quota note, or counts a Copilot
// review as one that covers a commit. PR Auto-Merge's side is pinned in pr-automerge.test.mjs ("#175: ...").
public partial class MergeCheckTests
{
	static string MergeFromMainJob => Before(After(Workflow, "  merge-from-main:"), "\n  review:");

	static string MergeFromMainSteps => After(MergeFromMainJob, "    steps:\n");

	static string ReviewJob => Before(After(Workflow, "\n  review:"), "\n  post:");

	static string PostJob => After(Workflow, "\n  post:");

	static string ClaudeReviewHeader => Workflow.Split("\n\"on\":", 2)[0];

	[Fact]
	public void ClaudeOnly_TheSkipOutput_IsTheMergeChecksAlone()
	{
		var skip = Regex.Match(MergeFromMainJob, "^      skip: (.*)$", RegexOptions.Multiline);

		Assert.True(skip.Success, "merge-from-main has no skip output");
		Assert.Equal("${{ steps.check.outputs.skip == 'true' }}", skip.Groups[1].Value.Trim());
	}

	[Fact]
	public void ClaudeOnly_NoStepOfTheMergeFromMainJob_ReadsCopilot()
	{
		Assert.DoesNotMatch(new Regex("copilot", RegexOptions.IgnoreCase), MergeFromMainSteps);
		Assert.DoesNotContain("can_review", Workflow, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("actions/checkout")]
	[InlineData("id: check")]
	public void ClaudeOnly_TheCheckoutAndTheMergeCheck_RunOnEveryEventTheJobTakes(string fragment)
	{
		// Split at each step's start of line, so the first piece is whatever precedes the first step (comments, or nothing)
		// and Skip(1) drops only that, never a step.
		var steps = Regex.Split(MergeFromMainSteps, "^      - name: ", RegexOptions.Multiline)
			.Skip(1)
			.Where(step => step.Contains(fragment, StringComparison.Ordinal))
			.ToList();

		var step = Assert.Single(steps);
		Assert.DoesNotMatch(new Regex("^        if:", RegexOptions.Multiline), step);
	}

	[Fact]
	public void ClaudeOnly_TheHeader_SaysTheLabelStartsAReviewWhoeverAddsIt_AndNeverThatCopilotReviews()
	{
		var header = ClaudeReviewHeader;

		Assert.Contains("Claude is the only AI reviewer", header, StringComparison.Ordinal);
		Assert.Contains("whoever adds it", header, StringComparison.Ordinal);
		Assert.DoesNotMatch(new Regex("ignored while Copilot|backup to Copilot|in place of Copilot's|Copilot's note", RegexOptions.IgnoreCase), header);
	}

	// PR Auto-Merge holds the label off when a person took it off, and overrides only its own removal (at exhaustion, the cap or a
	// clean review of an earlier head), so its header names whose removal the add overrides.
	[Fact]
	public void ClaudeOnly_PrAutomergesHeader_OverridesOnlyThisRunsOwnRemoval_NotAPersons()
	{
		var header = File.ReadAllText(Repo.Path(".github", "workflows", "pr-automerge.yml")).Split("\n\"on\":", 2)[0];
		var prose = Regex.Replace(header, @"\n#\s*", " ");

		Assert.Contains("no person took the label off", prose, StringComparison.Ordinal);
		Assert.Contains("even if this run took it off earlier", prose, StringComparison.Ordinal);
		Assert.DoesNotContain("even if an earlier removal took it off", prose, StringComparison.Ordinal);
	}

	// #175 (Mal's verdicts and the owner's decisions): the auto-merge guard's limits are written down where the guard is. A refused
	// turn-off fails the run; bot PRs are exempt from Claude review by the owner's decision, and a bot docs PR is told by its branch
	// and commit authors only, which stops accidents, not someone with write access; fork PRs are outside the guard.
	[Fact]
	public void ClaudeOnly_PrAutomergesHeader_SaysWhatTheAutoMergeGuardCovers()
	{
		var header = File.ReadAllText(Repo.Path(".github", "workflows", "pr-automerge.yml")).Split("\n\"on\":", 2)[0];
		var prose = Regex.Replace(header, @"\n#\s*", " ");

		// #176: a refusal fails the run only when a fresh read shows auto-merge still on.
		Assert.Contains("A refused turn-off fails the run only when a fresh read shows auto-merge still on", prose, StringComparison.Ordinal);
		Assert.Contains("Bot PRs (release notes, blog backfill and Dependabot's) are exempt from Claude review by the owner's decision.", prose, StringComparison.Ordinal);
		Assert.Contains("A bot docs PR is recognised by its branch name and commit authors only: the guard stops accidents, not someone with write access, who can already merge.", prose, StringComparison.Ordinal);
		Assert.Contains("Fork PRs are outside this guard: they're never judged here, and only someone with write access can arm one.", prose, StringComparison.Ordinal);
	}

	[Fact]
	public void ClaudeOnly_TheHeader_SaysAnExhaustedLoopsClaudeThreadsGoToOneFollowUpIssue_AndAreRepliedOnAndResolved()
	{
		var prose = Regex.Replace(ClaudeReviewHeader, @"\n#\s*", " ");

		Assert.DoesNotContain("documents the open threads in one comment", prose, StringComparison.Ordinal);
		Assert.Contains("one follow-up issue", prose, StringComparison.Ordinal);
		Assert.Matches(new Regex(@"replies on each[^.]*resolves it"), prose);
		Assert.Contains("a thread anyone else opened holds the merge", prose, StringComparison.Ordinal);
	}

	[Fact]
	public void ClaudeOnly_ACopilotReviewOfTheCommitAMergeFromMainSitsOn_DoesNotSkipTheReview()
	{
		using var repo = new History();
		var head = repo.Merge("main");

		var check = repo.Check(head, reviews: [Review(Copilot, repo.Rev, "Copilot reviewed 3 files.")]);

		AssertSkip("false", check);
		Assert.Empty(check.Reviewed);
	}

	[Fact]
	public void ClaudeOnly_ACopilotReviewOfTheHead_DoesNotSkipTheReview()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, reviews: [Review(Copilot, repo.Rev, "Copilot reviewed 3 files.")]);

		AssertSkip("false", check);
	}

	[Fact]
	public void ClaudeOnly_TheReviewedList_HoldsClaudesReviewsAlone()
	{
		using var repo = new History();

		var check = repo.Check(repo.Rev, reviews: [
			Review(Copilot, "copilot-reviewed", "Copilot reviewed 3 files."),
			Review(Copilot, "note-only", QuotaNote),
			ClaudeReviewOf("claude-reviewed"),
			Review(Actions, "unmarked", "Some other workflow's review."),
		]);

		Assert.Equal(["claude-reviewed"], check.Reviewed);
	}

	[Fact]
	public void ClaudeOnly_AStaleHeadUnderABotPushedCleanMerge_IsReviewed_AndThatReviewCoversTheMerge()
	{
		// PR Auto-Merge counts Claude's review of any commit, so the review of rev covers the newer clean merge on top of it: this
		// run reviews rev, and never the newer head against main's tip.
		using var repo = new History();
		var newer = repo.Merge("main");

		var check = repo.Check(repo.Rev, [], current: newer, runs: ["skipped"]);

		AssertSkip("false", check);
		Assert.Contains($"so Claude reviews {repo.Rev}: that covers {newer}", check.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("Copilot", check.Stdout, StringComparison.Ordinal);
		Assert.Equal("true", check.Outputs["stale"]);
		Assert.False(check.Outputs.ContainsKey("sha"), "the check names no other commit to review");
		Assert.False(check.Outputs.ContainsKey("base"), "the check names no other base to diff against");
	}

	[Fact]
	public void ClaudeOnly_TheReviewAndPostJobs_ReviewAndPostOnTheEventsHead()
	{
		Assert.DoesNotMatch(new Regex(@"^      (sha|base): ", RegexOptions.Multiline), MergeFromMainJob);
		Assert.Contains("ref: ${{ github.event.pull_request.head.sha }}", ReviewJob, StringComparison.Ordinal);
		Assert.Contains("HEAD_SHA: ${{ github.event.pull_request.head.sha }}", ReviewJob, StringComparison.Ordinal);
		Assert.Contains("BASE_SHA: ${{ github.event.pull_request.base.sha }}", ReviewJob, StringComparison.Ordinal);
		Assert.Contains("HEAD_SHA: ${{ github.event.pull_request.head.sha }}", PostJob, StringComparison.Ordinal);
		Assert.DoesNotContain("outputs.sha", Workflow, StringComparison.Ordinal);
		Assert.DoesNotContain("outputs.base", Workflow, StringComparison.Ordinal);
	}

	[Fact]
	public void ClaudeOnly_ThePostJobsWarningWithoutTheBasesScript_DoesNotSendThePrToCopilot()
	{
		var warning = After(PostJob, "The base has no .github/scripts/post_claude_review.cs yet");

		// The warning is the workflow's last step, so its text runs to the end of the file.
		Assert.Contains("The PR needs a merge by hand.", warning, StringComparison.Ordinal);
		Assert.DoesNotContain("Copilot", warning, StringComparison.Ordinal);
	}

	[Fact]
	public void ClaudeOnly_TheReviewPrompt_DoesNotSayClaudeStandsInForCopilot()
	{
		Assert.DoesNotMatch(new Regex(@"stands in\s+(#\s+)?for Copilot", RegexOptions.IgnoreCase), Workflow);
	}

	// #176: docs/migration/pytest-map-claude-review.tsv points at xUnit cases that exist. #175 removed the Copilot gate's cases (DROPPED rows) and renamed others.
	[Fact]
	public void ClaudeOnly_ThePytestMap_NamesOnlyCasesThatExist()
	{
		var rows = File.ReadAllLines(Repo.Path("docs", "migration", "pytest-map-claude-review.tsv"))
			.Where(line => line.Length > 0)
			.Select(line => line.Split('\t'))
			.Where(columns => columns[1] != "DROPPED")
			.ToList();

		Assert.NotEmpty(rows);
		var missing = rows
			.Where(columns => typeof(MergeCheckTests).Assembly.GetType(columns[1])?.GetMethod(columns[2]) is null)
			.Select(columns => $"{columns[1]}.{columns[2]}")
			.Distinct()
			.ToList();
		Assert.Empty(missing);
	}

	[Fact]
	public void ClaudeOnly_NoRemainingReadOfCopilotsReviewState_InTheWorkflow()
	{
		foreach (var gone in new[] { "requested_reviewers", "copilot-asked", "Copilot was unable to review", "copilot-pull-request-reviewer" })
			Assert.DoesNotContain(gone, Workflow, StringComparison.Ordinal);
	}
}
