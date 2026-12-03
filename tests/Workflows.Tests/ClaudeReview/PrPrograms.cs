using Workflows.Tests.Support;

namespace Workflows.Tests.ClaudeReview;

/// <summary>
/// A pull request's own copy of a program a ported step starts (git, gh), for the tests that hold every Script.Start caller to the
/// absolute PATH folders (#250). The step runs from the PR's checkout, and .NET's own lookup of a bare name tries the current folder
/// before PATH, so a caller that goes back to a bare name, or a Script.Start that retries one, runs the PR's copy: with GH_TOKEN, for gh.
/// </summary>
internal static class PrPrograms
{
	/// <summary>Each relative form of a PATH folder: empty (the current folder), ".", and a name, each a folder of the checkout.</summary>
	public static readonly string[] RelativeFolders = ["", ".", "relative"];

	const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

	/// <summary>
	/// Puts the PR's name at the checkout's top and in its folder "relative": each appends its arguments to marker, then runs real, so a
	/// run that starts it still works and leaves the marker behind.
	/// </summary>
	public static void Plant(string checkout, string name, string real, string marker)
	{
		foreach (var folder in (string[])["", "relative"])
		{
			var program = Path.Combine(Directory.CreateDirectory(Path.Combine(checkout, folder)).FullName, name);
			File.WriteAllText(program, $"#!/bin/sh\nprintf '%s\\n' \"$*\" >> '{marker}'\nexec '{real}' \"$@\"\n");
			File.SetUnixFileMode(program, Executable);
		}
	}

	/// <summary>An absolute folder whose name can't start: a script with no execute bits (EACCES), which every start passes over.</summary>
	public static string CantStart(string folder, string name)
	{
		Directory.CreateDirectory(folder);
		var program = Path.Combine(folder, name);
		File.WriteAllText(program, "#!/bin/sh\nexit 0\n");
		File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite);
		return folder;
	}

	/// <summary>An absolute folder of links to the tools a step needs (and its fakes: bash, jq), so a PATH can hold no git or gh at all.</summary>
	public static string Tools(string folder, params string[] tools)
	{
		Directory.CreateDirectory(folder);
		foreach (var tool in tools)
			File.CreateSymbolicLink(Path.Combine(folder, tool), RequiredTools.Require(tool));
		return folder;
	}
}
