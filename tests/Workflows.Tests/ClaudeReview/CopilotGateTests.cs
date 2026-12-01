using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

// claude-review.yml's "Skip while Copilot can review" step (id: copilot).
//
// Claude reviews only where Copilot can't: its quota note is on the head, or it was asked, the ask settled and no request is
// pending. While Copilot can review, review:claude means nothing and the workflow starts no paid review. The step runs as the
// workflow runs it, against the checked-in fake gh in Fakes/RoutedGh, which serves canned JSON by URL. It must agree with PR
// Auto-Merge's rule (pr-automerge.yml's copilotCannotReview), which pr-automerge.test.mjs covers on the same shapes of state.
//
// Ported from .github/scripts/tests/test_claude_review_copilot_gate.py (#4); docs/migration/pytest-map-claude-review.tsv maps each case.
public partial class CopilotGateTests
{
	const string Repository = "octo/demo";
	const int Pr = 7;
	static readonly string Head = new('a', 40);
	static readonly string Other = new('b', 40);
	const string AskMarker = "<!-- pr-automerge:copilot-asked -->";
	const string QuotaNote = "Copilot was unable to review this pull request because the user who requested the review has reached their quota limit.";
	const string Bot = "copilot-pull-request-reviewer[bot]";

	/// <summary>Logins that merely contain "copilot": anyone can register one on a public repo, and none is Copilot.</summary>
	public static TheoryData<string> Impostors =>
		["copilot-x", "not-copilot-pull-request-reviewer[bot]", "copilot-pull-request-reviewer", "myCopilot", "COPILOT-PULL-REQUEST-REVIEWER[BOT]"];

	public static TheoryData<string> Reads => [$"pulls/{Pr}", $"pulls/{Pr}/reviews", $"pulls/{Pr}/requested_reviewers", $"issues/{Pr}/comments"];

	static string Workflow => File.ReadAllText(Repo.Path(".github", "workflows", "claude-review.yml"));

	static string Ago(int seconds) =>
		DateTime.UtcNow.AddSeconds(-seconds).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

	static JsonObject AskRecord(int age = 3600, string login = "github-actions[bot]") => new()
	{
		["user"] = new JsonObject { ["login"] = login },
		["body"] = "PR Auto-Merge asked Copilot to review this PR.\n\n" + AskMarker,
		["created_at"] = Ago(age),
	};

	static JsonObject CopilotReview(string? commit = null, string body = "Looks good, two nits.", string login = Bot) => new()
	{
		["user"] = new JsonObject { ["login"] = login },
		["body"] = body,
		["commit_id"] = commit ?? Head,
	};

	static JsonObject QuotaNoteOn(string? commit = null) => CopilotReview(commit, QuotaNote);

	// The routes the fake gh serves, by path after repos/<owner>/<repo>/. failing: routes that error; raw: ones that print junk.
	static JsonObject Serve(string? current = null, JsonObject[]? reviews = null, string[]? pending = null, string[]? teams = null,
		JsonObject[]? comments = null, string[]? failing = null, string[]? raw = null)
	{
		var routes = new JsonObject
		{
			[$"pulls/{Pr}"] = Payload(new JsonObject { ["head"] = new JsonObject { ["sha"] = current ?? Head } }),
			[$"pulls/{Pr}/reviews"] = Payload(new JsonArray([.. reviews ?? []])),
			[$"pulls/{Pr}/requested_reviewers"] = Payload(new JsonObject
			{
				["users"] = new JsonArray([.. (pending ?? []).Select(login => new JsonObject { ["login"] = login })]),
				["teams"] = new JsonArray([.. (teams ?? []).Select(name => new JsonObject { ["name"] = name })]),
			}),
			[$"issues/{Pr}/comments"] = Payload(new JsonArray([.. comments ?? []])),
		};
		foreach (var route in failing ?? [])
			routes[route] = new JsonObject { ["__error__"] = "HTTP 502: Bad Gateway" };
		foreach (var route in raw ?? [])
			routes[route] = new JsonObject { ["__raw__"] = "this is not json" };
		return routes;
	}

	static JsonObject Payload(JsonNode payload) => new() { ["payload"] = payload };

	sealed record Ran(string? CanReview, string Stdout, List<List<string>> Calls);

	// Runs the step: its can_review output, what it printed and the gh calls it made.
	static Ran RunStep(JsonObject routes, string? head = null)
	{
		using var folder = new TempFolder();
		var routesFile = folder.File("routes.json");
		File.WriteAllText(routesFile, routes.ToJsonString());
		var log = folder.File("gh.log");
		File.WriteAllText(log, "");
		var output = folder.File("output");
		File.WriteAllText(output, "");
		var env = new Dictionary<string, string>
		{
			["PATH"] = Fakes.OnPath("RoutedGh"),
			["GH_TOKEN"] = "token",
			["REPOSITORY"] = Repository,
			["PR_NUMBER"] = Pr.ToString(CultureInfo.InvariantCulture),
			["HEAD_SHA"] = head ?? Head,
			["GITHUB_OUTPUT"] = output,
			["RUNNER_TEMP"] = folder.Path,
			["FAKE_GH_ROUTES"] = routesFile,
			["FAKE_GH_LOG"] = log,
		};

		var result = Steps.RunStep(WorkflowFiles.Step("claude-review.yml", "copilot"), env);

		Assert.True(result.ExitCode == 0, result.Stderr);
		var calls = File.ReadAllLines(log).Select(line => JsonSerializer.Deserialize<List<string>>(line)!).ToList();
		return new Ran(StepOutputs.Read(output).GetValueOrDefault("can_review"), result.Stdout, calls);
	}

	// ── Acceptance criterion 1: with Copilot available, no review starts ──

	[Fact]
	public void CopilotStep_APrNeverAskedForCopilotsReview_CanReview()
	{
		// A person's add of review:claude on such a PR changes nothing.
		var ran = RunStep(Serve());

		Assert.Equal("true", ran.CanReview);
		Assert.StartsWith("::notice::", ran.Stdout, StringComparison.Ordinal);
		Assert.Contains($"#{Pr}", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_APendingCopilotRequest_CanReview()
	{
		// The Bot as a requested reviewer is the REST user "Copilot"; its review login is the [bot] one.
		foreach (var pending in (string[])["Copilot", Bot])
			Assert.True(RunStep(Serve(comments: [AskRecord(3600)], pending: [pending])).CanReview == "true", pending);
	}

	[Fact]
	public void CopilotStep_APendingRequestOfSomeoneElse_IsNotCopilots() =>
		Assert.Equal("false", RunStep(Serve(comments: [AskRecord(3600)], pending: ["octocat"])).CanReview);

	[Fact]
	public void CopilotStep_AnAskLessThan30SecondsOld_CanReview() =>
		Assert.Equal("true", RunStep(Serve(comments: [AskRecord(10)])).CanReview);

	[Fact]
	public void CopilotStep_ARealCopilotReviewOfTheHeadAfterASettledAsk_CanReview() =>
		// A settled ask with no request pending is also what a finished Copilot review leaves behind.
		Assert.Equal("true", RunStep(Serve(comments: [AskRecord(3600)], reviews: [CopilotReview()])).CanReview);

	[Fact]
	public void CopilotStep_AnAskRecordBySomeoneElse_IsNoRecord() =>
		Assert.Equal("true", RunStep(Serve(comments: [AskRecord(3600, login: "mallory")])).CanReview);

	// ── Acceptance criterion 2: where Copilot can't review, Claude does ──

	[Fact]
	public void CopilotStep_ASettledAskWithNoRequestPending_CantReview() =>
		Assert.Equal("false", RunStep(Serve(comments: [AskRecord(3600)])).CanReview);

	[Fact]
	public void CopilotStep_AnAskRecordByTheRepositoryOwner_Counts() =>
		// The owner can write the record by hand.
		Assert.Equal("false", RunStep(Serve(comments: [AskRecord(3600, login: "octo")])).CanReview);

	[Fact]
	public void CopilotStep_SeveralRecords_TheFirstDecides() =>
		Assert.Equal("false", RunStep(Serve(comments: [AskRecord(3600), AskRecord(5)])).CanReview);

	[Fact]
	public void CopilotStep_CopilotsQuotaNoteOnTheHeadWithNoAsk_CantReview() =>
		Assert.Equal("false", RunStep(Serve(reviews: [QuotaNoteOn()])).CanReview);

	[Fact]
	public void CopilotStep_CopilotsQuotaNoteOnTheEventHeadAfterThePrMovedOn_CantReview() =>
		// A stale run: the PR's head is another commit now, but the note is on the commit this run was started for.
		Assert.Equal("false", RunStep(Serve(current: Other, reviews: [QuotaNoteOn(Head)])).CanReview);

	[Fact]
	public void CopilotStep_AQuotaNoteOnAnOlderCommit_IsNotCopilotsAnswerForTheHead() =>
		Assert.Equal("true", RunStep(Serve(reviews: [QuotaNoteOn(new string('c', 40))])).CanReview);

	[Fact]
	public void CopilotStep_APendingRequestAndASettledRecord_TheRequestWins() =>
		Assert.Equal("true", RunStep(Serve(comments: [AskRecord(3600)], pending: ["Copilot"])).CanReview);

	[Fact]
	public void CopilotStep_ANoteOnTheHead_StandsWhateverIsPending() =>
		Assert.Equal("false", RunStep(Serve(reviews: [QuotaNoteOn()], pending: ["Copilot"])).CanReview);

	// ── Unreadable state: no paid review is bought on a guess, and the person is told ──

	[Theory]
	[MemberData(nameof(Reads))]
	public void CopilotStep_AReadThatFails_GivesUnknownAndAWarningNamingThePr(string route)
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], failing: [route]));

		Assert.Equal("unknown", ran.CanReview);
		Assert.Contains("::warning::", ran.Stdout, StringComparison.Ordinal);
		Assert.Contains($"#{Pr}", ran.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Reads))]
	public void CopilotStep_AReadThatPrintsJunk_GivesUnknown(string route)
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], raw: [route]));

		Assert.Equal("unknown", ran.CanReview);
		Assert.Contains("::warning::", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_TheWarning_SaysWhatToDoOnceTheApiWorks() =>
		Assert.Matches(new Regex("push|re-?add|label", RegexOptions.IgnoreCase), RunStep(Serve(failing: [$"issues/{Pr}/comments"])).Stdout);

	[Fact]
	public void CopilotStep_EveryRead_IsAGetThroughGhApiForThisPr()
	{
		var calls = RunStep(Serve(comments: [AskRecord(3600)])).Calls;

		Assert.NotEmpty(calls);
		Assert.All(calls, call => Assert.Equal("api", call[0]));
		var paths = calls.Select(call => call[1].Split('?')[0].TrimStart('/')).ToHashSet();
		foreach (var needed in (string[])[$"pulls/{Pr}/reviews", $"pulls/{Pr}/requested_reviewers", $"issues/{Pr}/comments"])
			Assert.Contains($"repos/{Repository}/{needed}", paths);
		Assert.All(calls, call => Assert.DoesNotContain(call, arg => arg is "-X" or "--method" or "POST" or "PATCH" or "DELETE"));
	}

	// ── The step's wiring in the workflow ──

	[GeneratedRegex(@"^  [a-z-]+:$")]
	private static partial Regex JobLine();

	// The steps of the merge-from-main job, each as its lines, in order.
	static List<List<string>> MergeFromMainSteps()
	{
		var lines = Workflow.Split('\n');
		var start = Array.IndexOf(lines, "  merge-from-main:");
		var end = Enumerable.Range(start + 1, lines.Length - start - 1).First(i => JobLine().IsMatch(lines[i]));
		var job = lines[start..end];
		var first = Array.FindIndex(job, line => line.Trim() == "steps:");
		var steps = new List<List<string>>();
		foreach (var line in job[(first + 1)..])
		{
			if (line.StartsWith("      - ", StringComparison.Ordinal))
				steps.Add([line]);
			else if (steps.Count > 0)
				steps[^1].Add(line);
		}
		return steps;
	}

	static string StepNamed(string fragment)
	{
		var found = MergeFromMainSteps().Where(step => step.Any(line => line.Contains(fragment, StringComparison.Ordinal))).ToList();
		Assert.True(found.Count == 1, $"{fragment}: {found.Count} steps");
		return string.Join('\n', found[0]);
	}

	[Fact]
	public void CopilotStep_InTheJob_RunsBeforeTheCheckoutAndTheMergeCheck()
	{
		var steps = MergeFromMainSteps();
		var ids = steps.Select(step => step.Select(line => line.Trim()).FirstOrDefault(line => line.StartsWith("id: ", StringComparison.Ordinal))?[4..]).ToList();

		Assert.Equal(0, ids.IndexOf("copilot"));
		Assert.Single(ids, id => id == "check");
		Assert.True(ids.IndexOf("copilot") < ids.IndexOf("check"));
		Assert.True(steps[1].Any(line => line.Contains("actions/checkout", StringComparison.Ordinal)), "the checkout follows the Copilot step");
	}

	[Fact]
	public void CopilotStep_InTheJob_FailsOpenAndHasATimeout()
	{
		var step = StepNamed("id: copilot");

		Assert.Contains("continue-on-error: true", step, StringComparison.Ordinal);
		Assert.Matches(@"timeout-minutes: \d+", step);
		Assert.Contains("GH_TOKEN: ${{ github.token }}", step, StringComparison.Ordinal);
		Assert.Contains("python3 -I -", step, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("actions/checkout")]
	[InlineData("id: check")]
	public void CheckoutAndMergeCheck_InTheJob_RunOnlyWhereCopilotCantReview(string fragment)
	{
		var step = StepNamed(fragment);

		Assert.True(step.Replace("\"", "'", StringComparison.Ordinal).Contains("if: steps.copilot.outputs.can_review == 'false'", StringComparison.Ordinal)
			|| Regex.IsMatch(step, @"if: \$\{\{\s*steps\.copilot\.outputs\.can_review == 'false'\s*\}\}"), step);
	}

	[Fact]
	public void MergeFromMainJob_ItsSkipOutput_AlsoSkipsWhileCopilotCanReviewOrTheStateIsUnknown()
	{
		var skip = Regex.Match(Workflow, "^      skip: (.*)$", RegexOptions.Multiline);

		Assert.True(skip.Success, "merge-from-main has no skip output");
		Assert.Contains("steps.copilot.outputs.can_review != 'false'", skip.Groups[1].Value, StringComparison.Ordinal);
		Assert.Contains("steps.check.outputs.skip == 'true'", skip.Groups[1].Value, StringComparison.Ordinal);
	}

	static string Script => Steps.Heredoc(WorkflowFiles.Step("claude-review.yml", "copilot")).Run;

	[Fact]
	public void CopilotStep_TheQuotaNoteAndTheAskMarker_AreTheOnesPrAutoMergeUses()
	{
		var script = Script;
		var source = File.ReadAllText(Repo.Path(".github", "workflows", "pr-automerge.yml"));

		Assert.Contains(AskMarker, script, StringComparison.Ordinal);
		Assert.Contains("Copilot was unable to review", script, StringComparison.Ordinal);
		Assert.Contains($"const COPILOT_ASKED_MARKER = \"{AskMarker}\";", source, StringComparison.Ordinal);
		Assert.Contains("COPILOT_NO_REVIEW", source, StringComparison.Ordinal);
		Assert.Matches(new Regex("settle|30", RegexOptions.IgnoreCase), script);
	}

	static string Header => Workflow.Split("\n\"on\":", 2)[0];

	[Fact]
	public void WorkflowHeader_ClaudeReviewsOnlyWhereCopilotCant_AndTheLabelIsIgnoredOtherwise()
	{
		Assert.True(Regex.IsMatch(Header, "ignored while Copilot"), "claude-review.yml's header must say the label is ignored while Copilot can review");
		Assert.Matches(new Regex("never (gets|reviews)|only where Copilot can't|no exception", RegexOptions.IgnoreCase), Header);
	}

	// ── Acceptance criterion 2: Copilot is the exact bot, as in PR Auto-Merge ──
	// On a public repo anyone can register a login such as copilot-x. A review, a requested reviewer or a quota note from an
	// account whose login merely contains "copilot" is not Copilot's.

	[Theory]
	[MemberData(nameof(Impostors))]
	public void CopilotStep_AReviewOfTheHeadByALoginContainingCopilot_IsNotCopilotsReview(string login)
	{
		// With a settled ask, an impostor's COMMENT review must not make the step answer "Copilot has reviewed the head".
		var ran = RunStep(Serve(comments: [AskRecord(3600)], reviews: [CopilotReview(login: login)]));

		Assert.True(ran.CanReview == "false", ran.Stdout);
		Assert.DoesNotContain("Copilot has reviewed the head", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_TheRealBotsReviewOfTheHead_CanReview()
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], reviews: [CopilotReview()]));

		Assert.Equal("true", ran.CanReview);
		Assert.Contains("Copilot has reviewed the head", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_AnImpostorsReviewOfTheHeadWithNoAsk_DoesNotStallThePr()
	{
		// No ask at all: the answer is "Copilot hasn't been asked", and the impostor's review is not what says so.
		var ran = RunStep(Serve(reviews: [CopilotReview(login: "copilot-x")]));

		Assert.Equal("true", ran.CanReview);
		Assert.DoesNotContain("Copilot has reviewed the head", ran.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Impostors))]
	public void CopilotStep_ARequestedReviewerWhoseLoginContainsCopilot_IsNotACopilotRequest(string login)
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], pending: [login]));

		Assert.True(ran.CanReview == "false", ran.Stdout);
		Assert.DoesNotContain("review is requested", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_ATeamNamedCopilot_IsNotACopilotRequest()
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], teams: ["copilot"]));

		Assert.True(ran.CanReview == "false", ran.Stdout);
		Assert.DoesNotContain("review is requested", ran.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("Copilot")]
	[InlineData(Bot)]
	public void CopilotStep_TheBotsOwnLoginsAsARequestedReviewer_AreCopilotsRequest(string login)
	{
		var ran = RunStep(Serve(comments: [AskRecord(3600)], pending: [login]));

		Assert.Equal("true", ran.CanReview);
		Assert.Contains("review is requested", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_AnImpostorAmongOtherPendingReviewers_DoesNotHideTheRealRequest() =>
		Assert.Equal("true", RunStep(Serve(comments: [AskRecord(3600)], pending: ["copilot-x", "Copilot"])).CanReview);

	[Theory]
	[MemberData(nameof(Impostors))]
	public void CopilotStep_AnImpostorsQuotaNoteOnTheHead_IsNotCopilotsAnswer(string login)
	{
		// No ask: the impostor's "Copilot was unable to review" note must not call in a paid review the merge gate doesn't count.
		var ran = RunStep(Serve(reviews: [CopilotReview(Head, QuotaNote, login)]));

		Assert.True(ran.CanReview == "true", ran.Stdout);
		Assert.DoesNotContain("quota note", ran.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[MemberData(nameof(Impostors))]
	public void CopilotStep_AnImpostorsQuotaNoteOnTheEventHeadAfterThePrMovedOn_IsNotCopilotsAnswer(string login)
	{
		var ran = RunStep(Serve(current: Other, reviews: [CopilotReview(Head, QuotaNote, login)]));

		Assert.True(ran.CanReview == "true", ran.Stdout);
		Assert.DoesNotContain("quota note", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_AnImpostorsQuotaNote_DoesNotStandInForASettledAsk()
	{
		// With a settled ask the answer is the ask's, never "answered with its quota note".
		var ran = RunStep(Serve(comments: [AskRecord(3600)], reviews: [CopilotReview(Head, QuotaNote, "copilot-x")]));

		Assert.Equal("false", ran.CanReview);
		Assert.DoesNotContain("quota note", ran.Stdout, StringComparison.Ordinal);
		Assert.Contains("no review request is pending", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_TheRealBotsQuotaNote_CantReview()
	{
		var ran = RunStep(Serve(reviews: [QuotaNoteOn()]));

		Assert.Equal("false", ran.CanReview);
		Assert.Contains("quota note", ran.Stdout, StringComparison.Ordinal);
	}

	[Fact]
	public void CopilotStep_ItsScript_NamesTheExactBotLoginAndMatchesNoLooseCopilot()
	{
		var script = Script;

		Assert.Contains(Bot, script, StringComparison.Ordinal);
		Assert.False(Regex.IsMatch(script, @"re\.compile\(\s*[""']copilot[""']", RegexOptions.IgnoreCase), "the step still matches any login containing 'copilot'");
	}

	// ── Acceptance criterion 3: the header names the exact bot ──

	[Fact]
	public void WorkflowHeader_SaysPrAutoMergePostsTheAskRecord_AndNamesTheExactBot()
	{
		Assert.True(Header.Contains("The ask record that rule reads is posted by PR\n# Auto-Merge.", StringComparison.Ordinal), "the header must say who posts the ask record");
		Assert.True(Header.Contains(Bot, StringComparison.Ordinal), "the header must name the exact bot Copilot is matched as");
	}
}
