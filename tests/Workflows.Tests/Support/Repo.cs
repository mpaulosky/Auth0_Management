using System.Reflection;

namespace Workflows.Tests.Support;

/// <summary>The repository's root (the project's RepoRoot metadata), for the files a test reads.</summary>
internal static class Repo
{
	public static readonly string Root = typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RepoRoot").Value!;

	public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

	/// <summary>The folder that holds the repo's workflows.</summary>
	public static string Workflows => Path(".github", "workflows");
}
