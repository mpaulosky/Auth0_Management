namespace Workflows.Tests.Support;

/// <summary>
/// The checkout's .github/scripts/claude_review_steps.cs, built once per test run as claude-review.yml's "Build the base's review steps"
/// builds the base's: the file alone, with the repository's global.json, in a temp folder of its own, with dotnet build -o out. A step
/// runs it from RUNNER_TEMP/claude-review-steps/out/claude_review_steps.dll, so a test links that folder into its RUNNER_TEMP.
/// </summary>
internal static class ReviewStepsBuild
{
	static readonly Lazy<string> Built = new(Build);

	/// <summary>The folder the build step leaves, holding out/claude_review_steps.dll.</summary>
	public static string Folder => Built.Value;

	/// <summary>Links runnerTemp/claude-review-steps to the build, as the build step leaves it in RUNNER_TEMP; returns runnerTemp.</summary>
	public static string Into(string runnerTemp)
	{
		Directory.CreateDirectory(runnerTemp);
		File.CreateSymbolicLink(Path.Combine(runnerTemp, "claude-review-steps"), Folder);
		return runnerTemp;
	}

	static string Build()
	{
		var folder = Directory.CreateTempSubdirectory("workflows-tests-review-steps-").FullName;
		AppDomain.CurrentDomain.ProcessExit += (_, _) =>
		{
			try
			{
				Directory.Delete(folder, recursive: true);
			}
			catch (IOException)
			{
				// The system's temp cleanup takes it.
			}
		};
		File.Copy(Repo.Path(".github", "scripts", "claude_review_steps.cs"), Path.Combine(folder, "claude_review_steps.cs"));
		File.Copy(Repo.Path("global.json"), Path.Combine(folder, "global.json"));
		var env = new Dictionary<string, string>
		{
			["PATH"] = Environment.GetEnvironmentVariable("PATH") ?? "",
			["HOME"] = Environment.GetEnvironmentVariable("HOME") ?? folder,
			["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
			["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1",
			["DOTNET_NOLOGO"] = "1",
			["MSBUILDDISABLENODEREUSE"] = "1",
			["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0",
		};
		foreach (var name in (string[])["DOTNET_ROOT", "NUGET_PACKAGES", "TMPDIR"])
		{
			if (Environment.GetEnvironmentVariable(name) is { Length: > 0 } value)
				env[name] = value;
		}
		var built = Processes.Run("dotnet", ["build", "claude_review_steps.cs", "-o", Path.Combine(folder, "out"), "-p:UseSharedCompilation=false"], env,
			workingDirectory: folder, deadline: TimeSpan.FromMinutes(5));
		if (built.ExitCode != 0)
			throw new InvalidOperationException($"dotnet build claude_review_steps.cs exited {built.ExitCode}:\n{built.Stdout}{built.Stderr}");
		return folder;
	}
}
