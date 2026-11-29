using System.Reflection;

namespace Scripts.Tests.Integration;

// The repository's root (the project's RepoRoot metadata), for the scripts, their parity cases and the fake gh.
static class Repo
{
	public static readonly string Root = typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RepoRoot").Value!;

	public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

	// This project's folder, where FakeGh/ lives.
	public static string Project(params string[] parts) => Path(["tests", "Scripts.Tests.Integration", .. parts]);

	// The parity cases, .github/scripts/parity/<script>/<case>/. They live beside the scripts, not under tests/: their trees hold
	// fixture .csproj and Directory.Packages.props files, some malformed on purpose, which discover_tests.cs (it reads every .csproj
	// under tests/) and check_central_pins.cs (it walks the repo, skipping dot folders) would read as the repo's own.
	public static string Cases(params string[] parts) => Path([".github", "scripts", "parity", .. parts]);
}
