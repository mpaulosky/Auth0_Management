using System.Text.Json.Nodes;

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
			 {"context":"Cleanup script tests","integration_id":15368},{"context":"Hook tests","integration_id":15368},{"context":"PR watcher script tests","integration_id":15368}]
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

	// The environments on origin once the owner has set up security-audit: each limited to the branch policies the baseline names.
	const string Environments = """
			{"total_count":2,"environments":[
			 {"id":1,"name":"github-pages","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}},
			 {"id":2,"name":"security-audit","deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}}]}
			""";

	static ApiResponse BranchPolicies(params string[] policies) =>
			Ok($$"""{"total_count":{{policies.Length}},"branch_policies":[{{string.Join(",", policies)}}]}""");

	const string MainPolicy = """{"id":68778096,"name":"main","type":"branch"}""";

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
			["branches/main/protection"] = Status(404, "Branch not protected"),
			["rules/branches/main?per_page=100"] = new(200, rules, ""),
			["rulesets?includes_parents=true&per_page=100"] = Ok("""[{"id":28320511,"name":"main-rules","target":"branch","source_type":"Repository","enforcement":"active"}]"""),
			["rulesets/28320511"] = Ok($$$"""
					{"id":28320511,"name":"main-rules","target":"branch","enforcement":"active","bypass_actors":[],"current_user_can_bypass":"never",
					 "conditions":{"ref_name":{"exclude":[],"include":["~DEFAULT_BRANCH"]}},"rules":{{{Rules()}}}}
					"""),
			["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"all","sha_pinning_required":false}"""),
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
		};
	}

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

	static List<AuditSection> Audit(Dictionary<string, ApiResponse> responses) => SecurityAudit.Audit(new FakeAudit(responses), Baseline());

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

	[Fact]
	public void Audit_OpenDependabotAlert_IsAFindingNamingItsAdvisoryAndPackage()
	{
		var responses = Clean();
		responses["dependabot/alerts?state=open&per_page=100"] = Ok("""
				[{"number":3,"state":"open","dependency":{"package":{"ecosystem":"npm","name":"re2js"},"manifest_path":"src/UI/pnpm-lock.yaml"},
				  "security_advisory":{"ghsa_id":"GHSA-xxxx-yyyy-zzzz","severity":"high","summary":"ReDoS"}}]
				""");

		var finding = OnlyFinding(responses, "Dependabot alerts");

		Assert.Contains("#3", finding);
		Assert.Contains("high", finding);
		Assert.Contains("re2js", finding);
		Assert.Contains("GHSA-xxxx-yyyy-zzzz", finding);
		Assert.Contains("src/UI/pnpm-lock.yaml", finding);
	}

	[Fact]
	public void Audit_OpenCodeScanningAlert_IsAFindingNamingItsRuleAndPlace()
	{
		var responses = Clean();
		responses["code-scanning/alerts?state=open&per_page=100"] = Ok("""
				[{"number":5,"state":"open","rule":{"id":"actions/untrusted-checkout","severity":"error","security_severity_level":"critical"},"tool":{"name":"CodeQL"},
				  "most_recent_instance":{"location":{"path":".github/workflows/x.yml","start_line":12}}}]
				""");

		var finding = OnlyFinding(responses, "Code scanning alerts");

		Assert.Contains("#5", finding);
		Assert.Contains("actions/untrusted-checkout", finding);
		Assert.Contains("critical", finding);
		Assert.Contains(".github/workflows/x.yml:12", finding);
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

	// The baseline is origin's: the 12 checks main-rules requires (#46 added the last three) and the three Actions secrets origin has.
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
	public void Audit_ActionsSecretOriginDoesNotHave_IsAFinding(string name)
	{
		var responses = Clean();
		responses["actions/secrets?per_page=100"].Body!["secrets"]!.AsArray().Add(new JsonObject { ["name"] = name });

		Assert.Contains(name, OnlyFinding(responses, "Secret names"));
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
	public void Audit_RulesetGainsABypassActor_IsAFindingNamingIt()
	{
		var responses = Clean();
		responses["rulesets/28320511"].Body!["bypass_actors"] = JsonNode.Parse("""[{"actor_id":5,"actor_type":"RepositoryRole","bypass_mode":"always"}]""");

		var finding = OnlyFinding(responses, "Branch protection and rulesets on main");

		Assert.Contains("main-rules", finding);
		Assert.Contains("RepositoryRole:5", finding);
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

	[Fact]
	public void Audit_ShaPinningRequiredByTheBaselineSwitchedOff_IsAFinding()
	{
		var baseline = Baseline();
		baseline["actions"]!["shaPinningRequired"] = true;
		var responses = Clean();
		responses["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"all","sha_pinning_required":true}""");
		Assert.Empty(SecurityAudit.Audit(new FakeAudit(responses), baseline).SelectMany(s => s.Findings));

		responses["actions/permissions"] = Ok("""{"enabled":true,"allowed_actions":"all","sha_pinning_required":false}""");

		Assert.Contains(SecurityAudit.Audit(new FakeAudit(responses), baseline).SelectMany(s => s.Findings), f => f.Contains("sha_pinning_required", StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_UnknownForkApprovalPolicy_IsAFinding()
	{
		var responses = Clean();
		responses["actions/permissions/fork-pr-contributor-approval"] = Ok("""{"approval_policy":"something_new"}""");

		Assert.Contains("something_new", OnlyFinding(responses, "Actions permissions"));
	}

	[Fact]
	public void Audit_DeployKeyAdded_IsAFindingAndAWritableOneIsTwo()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok($$$"""[{"id":9,"title":"ci box","read_only":false,"key":"ssh-ed25519 {{{Planted}}}","created_at":"2026-11-30T00:00:00Z"}]""");

		var findings = Assert.Single(Audit(responses), s => s.Title == "Deploy keys and webhooks").Findings;

		Assert.Equal(2, findings.Count);
		Assert.All(findings, finding => Assert.Contains("ci box", finding));
		Assert.Contains(findings, finding => finding.Contains("write", StringComparison.Ordinal));
	}

	[Fact]
	public void Audit_WebhookAdded_IsAFindingAndOneWithoutTlsChecksIsTwo()
	{
		var responses = Clean();
		responses["hooks?per_page=100"] = Ok($$$"""
				[{"id":11,"name":"web","active":true,"events":["push","pull_request"],
				  "config":{"url":"https://hooks.example.test/?token={{{Planted}}}","secret":"{{{Planted}}}","insecure_ssl":"1","content_type":"json"}}]
				""");

		var findings = Assert.Single(Audit(responses), s => s.Title == "Deploy keys and webhooks").Findings;

		Assert.Equal(2, findings.Count);
		Assert.All(findings, finding => Assert.Contains("11", finding));
		Assert.Contains(findings, finding => finding.Contains("TLS", StringComparison.Ordinal));
	}

	[Theory]
	[InlineData("actions/secrets?per_page=100", "secrets")]
	[InlineData("dependabot/secrets?per_page=100", "secrets")]
	[InlineData("environments/security-audit/secrets?per_page=100", "secrets")]
	public void Audit_SecretNameOutsideTheBaseline_IsAFindingNamingOnlyTheName(string path, string key)
	{
		var responses = Clean();
		responses[path].Body![key]!.AsArray().Add(new JsonObject { ["name"] = "NEW_DEPLOY_TOKEN", ["value"] = Planted });

		var finding = OnlyFinding(responses, "Secret names");

		Assert.Contains("NEW_DEPLOY_TOKEN", finding);
		Assert.DoesNotContain(Planted, finding);
	}

	[Fact]
	public void Audit_NewEnvironment_IsReadAndItsSecretNamesChecked()
	{
		var responses = Clean();
		responses["environments?per_page=100"].Body!["environments"]!.AsArray().Add(new JsonObject { ["name"] = "release env", ["deployment_branch_policy"] = null });
		responses["environments/release%20env/secrets?per_page=100"] = Ok("""{"total_count":1,"secrets":[{"name":"RELEASE_PR_PAT"}]}""");

		var finding = OnlyFinding(responses, "Secret names");

		Assert.Contains("release env", finding);
		Assert.Contains("RELEASE_PR_PAT", finding);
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
	[InlineData("keys?per_page=100", "Deploy keys and webhooks", "Administration: read")]
	[InlineData("hooks?per_page=100", "Deploy keys and webhooks", "Webhooks: read")]
	[InlineData("actions/secrets?per_page=100", "Secret names", "Secrets: read")]
	[InlineData("dependabot/secrets?per_page=100", "Secret names", "Dependabot secrets: read")]
	[InlineData("environments/github-pages/secrets?per_page=100", "Secret names", "Environments: read")]
	[InlineData("environments/security-audit/secrets?per_page=100", "Secret names", "Environments: read")]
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
		SecurityAudit.Audit(fake, Baseline());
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

	// The environments: security-audit holds the audit's token, and github-pages publishes the site; each is limited to main.

	[Theory]
	[InlineData("security-audit")]
	[InlineData("github-pages")]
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
		Assert.Contains("box", report);
	}

	[Fact]
	public void Report_ValueFromTheApi_IsACodeSpanThatCannotBreakOutOrMention()
	{
		var responses = Clean();
		responses["keys?per_page=100"] = Ok("""[{"id":9,"title":"x` @mpaulosky\n::error::boom <b>","read_only":true}]""");

		var report = SecurityAudit.Report(Repository, Audit(responses));

		Assert.Contains("`x' @mpaulosky ::error::boom <b>`", report);
		Assert.DoesNotContain("\n::error::", report);
	}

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
		Assert.Contains("box", issues.Body);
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
