// security_audit.cs's logic: read the repository's security settings on GitHub, compare them with .github/security-audit.json, and keep
// one squad:river tracking issue in step with what was found. security_audit.cs is its entry file, and its header the contract.
//
// The audit only reads. Each value it quotes from the API is put in a code span with its backticks, control characters, invisible
// characters and line separators replaced, so it can't end the span, mention anyone, start a line of its own or pass for other text.
// It never reads a field that can hold a secret: a webhook's config (its URL
// and secret), a deploy key's key, or a secret's value, which the API doesn't return anyway. An endpoint it can't read is a finding,
// never a pass.
//
// The report is public on a public repository: anyone can read the tracking issue, and anyone signed in to GitHub the run's summary, which
// GitHub can't redact short of deleting the run. results.json, the summary and the issue all hold the same lines, so the lines hold only the
// settings findings, the endpoints it couldn't read, and counts: an open alert is its number and a link to it built from --repo, and bypass
// actors, deploy keys, webhooks and secret names outside the baseline are counted. GitHub shows the details to those with access.
using System.Diagnostics;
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

// The tracking issue, through the gh CLI with the job's token in GH_TOKEN. A body goes to gh as JSON on stdin (--input -), never in its
// arguments, so a failed call's error, which names them, keeps the report out of the job's log: it says only the call and gh's HTTP status.
sealed partial class GhIssues(string repository) : IIssueGitHub
{
	[GeneratedRegex(@"\(HTTP (?<status>\d{3})\)")]
	private static partial Regex HttpStatus();

	static JsonNode? Call(IReadOnlyList<string> argv, JsonObject? body = null)
	{
		List<string> command = ["gh", "api", .. argv];
		if (body is not null)
			command.AddRange(["--input", "-"]);
		var start = new ProcessStartInfo(Script.Which("gh", Environment.GetEnvironmentVariable("PATH")))
		{
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};
		foreach (var arg in command.Skip(1))
			start.ArgumentList.Add(arg);
		using var run = Process.Start(start)!;
		using MemoryStream output = new(), error = new();
		var reads = Task.WhenAll(run.StandardOutput.BaseStream.CopyToAsync(output), run.StandardError.BaseStream.CopyToAsync(error));
		try
		{
			run.StandardInput.BaseStream.Write(new UTF8Encoding(false).GetBytes(body?.ToJsonString() ?? ""));
			run.StandardInput.Close();
		}
		catch (IOException)
		{
			// gh exited without reading its input; its exit code says why.
		}
		run.WaitForExit();
		reads.GetAwaiter().GetResult();
		if (run.ExitCode != 0)
		{
			var status = HttpStatus().Match(SurrogateEscape.Decode(error.ToArray()));
			throw new CalledProcessError(command, run.ExitCode, status.Success ? $"HTTP {status.Groups["status"].Value}" : "");
		}
		return JsonNode.Parse(output.ToArray());
	}

	public long? FindOpenIssue(string title, string label, string creator)
	{
		var pages = Call([$"repos/{repository}/issues?state=open&labels={Uri.EscapeDataString(label)}&creator={Uri.EscapeDataString(creator)}&per_page=100",
				"--paginate", "--slurp"]);
		return (GhAudit.Pages(pages) as JsonArray ?? [])
				.Where(issue => SecurityAudit.Text(issue, "title") == title && issue?["pull_request"] is null)
				.Select(issue => SecurityAudit.Number(issue, "number")).Min();
	}

	public long CreateIssue(string title, string body, string label) =>
			SecurityAudit.Number(Call(["-X", "POST", $"repos/{repository}/issues"], new() { ["title"] = title, ["body"] = body, ["labels"] = new JsonArray(label) }), "number")
			?? throw new InvalidOperationException("GitHub created the issue but didn't give its number");

	public void EditIssue(long number, string body) => Call(["-X", "PATCH", $"repos/{repository}/issues/{number}"], new() { ["body"] = body });

	public void Comment(long number, string body) => Call(["-X", "POST", $"repos/{repository}/issues/{number}/comments"], new() { ["body"] = body });

	public void CloseIssue(long number) =>
			Call(["-X", "PATCH", $"repos/{repository}/issues/{number}"], new() { ["state"] = "closed", ["state_reason"] = "completed" });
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

	// A code_scanning tool's thresholds, loosest first: the lowest alert severity that blocks a merge.
	static readonly string[] AlertsThresholds = ["none", "errors", "errors_and_warnings", "all"];
	static readonly string[] SecurityAlertsThresholds = ["none", "critical", "high_or_higher", "medium_or_higher", "all"];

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

	// A value from the API, as a code span it can't break out of: no backtick, no control character, at most MaxValue characters. A Format
	// character (a bidi override or isolate, a zero-width character, a tag) and U+2028 and U+2029 become a space too, since they let a value
	// read as other text or break its line. It's read by rune, so a character outside the BMP is one character, not two halves.
	public static string Code(string? value)
	{
		var text = new StringBuilder();
		foreach (var rune in (value ?? "").EnumerateRunes())
			text.Append(rune.Value == '`' ? "'" : Rune.IsControl(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Format
					or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? " " : rune.ToString());
		var clean = text.ToString().Trim();
		if (clean.Length > MaxValue)
			clean = clean[..MaxValue] + "...";
		return clean.Length == 0 ? "(empty)" : $"`{clean}`";
	}

	static string Unread(string what, ApiResponse response, string permission) =>
			$"Couldn't read {what}: HTTP {response.Status} {Code(response.Message)}. The audit token needs {permission}.";

	static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

	// An owner and a repository name as GitHub allows them, so a link built from them points at the repository and can't hold Markdown.
	// "\z", not "$": .NET's "$" also matches before a final line break.
	static readonly Regex OwnerAndName = new(@"^[A-Za-z0-9-]+/(?!\.+\z)[A-Za-z0-9._-]+\z");

	// The repository's page, built from --repo, or null when that isn't an owner and a name. A link in the report is only ever built from this,
	// never taken from the API.
	static string? Site(string repository) => OwnerAndName.IsMatch(repository) ? $"https://github.com/{repository}" : null;

	// ": {page}" for a page of the repository, or "" when there's no link to build.
	static string Link(string? site, string page) => site is null ? "" : $": {site}{page}";

	// The audit, when there's no token to make it with: the missing secret is the one finding.
	public static List<AuditSection> NoToken() =>
	[
		new("Audit token", [], ["GH_TOKEN is empty, so nothing was read. Set the SECURITY_AUDIT_TOKEN secret in the security-audit environment (see .github/workflows/security-audit.yml)."]),
	];

	// Each section's state and findings: the origin read through gh, against baseline (.github/security-audit.json's JSON). repository is
	// --repo, which the report's links are built from.
	//
	// The lines are the report, and the report is public on a public repository: anyone can read the tracking issue, and anyone signed in the
	// run's summary. So they hold the settings, which are what the audit is for, and counts, never what GitHub shows only to those with access:
	// an alert's package, advisory, rule or place, a bypass actor, a deploy key or webhook, or a secret name the baseline doesn't list.
	public static List<AuditSection> Audit(IAuditGitHub gh, JsonNode baseline, string repository)
	{
		var site = Site(repository);
		var branch = Text(baseline, "branch") ?? "main";
		// Read once: the environments' branch policies and their secrets' names both come from it.
		var environments = gh.Get("environments?per_page=100");
		return
		[
			Alerts(gh, "Dependabot alerts", "dependabot", "auto_dismissed,dismissed", DependabotReasons, "Dependabot alerts: read", site,
					Field(baseline, "dismissedAlerts", "dependabot")),
			Alerts(gh, "Code scanning alerts", "code-scanning", "dismissed", CodeScanningReasons, "Code scanning alerts: read", site,
					Field(baseline, "dismissedAlerts", "codeScanning")),
			SecretScanning(gh, baseline),
			Branch(gh, baseline, branch),
			Actions(gh, Field(baseline, "actions")),
			Environments(gh, environments, Field(baseline, "environments")),
			KeysAndHooks(gh, baseline, site),
			SecretNames(gh, Field(baseline, "secrets"), environments),
		];
	}

	// The dismissed_reason values GitHub gives (Dependabot's, and code scanning's).
	static readonly string[] DependabotReasons = ["fix_started", "inaccurate", "no_bandwidth", "not_used", "tolerable_risk"];
	static readonly string[] CodeScanningReasons = ["false positive", "won't fix", "used in tests"];

	// Each open alert is its number and a link to it on the Security tab (security/{kind}/{number}), built from the repository, not read from
	// html_url. GitHub shows the alert itself only to those who may see it.
	//
	// A dismissed alert leaves the open list, so the dismissed ones (in dismissedStates) are read too (#78). They're counted by reason, from
	// GitHub's set (reasons) or as auto-dismissed, and any other reason is counted as another, never printed. One the baseline's allowed list
	// doesn't name is a finding, by its number and link only, as an open alert is. One it names that's no longer dismissed isn't.
	static AuditSection Alerts(IAuditGitHub gh, string title, string kind, string dismissedStates, string[] reasons, string permission, string? site,
			JsonNode? allowed)
	{
		List<string> state = [];
		List<string> findings = [];
		var tab = site is null ? ", on the repository's Security tab" : $": {site}/security";
		string Link(long? number, string which, string unlisted) => (number, site) switch
		{
			({ } n, { }) => $"{which} alert {n}{unlisted}: {site}/security/{kind}/{n}.",
			({ } n, null) => $"{which} alert {n}{unlisted}, on the repository's Security tab.",
			(null, { }) => $"{(which == "Open" ? "An open" : "A dismissed")} alert with no number: {site}/security/{kind}.",
			(null, null) => $"{(which == "Open" ? "An open" : "A dismissed")} alert with no number, on the repository's Security tab.",
		};

		var open = gh.Get($"{kind}/alerts?state=open&per_page=100", list: true);
		if (open.Status != 200)
			findings.Add(Unread($"the open {title.ToLowerInvariant()}", open, permission));
		else
		{
			var alerts = Items(open.Body);
			state.Add(alerts.Count == 0 ? "No open alerts." : $"{Count(alerts.Count, "open alert", "open alerts")}{tab}.");
			findings.AddRange(alerts.Select(alert => Link(Number(alert, "number"), "Open", "")));
		}

		var dismissed = gh.Get($"{kind}/alerts?state={dismissedStates}&per_page=100", list: true);
		if (dismissed.Status != 200)
		{
			findings.Add(Unread($"the dismissed {title.ToLowerInvariant()}", dismissed, permission));
			return new(title, state, findings);
		}
		var gone = Items(dismissed.Body);
		var listed = Items(allowed).Select(item => item is JsonValue scalar && scalar.TryGetValue<long>(out var number) ? number : (long?)null).OfType<long>().ToHashSet();
		string Reason(JsonNode? alert) => Text(alert, "state") == "auto_dismissed" ? "auto-dismissed"
				: Text(alert, "dismissed_reason") is { } reason && reasons.Contains(reason) ? Code(reason) : "for another reason";
		state.Add(gone.Count == 0 ? "No dismissed alerts."
				: $"{Count(gone.Count, "dismissed alert", "dismissed alerts")}: "
						+ string.Join(", ", gone.GroupBy(Reason).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Count()} {group.Key}")) + ".");
		findings.AddRange(gone.Where(alert => Number(alert, "number") is not { } number || !listed.Contains(number))
				.Select(alert => Link(Number(alert, "number"), "Dismissed", ", which the baseline doesn't list")));
		return new(title, state, findings);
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
				findings.Add(Unread($"ruleset {Code(name)}", detail, "Metadata: read"));
				continue;
			}
			var enforcement = Text(detail.Body, "enforcement") ?? "unknown";
			if (baselined.Contains(name ?? "") && enforcement != "active")
				findings.Add($"Ruleset {Code(name)} is {Code(enforcement)}, not active.");
			if (Field(detail.Body, "bypass_actors") is not JsonArray actors)
			{
				state.Add($"Ruleset {Code(name)} (ID {Code(id?.ToString(CultureInfo.InvariantCulture))}): {Code(enforcement)}.");
				findings.Add($"GitHub didn't show ruleset {Code(name)}'s bypass actors. The audit token needs Administration: read.");
				continue;
			}
			state.Add($"Ruleset {Code(name)} (ID {Code(id?.ToString(CultureInfo.InvariantCulture))}): {Code(enforcement)}, {Count(actors.Count, "bypass actor", "bypass actors")}.");
			// Who may bypass a ruleset is admin-only, and names the account to go after: only how many the baseline doesn't allow is reported.
			var unlisted = actors.Count(actor => !allowed.Contains($"{Text(actor, "actor_type")}:{Number(actor, "actor_id")}"));
			if (unlisted > 0)
				findings.Add($"Ruleset {Code(name)} has {Count(unlisted, "bypass actor", "bypass actors")} the baseline doesn't allow.");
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
			var baselined = Strings(Field(want, "requiredStatusChecks"));
			foreach (var context in baselined.Where(context => !contexts.Contains(context)))
				findings.Add($"Required status check {Code(context)} is no longer required on {branch}.");
			// Without an integration_id, or with another app's, a status of that name from anywhere satisfies the rule.
			if (Number(want, "requiredStatusCheckIntegrationId") is { } app)
			{
				var required = checks.SelectMany(rule => Items(Field(rule, "parameters", "required_status_checks"))).ToList();
				foreach (var context in baselined.Where(contexts.Contains))
				{
					var apps = required.Where(check => Text(check, "context") == context).Select(check => Number(check, "integration_id")).ToList();
					if (!apps.Contains(app))
						findings.Add($"Required status check {Code(context)} on {branch} isn't tied to integration_id {app} (GitHub Actions) but to " +
								$"{string.Join(", ", apps.Select(id => id is null ? "any source" : Code(id.Value.ToString(CultureInfo.InvariantCulture))))}: " +
								"a status of that name from elsewhere satisfies it.");
				}
			}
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
			var tools = scanning.SelectMany(rule => Items(Field(rule, "parameters", "code_scanning_tools"))).ToList();
			state.Add(tools.Count == 0 ? "Required code scanning tools: none." : "Required code scanning tools: " + string.Join(", ", tools.Select(tool =>
					$"{Code(Text(tool, "tool"))} (alerts_threshold {Code(Text(tool, "alerts_threshold") ?? "not shown")}, " +
					$"security_alerts_threshold {Code(Text(tool, "security_alerts_threshold") ?? "not shown")})")) + ".");
			foreach (var expected in Items(Field(want, "codeScanningTools")))
			{
				var name = Text(expected, "tool");
				var found = tools.Where(tool => Text(tool, "tool") == name).ToList();
				if (found.Count == 0)
				{
					findings.Add($"Code scanning tool {Code(name)} is no longer required on {branch}.");
					continue;
				}
				Threshold(found, name, "alerts_threshold", AlertsThresholds, Text(expected, "alertsThreshold"), branch, findings);
				Threshold(found, name, "security_alerts_threshold", SecurityAlertsThresholds, Text(expected, "securityAlertsThreshold"), branch, findings);
			}
		}
	}

	// The strictest of a tool's rules sets the threshold: a finding when it's looser than the baseline's, or one the audit doesn't know.
	static void Threshold(List<JsonNode?> tools, string? name, string key, string[] ranks, string? wanted, string branch, List<string> findings)
	{
		var needed = Math.Max(0, Array.IndexOf(ranks, wanted ?? ranks[0]));
		var values = tools.Select(tool => Text(tool, key)).ToList();
		var rank = values.Max(value => Array.IndexOf(ranks, value));
		if (rank >= needed)
			return;
		var shown = string.Join(", ", values.Select(value => Code(value ?? "not shown")));
		findings.Add(rank < 0 && values.Any(value => value is not null)
				? $"Code scanning tool {Code(name)}'s {key} on {branch} is {shown}, one the audit doesn't know."
				: $"Code scanning tool {Code(name)}'s {key} on {branch} is {shown}, looser than the baseline's {Code(ranks[needed])}: " +
						"alerts below it no longer block a merge.");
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

	// Each environment in the baseline must exist, limited to custom branch policies that are exactly the baseline's: security-audit's token
	// reads the repository's settings, so a branch other than main mustn't be able to run a job in it.
	static AuditSection Environments(IAuditGitHub gh, ApiResponse environments, JsonNode? want)
	{
		const string title = "Environments";
		if (environments.Status != 200)
			return new(title, [], [Unread("the environments", environments, "Actions: read")]);
		List<string> state = [], findings = [];
		var listed = Items(Field(environments.Body, "environments"));
		var expected = want as JsonObject ?? [];
		foreach (var environment in listed)
		{
			var name = Text(environment, "name") ?? "";
			var policy = Field(environment, "deployment_branch_policy") as JsonObject;
			var limited = policy is null ? "any branch" : Flag(policy, "custom_branch_policies") == true ? "the branches its policies name" : "any protected branch";
			state.Add($"Environment {Code(name)}: jobs from {limited} can run in it{(expected.ContainsKey(name) ? "" : " (not in the baseline)")}.");
		}
		foreach (var (name, policies) in expected)
		{
			var environment = listed.FirstOrDefault(environment => Text(environment, "name") == name);
			if (environment is null)
			{
				findings.Add($"Environment {Code(name)} doesn't exist. A workflow run that names it creates it with no branch policy, so any branch could run a job in it.");
				continue;
			}
			var policy = Field(environment, "deployment_branch_policy") as JsonObject;
			if (policy is null)
			{
				findings.Add($"Environment {Code(name)} has no deployment branch policy: any branch can run a job in it and read its secrets.");
				continue;
			}
			if (Flag(policy, "custom_branch_policies") != true || Flag(policy, "protected_branches") == true)
			{
				findings.Add($"Environment {Code(name)} lets any protected branch run a job in it, not only its branch policies.");
				continue;
			}
			var read = gh.Get($"environments/{Uri.EscapeDataString(name)}/deployment-branch-policies?per_page=100");
			if (read.Status != 200)
			{
				findings.Add(Unread($"environment {Code(name)}'s deployment branch policies", read, "Actions: read"));
				continue;
			}
			var have = Items(Field(read.Body, "branch_policies")).Select(item => $"{Text(item, "type") ?? "branch"}:{Text(item, "name")}").ToList();
			var need = Strings(policies);
			state.Add($"Environment {Code(name)}'s branch policies: {(have.Count == 0 ? "none" : string.Join(", ", have.Select(Code)))}.");
			foreach (var extra in have.Where(item => !need.Contains(item)))
				findings.Add($"Environment {Code(name)} lets {Code(extra)} run a job in it, which the baseline doesn't name.");
			foreach (var missing in need.Where(item => !have.Contains(item)))
				findings.Add($"Environment {Code(name)} has no {Code(missing)} branch policy, which the baseline names.");
		}
		return new(title, state, findings);
	}

	// Deploy keys and webhooks are admin-only, and their titles, ids, dates, names and events tell which outside systems the repository
	// trusts. They are counted, with a link to the settings page that lists them.
	static AuditSection KeysAndHooks(IAuditGitHub gh, JsonNode baseline, string? site)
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
			var unlisted = listed.Count(key => !allowed.Contains(Text(key, "title") ?? ""));
			var writable = listed.Count(key => Flag(key, "read_only") != true);
			if (unlisted > 0)
				findings.Add($"{Count(unlisted, "deploy key isn't", "deploy keys aren't")} in the baseline{Link(site, "/settings/keys")}.");
			if (writable > 0)
				findings.Add($"{Count(writable, "deploy key", "deploy keys")} can write to the repository{Link(site, "/settings/keys")}.");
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
			var unlisted = listed.Count(hook => Number(hook, "id") is not { } id || !allowed.Contains(id));
			var insecure = listed.Count(hook => Text(Field(hook, "config"), "insecure_ssl") == "1");
			if (unlisted > 0)
				findings.Add($"{Count(unlisted, "webhook isn't", "webhooks aren't")} in the baseline{Link(site, "/settings/hooks")}.");
			if (insecure > 0)
				findings.Add($"{Count(insecure, "webhook skips", "webhooks skip")} TLS certificate checks (insecure_ssl is 1){Link(site, "/settings/hooks")}.");
		}
		return new(title, state, findings);
	}

	static AuditSection SecretNames(IAuditGitHub gh, JsonNode? want, ApiResponse environments)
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
			// Only each secret's name is read. A name in the baseline is public already, in .github/security-audit.json and the workflows; one
			// outside it can name a provider or an integration, so it is only counted.
			var names = Items(Field(response.Body, "secrets")).Select(secret => Text(secret, "name")).OfType<string>().ToList();
			var unlisted = names.Count(name => !expected.Contains(name));
			List<string> shown = [.. names.Where(expected.Contains).Select(Code)];
			if (unlisted > 0)
				shown.Add($"{Count(unlisted, "other", "others")}, not in the baseline");
			state.Add($"{label} secrets: {(shown.Count == 0 ? "none" : string.Join(", ", shown))}.");
			if (unlisted > 0)
				findings.Add($"{Count(unlisted, $"{label} secret isn't", $"{label} secrets aren't")} in the baseline.");
			if (expected.Where(name => !names.Contains(name)).ToList() is { Count: > 0 } unset)
				state.Add($"{label} secrets in the baseline but not set: {string.Join(", ", unset.Select(Code))}.");
		}

		Scope("Actions", "actions/secrets?per_page=100", "Secrets: read", Strings(Field(want, "actions")));
		Scope("Dependabot", "dependabot/secrets?per_page=100", "Dependabot secrets: read", Strings(Field(want, "dependabot")));

		var expectedEnvironments = Field(want, "environments") as JsonObject ?? [];
		if (environments.Status != 200)
		{
			// The Environments section reports it as a finding.
			state.Add("Environment secrets: not read, as the environments couldn't be (see Environments).");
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
		// The run's results file isn't uploaded, so the rest is where those who may see it can look.
		var tab = Site(repository) is { } site ? $"on the Security tab, {site}/security," : "on the repository's Security tab,";
		return text.ToString(0, cut + 1) + $"\n... The report was cut here to fit an issue. Open alerts are {tab} and a run by hand prints the rest.\n";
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
					: Audit((audit ?? (name => new GhAudit(name)))(repository), JsonNode.Parse(File.ReadAllText(parser.Value("--baseline", "")))!, repository);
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
