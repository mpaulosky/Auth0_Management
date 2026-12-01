using System.Text.Json.Nodes;

using Workflows.Tests.Support;

namespace Workflows.Tests;

// The release docs job and the backfill job run check-blog-posts.sh on the posts they wrote before they push them (#32).
//
// Both jobs rebuild every post main doesn't have and force-push the result to one branch, docs/release-notes or
// docs/backfill-blog-posts, whose PR has auto-merge armed. A post that fails check-blog-posts.sh fails that PR's required markdownlint
// job, and the next run's rebuild wipes any hand-fix to it, so the PR stays stuck and holds back every later post. Running the check
// between writing the posts and pushing them fails the run instead, before anything reaches the branch.
//
// The contract:
// - Each job has one step that runs `bash .github/ci/check-blog-posts.sh`, after the step that writes the posts and before the step
//   that force-pushes them, run when the posts changed, as the push is, and never with continue-on-error.
// - The step's run fails on a post check-blog-posts.sh fails, and passes on one it passes.
//
// Ported from .github/scripts/tests/test_blog_post_check_before_push.py (#117); docs/migration/pytest-map-workflows.tsv maps each case.
public class BlogPostCheckTests
{
	const string Check = "bash .github/ci/check-blog-posts.sh";

	// The scratch site's one record. Named apart from its folder so this file holds no docs/adr/ path, which Architecture.Tests'
	// AdrLinkTests would read as a link to a record the repo doesn't have.
	const string Record = "0004-a-record.md";

	// (workflow, job, the id of the step that writes the posts)
	public static TheoryData<string, string, string> Jobs => new()
	{
		{ "release.yml", "docs", "docs" },
		{ "backfill-blog-posts.yml", "backfill", "docs" },
	};

	internal static JsonArray JobSteps(string workflow, string job)
	{
		var jobs = WorkflowFiles.Json(workflow)["jobs"]!.AsObject();
		Assert.True(jobs.ContainsKey(job), $"{workflow} has no {job} job: {string.Join(", ", jobs.Select(pair => pair.Key))}");
		return jobs[job]!["steps"]!.AsArray();
	}

	// The one step of the job that matches, failing the test, naming what it looked for, when there's none or more than one.
	internal static JsonNode One(JsonArray steps, Func<JsonNode, bool> matches, string what)
	{
		var found = steps.OfType<JsonNode>().Where(matches).ToList();
		Assert.True(found.Count == 1, $"expected one step that {what}: {found.Count}");
		return found[0];
	}

	static JsonNode CheckStep(JsonArray steps) =>
		One(steps, step => WorkflowFiles.Text(step["run"]).Contains(Check, StringComparison.Ordinal), $"runs '{Check}'");

	internal static JsonNode PushStep(JsonArray steps) =>
		One(steps, step => WorkflowFiles.Text(step["run"]).Contains("git push --force", StringComparison.Ordinal), "force-pushes the posts");

	internal static JsonNode WriteStep(JsonArray steps, string stepId) =>
		One(steps, step => step["id"] is JsonValue id && WorkflowFiles.Text(id) == stepId, $"has id {stepId}");

	// A root holding the repo's .github/ci scripts, one ADR and one post with the given body.
	static string Site(TempFolder scratch, string body)
	{
		var root = scratch.Folder("site");
		Folders.Copy(Repo.Path(".github", "ci"), Path.Combine(root, ".github", "ci"));
		var adr = Directory.CreateDirectory(Path.Combine(root, "docs", "adr")).FullName;
		File.WriteAllText(Path.Combine(adr, Record), "# A record\n");
		var blogs = Directory.CreateDirectory(Path.Combine(root, "docs", "blogs")).FullName;
		File.WriteAllText(Path.Combine(blogs, "2026-01-01-pr-1-post.md"), $"---\npost_title: \"A post\"\n---\n# A post\n\n{body}\n");
		return root;
	}

	// The check step's run, as the runner runs it (bash -e -o pipefail), from the root.
	static ProcessResult RunCheck(string workflow, string job, string root)
	{
		var step = CheckStep(JobSteps(workflow, job));
		var runnable = new WorkflowStep(workflow, WorkflowFiles.Text(step["id"]), WorkflowFiles.Text(step["name"]), WorkflowFiles.Text(step["run"]),
			new Dictionary<string, string>());
		// check-blog-posts.sh runs git and perl, so a missing one fails here, naming it and how to install it.
		RequiredTools.Require("git");
		RequiredTools.Require("perl");
		return Steps.RunStep(runnable, new Dictionary<string, string>(), workingDirectory: root);
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CheckStep_RunsAfterTheWriteAndBeforeThePush(string workflow, string job, string stepId)
	{
		var steps = JobSteps(workflow, job);

		var written = steps.IndexOf(WriteStep(steps, stepId));
		var checkedAt = steps.IndexOf(CheckStep(steps));
		var pushed = steps.IndexOf(PushStep(steps));

		Assert.True(written < checkedAt && checkedAt < pushed, $"{workflow}'s {job} job: write {written}, check {checkedAt}, push {pushed}");
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CheckStep_RunsWheneverThePushDoes_AndItsFailureStopsTheJob(string workflow, string job, string stepId)
	{
		_ = stepId;
		var steps = JobSteps(workflow, job);
		var step = CheckStep(steps);

		Assert.True(JsonNode.DeepEquals(step["if"], PushStep(steps)["if"]), $"{workflow}'s {job} job: the check and the push run on different ifs");
		Assert.False(WorkflowFiles.Truthy(step["continue-on-error"]), $"{workflow}'s {job} job: a failed check must fail the job");
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CheckStep_APostWithALinkThatDoesNotResolve_FailsTheRun(string workflow, string job, string stepId)
	{
		_ = stepId;
		using var scratch = new TempFolder();

		var done = RunCheck(workflow, job, Site(scratch, $"See [the record](docs/adr/{Record})."));

		Assert.True(done.ExitCode != 0, done.Stdout + done.Stderr);
		Assert.True(done.Stdout.Contains("doesn't resolve from docs/blogs/", StringComparison.Ordinal), done.Stdout + done.Stderr);
	}

	[Theory]
	[MemberData(nameof(Jobs))]
	public void CheckStep_APostThatCheckBlogPostsPasses_Passes(string workflow, string job, string stepId)
	{
		_ = stepId;
		using var scratch = new TempFolder();

		var done = RunCheck(workflow, job, Site(scratch, $"See [the record](../adr/{Record})."));

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
	}
}
