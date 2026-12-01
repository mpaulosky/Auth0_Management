using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The release docs job and the backfill job run Lint Markdown's markdownlint check before they push (#43).
//
// #42 runs check-blog-posts.sh in both jobs before the force-push. Lint Markdown's required markdownlint job also runs
// markdownlint-cli2 over **/*.md under .markdownlint-cli2.jsonc, and these jobs rewrite README.md and docs/README.md (the release
// tables) as well as writing posts, so a file that breaks a rule would still open a PR that never passes. That config ignores
// docs/blogs/**, so for a post the check is check-blog-posts.sh; for the tables it is markdownlint.
//
// The contract:
// - Each job has one step that uses DavidAnson/markdownlint-cli2-action at the full SHA Lint Markdown's markdownlint step pins, with
//   the same inputs (globs "**/*.md", no config of its own, so .markdownlint-cli2.jsonc applies), so the two check the same files under
//   the same rules and the same markdownlint-cli2. Neither workflow runs npx.
// - The step runs after the step that writes the files and before the step that force-pushes them, on the push's if, with no
//   continue-on-error.
// - Run as the step runs it (markdownlint-cli2 over its globs, from the root), a README.md that breaks a markdownlint rule fails and a
//   clean one passes. markdownlint-cli2 is required: the one pnpm install puts in node_modules/.bin, or else one on PATH.
//
// Ported from .github/scripts/tests/test_blog_post_markdownlint_before_push.py (#117); docs/migration/pytest-map-workflows.tsv maps
// each case.
public class BlogPostMarkdownlintTests
{
	const string Action = "DavidAnson/markdownlint-cli2-action@";

	// (workflow, job, the id of the step that writes the files)
	public static TheoryData<string, string, string> Jobs => BlogPostCheckTests.Jobs;

	public static TheoryData<string> Workflows => ["backfill-blog-posts.yml", "release.yml"];

	static List<JsonNode> LintSteps(JsonArray steps) =>
		[.. steps.OfType<JsonNode>().Where(step => WorkflowFiles.Text(step["uses"]).StartsWith(Action, StringComparison.Ordinal))];

	static JsonNode LintStep(string workflow, string job) => LintStep(BlogPostCheckTests.JobSteps(workflow, job), workflow, job);

	static JsonNode LintStep(JsonArray steps, string workflow, string job)
	{
		var found = LintSteps(steps);
		Assert.True(found.Count == 1, $"{workflow}'s {job} job should use {Action} in exactly one step: {found.Count}");
		return found[0];
	}

	static JsonNode RequiredStep()
	{
		var found = LintSteps(BlogPostCheckTests.JobSteps("lint-markdown.yml", "markdownlint"));
		Assert.True(found.Count == 1, $"Lint Markdown's markdownlint job should use {Action} once: {found.Count}");
		return found[0];
	}

	// markdownlint-cli2 over the job's lint step's globs, from the root, as the action runs it.
	static ProcessResult Lint(string workflow, string job, string root)
	{
		var globs = WorkflowFiles.Text(LintStep(workflow, job)["with"]!["globs"]);
		using var home = new TempFolder();
		var env = GitEnvironment.Isolated(home.Path);
		env["PATH"] = Repo.Path("node_modules", ".bin") + Path.PathSeparator + env["PATH"];
		return Processes.Run("markdownlint-cli2", [globs], env, workingDirectory: root);
	}

	static string Site(string folder, string readme)
	{
		var root = Directory.CreateDirectory(Path.Combine(folder, "site")).FullName;
		File.Copy(Repo.Path(".markdownlint-cli2.jsonc"), Path.Combine(root, ".markdownlint-cli2.jsonc"));
		File.WriteAllText(Path.Combine(root, "README.md"), readme);
		return root;
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void LintStep_IsLintMarkdownsCheck_AtTheSamePinAndInputs(string workflow, string job, string stepId)
	{
		_ = stepId;
		var step = LintStep(workflow, job);
		var required = RequiredStep();

		Assert.True(JsonNode.DeepEquals(step["uses"], required["uses"]), $"{workflow}: {WorkflowFiles.Text(step["uses"])} isn't Lint Markdown's {WorkflowFiles.Text(required["uses"])}");
		Assert.True(JsonNode.DeepEquals(step["with"], required["with"]) && JsonNode.DeepEquals(required["with"], new JsonObject { ["globs"] = "**/*.md" }),
			step["with"]?.ToJsonString());
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void LintStep_RunsAfterTheWriteAndBeforeThePush(string workflow, string job, string stepId)
	{
		var steps = BlogPostCheckTests.JobSteps(workflow, job);

		var written = steps.IndexOf(BlogPostCheckTests.WriteStep(steps, stepId));
		var linted = steps.IndexOf(LintStep(steps, workflow, job));
		var pushed = steps.IndexOf(BlogPostCheckTests.PushStep(steps));

		Assert.True(written < linted && linted < pushed, $"{workflow}'s {job} job: write {written}, lint {linted}, push {pushed}");
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void LintStep_RunsWheneverThePushDoes_AndItsFailureStopsTheJob(string workflow, string job, string stepId)
	{
		_ = stepId;
		var steps = BlogPostCheckTests.JobSteps(workflow, job);
		var step = LintStep(steps, workflow, job);

		Assert.True(JsonNode.DeepEquals(step["if"], BlogPostCheckTests.PushStep(steps)["if"]),
			$"{workflow}: the lint and the push run on different ifs");
		Assert.False(WorkflowFiles.Truthy(step["continue-on-error"]), $"{workflow}: a failed lint must fail the job");
	}

	[Theory]
	[MemberData(nameof(Workflows))]
	public void Workflow_Npx_IsNeverRun(string workflow) =>
		Assert.False(File.ReadAllText(Repo.Path(".github", "workflows", workflow)).Contains("npx", StringComparison.Ordinal), $"{workflow} runs npx");

	[Theory]
	[MemberData(nameof(Jobs))]
	public void LintStep_AReadmeThatBreaksARule_FailsAndACleanOnePasses(string workflow, string job, string stepId)
	{
		_ = stepId;
		using var scratch = new TempFolder();

		var bad = Lint(workflow, job, Site(scratch.Folder("bad"), "# Releases\n\n#No space after the hash\n"));
		Assert.True(bad.ExitCode != 0, bad.Stdout + bad.Stderr);
		Assert.Contains("MD018", bad.Stdout + bad.Stderr, StringComparison.Ordinal);

		var good = Lint(workflow, job, Site(scratch.Folder("good"), "# Releases\n\n| Release | Post |\n| --- | --- |\n| v1.0.0 | A post |\n"));
		Assert.True(good.ExitCode == 0, good.Stdout + good.Stderr);
	}
}
