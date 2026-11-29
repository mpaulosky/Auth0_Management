using System.Reflection;

// The repository's root (the project's RepoRoot metadata), for the files a test reads beside the scripts.
static class Repo
{
	public static readonly string Root = typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RepoRoot").Value!;

	public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

	// The repo's workflow of that name, under .github/workflows/.
	public static string Workflow(string name) => File.ReadAllText(Path(".github", "workflows", name));
}
