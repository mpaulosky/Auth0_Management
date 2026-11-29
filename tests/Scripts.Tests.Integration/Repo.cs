using System.Reflection;

namespace Scripts.Tests.Integration;

// The repository's root (the project's RepoRoot metadata), for the scripts, the cases and the fake gh.
static class Repo
{
	public static readonly string Root = typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RepoRoot").Value!;

	public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

	// This project's folder, where Cases/ and FakeGh/ live.
	public static string Project(params string[] parts) => Path(["tests", "Scripts.Tests.Integration", .. parts]);
}
