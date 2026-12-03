using System.Text.Json;
using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// #217 (decision Q61 a): Claude Review skips a PR whose current head Copilot has reviewed. claude-review.yml's "Look for Copilot's
// review" step (id: copilot) reads the PR's reviews and outputs reviewed=true when Copilot's bot submitted one of the event's head
// whose body starts with Copilot's overview marker; a review of an older head, or a quota or failure note (no marker),
// leaves the review to Claude. The head is the PR's live one, read just before the reviews and again after (thread 4jAV), not
// the event's (HEAD_SHA): an app's clean merge of main while the run was queued moves the head on, and the app's own run skips, so Copilot's review of the event's head must not
// skip the review that covers the merge (Copilot's thread z2Us on #223). A failed or empty read of the live head reviews. The merge-from-main job runs
// it first and skips the review on it; the post job runs it again, so a review Claude started before Copilot's arrived (the race) isn't
// posted, though an answer the review job withheld still fails. PR Auto-Merge reads Copilot's reviews by the same rule
// (copilotReviewed, pr-automerge.test.mjs).
public class CopilotSkipTests
{
	const string Workflow = "claude-review.yml";
	const string Repository = "octo/demo";
	const string CopilotBot = "copilot-pull-request-reviewer[bot]";
	const string Marker = "<!-- ccr-overview-v2 -->";
	const string QuotaNote = "Copilot was unable to review this pull request because the user who requested the review has reached their quota limit.";
	const string Reviewed = "steps.copilot.outputs.reviewed";
	// The event's head, which the step reads as HEAD_SHA.
	const string Head = "abc1234";

	static JsonObject Review(string login, string type, string? body, string? commit = Head) => new()
	{
		["user"] = new JsonObject { ["login"] = login, ["type"] = type },
		["body"] = body,
		["commit_id"] = commit,
	};

	static JsonObject CopilotReview(string? commit = Head) =>
		Review(CopilotBot, "Bot", $"{Marker}\n\n## Pull request overview\n\nCopilot reviewed 3 out of 3 changed files.", commit);

	sealed record Looked(int ExitCode, string Output, string? Reviewed, List<List<string>> Calls);

	// Runs a job's copilot step against the fake gh, whose reviews route serves reviews, or fails when reviews is null.
	static Looked Look(string job, JsonArray? reviews) =>
		LookAt(job, reviews is null
			? new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" }
			: new JsonObject { ["payload"] = reviews });

	// The fake gh's route for the PR itself: its live head is the event's.
	static JsonObject LiveHead(string sha = Head) => new() { ["payload"] = new JsonObject { ["head"] = new JsonObject { ["sha"] = sha } } };

	// Runs a job's copilot step against the fake gh, whose reviews route is route and whose PR route is pull (the event's head
	// by default).
	static Looked LookAt(string job, JsonObject route, JsonObject? pull = null)
	{
		using var runner = new TempFolder();
		var routes = new JsonObject
		{
			["pulls/7"] = pull ?? LiveHead(),
			["pulls/7/reviews"] = route,
		};
		var routesFile = runner.File("routes.json");
		File.WriteAllText(routesFile, routes.ToJsonString());
		var log = runner.File("gh.log");
		File.WriteAllText(log, "");
		var output = runner.File("output");
		File.WriteAllText(output, "");
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("RoutedGh"),
			["GH_TOKEN"] = "token",
			["REPOSITORY"] = Repository,
			["PR_NUMBER"] = "7",
			["HEAD_SHA"] = Head,
			["GITHUB_OUTPUT"] = output,
			["RUNNER_TEMP"] = runner.Path,
			["FAKE_GH_ROUTES"] = routesFile,
			["FAKE_GH_LOG"] = log,
		};

		var result = Steps.RunStep(WorkflowFiles.Step(Workflow, job, "copilot"), env, workingDirectory: runner.Path);

		var calls = File.ReadAllLines(log).Select(line => JsonSerializer.Deserialize<List<string>>(line)!).ToList();
		return new Looked(result.ExitCode, result.Stdout + result.Stderr, StepOutputs.Read(output).GetValueOrDefault("reviewed"), calls);
	}

	public static TheoryData<string> Jobs => new() { "merge-from-main", "post" };

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CopilotStep_CopilotsMarkedReview_OfTheHead_IsReviewed(string job)
	{
		// Beside it, an older head's review and one with no commit change nothing.
		foreach (var others in new[] { Array.Empty<JsonObject>(), [CopilotReview("0ld0000"), CopilotReview(null)] })
		{
			var looked = Look(job, [Review("octo", "User", "Looks good."), .. others.Select(review => review.DeepClone()), CopilotReview()]);

			Assert.True(looked.ExitCode == 0, looked.Output);
			Assert.Equal("true", looked.Reviewed);
			Assert.Contains("::notice::", looked.Output, StringComparison.Ordinal);
			Assert.Equal(
				[
					["api", $"repos/{Repository}/pulls/7", "--jq", ".head.sha"],
					["api", "--paginate", "--slurp", $"repos/{Repository}/pulls/7/reviews"],
					["api", $"repos/{Repository}/pulls/7", "--jq", ".head.sha"],
				],
				looked.Calls);
		}
	}

	public static TheoryData<string, JsonObject[]> NotCopilots => new()
	{
		{ "no review", [] },
		{ "Copilot's quota note", [Review(CopilotBot, "Bot", QuotaNote)] },
		{ "a body with the marker later on", [Review(CopilotBot, "Bot", $"Note.\n{Marker}")] },
		{ "an empty body", [Review(CopilotBot, "Bot", "")] },
		{ "a null body", [Review(CopilotBot, "Bot", null)] },
		{ "a user's login like Copilot's", [Review(CopilotBot, "User", Marker)] },
		{ "Copilot's login without [bot]", [Review("copilot-pull-request-reviewer", "Bot", Marker)] },
		{ "another bot", [Review("github-actions[bot]", "Bot", Marker)] },
		{ "Claude's review", [Review("github-actions[bot]", "Bot", "<!-- claude-review -->\nNo findings.")] },
		// Decision Q61 a: only a review of the current head skips Claude.
		{ "Copilot's review of an older head", [CopilotReview("0ld0000")] },
		{ "Copilot's review with no commit", [CopilotReview(null)] },
	};

	[Theory]
	[MemberData(nameof(NotCopilots))]
	public void CopilotStep_NoMarkedCopilotReview_LeavesTheReviewToClaude(string name, JsonObject[] reviews)
	{
		foreach (var job in new[] { "merge-from-main", "post" })
		{
			var looked = Look(job, [.. reviews.Select(review => review.DeepClone())]);

			Assert.True(looked.ExitCode == 0, $"{name} ({job}): {looked.Output}");
			Assert.Null(looked.Reviewed);
		}
	}

	// An app clean-merged main while the run was queued: Copilot reviewed the event's head, not the live one, so Claude reviews,
	// and its review of the event's head covers the merge (the check step and PR Auto-Merge count it under a clean merge).
	[Theory]
	[MemberData(nameof(Jobs))]
	public void CopilotStep_CopilotsReviewOfTheEventsHead_WhenTheLiveHeadMovedOn_LeavesTheReviewToClaude(string job)
	{
		var looked = LookAt(job, new JsonObject { ["payload"] = new JsonArray(CopilotReview()) }, LiveHead("def5678"));

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Null(looked.Reviewed);
	}

	// Copilot reviewed the live head: nothing Claude would review is left uncovered, so it skips (the newer head's own run does too).
	[Theory]
	[MemberData(nameof(Jobs))]
	public void CopilotStep_CopilotsReviewOfTheLiveHead_WhenTheEventsHeadIsOlder_IsReviewed(string job)
	{
		var looked = LookAt(job, new JsonObject { ["payload"] = new JsonArray(CopilotReview("def5678")) }, LiveHead("def5678"));

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Equal("true", looked.Reviewed);
	}

	// Copilot's thread 4jAV on #223: an app clean-merged main between the head read and the reviews read, so the head Copilot
	// reviewed isn't the PR's any more, and the app's own run skips. The step reads the head again after the reviews and
	// leaves the review to Claude when it moved on, or can't be read, or gh printed nothing for it.
	public static TheoryData<string, string> SecondHeadReads => new()
	{
		{ "merge-from-main", "moved" }, { "post", "moved" }, { "merge-from-main", "error" }, { "post", "error" },
		{ "merge-from-main", "empty" }, { "post", "empty" },
	};

	[Theory]
	[MemberData(nameof(SecondHeadReads))]
	public void CopilotStep_TheHeadMovingOnOrUnreadAfterTheReviewsRead_LeavesTheReviewToClaude(string job, string how)
	{
		JsonNode again = how switch
		{
			"moved" => LiveHead("def5678"),
			"error" => new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" },
			_ => new JsonObject { ["__raw__"] = "" },
		};
		var pull = new JsonObject { ["__sequence__"] = new JsonArray(LiveHead(), again) };

		var looked = LookAt(job, new JsonObject { ["payload"] = new JsonArray(CopilotReview()) }, pull);

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Null(looked.Reviewed);
		Assert.Contains("::warning::", looked.Output, StringComparison.Ordinal);
		Assert.Equal(3, looked.Calls.Count);
	}

	// The live head can't be read, or gh printed nothing for it: the step can't tell which head Copilot must have reviewed, so
	// Claude reviews, even with Copilot's review of the event's head in.
	public static TheoryData<string, string> UnreadLiveHeads => new()
	{
		{ "merge-from-main", "error" }, { "post", "error" }, { "merge-from-main", "empty" }, { "post", "empty" },
	};

	[Theory]
	[MemberData(nameof(UnreadLiveHeads))]
	public void CopilotStep_AnUnreadLiveHead_WarnsAndLeavesTheReviewToClaude(string job, string how)
	{
		var pull = how == "error" ? new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" } : new JsonObject { ["__raw__"] = "" };
		var looked = LookAt(job, new JsonObject { ["payload"] = new JsonArray(CopilotReview()) }, pull);

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Null(looked.Reviewed);
		Assert.Contains("::warning::", looked.Output, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CopilotStep_AFailedRead_WarnsAndLeavesTheReviewToClaude(string job)
	{
		var looked = Look(job, null);

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Null(looked.Reviewed);
		Assert.Contains("::warning::", looked.Output, StringComparison.Ordinal);
	}

	// gh can succeed and print nothing (an interrupted page, a proxy's empty answer): no review was read, so Claude reviews.
	[Theory]
	[MemberData(nameof(Jobs))]
	public void CopilotStep_AnEmptyAnswer_LeavesTheReviewToClaude(string job)
	{
		var looked = LookAt(job, new JsonObject { ["__raw__"] = "" });

		Assert.True(looked.ExitCode == 0, looked.Output);
		Assert.Null(looked.Reviewed);
	}

	[Fact]
	public void CopilotStep_IsTheSameInBothJobs()
	{
		var check = WorkflowFiles.Step(Workflow, "merge-from-main", "copilot");
		var post = WorkflowFiles.Step(Workflow, "post", "copilot");

		// Both read the event's head, the head the review job reviews and the post job posts on.
		Assert.Equal("${{ github.event.pull_request.head.sha }}", check.Env["HEAD_SHA"]);

		Assert.Equal(check.Run, post.Run);
		Assert.Equal(check.Env, post.Env);
		Assert.Equal("Look for Copilot's review", check.Name);
		Assert.Equal("Look for Copilot's review", post.Name);
	}

	static JsonObject Job(string name) => WorkflowFiles.Json(Workflow)["jobs"]![name]!.AsObject();

	static JsonObject[] StepsOf(string job) => [.. Job(job)["steps"]!.AsArray().Select(step => step!.AsObject())];

	[Fact]
	public void MergeFromMain_LooksFirst_SkipsOnIt_AndChecksOutBuildsAndChecksNothingForACopilotReviewedPr()
	{
		var job = Job("merge-from-main");
		var steps = StepsOf("merge-from-main");

		Assert.Equal("copilot", WorkflowFiles.Text(steps[0]["id"]));
		Assert.True(WorkflowFiles.Truthy(steps[0]["continue-on-error"]));
		Assert.Equal($"${{{{ {Reviewed} == 'true' || steps.check.outputs.skip == 'true' }}}}", WorkflowFiles.Text(job["outputs"]!["skip"]));
		Assert.Equal($"{Reviewed} != 'true'", WorkflowFiles.Text(steps.Single(step => WorkflowFiles.Text(step["id"]) == "check")["if"]));
		// Nor checks out or builds anything for it: every step after the look but Setup .NET (which follows the SDK step) is gated on it.
		foreach (var step in steps.Skip(1).Where(step => WorkflowFiles.Text(step["name"]) != "Setup .NET"))
			Assert.Equal($"{Reviewed} != 'true'", WorkflowFiles.Text(step["if"]));
		// The review job runs only on the skip output.
		Assert.Equal("needs.merge-from-main.outputs.skip != 'true'", WorkflowFiles.Text(Job("review")["if"]));
	}

	[Fact]
	public void Post_LooksBeforeItPosts_AndPassesTheAnswerToThePostStep()
	{
		var steps = StepsOf("post");
		var look = Array.FindIndex(steps, step => WorkflowFiles.Text(step["id"]) == "copilot");
		var post = Array.FindIndex(steps, step => WorkflowFiles.Text(step["name"]) == "Post the review on the head commit");

		// Just before it, so the answer is as fresh as it can be when Claude's review would be posted.
		Assert.Equal(post - 1, look);
		Assert.Equal($"${{{{ {Reviewed} }}}}", WorkflowFiles.Text(steps[post]["env"]!["COPILOT_REVIEWED"]));
		Assert.True(WorkflowFiles.Truthy(steps[look]["continue-on-error"]));
	}

	[Fact]
	public void TheJobsPermissions_AreUnchanged()
	{
		Assert.Equal("""{"actions":"read","contents":"read","pull-requests":"read"}""", Job("merge-from-main")["permissions"]!.ToJsonString());
		Assert.Equal("""{"contents":"read","pull-requests":"write"}""", Job("post")["permissions"]!.ToJsonString());
	}

	// ── The race: Claude's review started before Copilot's arrived ──

	static ProcessResult RunPostStep(string findings, string? copilotReviewed)
	{
		using var folder = new TempFolder();
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("BuildingDotnet"),
			["RUNNER_TEMP"] = folder.Folder("runner-temp"),
			["FINDINGS"] = findings,
			["REDACTED"] = "0",
			["REPOSITORY"] = Repository,
			["PR_NUMBER"] = "7",
			["HEAD_SHA"] = "abc1234",
			["REVIEW_EFFORT"] = "high (claude-sonnet-5-5)",
		};
		if (copilotReviewed is not null)
			env["COPILOT_REVIEWED"] = copilotReviewed;
		// No git repo: a step that went on past the Copilot check would fail on its merge-commit check.
		return Steps.RunStep(WorkflowFiles.Step(Workflow, "Post the review on the head commit"), env, workingDirectory: folder.Folder("work"));
	}

	[Fact]
	public void PostStep_CopilotReviewedMeanwhile_PostsNothing()
	{
		var done = RunPostStep("{}", "true");

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
		Assert.Contains("::notice::", done.Stdout, StringComparison.Ordinal);
		Assert.Contains("Copilot", done.Stdout, StringComparison.Ordinal);
		Assert.DoesNotContain("ran from", done.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("")]
	[InlineData("{\"malformed\": \"not the schema\"}")]
	public void PostStep_CopilotReviewedMeanwhile_StillFailsOnAWithheldAnswer(string findings)
	{
		var done = RunPostStep(findings, "true");

		Assert.Equal(1, done.ExitCode);
		Assert.Contains("::error::", done.Stdout + done.Stderr, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("false")]
	public void PostStep_NoCopilotReview_GoesOnToPost(string? copilotReviewed)
	{
		var done = RunPostStep("{}", copilotReviewed);

		// It went on: the merge-commit check, the next thing the step does, fails outside a git repo.
		Assert.Equal(1, done.ExitCode);
		Assert.Contains("isn't the PR's merge commit", done.Stdout + done.Stderr, StringComparison.Ordinal);
	}
}
