// security_audit.cs's logic: read the repository's security settings on GitHub, compare them with .github/security-audit.json, and keep
// one squad:river tracking issue in step with what was found. security_audit.cs is its entry file, and its header the contract.
//
// The audit only reads. Each value it quotes from the API is put in a code span with its backticks and control characters replaced, so it
// can't end the span, mention anyone or start a line of its own. It never reads a field that can hold a secret: a webhook's config (its URL
// and secret), a deploy key's key, or a secret's value, which the API doesn't return anyway. An endpoint it can't read is a finding,
// never a pass.
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline;

// One API answer: its HTTP status (200 when gh succeeded, 0 when gh gave none), its body when it succeeded, and GitHub's message when not.
readonly record struct ApiResponse(int Status, JsonNode? Body, string Message);

// The audit's reads, each a path under repos/{owner}/{repo} ("" is the repository itself). A list endpoint is read across all its pages.
interface IAuditGitHub
{
	ApiResponse Get(string path, bool list = false);
}

// The tracking issue's calls.
interface IIssueGitHub
{
	long? FindOpenIssue(string title, string label, string creator);

	long CreateIssue(string title, string body, string label);

	void EditIssue(long number, string body);

	void Comment(long number, string body);

	void CloseIssue(long number);
}

// One part of the report: what the audit saw, and what of that falls short of the baseline.
sealed record AuditSection(string Title, List<string> State, List<string> Findings);

// The reads, made through the gh CLI with the token in GH_TOKEN.
sealed partial class GhAudit(string repository) : IAuditGitHub
{
	[GeneratedRegex(@"\(HTTP (?<status>\d{3})\)")]
	private static partial Regex HttpStatus();

	public ApiResponse Get(string path, bool list = false)
	{
		List<string> command = ["gh", "api", path.Length == 0 ? $"repos/{repository}" : $"repos/{repository}/{path}"];
		if (list)
			command.AddRange(["--paginate", "--slurp"]);
		var ran = Script.Capture(command);
		if (ran.Code == 0)
		{
			var body = JsonNode.Parse(Encoding.UTF8.GetString(ran.Stdout));
			return new(200, list ? Pages(body) : body, "");
		}
		var said = SurrogateEscape.Decode(ran.Stderr);
		var status = HttpStatus().Match(said) is { Success: true } match ? int.Parse(match.Groups["status"].Value, CultureInfo.InvariantCulture) : 0;
		var first = said.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "gh failed";
		return new(status, null, HttpStatus().Replace(first.StartsWith("gh: ", StringComparison.Ordinal) ? first[4..] : first, "").Trim());
	}

	// --slurp's array of pages: one array when the pages are arrays (a list endpoint), else the first page.
	public static JsonNode? Pages(JsonNode? pages)
	{
		if (pages is not JsonArray array || array.Count == 0)
			return pages;
		if (array[0] is not JsonArray)
			return array[0]?.DeepClone();
		return new JsonArray([.. array.SelectMany(page => page is JsonArray items ? items : []).Select(item => item?.DeepClone())]);
	}
}

// The tracking issue, through the gh CLI with the job's token in GH_TOKEN.
sealed class GhIssues(string repository) : IIssueGitHub
{
	static JsonNode? Call(params string[] argv) => JsonNode.Parse(Encoding.UTF8.GetString(Script.CheckOutput(["gh", "api", .. argv])));

	public long? FindOpenIssue(string title, string label, string creator)
	{
		var pages = Call($"repos/{repository}/issues?state=open&labels={Uri.EscapeDataString(label)}&creator={Uri.EscapeDataString(creator)}&per_page=100",
				"--paginate", "--slurp");
		return (GhAudit.Pages(pages) as JsonArray ?? [])
				.Where(issue => SecurityAudit.Text(issue, "title") == title && issue?["pull_request"] is null)
				.Select(issue => SecurityAudit.Number(issue, "number")).Min();
	}

	public long CreateIssue(string title, string body, string label) =>
			SecurityAudit.Number(Call("-X", "POST", $"repos/{repository}/issues", "-f", $"title={title}", "-f", $"body={body}", "-f", $"labels[]={label}"), "number")
			?? throw new InvalidOperationException("GitHub created the issue but didn't give its number");

	public void EditIssue(long number, string body) => Call("-X", "PATCH", $"repos/{repository}/issues/{number}", "-f", $"body={body}");

	public void Comment(long number, string body) => Call("-X", "POST", $"repos/{repository}/issues/{number}/comments", "-f", $"body={body}");

	public void CloseIssue(long number) => Call("-X", "PATCH", $"repos/{repository}/issues/{number}", "-f", "state=closed", "-f", "state_reason=completed");
}

static class SecurityAudit
{
	public const string IssueTitle = "Security audit: findings";
	public const string Label = "squad:river";
	// The login GitHub gives an issue the workflow's GITHUB_TOKEN opens, so an issue someone else opened with the same title is never taken over.
	public const string Creator = "github-actions[bot]";
	// GitHub refuses an issue body over 65,536 characters.
	const int MaxBody = 60000;
	// Lines shown per list in a section; the rest are counted.
	const int MaxLines = 50;
	const int MaxValue = 120;

	const string Usage = "[-h] (--audit | --track) --repo REPO --results RESULTS [--baseline BASELINE] [--report REPORT] [--run-url RUN_URL]";

	// The fork PR approval policies, loosest first.
	static readonly string[] ForkPolicies = ["first_time_contributors_new_to_github", "first_time_contributors", "all_external_contributors"];

	// allowed_actions, loosest first.
	static readonly string[] AllowedActions = ["all", "selected", "local_only"];

	// JSON reading that never throws on a missing or mistyped field.

	public static string? Text(JsonNode? node, string key) =>
			node is JsonObject map && map.TryGetPropertyValue(key, out var value) && value is JsonValue scalar && scalar.TryGetValue<string>(out var text) ? text : null;

	public static long? Number(JsonNode? node, string key) =>
			node is JsonObject map && map.TryGetPropertyValue(key, out var value) && value is JsonValue scalar && scalar.TryGetValue<long>(out var number) ? number : null;

	static bool? Flag(JsonNode? node, string key) =>
			node is JsonObject map && map.TryGetPropertyValue(key, out var value) && value is JsonValue scalar && scalar.TryGetValue<bool>(out var flag) ? flag : null;

	// A flag as the API writes it, not as C# prints a bool.
	static string Json(bool? flag) => flag switch { true => "true", false => "false", null => "not shown" };

	static JsonNode? Field(JsonNode? node, params string[] keys)
	{
		foreach (var key in keys)
			node = node is JsonObject map && map.TryGetPropertyValue(key, out var value) ? value : null;
		return node;
	}

	static List<JsonNode?> Items(JsonNode? node) => node is JsonArray array ? [.. array] : [];

	static List<string> Strings(JsonNode? node) => [.. Items(node).Select(item => item is JsonValue scalar && scalar.TryGetValue<string>(out var text) ? text : null).OfType<string>()];

	// A value from the API, as a code span it can't break out of: no backtick, no control character, at most MaxValue characters.
	public static string Code(string? value)
	{
		var text = new StringBuilder();
		foreach (var c in value ?? "")
			text.Append(c == '`' ? '\'' : char.IsControl(c) ? ' ' : c);
		var clean = text.ToString().Trim();
		if (clean.Length > MaxValue)
			clean = clean[..MaxValue] + "...";
		return clean.Length == 0 ? "(empty)" : $"`{clean}`";
	}

	static string Unread(string what, ApiResponse response, string permission) =>
			$"Couldn't read {what}: HTTP {response.Status} {Code(response.Message)}. The audit token needs {permission}.";

	static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

	// The audit, when there's no token to make it with: the missing secret is the one finding.
	public static List<AuditSection> NoToken() =>
	[
		new("Audit token", [], ["GH_TOKEN is empty, so nothing was read. Set the SECURITY_AUDIT_TOKEN secret in the security-audit environment (see .github/workflows/security-audit.yml)."]),
	];

	// Each section's state and findings: the origin read through gh, against baseline (.github/security-audit.json's JSON).
	public static List<AuditSection> Audit(IAuditGitHub gh, JsonNode baseline)
	{
		var branch = Text(baseline, "branch") ?? "main";
		return
		[
			Alerts(gh, "Dependabot alerts", "dependabot/alerts?state=open&per_page=100", "Dependabot alerts: read", alert =>
					$"Open alert #{Number(alert, "number")}: {Code(Text(Field(alert, "security_advisory"), "severity") ?? "unknown")} " +
					$"{Code($"{Text(Field(alert, "dependency", "package"), "ecosystem")}/{Text(Field(alert, "dependency", "package"), "name")}")} " +
					$"({Code(Text(Field(alert, "security_advisory"), "ghsa_id"))}) in {Code(Text(Field(alert, "dependency"), "manifest_path"))}."),
			Alerts(gh, "Code scanning alerts", "code-scanning/alerts?state=open&per_page=100", "Code scanning alerts: read", alert =>
					$"Open alert #{Number(alert, "number")}: {Code(Text(Field(alert, "rule"), "security_severity_level") ?? Text(Field(alert, "rule"), "severity") ?? "unknown")} " +
					$"{Code(Text(Field(alert, "rule"), "id"))} from {Code(Text(Field(alert, "tool"), "name"))} at " +
					$"{Code($"{Text(Field(alert, "most_recent_instance", "location"), "path")}:{Number(Field(alert, "most_recent_instance", "location"), "start_line")}")}."),
			SecretScanning(gh, baseline),
			Branch(gh, baseline, branch),
			Actions(gh, Field(baseline, "actions")),
			KeysAndHooks(gh, baseline),
			SecretNames(gh, Field(baseline, "secrets")),
		];
	}

	static AuditSection Alerts(IAuditGitHub gh, string title, string path, string permission, Func<JsonNode?, string> describe)
	{
		var response = gh.Get(path, list: true);
		if (response.Status != 200)
			return new(title, [], [Unread($"the open {title.ToLowerInvariant()}", response, permission)]);
		var alerts = Items(response.Body);
		return new(title, [alerts.Count == 0 ? "No open alerts." : $"{Count(alerts.Count, "open alert", "open alerts")}."], [.. alerts.Select(describe)]);
	}

	static AuditSection SecretScanning(IAuditGitHub gh, JsonNode baseline)
	{
		const string title = "Secret scanning and push protection";
		var response = gh.Get("");
		if (response.Status != 200)
			return new(title, [], [Unread("the repository", response, "Metadata: read")]);
		if (Field(response.Body, "security_and_analysis") is not JsonObject features)
			return new(title, [], ["GitHub didn't show the repository's security_and_analysis settings. The audit token needs Administration: read."]);
		List<string> state = [.. features.Select(feature => $"{Code(feature.Key)}: {Code(Text(feature.Value, "status") ?? "unknown")}")];
		List<string> findings = [];
		foreach (var feature in Strings(Field(baseline, "securityAndAnalysis", "enabled")))
		{
			var status = Text(Field(features, feature), "status");
			if (status != "enabled")
				findings.Add($"{Code(feature)} is {Code(status ?? "not shown")}, and the baseline needs it enabled.");
		}
		return new(title, state, findings);
	}

	static AuditSection Branch(IAuditGitHub gh, JsonNode baseline, string branch)
	{
		var title = $"Branch protection and rulesets on {branch}";
		var want = Field(baseline, "rules");
		List<string> state = [], findings = [];

		var protection = gh.Get($"branches/{Uri.EscapeDataString(branch)}/protection");
		if (protection.Status == 404 && protection.Message.Contains("not protected", StringComparison.OrdinalIgnoreCase))
			state.Add($"Classic branch protection: none (the rulesets protect {branch}).");
		else if (protection.Status == 200)
			state.Add($"Classic branch protection: set on {branch}, alongside the rulesets.");
		else
			findings.Add(Unread($"{branch}'s classic branch protection", protection, "Administration: read"));

		var rules = gh.Get($"rules/branches/{Uri.EscapeDataString(branch)}?per_page=100", list: true);
		if (rules.Status != 200)
			findings.Add(Unread($"the rules on {branch}", rules, "Metadata: read"));
		else
			RulesOnBranch(Items(rules.Body), want, branch, state, findings);

		var rulesets = gh.Get("rulesets?includes_parents=true&per_page=100", list: true);
		if (rulesets.Status != 200)
		{
			findings.Add(Unread("the rulesets", rulesets, "Metadata: read"));
			return new(title, state, findings);
		}
		var listed = Items(rulesets.Body);
		var baselined = Strings(Field(want, "rulesets"));
		foreach (var name in baselined.Where(name => !listed.Any(ruleset => Text(ruleset, "name") == name)))
			findings.Add($"Ruleset {Code(name)} is gone.");
		var allowed = Strings(Field(want, "bypassActors")).ToHashSet(StringComparer.Ordinal);
		foreach (var ruleset in listed.Where(ruleset => Text(ruleset, "target") == "branch"))
		{
			var name = Text(ruleset, "name");
			var id = Number(ruleset, "id");
			var detail = gh.Get($"rulesets/{id}");
			if (detail.Status != 200)
			{
				findings.Add(Unread($"ruleset {Code(name)}", detail, "Administration: read"));
				continue;
			}
			var enforcement = Text(detail.Body, "enforcement") ?? "unknown";
			if (baselined.Contains(name ?? "") && enforcement != "active")
				findings.Add($"Ruleset {Code(name)} is {Code(enforcement)}, not active.");
			if (Field(detail.Body, "bypass_actors") is not JsonArray actors)
			{
				state.Add($"Ruleset {Code(name)} (#{id}): {Code(enforcement)}.");
				findings.Add($"GitHub didn't show ruleset {Code(name)}'s bypass actors. The audit token needs Administration: read.");
				continue;
			}
			state.Add($"Ruleset {Code(name)} (#{id}): {Code(enforcement)}, {Count(actors.Count, "bypass actor", "bypass actors")}.");
			foreach (var actor in actors)
			{
				var key = $"{Text(actor, "actor_type")}:{Number(actor, "actor_id")}";
				if (!allowed.Contains(key))
					findings.Add($"Ruleset {Code(name)} lets {Code(key)} bypass it ({Code(Text(actor, "bypass_mode") ?? "unknown mode")}).");
			}
		}
		return new(title, state, findings);
	}

	static void RulesOnBranch(List<JsonNode?> rules, JsonNode? want, string branch, List<string> state, List<string> findings)
	{
		List<JsonNode?> Of(string type) => [.. rules.Where(rule => Text(rule, "type") == type)];
		var types = rules.Select(rule => Text(rule, "type")).OfType<string>().Distinct().ToList();
		state.Add($"Rules on {branch}: {(types.Count == 0 ? "none" : string.Join(", ", types.Select(Code)))}.");
		foreach (var type in Strings(Field(want, "types")).Where(type => !types.Contains(type)))
			findings.Add($"Rule {Code(type)} no longer applies to {branch}.");

		var checks = Of("required_status_checks");
		if (checks.Count > 0)
		{
			var contexts = checks.SelectMany(rule => Items(Field(rule, "parameters", "required_status_checks")).Select(check => Text(check, "context"))).OfType<string>().ToHashSet();
			state.Add($"Required status checks: {string.Join(", ", contexts.Order(StringComparer.Ordinal).Select(Code))}.");
			foreach (var context in Strings(Field(want, "requiredStatusChecks")).Where(context => !contexts.Contains(context)))
				findings.Add($"Required status check {Code(context)} is no longer required on {branch}.");
			if (Flag(want, "strictRequiredStatusChecks") == true && !checks.Any(rule => Flag(Field(rule, "parameters"), "strict_required_status_checks_policy") == true))
				findings.Add($"strict_required_status_checks_policy is off on {branch}: a PR can merge without being up to date with it.");
		}

		var pulls = Of("pull_request");
		if (pulls.Count > 0)
		{
			if (Flag(want, "dismissStaleReviewsOnPush") == true && !pulls.Any(rule => Flag(Field(rule, "parameters"), "dismiss_stale_reviews_on_push") == true))
				findings.Add($"dismiss_stale_reviews_on_push is off on {branch}: an approval survives a later push.");
			var approvals = pulls.Max(rule => Number(Field(rule, "parameters"), "required_approving_review_count") ?? 0);
			var needed = Number(want, "requiredApprovingReviewCount") ?? 0;
			state.Add($"Required approvals: {approvals}.");
			if (approvals < needed)
				findings.Add($"required_approving_review_count is {approvals} on {branch}, below the baseline's {needed}.");
		}

		var scanning = Of("code_scanning");
		if (scanning.Count > 0)
		{
			var tools = scanning.SelectMany(rule => Items(Field(rule, "parameters", "code_scanning_tools")).Select(tool => Text(tool, "tool"))).OfType<string>().ToHashSet();
			state.Add($"Required code scanning tools: {(tools.Count == 0 ? "none" : string.Join(", ", tools.Order(StringComparer.Ordinal).Select(Code)))}.");
			foreach (var tool in Strings(Field(want, "codeScanningTools")).Where(tool => !tools.Contains(tool)))
				findings.Add($"Code scanning tool {Code(tool)} is no longer required on {branch}.");
		}
	}

	static AuditSection Actions(IAuditGitHub gh, JsonNode? want)
	{
		const string title = "Actions permissions";
		List<string> state = [], findings = [];

		var permissions = gh.Get("actions/permissions");
		if (permissions.Status != 200)
			findings.Add(Unread("the Actions permissions", permissions, "Administration: read"));
		else
		{
			var allowed = Text(permissions.Body, "allowed_actions");
			var pinning = Flag(permissions.Body, "sha_pinning_required");
			state.Add($"Actions enabled: {Code(Json(Flag(permissions.Body, "enabled")))}; allowed_actions: {Code(allowed)}; sha_pinning_required: {Code(Json(pinning))}.");
			var rank = Array.IndexOf(AllowedActions, allowed);
			var needed = Math.Max(0, Array.IndexOf(AllowedActions, Text(want, "allowedActions") ?? "all"));
			if (rank < 0)
				findings.Add($"allowed_actions {Code(allowed)} is one the audit doesn't know.");
			else if (rank < needed)
				findings.Add($"allowed_actions is {Code(allowed)}, looser than the baseline's {Code(AllowedActions[needed])}.");
			if (Flag(want, "shaPinningRequired") == true && pinning != true)
				findings.Add("sha_pinning_required is off: a workflow may use an action by tag or branch.");
		}

		var workflow = gh.Get("actions/permissions/workflow");
		if (workflow.Status != 200)
			findings.Add(Unread("the default workflow permissions", workflow, "Administration: read"));
		else
		{
			var defaults = Text(workflow.Body, "default_workflow_permissions");
			var approve = Flag(workflow.Body, "can_approve_pull_request_reviews");
			state.Add($"default_workflow_permissions: {Code(defaults)}; can_approve_pull_request_reviews: {Code(Json(approve))}.");
			if (Text(want, "defaultWorkflowPermissions") == "read" && defaults != "read")
				findings.Add($"default_workflow_permissions is {Code(defaults)}, and the baseline needs read.");
			if (Flag(want, "canApprovePullRequestReviews") == false && approve != false)
				findings.Add("can_approve_pull_request_reviews is on: a workflow's token may approve a pull request.");
		}

		var fork = gh.Get("actions/permissions/fork-pr-contributor-approval");
		if (fork.Status != 200)
			findings.Add(Unread("the fork pull request approval policy", fork, "Administration: read"));
		else
		{
			var policy = Text(fork.Body, "approval_policy");
			state.Add($"Fork PR approval_policy: {Code(policy)}.");
			var rank = Array.IndexOf(ForkPolicies, policy);
			var needed = Math.Max(0, Array.IndexOf(ForkPolicies, Text(want, "forkPrApprovalPolicy") ?? ForkPolicies[0]));
			if (rank < 0)
				findings.Add($"Fork PR approval_policy {Code(policy)} is one the audit doesn't know.");
			else if (rank < needed)
				findings.Add($"Fork PR approval_policy is {Code(policy)}, looser than the baseline's {Code(ForkPolicies[needed])}.");
		}
		return new(title, state, findings);
	}

	static AuditSection KeysAndHooks(IAuditGitHub gh, JsonNode baseline)
	{
		const string title = "Deploy keys and webhooks";
		List<string> state = [], findings = [];

		var keys = gh.Get("keys?per_page=100", list: true);
		if (keys.Status != 200)
			findings.Add(Unread("the deploy keys", keys, "Administration: read"));
		else
		{
			var allowed = Strings(Field(baseline, "deployKeys")).ToHashSet(StringComparer.Ordinal);
			var listed = Items(keys.Body);
			state.Add(listed.Count == 0 ? "No deploy keys." : $"{Count(listed.Count, "deploy key", "deploy keys")}.");
			// The key itself is never read.
			foreach (var key in listed)
			{
				var name = Text(key, "title");
				var readOnly = Flag(key, "read_only") == true;
				var described = $"Deploy key {Code(name)} (#{Number(key, "id")}, {(readOnly ? "read-only" : "read and write")}, added {Code(Text(key, "created_at") ?? "unknown")})";
				state.Add($"{described}.");
				if (!allowed.Contains(name ?? ""))
					findings.Add($"{described} isn't in the baseline.");
				if (!readOnly)
					findings.Add($"Deploy key {Code(name)} (#{Number(key, "id")}) can write to the repository.");
			}
		}

		var hooks = gh.Get("hooks?per_page=100", list: true);
		if (hooks.Status != 200)
			findings.Add(Unread("the webhooks", hooks, "Webhooks: read"));
		else
		{
			var allowed = Items(Field(baseline, "webhooks")).Select(id => id is JsonValue scalar && scalar.TryGetValue<long>(out var n) ? n : (long?)null).OfType<long>().ToHashSet();
			var listed = Items(hooks.Body);
			state.Add(listed.Count == 0 ? "No webhooks." : $"{Count(listed.Count, "webhook", "webhooks")}.");
			// Only config.insecure_ssl is read: config's url and secret can hold a credential.
			foreach (var hook in listed)
			{
				var id = Number(hook, "id");
				var described = $"Webhook #{id} ({Code(Text(hook, "name"))}, {(Flag(hook, "active") == true ? "active" : "inactive")}, events {Code(string.Join(", ", Strings(Field(hook, "events"))))})";
				state.Add($"{described}.");
				if (id is not { } known || !allowed.Contains(known))
					findings.Add($"{described} isn't in the baseline.");
				if (Text(Field(hook, "config"), "insecure_ssl") == "1")
					findings.Add($"Webhook #{id} skips TLS certificate checks (insecure_ssl is 1).");
			}
		}
		return new(title, state, findings);
	}

	static AuditSection SecretNames(IAuditGitHub gh, JsonNode? want)
	{
		const string title = "Secret names";
		List<string> state = [], findings = [];

		void Scope(string label, string path, string permission, List<string> expected)
		{
			var response = gh.Get(path);
			if (response.Status != 200)
			{
				findings.Add(Unread($"the {label} secrets' names", response, permission));
				return;
			}
			// Only each secret's name is read.
			var names = Items(Field(response.Body, "secrets")).Select(secret => Text(secret, "name")).OfType<string>().ToList();
			state.Add($"{label} secrets: {(names.Count == 0 ? "none" : string.Join(", ", names.Select(Code)))}.");
			foreach (var name in names.Where(name => !expected.Contains(name)))
				findings.Add($"{label} secret {Code(name)} isn't in the baseline.");
			if (expected.Where(name => !names.Contains(name)).ToList() is { Count: > 0 } unset)
				state.Add($"{label} secrets in the baseline but not set: {string.Join(", ", unset.Select(Code))}.");
		}

		Scope("Actions", "actions/secrets?per_page=100", "Secrets: read", Strings(Field(want, "actions")));
		Scope("Dependabot", "dependabot/secrets?per_page=100", "Dependabot secrets: read", Strings(Field(want, "dependabot")));

		var expectedEnvironments = Field(want, "environments") as JsonObject ?? [];
		var environments = gh.Get("environments?per_page=100");
		if (environments.Status != 200)
		{
			findings.Add(Unread("the environments", environments, "Actions: read"));
			return new(title, state, findings);
		}
		var names = Items(Field(environments.Body, "environments")).Select(environment => Text(environment, "name")).OfType<string>().ToList();
		foreach (var name in names)
			Scope($"Environment {Code(name)}", $"environments/{Uri.EscapeDataString(name)}/secrets?per_page=100", "Environments: read",
					Strings(Field(expectedEnvironments, name)));
		foreach (var (name, expected) in expectedEnvironments.Where(environment => !names.Contains(environment.Key)))
			state.Add($"Environment {Code(name)} doesn't exist, so its baseline secrets are not set: {string.Join(", ", Strings(expected).Select(Code))}.");
		return new(title, state, findings);
	}

	// The report: a headline with the number of findings, then each section's findings and state. It is the issue's body and the run's
	// summary, so it stays under GitHub's issue body limit.
	public static string Report(string repository, IReadOnlyList<AuditSection> sections)
	{
		var total = sections.Sum(section => section.Findings.Count);
		var text = new StringBuilder("<!-- security-audit -->\n");
		text.Append($"# Security audit of {Code(repository)}\n\n");
		text.Append(total == 0 ? "No findings: every setting meets .github/security-audit.json.\n" :
				$"**{Count(total, "finding", "findings")}**: settings that fall short of .github/security-audit.json, or that the audit couldn't read.\n");
		foreach (var section in sections)
		{
			text.Append($"\n## {section.Title}\n\n");
			if (section.Findings.Count > 0)
			{
				text.Append("Findings:\n\n");
				Lines(text, section.Findings);
				text.Append('\n');
			}
			if (section.State.Count > 0)
			{
				text.Append("State:\n\n");
				Lines(text, section.State);
			}
		}
		if (text.Length <= MaxBody)
			return text.ToString();
		var cut = text.ToString(0, MaxBody).LastIndexOf('\n');
		return text.ToString(0, cut + 1) + "\n... The report was cut here to fit an issue. The run's results file holds all of it.\n";
	}

	static void Lines(StringBuilder text, List<string> lines)
	{
		foreach (var line in lines.Take(MaxLines))
			text.Append($"- {line}\n");
		if (lines.Count > MaxLines)
			text.Append($"- ... and {lines.Count - MaxLines} more.\n");
	}

	// Opens, updates or closes the one tracking issue, and says which.
	public static string Track(IIssueGitHub gh, string repository, IReadOnlyList<AuditSection> sections, string runUrl)
	{
		var total = sections.Sum(section => section.Findings.Count);
		var open = gh.FindOpenIssue(IssueTitle, Label, Creator);
		var run = runUrl.Length > 0 ? $" ([the run]({runUrl}))" : "";
		if (total > 0)
		{
			var body = Report(repository, sections) + $"\nThe scheduled security audit{run} keeps this issue up to date, and closes it once a run finds nothing.\n";
			if (open is { } number)
			{
				gh.EditIssue(number, body);
				return $"Updated #{number} with {Count(total, "finding", "findings")}.";
			}
			return $"Opened #{gh.CreateIssue(IssueTitle, body, Label)} with {Count(total, "finding", "findings")}.";
		}
		if (open is { } clean)
		{
			gh.Comment(clean, $"The scheduled security audit{run} found nothing, so this issue is closed.");
			gh.CloseIssue(clean);
			return $"No findings: closed #{clean}.";
		}
		return "No findings, and no tracking issue is open.";
	}

	static JsonObject Results(string repository, IReadOnlyList<AuditSection> sections) => new()
	{
		["repository"] = repository,
		["sections"] = new JsonArray([.. sections.Select(section => new JsonObject
		{
			["title"] = section.Title,
			["state"] = new JsonArray([.. section.State.Select(line => JsonValue.Create(line))]),
			["findings"] = new JsonArray([.. section.Findings.Select(line => JsonValue.Create(line))]),
		})]),
	};

	static List<AuditSection> ReadResults(string path, string repository)
	{
		var results = JsonNode.Parse(File.ReadAllText(path));
		if (Text(results, "repository") != repository)
			throw new InvalidOperationException($"{path} holds the audit of {Text(results, "repository") ?? "no repository"}, not {repository}.");
		return [.. Items(Field(results, "sections")).Select(section =>
				new AuditSection(Text(section, "title") ?? "", Strings(Field(section, "state")), Strings(Field(section, "findings"))))];
	}

	// The script. environ, audit and issues stand in for the process's environment and the gh calls in a test.
	public static int Run(IEnumerable<string> args, TextWriter stdout, TextWriter stderr, Func<string, string?>? environ = null,
			Func<string, IAuditGitHub>? audit = null, Func<string, IIssueGitHub>? issues = null)
	{
		var parser = new Arguments("security_audit.cs", Usage, "Audit the repository's security settings on GitHub, and keep its tracking issue in step.")
				.Flag("--audit", "read the settings, then write the results and the report")
				.Flag("--track", "open, update or close the tracking issue from the results")
				.OneOf("--audit", "--track")
				.Required("--repo", "the repository, owner/name")
				.Required("--results", "the results file --audit writes and --track reads")
				.Option("--baseline", "the baseline to compare with (--audit)")
				.Option("--report", "a file to append the Markdown report to, such as $GITHUB_STEP_SUMMARY (--audit)")
				.Option("--run-url", "the run's URL, for the issue (--track)");
		if (parser.Parse(args, stdout, stderr) is int exit)
			return exit;
		if (parser.Has("--audit") && !parser.Has("--baseline"))
			return parser.Error("argument --audit: needs --baseline", stderr);

		var repository = parser.Value("--repo", "");
		var results = parser.Value("--results", "");
		return Script.Run((output, _) =>
		{
			if (parser.Has("--track"))
			{
				var sections = ReadResults(results, repository);
				Script.Write(output, $"{Track((issues ?? (name => new GhIssues(name)))(repository), repository, sections, parser.Value("--run-url", ""))}\n");
				return 0;
			}

			// GH_TOKEN set but empty is the workflow's unset SECURITY_AUDIT_TOKEN; unset, gh uses its own login (a run by hand).
			var audited = (environ ?? Environment.GetEnvironmentVariable)("GH_TOKEN") is ""
					? NoToken()
					: Audit((audit ?? (name => new GhAudit(name)))(repository), JsonNode.Parse(File.ReadAllText(parser.Value("--baseline", "")))!);
			File.WriteAllText(results, Results(repository, audited).ToJsonString());
			if (parser.Has("--report"))
				File.AppendAllText(parser.Value("--report", ""), Report(repository, audited));
			// Counts and titles only: this is the job's log, where a value from the API could pass for a workflow command.
			Script.Write(output, $"Security audit of {repository}: {Count(audited.Sum(section => section.Findings.Count), "finding", "findings")}.\n");
			foreach (var section in audited)
				Script.Write(output, $"  {section.Title}: {Count(section.Findings.Count, "finding", "findings")}\n");
			return 0;
		}, stdout, stderr);
	}
}
