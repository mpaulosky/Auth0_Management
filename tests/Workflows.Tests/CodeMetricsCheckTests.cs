using Workflows.Tests.Support;

namespace Workflows.Tests;

// code-metrics.yml's "Check CODE_METRICS.md" (#96, #143 round 1, Mal). The metrics container runs as the runner's user and writes
// CODE_METRICS.md into the report folder under RUNNER_TEMP (#143, River: no part of the workspace is mounted), so it could leave it as a
// symlink, to /proc/self/environ say, which upload-artifact would follow on the host while it holds the runtime token. The step takes the file only as a regular file of at most 1 MiB and copies it to RUNNER_TEMP without
// following a link; the upload takes the copy (EnvironmentSecretsTests.CodeMetrics_Upload_TakesTheCheckedCopy pins that).
//
// Each case runs the step's own script with Steps.RunStep, so the run has a deadline that kills it: a fifo blocks cp when the check
// that rejects it is gone (#143 round 2, Mal), and the case then fails naming the deadline rather than hanging the suite.
public class CodeMetricsCheckTests
{
	// Far above the step's real run (milliseconds), far below the suite's own 120-second default.
	static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

	[Theory]
	[InlineData("regular", true)]
	[InlineData("symlink", false)]
	[InlineData("symlink to a regular file", false)]
	[InlineData("missing", false)]
	[InlineData("directory", false)]
	[InlineData("fifo", false)]
	[InlineData("over 1 MiB", false)]
	[InlineData("exactly 1 MiB", true)]
	public void Check_TakesOnlyARegularFileUpTo1MiB(string kind, bool taken)
	{
		var step = WorkflowFiles.Step("code-metrics.yml", "check-code-metrics");
		using var folder = new TempFolder();
		var workspace = folder.Folder("workspace");
		var temp = folder.Folder("temp");
		var report = Directory.CreateDirectory(Path.Combine(temp, "code-metrics-report")).FullName;
		var secret = folder.File("environ");
		File.WriteAllText(secret, "ACTIONS_RUNTIME_TOKEN=leaked");
		var file = Path.Combine(report, "CODE_METRICS.md");
		switch (kind)
		{
			case "regular": File.WriteAllText(file, "# Code Metrics\n"); break;
			case "symlink": File.CreateSymbolicLink(file, "/proc/self/environ"); break;
			case "symlink to a regular file": File.CreateSymbolicLink(file, secret); break;
			case "missing": break;
			case "directory": Directory.CreateDirectory(file); break;
			case "fifo":
				Assert.Equal(0, Processes.Run("mkfifo", ["--", file], GitEnvironment.Isolated(folder.Folder("home")), workingDirectory: temp).ExitCode);
				break;
			case "over 1 MiB": File.WriteAllBytes(file, new byte[1048577]); break;
			case "exactly 1 MiB": File.WriteAllBytes(file, new byte[1048576]); break;
			default: Assert.Fail($"no case named {kind}"); break;
		}

		var result = Steps.RunStep(step, new Dictionary<string, string> { ["GITHUB_WORKSPACE"] = workspace, ["RUNNER_TEMP"] = temp },
			workingDirectory: workspace, deadline: Deadline);

		var copy = Path.Combine(temp, "code-metrics", "CODE_METRICS.md");
		if (taken)
		{
			Assert.True(result.ExitCode == 0, result.Stdout + result.Stderr);
			Assert.Null(new FileInfo(copy).LinkTarget);
			Assert.Equal(File.ReadAllBytes(file), File.ReadAllBytes(copy));
		}
		else
		{
			Assert.NotEqual(0, result.ExitCode);
			Assert.Contains("::error::", result.Stdout + result.Stderr, StringComparison.Ordinal);
			Assert.False(Path.Exists(copy) || new FileInfo(copy).LinkTarget is not null, "a copy was made");
		}
	}
}
