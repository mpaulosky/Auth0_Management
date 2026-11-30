using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// Tests of this repo's .github/scripts/SecurityAudit.cs, one method each (named Method_Scenario_Expected). The GitHub API is a stand-in that
// answers each path from a fixture: Clean() is the origin's state at River's last audit (2026-11-29), which the checked-in baseline,
// .github/security-audit.json, accepts. Each test plants one change in it and checks what the audit and the tracking issue make of it.
public sealed class SecurityAuditTests : IDisposable
{
	const string Repository = "mpaulosky/Auth0_Management";
	// A value no report, results file or issue may ever hold: it stands for a secret in a field the audit must not read.
	const string Planted = "PLANTED-SECRET-VALUE-0123456789";

	readonly string tmp = Directory.CreateTempSubdirectory("security-audit.").FullName;

	public void Dispose() => Directory.Delete(tmp, true);

	static JsonNode Baseline() => JsonNode.Parse(File.ReadAllText(Repo.Path(".github", "security-audit.json")))!;

	static ApiResponse Ok(string json) => new(200, JsonNode.Parse(json), "");

	static ApiResponse Status(int status, string message) => new(status, null, message);

	const string StatusChecks = """
			[{"context":"Build Solution","integration_id":15368},{"context":"Test Suite","integration_id":15368},{"context":"Branch name","integration_id":15368},
			 {"context":"PR title","integration_id":15368},{"context":"actionlint","integration_id":15368},{"context":"zizmor","integration_id":15368},
			 {"context":"shellcheck","integration_id":15368},{"context":"markdownlint","integration_id":15368},{"context":"yamllint","integration_id":15368},
			 {"context":"Cleanup script tests","integration_id":15368},{"context":"Hook tests","integration_id":15368},{"context":"PR watcher script tests","integration_id":15368},
			 {"context":"Auto-merge tests","integration_id":15368}]
			""";

	// The required checks with one changed: dropped when change is null, else rewritten by it.
	static string StatusChecksWith(string context, Action<JsonObject>? change = null)
	{
		var checks = JsonNode.Parse(StatusChecks)!.AsArray();
		var check = checks.Single(c => (string?)c!["context"] == context)!.AsObject();
		if (change is null)
			checks.Remove(check);
		else
			change(check);
		return checks.ToJsonString();
	}

	const string CodeQl = """[{"alerts_threshold":"errors","security_alerts_threshold":"high_or_higher","tool":"CodeQL"}]""";

	// The environments on origin once the owner has set up security-audit and #52's ci, release and review (#71): each limited to the
	// branch policies the baseline names.
	const string Environments = """
			{"total_count":5,"environments":[
			 {"id":1,"name":"github-pages","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}},
			 {"id":2,"name":"security-audit","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}},
			 {"id":3,"name":"ci","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}},
			 {"id":4,"name":"release","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}},
			 {"id":5,"name":"review","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}}]}
			""";

	static ApiResponse BranchPolicies(params string[] policies) =>
			Ok($$"""{"total_count":{{policies.Length}},"branch_policies":[{{string.Join(",", policies)}}]}""");

	const string MainPolicy = """{"id":68778096,"name":"main","type":"branch"}""";
	const string PullMergePolicy = """{"id":68778097,"name":"refs/pull/*/merge","type":"branch"}""";

	static ApiResponse SecretsNamed(params string[] names) =>
			Ok($$"""{"total_count":{{names.Length}},"secrets":[{{string.Join(",", names.Select(name => $$$"""{"name":"{{{name}}}","created_at":"2026-11-30T00:00:00Z"}"""))}}]}""");

	static string Rules(string pullRequest = """{"allowed_merge_methods":["squash"],"dismiss_stale_reviews_on_push":true,"require_code_owner_review":false,"require_last_push_approval":false,"required_approving_review_count":0,"required_review_thread_resolution":false}""",
			string statusChecks = StatusChecks, bool strict = true, string tools = CodeQl) => $$$"""
			[{"type":"deletion"},{"type":"non_fast_forward"},{"type":"required_linear_history"},
			 {"type":"pull_request","parameters":{{{pullRequest}}}},
			 {"type":"required_status_checks","parameters":{"do_not_enforce_on_create":true,"required_status_checks":{{{statusChecks}}},"strict_required_status_checks_policy":{{{(strict ? "true" : "false")}}}}},
			 {"type":"code_scanning","parameters":{"code_scanning_tools":{{{tools}}}}}]
			""";

	// The origin's state at River's last audit, path by path (each relative to repos/{owner}/{repo}).
	static Dictionary<string, ApiResponse> Clean()
	{
		var rules = JsonNode.Parse(Rules())!.AsArray();
		foreach (var rule in rules)
			rule!["ruleset_id"] = 28320511;
		return new()
		{
			[""] = Ok("""
					{"full_name":"mpaulosky/Auth0_Management","security_and_analysis":{"dependabot_security_updates":{"status":"enabled"},"secret_scanning":{"status":"enabled"},
					 "secret_scanning_non_provider_patterns":{"status":"disabled"},"secret_scanning_push_protection":{"status":"enabled"},"secret_scanning_validity_checks":{"status":"disabled"}}}
					"""),
			["dependabot/alerts?state=open&per_page=100"] = Ok("[]"),
			["code-scanning/alerts?state=open&per_page=100"] = Ok("[]"),
			[DismissedDependabot] = Ok(DependabotAlertOne),
			[DismissedCodeScanning] = Ok("[]"),
			["branches/main/protection"] = Status(404, "Branch not protected"),
			["rules/branches/main?per_page=100"] = new(200, rules, ""),
			["rulesets?includes_parents=true&per_page=100"] = Ok("""[{"id":28320511,"name":"main-rules","target":"branch","source_type":"Repository","enforcement":"active"}]"""),
			["rulesets/28320511"] = Ok($$$"""
					{"id":28320511,"name":"main-rules","target":"branch","enforcement":"active","bypass_actors":[],"current_user_can_bypass":"never",
					 "conditions":{"ref_name":{"exclude":[],"include":["~DEFAULT_BRANCH"]}},"rules":{{{Rules()}}}}
					"""),
			["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"all","sha_pinning_required":true}"""),
			["actions/permissions/workflow"] = Ok("""{"default_workflow_permissions":"read","can_approve_pull_request_reviews":false}"""),
			["actions/permissions/fork-pr-contributor-approval"] = Ok("""{"approval_policy":"first_time_contributors"}"""),
			["keys?per_page=100"] = Ok("[]"),
			["hooks?per_page=100"] = Ok("[]"),
			["actions/secrets?per_page=100"] = Ok("""
					{"total_count":3,"secrets":[{"name":"CLAUDE_CODE_OAUTH_TOKEN","created_at":"2026-11-29T17:31:42Z"},{"name":"RELEASE_PR_PAT","created_at":"2026-11-29T17:31:42Z"},
					 {"name":"TEST_ENV","created_at":"2026-11-29T17:31:44Z"}]}
					"""),
			["dependabot/secrets?per_page=100"] = Ok("""{"total_count":0,"secrets":[]}"""),
			["environments?per_page=100"] = Ok(Environments),
			["environments/github-pages/deployment-branch-policies?per_page=100"] = BranchPolicies(MainPolicy),
			["environments/security-audit/deployment-branch-policies?per_page=100"] = BranchPolicies(MainPolicy),
			["environments/github-pages/secrets?per_page=100"] = Ok("""{"total_count":0,"secrets":[]}"""),
			["environments/security-audit/secrets?per_page=100"] = Ok("""{"total_count":1,"secrets":[{"name":"SECURITY_AUDIT_TOKEN","created_at":"2026-11-30T00:00:00Z"}]}"""),
			["environments/ci/deployment-branch-policies?per_page=100"] = BranchPolicies(MainPolicy, PullMergePolicy),
			["environments/release/deployment-branch-policies?per_page=100"] = BranchPolicies(MainPolicy),
			["environments/review/deployment-branch-policies?per_page=100"] = BranchPolicies(PullMergePolicy),
			["environments/ci/secrets?per_page=100"] = SecretsNamed("TEST_ENV"),
			["environments/release/secrets?per_page=100"] = SecretsNamed("CLAUDE_CODE_OAUTH_TOKEN", "RELEASE_PR_PAT"),
			["environments/review/secrets?per_page=100"] = SecretsNamed("CLAUDE_CODE_OAUTH_TOKEN"),
		};
	}

	// The dismissed alerts' reads: Dependabot's, dismissed by hand or by an auto-triage rule, and code scanning's.
	const string DismissedDependabot = "dependabot/alerts?state=auto_dismissed,dismissed&per_page=100";
	const string DismissedCodeScanning = "code-scanning/alerts?state=dismissed&per_page=100";

	// Origin's one dismissed alert: katex, low, dismissed as not_used after #10's analysis.
	const string DependabotAlertOne = """
			[{"number":1,"state":"dismissed","dismissed_reason":"not_used","dismissed_comment":"Not used, see #10.",
			  "dependency":{"package":{"ecosystem":"npm","name":"katex"}},"security_advisory":{"severity":"low"}}]
			""";

	sealed class FakeAudit(Dictionary<string, ApiResponse> responses) : IAuditGitHub
	{
		public readonly List<string> Asked = [];

		public ApiResponse Get(string path, bool list = false)
		{
			Asked.Add(path);
			return responses.TryGetValue(path, out var response) ? response : throw new InvalidOperationException($"the audit asked for a path the fixture doesn't have: {path}");
		}
	}

	sealed class FakeIssues(long? open = null) : IIssueGitHub
	{
		public long? Open = open;
		public readonly List<string> Calls = [];
		public string Body = "";
		public string? FoundWith;

		public long? FindOpenIssue(string title, string label, string creator)
		{
			FoundWith = $"{title}|{label}|{creator}";
			return Open;
		}

		public long CreateIssue(string title, string body, string label)
		{
			Calls.Add($"create {title} [{label}]");
			Body = body;
			Open = 77;
			return 77;
		}

		public void EditIssue(long number, string body)
		{
			Calls.Add($"edit #{number}");
			Body = body;
		}

		public void Comment(long number, string body)
		{
			Calls.Add($"comment #{number}");
			Body = body;
		}

		public void CloseIssue(long number)
		{
			Calls.Add($"close #{number}");
			Open = null;
		}
	}

	static List<AuditSection> Audit(Dictionary<string, ApiResponse> responses) => SecurityAudit.Audit(new FakeAudit(responses), Baseline(), Repository);

	const string Site = $"https://github.com/{Repository}";

	static List<string> Findings(Dictionary<string, ApiResponse> responses) => [.. Audit(responses).SelectMany(section => section.Findings)];

	static string OnlyFinding(Dictionary<string, ApiResponse> responses, string section)
	{
		var sections = Audit(responses);
		Assert.All(sections.Where(s => s.Title != section), s => Assert.Empty(s.Findings));
		return Assert.Single(Assert.Single(sections, s => s.Title == section).Findings);
	}

	// Audit()

	[Fact]
	public void Audit_StateOnOrigin_HasNoFindingsInAnyOfTheEightSections()
	{
		var sections = Audit(Clean());

		Assert.Equal(["Dependabot alerts", "Code scanning alerts", "Secret scanning and push protection", "Branch protection and rulesets on main",
				"Actions permissions", "Environments", "Deploy keys and webhooks", "Secret names"], sections.Select(s => s.Title));
		Assert.All(sections, s => Assert.Empty(s.Findings));
		Assert.All(sections, s => Assert.NotEmpty(s.State));
	}

	// The repo is public, and so are the tracking issue and the run's summary: an open alert is counted and linked by its number, and the
	// link is built from the repository, never taken from the alert's html_url. GitHub shows its details only to those who may see them.
	[Fact]
	public void Audit_OpenDependabotAlert_IsAFindingLinkingOnlyItsNumber()
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""
				[{"number":3,"state":"open","html_url":"https://elsewhere.example.test/a","dependency":{"package":{"ecosystem":"npm","name":"re2js"},
				  "manifest_path":"src/UI/pnpm-lock.yaml"},"security_advisory":{"ghsa_id":"GHSA-xxxx-yyyy-zzzz","severity":"high","summary":"ReDoS"}}]
				""");

		var finding = OnlyFinding(responses, "Dependabot alerts");
		var state = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts").State;

		Assert.Equal($"Open alert 3: {Site}/security/dependabot/3.", finding);
		Assert.Equal($"1 open alert: {Site}/security.", state[0]);
	}

	[Fact]
	public void Audit_OpenCodeScanningAlert_IsAFindingLinkingOnlyItsNumber()
	{
		var responses = Clean();
		responses["code-scanning/alerts?state=open&per_page=100"] = Ok("""
				[{"number":5,"state":"open","html_url":"https://elsewhere.example.test/c","rule":{"id":"actions/untrusted-checkout","severity":"error",
				  "security_severity_level":"critical"},"tool":{"name":"CodeQL"},"most_recent_instance":{"location":{"path":".github/workflows/x.yml","start_line":12}}}]
				""");

		var finding = OnlyFinding(responses, "Code scanning alerts");

		Assert.Equal($"Open alert 5: {Site}/security/code-scanning/5.", finding);
	}

	[Fact]
	public void Audit_OpenAlertWithoutANumber_IsAFindingLinkingTheSecurityTab()
	{
		var responses = Clean();
		responses["code-scanning/alerts?state=open&per_page=100"] = Ok("""[{"state":"open","rule":{"id":"r"}}]""");

		Assert.Equal($"An open alert with no number: {Site}/security/code-scanning.", OnlyFinding(responses, "Code scanning alerts"));
	}

	[Theory]
	[InlineData("o/r)](https://elsewhere.example.test")]
	[InlineData("o/r <b>")]
	[InlineData("")]
	// .NET's "$" also matches before a final line break, so only "\z" keeps one out of a link.
	[InlineData("o/r\n")]
	public void Audit_RepositoryNotAnOwnerAndName_MakesNoLink(string repository)
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""[{"number":3}]""");

		var section = Assert.Single(SecurityAudit.Audit(new FakeAudit(responses), Baseline(), repository), s => s.Title == "Dependabot alerts");

		Assert.Equal("Open alert 3, on the repository's Security tab.", Assert.Single(section.Findings));
		Assert.Equal("1 open alert, on the repository's Security tab.", section.State[0]);
	}

	// A dismissed alert leaves the open list, so the audit reads the dismissed ones too (#78). Each is counted by its reason, and one the
	// baseline doesn't list is a finding, by its number and link only, as an open alert is. GitHub's reasons are a fixed set; any other is
	// counted as another reason, never printed.
	[Fact]
	public void Audit_DismissedAlertTheBaselineLists_IsCountedByItsReasonNotAFinding()
	{
		var section = Assert.Single(Audit(Clean()), s => s.Title == "Dependabot alerts");

		Assert.Empty(section.Findings);
		Assert.Equal(["No open alerts.", "1 dismissed alert: 1 `not_used`."], section.State);
		Assert.Equal(["No open alerts.", "No dismissed alerts."], Assert.Single(Audit(Clean()), s => s.Title == "Code scanning alerts").State);
	}

	[Theory]
	[InlineData(DismissedDependabot, "Dependabot alerts", "dependabot", """{"number":7,"state":"dismissed","dismissed_reason":"tolerable_risk"}""", "1 `tolerable_risk`")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "dependabot", """{"number":7,"state":"auto_dismissed","dismissed_reason":null}""", "1 auto-dismissed")]
	[InlineData(DismissedCodeScanning, "Code scanning alerts", "code-scanning", """{"number":7,"state":"dismissed","dismissed_reason":"won't fix"}""", "1 `won't fix`")]
	public void Audit_DismissedAlertTheBaselineDoesNotList_IsAFindingLinkingOnlyItsNumber(string path, string title, string kind, string alert, string counted)
	{
		var responses = Clean();
		responses[path].Body!.AsArray().Add(JsonNode.Parse(alert));

		var finding = OnlyFinding(responses, title);
		var state = Assert.Single(Audit(responses), s => s.Title == title).State;

		Assert.Equal($"Dismissed alert 7, which the baseline doesn't list: {Site}/security/{kind}/7.", finding);
		Assert.Contains(counted, state[1]);
	}

	[Fact]
	public void Audit_DismissedAlertWithoutANumber_IsAFindingLinkingTheSecurityTab()
	{
		var responses = Clean();
		responses[DismissedCodeScanning] = Ok("""[{"state":"dismissed","dismissed_reason":"false positive"}]""");

		Assert.Equal($"A dismissed alert with no number: {Site}/security/code-scanning.", OnlyFinding(responses, "Code scanning alerts"));
	}

	[Fact]
	public void Audit_DismissedAlertWithAReasonGitHubDoesNotGive_CountsItAsAnotherReason()
	{
		var responses = Clean();
		responses[DismissedDependabot] = Ok("""[{"number":1,"state":"dismissed","dismissed_reason":"`x` [link](https://elsewhere.example.test) ::error::"}]""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts");

		Assert.Empty(section.Findings);
		Assert.Equal("1 dismissed alert: 1 for another reason.", section.State[1]);
	}

	[Fact]
	public void Audit_AlertTheBaselineListsNoLongerDismissed_IsNoFinding()
	{
		var responses = Clean();
		responses[DismissedDependabot] = Ok("[]");

		var section = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts");

		Assert.Empty(section.Findings);
		Assert.Equal("No dismissed alerts.", section.State[1]);
	}

	[Fact]
	public void Baseline_DismissedAlerts_AreTheOneOriginHas()
	{
		var dismissed = Baseline()["dismissedAlerts"]!;

		Assert.Equal([1L], dismissed["dependabot"]!.AsArray().Select(n => (long)n!));
		Assert.Empty(dismissed["codeScanning"]!.AsArray());
	}

	// Each of GitHub's dismissed_reason values, for the kind that gives it, is counted as itself (Mal's REJECT 8be98327, R1): a reason the
	// audit doesn't know would read "for another reason".
	[Theory]
	[InlineData(DismissedDependabot, "Dependabot alerts", "fix_started")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "inaccurate")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "no_bandwidth")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "not_used")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "tolerable_risk")]
	[InlineData(DismissedCodeScanning, "Code scanning alerts", "false positive")]
	[InlineData(DismissedCodeScanning, "Code scanning alerts", "won't fix")]
	[InlineData(DismissedCodeScanning, "Code scanning alerts", "used in tests")]
	public void Audit_DismissedAlertForEachReasonGitHubGives_IsCountedAsThatReason(string path, string title, string reason)
	{
		var responses = Clean();
		responses[path] = Ok(new JsonArray(new JsonObject { ["number"] = 1, ["state"] = "dismissed", ["dismissed_reason"] = reason }).ToJsonString());

		Assert.Equal($"1 dismissed alert: 1 `{reason}`.", Assert.Single(Audit(responses), s => s.Title == title).State[1]);
	}

	// The state line counts each reason, in ordinal order (a backtick before "a"), and each alert the baseline doesn't list is a finding (R2).
	[Fact]
	public void Audit_DismissedAlertsForSeveralReasons_AreCountedByReasonAndEachIsAFinding()
	{
		var responses = Clean();
		responses[DismissedDependabot] = Ok("""
				[{"number":21,"state":"auto_dismissed","dismissed_reason":null},{"number":22,"state":"dismissed","dismissed_reason":"tolerable_risk"},
				 {"number":23,"state":"dismissed","dismissed_reason":"not_used"},{"number":24,"state":"dismissed","dismissed_reason":"not_used"}]
				""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts");

		Assert.Equal("4 dismissed alerts: 2 `not_used`, 1 `tolerable_risk`, 1 auto-dismissed.", section.State[1]);
		Assert.Equal([.. new[] { 21, 22, 23, 24 }.Select(n => $"Dismissed alert {n}, which the baseline doesn't list: {Site}/security/dependabot/{n}.")],
				section.Findings);
	}

	// Each kind reads its own list (R3): Dependabot's 1 doesn't allow code scanning's 1, and a code-scanning number the baseline lists is no
	// finding.
	[Fact]
	public void Audit_DismissedCodeScanningAlertWithTheNumberDependabotLists_IsAFinding()
	{
		var responses = Clean();
		responses[DismissedCodeScanning] = Ok("""[{"number":1,"state":"dismissed","dismissed_reason":"false positive"}]""");

		Assert.Equal($"Dismissed alert 1, which the baseline doesn't list: {Site}/security/code-scanning/1.", OnlyFinding(responses, "Code scanning alerts"));
	}

	[Fact]
	public void Audit_DismissedCodeScanningAlertTheBaselineLists_IsNoFinding()
	{
		var responses = Clean();
		responses[DismissedCodeScanning] = Ok("""[{"number":5,"state":"dismissed","dismissed_reason":"used in tests"}]""");
		var baseline = Baseline();
		baseline["dismissedAlerts"]!["codeScanning"] = JsonNode.Parse("[5]");

		var sections = SecurityAudit.Audit(new FakeAudit(responses), baseline, Repository);

		Assert.Empty(sections.SelectMany(s => s.Findings));
		Assert.Equal("1 dismissed alert: 1 `used in tests`.", Assert.Single(sections, s => s.Title == "Code scanning alerts").State[1]);
	}

	// The open and dismissed reads fail separately (R4): one that fails leaves the other's findings.
	[Fact]
	public void Audit_OpenAlertAndAFailingDismissedRead_GivesBothFindings()
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""[{"number":31,"state":"open"}]""");
		responses[DismissedDependabot] = Status(403, "Resource not accessible by personal access token");

		var section = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts");

		Assert.Equal(2, section.Findings.Count);
		Assert.Equal($"Open alert 31: {Site}/security/dependabot/31.", section.Findings[0]);
		Assert.StartsWith("Couldn't read the dismissed dependabot alerts: HTTP 403", section.Findings[1]);
		Assert.Equal(["1 open alert: " + Site + "/security."], section.State);
	}

	[Fact]
	public void Audit_FailingOpenReadAndAnUnlistedDismissedAlert_GivesBothFindings()
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Status(403, "Resource not accessible by personal access token");
		responses[DismissedDependabot] = Ok("""[{"number":32,"state":"dismissed","dismissed_reason":"inaccurate"}]""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Dependabot alerts");

		Assert.Equal(2, section.Findings.Count);
		Assert.StartsWith("Couldn't read the open dependabot alerts: HTTP 403", section.Findings[0]);
		Assert.Equal($"Dismissed alert 32, which the baseline doesn't list: {Site}/security/dependabot/32.", section.Findings[1]);
		Assert.Equal(["1 dismissed alert: 1 `inaccurate`."], section.State);
	}

	[Theory]
	[InlineData("secret_scanning")]
	[InlineData("secret_scanning_push_protection")]
	[InlineData("dependabot_security_updates")]
	public void Audit_BaselineFeatureSwitchedOff_IsAFinding(string feature)
	{
		var responses = Clean();
		responses[""].Body!["security_and_analysis"]![feature]!["status"] = "disabled";

		Assert.Contains(feature, OnlyFinding(responses, "Secret scanning and push protection"));
	}

	[Fact]
	public void Audit_FeatureOutsideTheBaselineSwitchedOn_IsNoFinding()
	{
		var responses = Clean();
		responses[""].Body!["security_and_analysis"]!["secret_scanning_validity_checks"]!["status"] = "enabled";

		Assert.Empty(Findings(responses));
	}

	[Fact]
	public void Audit_NoSecurityAndAnalysisBlock_IsAFindingNamingTheTokenPermission()
	{
		// GitHub shows the block only to a token that can administer the repository.
		var responses = Clean();
		responses[""].Body!.AsObject().Remove("security_and_analysis");

		Assert.Contains("Administration: read", OnlyFinding(responses, "Secret scanning and push protection"));
	}

	[Theory]
	[InlineData("deletion")]
	[InlineData("non_fast_forward")]
	[InlineData("required_linear_history")]
	[InlineData("pull_request")]
	[InlineData("required_status_checks")]
	[InlineData("code_scanning")]
	public void Audit_BaselineRuleGoneFromMain_IsAFinding(string type)
	{
		var responses = Clean();
		var rules = responses["rules/branches/main?per_page=100"].Body!.AsArray();
		rules.Remove(rules.Single(rule => (string?)rule!["type"] == type));

		Assert.Contains(Findings(responses), finding => finding.Contains(type, StringComparison.Ordinal));
	}

	// The baseline is origin's: the 13 checks main-rules requires (#46 added three, and the owner Auto-merge tests) and the three Actions secrets origin has.
	[Fact]
	public void Baseline_RequiredStatusChecks_AreTheOnesMainRulesRequires() =>
			Assert.Equal(JsonNode.Parse(StatusChecks)!.AsArray().Select(c => (string)c!["context"]!).Order(StringComparer.Ordinal),
					Baseline()["rules"]!["requiredStatusChecks"]!.AsArray().Select(c => (string)c!).Order(StringComparer.Ordinal));

	[Fact]
	public void Baseline_ActionsSecrets_AreTheThreeOriginHas() =>
			Assert.Equal(["CLAUDE_CODE_OAUTH_TOKEN", "RELEASE_PR_PAT", "TEST_ENV"],
					Baseline()["secrets"]!["actions"]!.AsArray().Select(c => (string)c!).Order(StringComparer.Ordinal));

	[Theory]
	[InlineData("zizmor")]
	[InlineData("Cleanup script tests")]
	[InlineData("Hook tests")]
	[InlineData("PR watcher script tests")]
	[InlineData("Auto-merge tests")]
	public void Audit_RequiredCheckDropped_IsAFindingNamingIt(string context)
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(statusChecks: StatusChecksWith(context)));

		Assert.Contains(context, OnlyFinding(responses, "Branch protection and rulesets on main"));
	}

	[Theory]
	[InlineData(99)]
	[InlineData(null)]
	public void Audit_RequiredCheckFromAnyApp_IsAFinding(int? integration)
	{
		// Without GitHub Actions' integration_id, a status of that name from any app or token satisfies the rule.
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(statusChecks: StatusChecksWith("Hook tests", check =>
		{
			if (integration is null)
				check.Remove("integration_id");
			else
				check["integration_id"] = integration;
		})));

		var finding = OnlyFinding(responses, "Branch protection and rulesets on main");

		Assert.Contains("Hook tests", finding);
		Assert.Contains("15368", finding);
	}

	[Theory]
	[InlineData("ANTHROPIC_API_KEY")]
	[InlineData("COPILOT_ASSIGN_TOKEN")]
	public void Audit_ActionsSecretOriginDoesNotHave_IsACountedFinding(string name)
	{
		var responses = Clean();
		responses["actions/secrets?per_page=100"].Body!["secrets"]!.AsArray().Add(new JsonObject { ["name"] = name });

		Assert.Equal("1 Actions secret isn't in the baseline.", OnlyFinding(responses, "Secret names"));
		Assert.DoesNotContain(name, SecurityAudit.Report(Repository, Audit(responses)));
	}

	[Fact]
	public void Audit_RequiredCheckAdded_IsNoFinding()
	{
		var responses = Clean();
		var checks = JsonNode.Parse(StatusChecks)!.AsArray();
		checks.Add(new JsonObject { ["context"] = "CodeQL" });
		responses["rules/branches/main?per_page=100"] = Ok(Rules(statusChecks: checks.ToJsonString()));

		Assert.Empty(Findings(responses));
	}

	[Fact]
	public void Audit_StrictStatusChecksOff_IsAFinding()
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(strict: false));

		Assert.Contains("strict", OnlyFinding(responses, "Branch protection and rulesets on main"));
	}

	[Fact]
	public void Audit_StaleReviewsKeptOnPush_IsAFinding()
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(pullRequest: """{"dismiss_stale_reviews_on_push":false,"required_approving_review_count":0}"""));

		Assert.Contains("dismiss_stale_reviews_on_push", OnlyFinding(responses, "Branch protection and rulesets on main"));
	}

	[Fact]
	public void Audit_MoreApprovalsRequired_IsNoFinding()
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(pullRequest: """{"dismiss_stale_reviews_on_push":true,"required_approving_review_count":2}"""));

		Assert.Empty(Findings(responses));
	}

	[Fact]
	public void Audit_CodeQlNoLongerRequired_IsAFinding()
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(tools: "[]"));

		Assert.Contains("CodeQL", OnlyFinding(responses, "Branch protection and rulesets on main"));
	}

	// The code_scanning rule blocks a merge on CodeQL alerts at or above its thresholds; a lower one lets more through.
	[Theory]
	[InlineData("none", "high_or_higher", "alerts_threshold")]
	[InlineData("errors", "none", "security_alerts_threshold")]
	[InlineData("errors", "critical", "security_alerts_threshold")]
	[InlineData("something_new", "high_or_higher", "something_new")]
	[InlineData("errors", null, "security_alerts_threshold")]
	public void Audit_CodeQlThresholdLowered_IsAFinding(string alerts, string? security, string named)
	{
		var tool = new JsonObject { ["alerts_threshold"] = alerts, ["tool"] = "CodeQL" };
		if (security is not null)
			tool["security_alerts_threshold"] = security;
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(tools: new JsonArray(tool).ToJsonString()));

		var finding = OnlyFinding(responses, "Branch protection and rulesets on main");

		Assert.Contains("CodeQL", finding);
		Assert.Contains(named, finding);
	}

	[Theory]
	[InlineData("errors_and_warnings", "high_or_higher")]
	[InlineData("errors", "medium_or_higher")]
	[InlineData("all", "all")]
	public void Audit_CodeQlThresholdRaised_IsNoFinding(string alerts, string security)
	{
		var responses = Clean();
		responses["rules/branches/main?per_page=100"] = Ok(Rules(tools: $$"""[{"alerts_threshold":"{{alerts}}","security_alerts_threshold":"{{security}}","tool":"CodeQL"}]"""));

		Assert.Empty(Findings(responses));
	}

	[Fact]
	public void Audit_RulesetGainsABypassActor_IsAFindingCountingIt()
	{
		var responses = Clean();
		responses["rulesets/28320511"].Body!["bypass_actors"] = JsonNode.Parse("""
				[{"actor_id":5,"actor_type":"RepositoryRole","bypass_mode":"always"},{"actor_id":6,"actor_type":"Team","bypass_mode":"pull_request"}]
				""");

		var finding = OnlyFinding(responses, "Branch protection and rulesets on main");

		// Who may bypass a ruleset is admin-only on GitHub, and names the account to go after.
		Assert.Equal("Ruleset `main-rules` has 2 bypass actors the baseline doesn't allow.", finding);
	}

	[Fact]
	public void Audit_RulesetWithoutBypassActorsShown_IsAFindingNamingTheTokenPermission()
	{
		var responses = Clean();
		responses["rulesets/28320511"].Body!.AsObject().Remove("bypass_actors");

		Assert.Contains("Administration: read", OnlyFinding(responses, "Branch protection and rulesets on main"));
	}

	[Theory]
	[InlineData("evaluate")]
	[InlineData("disabled")]
	public void Audit_BaselineRulesetNotActive_IsAFinding(string enforcement)
	{
		var responses = Clean();
		responses["rulesets?includes_parents=true&per_page=100"].Body![0]!["enforcement"] = enforcement;
		responses["rulesets/28320511"].Body!["enforcement"] = enforcement;

		Assert.Contains(Findings(responses), finding => finding.Contains("main-rules", StringComparison.Ordinal) && finding.Contains(enforcement, StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_BaselineRulesetGone_IsAFinding()
	{
		var responses = Clean();
		responses["rulesets?includes_parents=true&per_page=100"] = Ok("[]");

		Assert.Contains(Findings(responses), finding => finding.Contains("main-rules", StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_ClassicBranchProtectionAdded_IsStateNotAFinding()
	{
		var responses = Clean();
		responses["branches/main/protection"] = Ok("""{"enforce_admins":{"enabled":true}}""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Branch protection and rulesets on main");

		Assert.Empty(section.Findings);
		Assert.Contains(section.State, line => line.Contains("Classic branch protection", StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_DefaultWorkflowPermissionsWrite_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions/workflow"] = Ok("""{"default_workflow_permissions":"write","can_approve_pull_request_reviews":false}""");

		Assert.Contains("default_workflow_permissions", OnlyFinding(responses, "Actions permissions"));
	}

	[Fact]
	public void Audit_ActionsMayApprovePullRequests_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions/workflow"] = Ok("""{"default_workflow_permissions":"read","can_approve_pull_request_reviews":true}""");

		Assert.Contains("can_approve_pull_request_reviews", OnlyFinding(responses, "Actions permissions"));
	}

	[Fact]
	public void Audit_ForkApprovalLoosened_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions/fork-pr-contributor-approval"] = Ok("""{"approval_policy":"first_time_contributors_new_to_github"}""");

		Assert.Contains("approval_policy", OnlyFinding(responses, "Actions permissions"));
	}

	[Fact]
	public void Audit_ActionsTightened_IsNoFinding()
	{
		// #10's hardening: SHA pinning required and approval for every outside contributor; an allow-list of actions is stricter still.
		var responses = Clean();
		responses["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"selected","sha_pinning_required":true}""");
		responses["actions/permissions/fork-pr-contributor-approval"] = Ok("""{"approval_policy":"all_external_contributors"}""");

		Assert.Empty(Findings(responses));
	}

	// The owner turned sha_pinning_required on (#10), so the baseline requires it and switching it off is a finding.
	[Fact]
	public void Baseline_ShaPinning_IsRequiredAsOnOrigin() => Assert.True((bool)Baseline()["actions"]!["shaPinningRequired"]!);

	[Fact]
	public void Audit_ShaPinningSwitchedOff_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"all","sha_pinning_required":false}""");

		Assert.Contains("sha_pinning_required", OnlyFinding(responses, "Actions permissions"));
	}

	[Fact]
	public void Audit_UnknownForkApprovalPolicy_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions/fork-pr-contributor-approval"] = Ok("""{"approval_policy":"something_new"}""");

		Assert.Contains("something_new", OnlyFinding(responses, "Actions permissions"));
	}

	// Deploy keys and webhooks are admin-only on GitHub, and their titles, names and events tell which outside systems the repo trusts: the
	// report counts them and links the settings page.
	[Fact]
	public void Audit_DeployKeyAdded_IsACountedFindingAndAWritableOneIsTwo()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok($$$"""[{"id":9,"title":"ci box","read_only":false,"key":"ssh-ed25519 {{{Planted}}}","created_at":"2026-11-30T00:00:00Z"}]""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Deploy keys and webhooks");

		Assert.Equal([$"1 deploy key isn't in the baseline: {Site}/settings/keys.", $"1 deploy key can write to the repository: {Site}/settings/keys."], section.Findings);
		Assert.Equal(["1 deploy key.", "No webhooks."], section.State);
	}

	[Fact]
	public void Audit_WebhookAdded_IsACountedFindingAndOneWithoutTlsChecksIsTwo()
	{
		var responses = Clean();
		responses["hooks?per_page=100"] = Ok($$$"""
				[{"id":11,"name":"web","active":true,"events":["push","pull_request"],
				  "config":{"url":"https://hooks.example.test/?token={{{Planted}}}","secret":"{{{Planted}}}","insecure_ssl":"1","content_type":"json"}},
				 {"id":12,"name":"web","active":false,"events":["push"],"config":{"insecure_ssl":"1"}}]
				""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Deploy keys and webhooks");

		Assert.Equal([$"2 webhooks aren't in the baseline: {Site}/settings/hooks.", $"2 webhooks skip TLS certificate checks (insecure_ssl is 1): {Site}/settings/hooks."],
				section.Findings);
		Assert.Equal(["No deploy keys.", "2 webhooks."], section.State);
	}

	// The baseline's allowlists: a bypass actor, deploy key or webhook it lists is counted in the state but is no finding. Each case holds two;
	// with both allowed there's no finding, and with one allowed the finding counts only the other, so a count that ignores the allowlist
	// reads 2.
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Audit_BypassActorTheBaselineAllows_IsNoFinding(bool allowBoth)
	{
		var responses = Clean();
		responses["rulesets/28320511"].Body!["bypass_actors"] = JsonNode.Parse("""
				[{"actor_id":5,"actor_type":"RepositoryRole","bypass_mode":"always"},{"actor_id":6,"actor_type":"Team","bypass_mode":"always"}]
				""");
		var baseline = Baseline();
		baseline["rules"]!["bypassActors"] = allowBoth ? new JsonArray("RepositoryRole:5", "Team:6") : new JsonArray("RepositoryRole:5");

		var sections = SecurityAudit.Audit(new FakeAudit(responses), baseline, Repository);

		Assert.Equal(allowBoth ? [] : ["Ruleset `main-rules` has 1 bypass actor the baseline doesn't allow."], sections.SelectMany(s => s.Findings));
		Assert.Contains("Ruleset `main-rules` (ID `28320511`): `active`, 2 bypass actors.", sections.SelectMany(s => s.State));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Audit_DeployKeyTheBaselineAllows_IsNoFinding(bool allowBoth)
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok("""[{"id":9,"title":"ci box","read_only":true},{"id":10,"title":"other box","read_only":true}]""");
		var baseline = Baseline();
		baseline["deployKeys"] = allowBoth ? new JsonArray("ci box", "other box") : new JsonArray("ci box");

		var sections = SecurityAudit.Audit(new FakeAudit(responses), baseline, Repository);

		Assert.Equal(allowBoth ? [] : [$"1 deploy key isn't in the baseline: {Site}/settings/keys."], sections.SelectMany(s => s.Findings));
		Assert.Equal(["2 deploy keys.", "No webhooks."], Assert.Single(sections, s => s.Title == "Deploy keys and webhooks").State);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Audit_WebhookTheBaselineAllows_IsNoFinding(bool allowBoth)
	{
		var responses = Clean();
		responses["hooks?per_page=100"] = Ok("""[{"id":11,"config":{"insecure_ssl":"0"}},{"id":12,"config":{"insecure_ssl":"0"}}]""");
		var baseline = Baseline();
		// Parsed, as .github/security-audit.json is: an id read from JSON is a long.
		baseline["webhooks"] = JsonNode.Parse(allowBoth ? "[11, 12]" : "[11]");

		var sections = SecurityAudit.Audit(new FakeAudit(responses), baseline, Repository);

		Assert.Equal(allowBoth ? [] : [$"1 webhook isn't in the baseline: {Site}/settings/hooks."], sections.SelectMany(s => s.Findings));
		Assert.Equal(["No deploy keys.", "2 webhooks."], Assert.Single(sections, s => s.Title == "Deploy keys and webhooks").State);
	}

	// A secret name in the baseline is public already, in .github/security-audit.json; one outside it can name a provider, so it's counted.
	[Theory]
	[InlineData("actions/secrets?per_page=100", "Actions")]
	[InlineData("dependabot/secrets?per_page=100", "Dependabot")]
	[InlineData("environments/security-audit/secrets?per_page=100", "Environment `security-audit`")]
	[InlineData("environments/ci/secrets?per_page=100", "Environment `ci`")]
	[InlineData("environments/release/secrets?per_page=100", "Environment `release`")]
	[InlineData("environments/review/secrets?per_page=100", "Environment `review`")]
	public void Audit_SecretNameOutsideTheBaseline_IsAFindingCountingIt(string path, string label)
	{
		var responses = Clean();
		responses[path].Body!["secrets"]!.AsArray().Add(new JsonObject { ["name"] = "NEW_DEPLOY_TOKEN", ["value"] = Planted });

		var finding = OnlyFinding(responses, "Secret names");
		var section = Assert.Single(Audit(responses), s => s.Title == "Secret names");

		Assert.Equal($"1 {label} secret isn't in the baseline.", finding);
		Assert.Contains(section.State, line => line.StartsWith($"{label} secrets: ", StringComparison.Ordinal) && line.EndsWith("1 other, not in the baseline.", StringComparison.Ordinal));
		Assert.DoesNotContain(section.State, line => line.Contains("NEW_DEPLOY_TOKEN", StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_BaselineSecretNames_AreStillListed()
	{
		var section = Assert.Single(Audit(Clean()), s => s.Title == "Secret names");

		Assert.Contains("Actions secrets: `CLAUDE_CODE_OAUTH_TOKEN`, `RELEASE_PR_PAT`, `TEST_ENV`.", section.State);
		Assert.Contains("Environment `security-audit` secrets: `SECURITY_AUDIT_TOKEN`.", section.State);
		Assert.Contains("Environment `ci` secrets: `TEST_ENV`.", section.State);
		Assert.Contains("Environment `release` secrets: `CLAUDE_CODE_OAUTH_TOKEN`, `RELEASE_PR_PAT`.", section.State);
		Assert.Contains("Environment `review` secrets: `CLAUDE_CODE_OAUTH_TOKEN`.", section.State);
	}

	[Fact]
	public void Audit_NewEnvironment_IsReadAndItsSecretNamesChecked()
	{
		var responses = Clean();
		responses["environments?per_page=100"].Body!["environments"]!.AsArray().Add(new JsonObject { ["name"] = "release env", ["deployment_branch_policy"] = null });
		responses["environments/release%20env/secrets?per_page=100"] = Ok("""{"total_count":1,"secrets":[{"name":"RELEASE_PR_PAT"}]}""");

		var finding = OnlyFinding(responses, "Secret names");

		Assert.Equal("1 Environment `release env` secret isn't in the baseline.", finding);
	}

	[Fact]
	public void Audit_ExpectedSecretNotSet_IsStateNotAFinding()
	{
		var responses = Clean();
		responses["environments?per_page=100"] = Ok("""{"total_count":0,"environments":[]}""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Secret names");

		Assert.Empty(section.Findings);
		Assert.Contains(section.State, line => line.Contains("SECURITY_AUDIT_TOKEN", StringComparison.Ordinal) && line.Contains("not set", StringComparison.Ordinal));
	}

	// Every read the audit makes, with the section it reports in and the token permission its finding names.
	[Theory]
	[InlineData("", "Secret scanning and push protection", "Metadata: read")]
	[InlineData("dependabot/alerts?state=open&per_page=100", "Dependabot alerts", "Dependabot alerts: read")]
	[InlineData("code-scanning/alerts?state=open&per_page=100", "Code scanning alerts", "Code scanning alerts: read")]
	[InlineData(DismissedDependabot, "Dependabot alerts", "Dependabot alerts: read")]
	[InlineData(DismissedCodeScanning, "Code scanning alerts", "Code scanning alerts: read")]
	[InlineData("branches/main/protection", "Branch protection and rulesets on main", "Administration: read")]
	[InlineData("rules/branches/main?per_page=100", "Branch protection and rulesets on main", "Metadata: read")]
	[InlineData("rulesets?includes_parents=true&per_page=100", "Branch protection and rulesets on main", "Metadata: read")]
	[InlineData("rulesets/28320511", "Branch protection and rulesets on main", "Metadata: read")]
	[InlineData("actions/permissions", "Actions permissions", "Administration: read")]
	[InlineData("actions/permissions/workflow", "Actions permissions", "Administration: read")]
	[InlineData("actions/permissions/fork-pr-contributor-approval", "Actions permissions", "Administration: read")]
	[InlineData("environments?per_page=100", "Environments", "Actions: read")]
	[InlineData("environments/github-pages/deployment-branch-policies?per_page=100", "Environments", "Actions: read")]
	[InlineData("environments/security-audit/deployment-branch-policies?per_page=100", "Environments", "Actions: read")]
	[InlineData("environments/ci/deployment-branch-policies?per_page=100", "Environments", "Actions: read")]
	[InlineData("environments/release/deployment-branch-policies?per_page=100", "Environments", "Actions: read")]
	[InlineData("environments/review/deployment-branch-policies?per_page=100", "Environments", "Actions: read")]
	[InlineData("keys?per_page=100", "Deploy keys and webhooks", "Administration: read")]
	[InlineData("hooks?per_page=100", "Deploy keys and webhooks", "Webhooks: read")]
	[InlineData("actions/secrets?per_page=100", "Secret names", "Secrets: read")]
	[InlineData("dependabot/secrets?per_page=100", "Secret names", "Dependabot secrets: read")]
	[InlineData("environments/github-pages/secrets?per_page=100", "Secret names", "Environments: read")]
	[InlineData("environments/security-audit/secrets?per_page=100", "Secret names", "Environments: read")]
	[InlineData("environments/ci/secrets?per_page=100", "Secret names", "Environments: read")]
	[InlineData("environments/release/secrets?per_page=100", "Secret names", "Environments: read")]
	[InlineData("environments/review/secrets?per_page=100", "Secret names", "Environments: read")]
	public void Audit_EndpointItCannotRead_IsAFindingNotAPass(string path, string section, string permission)
	{
		var responses = Clean();
		responses[path] = Status(403, "Resource not accessible by personal access token");

		var finding = Assert.Single(Assert.Single(Audit(responses), s => s.Title == section).Findings);

		Assert.Contains("403", finding);
		Assert.Contains("Resource not accessible", finding);
		Assert.Contains(permission, finding);
	}

	// Each read the theory above covers is one the audit makes, so a new read can't go without a row.
	[Fact]
	public void Audit_EveryReadItMakes_IsInTheUnreadableTheory()
	{
		var fake = new FakeAudit(Clean());
		SecurityAudit.Audit(fake, Baseline(), Repository);
		var rows = typeof(SecurityAuditTests).GetMethod(nameof(Audit_EndpointItCannotRead_IsAFindingNotAPass))!
				.GetCustomAttributes(typeof(InlineDataAttribute), false).Cast<InlineDataAttribute>().Select(row => (string)row.Data[0]!);

		Assert.Equal(fake.Asked.Distinct().Order(StringComparer.Ordinal), rows.Order(StringComparer.Ordinal));
	}

	[Theory]
	[InlineData("Not Found", true)]
	[InlineData("Branch not protected", false)]
	public void Audit_BranchProtection404_IsAFindingUnlessTheBranchIsNotProtected(string message, bool finding)
	{
		var responses = Clean();
		responses["branches/main/protection"] = Status(404, message);

		Assert.Equal(finding ? 1 : 0, Assert.Single(Audit(responses), s => s.Title == "Branch protection and rulesets on main").Findings.Count);
	}

	[Fact]
	public void Audit_CodeScanningWithNoAnalysis_IsAFinding()
	{
		var responses = Clean();
		responses["code-scanning/alerts?state=open&per_page=100"] = Status(404, "no analysis found");

		Assert.Contains("404", OnlyFinding(responses, "Code scanning alerts"));
	}

	// The environments: security-audit holds the audit's token, and github-pages publishes the site; each is limited to main. #52's ci,
	// release and review hold the jobs' secrets (#71): release runs from main, review from a PR's merge ref, and ci from both.

	[Fact]
	public void Baseline_Environments_AreTheBranchPoliciesAndSecretsOriginHas()
	{
		var baseline = Baseline();
		var environments = baseline["environments"]!.AsObject().ToDictionary(e => e.Key, e => string.Join(",", e.Value!.AsArray().Select(p => (string)p!)));
		var secrets = baseline["secrets"]!["environments"]!.AsObject().ToDictionary(e => e.Key, e => string.Join(",", e.Value!.AsArray().Select(p => (string)p!)));

		Assert.Equal(new Dictionary<string, string>
		{
			["github-pages"] = "branch:main",
			["security-audit"] = "branch:main",
			["ci"] = "branch:main,branch:refs/pull/*/merge",
			["release"] = "branch:main",
			["review"] = "branch:refs/pull/*/merge",
		}, environments);
		Assert.Equal(new Dictionary<string, string>
		{
			["security-audit"] = "SECURITY_AUDIT_TOKEN",
			["ci"] = "TEST_ENV",
			["release"] = "CLAUDE_CODE_OAUTH_TOKEN,RELEASE_PR_PAT",
			["review"] = "CLAUDE_CODE_OAUTH_TOKEN",
		}, secrets);
	}

	[Theory]
	[InlineData("security-audit")]
	[InlineData("github-pages")]
	[InlineData("ci")]
	[InlineData("release")]
	[InlineData("review")]
	public void Audit_BaselineEnvironmentGone_IsAFinding(string name)
	{
		// A workflow run that names a missing environment creates it, with no branch policy.
		var responses = Clean();
		var environments = responses["environments?per_page=100"].Body!["environments"]!.AsArray();
		environments.Remove(environments.Single(e => (string?)e!["name"] == name));

		Assert.Contains(name, OnlyFinding(responses, "Environments"));
	}

	[Theory]
	[InlineData("""null""", "any branch")]
	[InlineData("""{"protected_branches":true,"custom_branch_policies":false}""", "protected branch")]
	public void Audit_EnvironmentNotLimitedToItsBranches_IsAFinding(string policy, string said)
	{
		var responses = Clean();
		responses["environments?per_page=100"].Body!["environments"]![1]!["deployment_branch_policy"] = JsonNode.Parse(policy);

		var finding = OnlyFinding(responses, "Environments");

		Assert.Contains("security-audit", finding);
		Assert.Contains(said, finding);
	}

	[Theory]
	[InlineData("""{"id":2,"name":"release/*","type":"branch"}""", "release/*")]
	[InlineData("""{"id":3,"name":"main","type":"tag"}""", "tag")]
	public void Audit_EnvironmentGainsABranchPolicy_IsAFindingNamingIt(string extra, string named)
	{
		var responses = Clean();
		responses["environments/security-audit/deployment-branch-policies?per_page=100"] = BranchPolicies(MainPolicy, extra);

		var finding = OnlyFinding(responses, "Environments");

		Assert.Contains("security-audit", finding);
		Assert.Contains(named, finding);
	}

	// A "*" policy lets any branch run a job in the environment and read its secrets.
	[Theory]
	[InlineData("ci", new[] { MainPolicy, PullMergePolicy })]
	[InlineData("release", new[] { MainPolicy })]
	[InlineData("review", new[] { PullMergePolicy })]
	public void Audit_EnvironmentPolicyWidenedToAnyBranch_IsAFindingNamingIt(string name, string[] policies)
	{
		var responses = Clean();
		responses[$"environments/{name}/deployment-branch-policies?per_page=100"] = BranchPolicies([.. policies, """{"id":9,"name":"*","type":"branch"}"""]);

		var finding = OnlyFinding(responses, "Environments");

		Assert.Contains($"`{name}`", finding);
		Assert.Contains("`branch:*`", finding);
	}

	[Fact]
	public void Audit_GithubPagesPolicyChanged_IsAFinding()
	{
		var responses = Clean();
		responses["environments/github-pages/deployment-branch-policies?per_page=100"] = BranchPolicies("""{"id":4,"name":"*","type":"branch"}""");

		var findings = Assert.Single(Audit(responses), s => s.Title == "Environments").Findings;

		Assert.Equal(2, findings.Count);
		Assert.All(findings, finding => Assert.Contains("github-pages", finding));
	}

	[Fact]
	public void Audit_EnvironmentOutsideTheBaseline_IsStateNotAFinding()
	{
		var responses = Clean();
		responses["environments?per_page=100"].Body!["environments"]!.AsArray().Add(new JsonObject { ["name"] = "preview", ["deployment_branch_policy"] = null });
		responses["environments/preview/secrets?per_page=100"] = Ok("""{"total_count":0,"secrets":[]}""");

		var section = Assert.Single(Audit(responses), s => s.Title == "Environments");

		Assert.Empty(Findings(responses));
		Assert.Contains(section.State, line => line.Contains("preview", StringComparison.Ordinal));
	}

	// Report()

	[Fact]
	public void Report_PlantedSecretsInFieldsItMustNotRead_NeverAppear()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok($$$"""[{"id":9,"title":"box","read_only":true,"key":"ssh-ed25519 {{{Planted}}}"}]""");
		responses["hooks?per_page=100"] = Ok($$$"""[{"id":11,"name":"web","active":true,"events":["push"],"config":{"url":"https://x.test/{{{Planted}}}","secret":"{{{Planted}}}","insecure_ssl":"0"}}]""");
		responses["actions/secrets?per_page=100"].Body!["secrets"]![0]!["value"] = Planted;

		var report = SecurityAudit.Report(Repository, Audit(responses));

		Assert.DoesNotContain(Planted, report);
		Assert.Contains("1 deploy key.", report);
		Assert.Contains("1 webhook.", report);
	}

	// The repo is public, so its tracking issue is readable by anyone, and its run summary by anyone signed in. Each detail GitHub keeps from
	// them, planted here as a value no line may hold, must stay out of everything the two steps write or print.
	[Fact]
	public void Report_AlertAndInventoryDetails_NeverAppearInResultsSummaryOrIssue()
	{
		string[] sentinels =
		[
			"sentinel-package", "GHSA-sent-inel-0001", "sentinel/manifest.lock", "sentinel/rule-id", "SentinelTool", "sentinel/alert-path.yml", "48613",
			"https://sentinel.example.test/alert", "SentinelActorType", "97531", "sentinel_mode", "sentinel key title", "24680", "2031-02-03T04:05:06Z",
			"sentinel-hook", "13579", "sentinel_event", "SENTINEL_SECRET_NAME", "sentinel-dismissed-package", "sentinel dismissal comment",
			"sentinel_reason", "sentinel/dismissed-rule",
		];
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""
				[{"number":3,"html_url":"https://sentinel.example.test/alert","dependency":{"package":{"ecosystem":"npm","name":"sentinel-package"},
				  "manifest_path":"sentinel/manifest.lock"},"security_advisory":{"ghsa_id":"GHSA-sent-inel-0001","severity":"high"}}]
				""");
		responses["code-scanning/alerts?state=open&per_page=100"] = Ok("""
				[{"number":5,"html_url":"https://sentinel.example.test/alert","rule":{"id":"sentinel/rule-id","severity":"error"},"tool":{"name":"SentinelTool"},
				  "most_recent_instance":{"location":{"path":"sentinel/alert-path.yml","start_line":48613}}}]
				""");
		responses[DismissedDependabot] = Ok("""
				[{"number":1,"state":"dismissed","dismissed_reason":"sentinel_reason","dismissed_comment":"sentinel dismissal comment",
				  "dependency":{"package":{"ecosystem":"npm","name":"sentinel-dismissed-package"}}}]
				""");
		responses[DismissedCodeScanning] = Ok("""[{"number":9,"state":"dismissed","dismissed_comment":"sentinel dismissal comment","rule":{"id":"sentinel/dismissed-rule"}}]""");
		responses["rulesets/28320511"].Body!["bypass_actors"] = JsonNode.Parse("""[{"actor_id":97531,"actor_type":"SentinelActorType","bypass_mode":"sentinel_mode"}]""");
		responses["keys?per_page=100"] = Ok("""[{"id":24680,"title":"sentinel key title","read_only":false,"created_at":"2031-02-03T04:05:06Z"}]""");
		responses["hooks?per_page=100"] = Ok("""[{"id":13579,"name":"sentinel-hook","active":true,"events":["sentinel_event"],"config":{"insecure_ssl":"1"}}]""");
		responses["actions/secrets?per_page=100"].Body!["secrets"]!.AsArray().Add(new JsonObject { ["name"] = "SENTINEL_SECRET_NAME" });
		FakeIssues created = new(), edited = new(open: 41);

		var audit = Run(AuditArgs(), responses);
		var create = Run(TrackArgs(), issues: created);
		var edit = Run(TrackArgs(), issues: edited);

		Assert.Equal((0, 0, 0), (audit.Code, create.Code, edit.Code));
		Assert.Equal(["edit #41"], edited.Calls);
		var written = new Dictionary<string, string>
		{
			["results.json"] = File.ReadAllText(Path.Join(tmp, "results.json")),
			["summary.md"] = File.ReadAllText(Path.Join(tmp, "summary.md")),
			["the created issue"] = created.Body,
			["the edited issue"] = edited.Body,
			["stdout"] = audit.Stdout + create.Stdout + edit.Stdout,
			["stderr"] = audit.Stderr + create.Stderr + edit.Stderr,
		};
		foreach (var (where, text) in written)
			foreach (var sentinel in sentinels)
				Assert.False(text.Contains(sentinel, StringComparison.Ordinal), $"{where} holds {sentinel}");
		// The findings are still there, counted and linked.
		Assert.Contains("9 findings", created.Body);
		Assert.Contains($"{Site}/security/dependabot/3", created.Body);
		Assert.Contains($"{Site}/security/code-scanning/9", created.Body);
		Assert.Contains($"{Site}/security/code-scanning/5", edited.Body);
	}

	[Fact]
	public void Report_ValueFromTheApi_IsACodeSpanThatCannotBreakOutOrMention()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Status(403, "x` @mpaulosky\n::error::boom <b>");

		var report = SecurityAudit.Report(Repository, Audit(responses));

		Assert.Contains("`x' @mpaulosky ::error::boom <b>`", report);
		Assert.DoesNotContain("\n::error::", report);
	}

	// A value from a response body, not only a gh error: a ruleset's name is set by whoever administers the repository.
	[Fact]
	public void Report_RulesetNameFromTheApi_IsACodeSpanThatCannotBreakOutOrMention()
	{
		var responses = Clean();
		const string Name = "x` @mpaulosky\n::error::boom <b>";
		responses["rulesets?includes_parents=true&per_page=100"].Body!.AsArray().Add(JsonNode.Parse("""{"id":77,"target":"branch","enforcement":"active"}"""));
		responses["rulesets?includes_parents=true&per_page=100"].Body![1]!["name"] = Name;
		responses["rulesets/77"] = Ok("""{"id":77,"target":"branch","enforcement":"active","bypass_actors":[{"actor_id":6,"actor_type":"Team"}]}""");

		var report = SecurityAudit.Report(Repository, Audit(responses));

		Assert.Contains("- Ruleset `x' @mpaulosky ::error::boom <b>` (ID `77`): `active`, 1 bypass actor.\n", report);
		Assert.Contains("- Ruleset `x' @mpaulosky ::error::boom <b>` has 1 bypass actor the baseline doesn't allow.\n", report);
		Assert.DoesNotContain("\n::error::", report);
	}

	// A character that renders as nothing or reorders the text (a bidi override, a zero-width one, a tag) or breaks the line (U+2028, U+2029)
	// would let a value look like something else, so it becomes a space too.
	[Theory]
	[InlineData("a\u202Eb")] // Format: right-to-left override
	[InlineData("a\u2066b")] // Format: left-to-right isolate
	[InlineData("a\u200Bb")] // Format: zero-width space
	[InlineData("a\uFEFFb")] // Format: zero-width no-break space
	[InlineData("a\U000E0041b")] // Format: tag latin capital letter A, outside the BMP
	[InlineData("a\u2028b")] // LineSeparator
	[InlineData("a\u2029b")] // ParagraphSeparator
	public void Code_InvisibleOrLineBreakingCharacter_BecomesASpace(string value) => Assert.Equal("`a b`", SecurityAudit.Code(value));

	[Theory]
	[InlineData("é请の")]
	[InlineData("a\U0001F600b")]
	public void Code_OtherNonAsciiText_IsKept(string value) => Assert.Equal($"`{value}`", SecurityAudit.Code(value));

	[Fact]
	public void Report_CleanRun_SaysSoAndListsEverySection()
	{
		var report = SecurityAudit.Report(Repository, Audit(Clean()));

		Assert.Contains("No findings", report);
		Assert.Contains("## Secret names", report);
		Assert.Contains("CLAUDE_CODE_OAUTH_TOKEN", report);
		Assert.Contains("main-rules", report);
	}

	[Fact]
	public void Report_ThousandsOfAlerts_StaysUnderTheIssueBodyLimit()
	{
		var responses = Clean();
		var alerts = new JsonArray();
		for (var n = 1; n <= 5000; n++)
			alerts.Add(JsonNode.Parse($$$"""{"number":{{{n}}},"dependency":{"package":{"ecosystem":"npm","name":"package-with-a-long-name-{{{n}}}"},"manifest_path":"src/UI/pnpm-lock.yaml"},"security_advisory":{"ghsa_id":"GHSA-aaaa-bbbb-cccc","severity":"low"}}"""));
		responses["dependabot/alerts?state=open&per_page=100"] = new(200, alerts, "");

		var report = SecurityAudit.Report(Repository, Audit(responses));

		Assert.True(report.Length < 60000, $"{report.Length} characters");
		Assert.Contains("5000 findings", report);
		Assert.Contains("more", report);
	}

	[Fact]
	public void Report_CutToFitAnIssue_PointsAtTheSecurityTab()
	{
		var sections = new List<AuditSection>();
		for (var n = 0; n < 40; n++)
			sections.Add(new($"Section {n}", [], [.. Enumerable.Range(0, 50).Select(i => $"Finding {i} of section {n}, with text to make it long enough to fill an issue body.")]));

		var report = SecurityAudit.Report(Repository, sections);

		// GitHub refuses an issue body over 65,536 characters.
		Assert.True(report.Length < 65536, $"{report.Length} characters");
		Assert.EndsWith($"... The report was cut here to fit an issue. Open alerts are on the Security tab, {Site}/security, and a run by hand prints the rest.\n", report);
		Assert.DoesNotContain("results file", report);
	}

	[Fact]
	public void Report_CutForARepositoryEndingInALineBreak_LinksNothing()
	{
		var sections = new List<AuditSection>();
		for (var n = 0; n < 40; n++)
			sections.Add(new($"Section {n}", [], [.. Enumerable.Range(0, 50).Select(i => $"Finding {i} of section {n}, with text to make it long enough to fill an issue body.")]));

		var report = SecurityAudit.Report("o/r\n", sections);

		Assert.EndsWith("... The report was cut here to fit an issue. Open alerts are on the repository's Security tab, and a run by hand prints the rest.\n", report);
		Assert.DoesNotContain("https://", report);
	}

	// The tracking issue is public, and GitHub renders it: outside a code span, "#3" links issue or PR 3 and adds a "mentioned this" event to
	// its timeline, and "@name" mentions an account (Mal's ruling on thread PRRT_kwDOV_wei869Xrjd). Alerts with and without a link, rulesets
	// and a report cut to fit hold neither.
	[Theory]
	[InlineData(Repository, false)]
	[InlineData("o/r\n", false)]
	[InlineData(Repository, true)]
	[InlineData("o/r\n", true)]
	public void Report_AnyRun_ReferencesNoIssueAndMentionsNoOneOutsideACodeSpan(string repository, bool cut)
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""[{"number":3,"dependency":{"package":{"ecosystem":"npm","name":"p"}}},{"number":12}]""");
		responses["code-scanning/alerts?state=open&per_page=100"] = Ok("""[{"number":5,"rule":{"id":"r"}},{"rule":{"id":"s"}}]""");
		var sections = SecurityAudit.Audit(new FakeAudit(responses), Baseline(), repository);
		if (cut)
			for (var n = 0; n < 40; n++)
				sections.Add(new($"Section {n}", [], [.. Enumerable.Range(0, 50).Select(i => $"Finding {i} of section {n}, with text to make it long enough to fill an issue body.")]));

		var report = SecurityAudit.Report(repository, sections);

		Assert.Contains("Ruleset `main-rules`", report);
		Assert.Contains("Open alert", report);
		Assert.Equal(cut, report.Contains("The report was cut here", StringComparison.Ordinal));
		var lines = report.Split('\n').Select(line => Regex.Replace(line, "`[^`]*`", "")).ToList();
		Assert.DoesNotContain(lines, line => Regex.IsMatch(line, @"#\d|(^|\s)@\w"));
	}

	// Track()

	[Fact]
	public void Track_FindingsAndNoOpenIssue_OpensOneLabelledForRiver()
	{
		var responses = Clean();
		responses["actions/permissions/workflow"] = Ok("""{"default_workflow_permissions":"write","can_approve_pull_request_reviews":false}""");
		var issues = new FakeIssues();

		SecurityAudit.Track(issues, Repository, Audit(responses), "https://run.example.test/1");

		Assert.Equal(["create Security audit: findings [squad:river]"], issues.Calls);
		Assert.Equal("Security audit: findings|squad:river|github-actions[bot]", issues.FoundWith);
		Assert.Contains("default_workflow_permissions", issues.Body);
		Assert.Contains("https://run.example.test/1", issues.Body);
	}

	[Fact]
	public void Track_FindingsAndAnOpenIssue_UpdatesItInPlace()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok("""[{"id":9,"title":"box","read_only":true}]""");
		var issues = new FakeIssues(open: 41);

		SecurityAudit.Track(issues, Repository, Audit(responses), "");

		Assert.Equal(["edit #41"], issues.Calls);
		Assert.Contains("1 deploy key isn't in the baseline", issues.Body);
		Assert.DoesNotContain("box", issues.Body);
	}

	[Fact]
	public void Track_CleanRunAndAnOpenIssue_CommentsAndClosesIt()
	{
		var issues = new FakeIssues(open: 41);

		SecurityAudit.Track(issues, Repository, Audit(Clean()), "https://run.example.test/2");

		Assert.Equal(["comment #41", "close #41"], issues.Calls);
		Assert.Contains("https://run.example.test/2", issues.Body);
	}

	[Fact]
	public void Track_CleanRunAndNoIssue_DoesNothing()
	{
		var issues = new FakeIssues();

		SecurityAudit.Track(issues, Repository, Audit(Clean()), "");

		Assert.Empty(issues.Calls);
	}

	// Run(): the two steps of the workflow, as it runs them.

	(int Code, string Stdout, string Stderr) Run(string[] args, Dictionary<string, ApiResponse>? responses = null, FakeIssues? issues = null, string? token = "a-token")
	{
		StringWriter stdout = new(), stderr = new();
		var code = SecurityAudit.Run(args, stdout, stderr, name => name == "GH_TOKEN" ? token : null,
				repository => repository == Repository ? new FakeAudit(responses ?? Clean()) : throw new InvalidOperationException(repository),
				repository => repository == Repository ? issues ?? new FakeIssues() : throw new InvalidOperationException(repository));
		return (code, stdout.ToString(), stderr.ToString());
	}

	string[] AuditArgs() => ["--audit", "--repo", Repository, "--baseline", Repo.Path(".github", "security-audit.json"), "--results", Path.Join(tmp, "results.json"),
			"--report", Path.Join(tmp, "summary.md")];

	string[] TrackArgs() => ["--track", "--repo", Repository, "--results", Path.Join(tmp, "results.json"), "--run-url", "https://run.example.test/3"];

	[Fact]
	public void Run_PlantedFindingThenCleanRun_OpensTheIssueThenClosesIt()
	{
		var responses = Clean();
		responses[""].Body!["security_and_analysis"]!["secret_scanning_push_protection"]!["status"] = "disabled";
		var issues = new FakeIssues();

		var audit = Run(AuditArgs(), responses);
		var track = Run(TrackArgs(), issues: issues);

		Assert.Equal((0, 0), (audit.Code, track.Code));
		Assert.Contains("1 finding", audit.Stdout);
		Assert.Equal(["create Security audit: findings [squad:river]"], issues.Calls);
		Assert.Contains("secret_scanning_push_protection", issues.Body);
		Assert.Contains("#77", track.Stdout);

		var again = Run(AuditArgs(), Clean());
		var close = Run(TrackArgs(), issues: issues);

		Assert.Equal((0, 0), (again.Code, close.Code));
		Assert.Contains("0 findings", again.Stdout);
		Assert.Equal(["create Security audit: findings [squad:river]", "comment #77", "close #77"], issues.Calls);
	}

	[Fact]
	public void Run_Audit_AppendsTheReportToTheSummaryAndPrintsOnlyCounts()
	{
		var summary = Path.Join(tmp, "summary.md");
		File.WriteAllText(summary, "earlier step\n");
		var responses = Clean();
		responses["keys?per_page=100"] = Ok("""[{"id":9,"title":"::warning::from-the-api","read_only":true}]""");

		var (code, stdout, _) = Run(AuditArgs(), responses);

		Assert.Equal(0, code);
		Assert.StartsWith("earlier step\n", File.ReadAllText(summary));
		Assert.Contains("## Deploy keys and webhooks", File.ReadAllText(summary));
		// stdout is the job's log, where a line from the API could be a workflow command: it holds counts and section titles only.
		Assert.DoesNotContain("from-the-api", stdout);
	}

	[Fact]
	public void Run_AuditWithAnEmptyToken_ReportsTheMissingSecretAndCallsNothing()
	{
		var responses = new Dictionary<string, ApiResponse>();

		var (code, stdout, _) = Run(AuditArgs(), responses, token: "");
		var issues = new FakeIssues();
		Run(TrackArgs(), issues: issues);

		Assert.Equal(0, code);
		Assert.Contains("1 finding", stdout);
		Assert.Contains("SECURITY_AUDIT_TOKEN", issues.Body);
		Assert.Equal(["create Security audit: findings [squad:river]"], issues.Calls);
	}

	[Fact]
	public void Run_TrackWithResultsForAnotherRepository_Fails()
	{
		Run(AuditArgs());

		var (code, _, stderr) = Run(["--track", "--repo", "someone/else", "--results", Path.Join(tmp, "results.json")]);

		Assert.Equal(1, code);
		Assert.Contains("someone/else", stderr);
	}

	[Fact]
	public void Run_TrackWithNoResultsFile_FailsNamingIt()
	{
		var (code, _, stderr) = Run(TrackArgs());

		Assert.Equal(1, code);
		Assert.Contains("results.json", stderr);
	}

	[Theory]
	[InlineData("--audit", "--repo", Repository, "--results", "r.json")]
	[InlineData("--repo", Repository, "--results", "r.json")]
	[InlineData("--audit", "--track", "--repo", Repository, "--results", "r.json")]
	[InlineData("--track", "--results", "r.json")]
	public void Run_UsageError_ExitsTwo(params string[] args) => Assert.Equal(2, Run(args).Code);
}
