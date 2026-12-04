namespace Workflows.Tests.Support;

/// <summary>The tools the tests run. A missing one fails the test; it's never skipped.</summary>
internal static class RequiredTools
{
	static readonly Dictionary<string, string> HowToInstall = new(StringComparer.Ordinal)
	{
		["bash"] = "Install bash: apt-get install bash, or brew install bash.",
		["git"] = "Install git: apt-get install git, or brew install git.",
		["install"] = "Install coreutils, which has install: apt-get install coreutils (macOS has its own in /usr/bin).",
		["jq"] = "Install jq: apt-get install jq, or brew install jq.",
		["markdownlint-cli2"] = "Run pnpm install at the repo root, which puts the version package.json pins in node_modules/.bin.",
		["openssl"] = "Install OpenSSL: apt-get install openssl, or brew install openssl.",
		["perl"] = "Install Perl: apt-get install perl, or brew install perl.",
		["python3"] = "Install Python 3: apt-get install python3, or brew install python.",
		["shellcheck"] = "Install shellcheck v0.11.0, the version CI runs: apt-get install shellcheck, or brew install shellcheck.",
		["yamllint"] = "Install yamllint: pipx install yamllint, apt-get install yamllint, or brew install yamllint.",
		["shfmt"] = "Install shfmt: apt-get install shfmt, brew install shfmt, or go install mvdan.cc/sh/v3/cmd/shfmt@latest.",
	};

	const UnixFileMode AnyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

	/// <summary>
	/// The full path of tool on path (this process's PATH when null): the first file of that name with an execute bit set, as the
	/// shell finds it, so a file that can't be run doesn't shadow the tool behind it. Fails the test, naming the tool and how to install it,
	/// when it isn't there.
	/// </summary>
	public static string Require(string tool, string? path = null)
	{
		foreach (var folder in (path ?? Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator))
		{
			if (folder.Length == 0)
				continue;
			var candidate = System.IO.Path.Combine(folder, tool);
			if (File.Exists(candidate) && (File.GetUnixFileMode(candidate) & AnyExecute) != 0)
				return System.IO.Path.GetFullPath(candidate);
		}
		var hint = HowToInstall.GetValueOrDefault(tool, $"Install {tool} and put it on PATH.");
		Assert.Fail($"{tool} is required and isn't on PATH. {hint}");
		return "";
	}
}
