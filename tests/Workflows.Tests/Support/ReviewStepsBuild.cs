namespace Workflows.Tests.Support;

/// <summary>
/// A script in the checkout's .github/scripts, built once per test run as claude-review.yml's review job builds the base's: the file
/// alone, with the repository's global.json, in a temp folder of its own, with dotnet build -o out. A step runs it from
/// RUNNER_TEMP/&lt;link&gt;/out/&lt;script&gt;.dll, so a test links that folder into its RUNNER_TEMP.
/// </summary>
internal sealed class ScriptBuild(string script, string link)
{
	readonly Lazy<string> built = new(() => Build(script));

	/// <summary>The script's file name, such as claude_review_steps.cs.</summary>
	public string Script { get; } = script;

	/// <summary>The folder under RUNNER_TEMP the review job builds it in.</summary>
	public string Link { get; } = link;

	/// <summary>The folder the build step leaves, holding out/&lt;script&gt;.dll.</summary>
	public string Folder => built.Value;

	/// <summary>The built dll.</summary>
	public string Dll => Path.Combine(Folder, "out", Path.ChangeExtension(Script, ".dll"));

	/// <summary>Links runnerTemp/&lt;link&gt; to the build, as the build step leaves it in RUNNER_TEMP; returns runnerTemp.</summary>
	public string Into(string runnerTemp)
	{
		Directory.CreateDirectory(runnerTemp);
		File.CreateSymbolicLink(Path.Combine(runnerTemp, Link), Folder);
		return runnerTemp;
	}

	static string Build(string script)
	{
		var folder = Directory.CreateTempSubdirectory($"workflows-tests-{Path.GetFileNameWithoutExtension(script).Replace('_', '-')}-").FullName;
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
		File.Copy(Repo.Path(".github", "scripts", script), Path.Combine(folder, script));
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
		var done = Processes.Run("dotnet", ["build", script, "-o", Path.Combine(folder, "out"), "-p:UseSharedCompilation=false"], env,
			workingDirectory: folder, deadline: TimeSpan.FromMinutes(5));
		if (done.ExitCode != 0)
			throw new InvalidOperationException($"dotnet build {script} exited {done.ExitCode}:\n{done.Stdout}{done.Stderr}");
		return folder;
	}
}

/// <summary>
/// The checkout's claude_review_steps.cs, built as "Build the base's review steps" builds the base's, in RUNNER_TEMP/claude-review-steps.
/// </summary>
internal static class ReviewStepsBuild
{
	public static readonly ScriptBuild Build = new("claude_review_steps.cs", "claude-review-steps");

	/// <summary>The folder the build step leaves, holding out/claude_review_steps.dll.</summary>
	public static string Folder => Build.Folder;

	/// <summary>Links runnerTemp/claude-review-steps to the build, as the build step leaves it in RUNNER_TEMP; returns runnerTemp.</summary>
	public static string Into(string runnerTemp) => Build.Into(runnerTemp);
}

/// <summary>
/// The checkout's post_claude_review.cs, built as "Build the base's post script" builds the base's, in RUNNER_TEMP/claude-review-post,
/// for the answer check (#7 part D).
/// </summary>
internal static class PostScriptBuild
{
	public static readonly ScriptBuild Build = new("post_claude_review.cs", "claude-review-post");
}
