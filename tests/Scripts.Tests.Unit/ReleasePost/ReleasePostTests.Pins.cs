using System.Diagnostics;
using System.Text;

namespace Baseline.Tests;

// A release's card and tables against every config pin, not only the term pins (#213). #205's post named the instructions file for Copilot's
// reviews, which the #197 pin forbids everywhere but the files its exemption list names. That list exempts docs/blogs, as a post for a PR that
// touches the tooling names it, but the release also repeats the post's title and excerpt in the docs/index.html card and its title in the
// README.md and docs/index.html release tables, so the next docs PR (#211) failed the pin. check-blog-posts.sh runs only the term pins, which
// is why nothing caught it before the PR. These tests write a release into a copy of this repo's tracked files and run its whole
// config-pins.test.sh there. The path is put together at run time, so this file holds none of it for the pin to find.
public sealed partial class ReleasePostTests
{
	internal static readonly string CopilotInstructions = ".github/copilot" + "-instructions.md";

	// PR 42, whose title and description name the instructions file for Copilot's reviews, as #205's did. It merges after every post this repo
	// holds, so its card is among the newest the landing page shows.
	static FakeGitHub CopilotGitHub()
	{
		FakeGitHub gh = new();
		gh.Pulls[42]["merged_at"] = "2099-01-01T00:00:00Z";
		gh.Pulls[42]["title"] = $"chore(ci): Remove {CopilotInstructions}";
		gh.Pulls[42]["body"] = $"Removes {CopilotInstructions}, which nothing reads now.";
		return gh;
	}

	// bash -c script, with args as $1 and on, run in dir: its exit code and its stdout and stderr together.
	static (int Code, string Output) Bash(string dir, string script, params string[] args)
	{
		var start = new ProcessStartInfo("bash", ["-c", script, "bash", .. args])
		{
			WorkingDirectory = dir,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var run = Process.Start(start)!;
		var error = run.StandardError.ReadToEndAsync();
		var output = run.StandardOutput.ReadToEnd();
		run.WaitForExit();
		return (run.ExitCode, output + error.Result);
	}

	// A git repo under tmp holding this repo's tracked files as its work tree has them, all of them tracked, as a release's checkout of main.
	string CopyOfThisRepo()
	{
		var copy = Path.Join(tmp, "repo");
		Directory.CreateDirectory(copy);
		CopyTrackedFiles(global::Repo.Root, copy, Environment.GetEnvironmentVariable("PATH"));
		var (code, output) = Bash(copy, "git init -q && git add -A");
		Assert.True(code == 0, output);
		return copy;
	}

	// Copies root's tracked files, as its work tree has them, into copy, without tar (#221: GNU tar's --ignore-failed-read broke these tests on
	// macOS, whose BSD tar refuses it). A tracked file missing from the work tree is skipped, as that option did, and so is one that is now a
	// folder (a submodule's path, say), which tar copied and this leaves out; a symlink stays a symlink, and File.Copy keeps an executable's mode. A path git lists more than once (an
	// unmerged one, once per stage) is copied once. A name that isn't UTF-8 fails the copy rather than being dropped. git runs with path as
	// its PATH.
	static void CopyTrackedFiles(string root, string copy, string? path)
	{
		var start = new ProcessStartInfo("git", ["-C", root, "ls-files", "-z"])
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = new UTF8Encoding(false, throwOnInvalidBytes: true),
		};
		if (path is not null)
			start.Environment["PATH"] = path;
		using var git = Process.Start(start)!;
		var error = git.StandardError.ReadToEndAsync();
		var listed = git.StandardOutput.ReadToEnd();
		git.WaitForExit();
		Assert.True(git.ExitCode == 0, error.Result);
		foreach (var name in listed.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
		{
			var from = new FileInfo(Path.Join(root, name));
			var to = Path.Join(copy, name);
			if (from.LinkTarget is { } target)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(to)!);
				File.CreateSymbolicLink(to, target);
			}
			else if (from.Exists)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(to)!);
				File.Copy(from.FullName, to);
			}
		}
	}

	// The whole config-pins.test.sh, run over root after git add -A, as Hook tests runs it over the docs PR.
	static (int Code, string Output) AllPins(string root)
	{
		var (added, error) = Bash(root, "git add -A");
		Assert.True(added == 0, error);
		return Bash(root, "bash .github/ci/tests/config-pins.test.sh");
	}

	// The #197 pin's result line, put together so this file doesn't name the tooling.
	static readonly string CopilotPin = "#197: nothing tracked but the files COPILOT_" + "SYNC_EXEMPT lists names the Copilot review " + "sync tooling";

	[Fact]
	public void Run_APostNamesAPathANonTermPinForbids_ItsCardAndTablesPassEveryPin()
	{
		var root = CopyOfThisRepo();

		Run(root, CopilotGitHub());

		// The card and both tables repeat what the post says, so the pins below read the path in each.
		var index = Read(Path.Join(root, "docs", "index.html"));
		Assert.Contains($"<p class=\"post-excerpt\">Removes {CopilotInstructions}, which nothing reads now.</p>", index);
		Assert.Contains($"<td>chore(ci): Remove {CopilotInstructions}</td>", index);
		Assert.Contains($"| chore(ci): Remove {CopilotInstructions} |", Read(Path.Join(root, "README.md")));
		var (code, output) = AllPins(root);
		Assert.True(code == 0, output);
		Assert.Contains($"ok   - {CopilotPin}\n", output);
	}

	// Only what the release writes is read without the pin: the same path, written by hand in docs/index.html outside its blocks, still fails.
	[Fact]
	public void Run_APostNamesAPathANonTermPinForbids_AHandWrittenLineOutsideTheBlocksStillFails()
	{
		var root = CopyOfThisRepo();
		Run(root, CopilotGitHub());
		var index = Path.Join(root, "docs", "index.html");
		File.WriteAllText(index, Read(index).Replace("    </main>", $"      <p>See {CopilotInstructions}.</p>\n    </main>", StringComparison.Ordinal));

		var (code, output) = AllPins(root);

		Assert.Equal(1, code);
		Assert.Contains($"FAIL - {CopilotPin}\n", output);
		Assert.Contains("matched in: docs/index.html\n", output);
	}
}
