using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Workflows.Tests.Support;

using static Workflows.Tests.ClaudeReview.DiffStep;

namespace Workflows.Tests.ClaudeReview;

// The diff step's parity suite (#7 part C1): small, made-up inputs that between them take every branch of claude-review.yml's "Write
// the PR's diff" heredoc, each run recorded from the unchanged Python (Recorded/diff/), so the C# port (part C2) is held to it byte
// for byte, and still is once part E removes the Python. SplitDiffTests and SplitDiffTimingTests keep their own assertions and aren't
// recorded: recording all 123 of their runs took 28 PR pieces (Mal's ruling on #7, 2026-12-01).
//
// Most runs use Small, the step with its limits a few hundred bytes wide, so every part of a run stays under StepRecordings.MaxKept and
// reads as text. The runs under "At the real limits" keep the step's own limits, and take each comparison with MAX_PIECE_BYTES,
// MAX_CONTEXT_BYTES or MAX_TOTAL_BYTES both exactly on it and a byte over, in UTF-8 text where the step counts bytes, so a limit or a
// comparison that moves by one, or a count of characters for bytes, changes the run; Small does the same for the other comparisons. Their
// parts over 4 KiB are kept as their SHA-256 and length alone. MAX_CONTEXT_USERS is never lowered, and USERS_TIMEOUT only for the run
// where the grep hangs. pr.diff, which the step's own git diff writes and its pieces show whole, is kept
// as its SHA-256 and length in every run.
//
// Every statement and both ways of every if and loop run, but one: the except that catches a failure finding the files around the
// change, which no git output reaches (each call it guards that can fail on its input has a catch or a check of its own). Part C2's
// Edge_GitGoingAwayPartway_WarnsAndLeavesOutWhatItCantRead reaches it, with a git that stops starting partway through the step.
//
// The asserts beside each recording check that the input takes the branch it's there for; the recording pins everything else.
public partial class DiffParityTests
{
	static string Lines(int count, Func<int, string> line) => string.Concat(Enumerable.Range(0, count).Select(line));

	static byte[] Raw(string latin1) => Encoding.Latin1.GetBytes(latin1);

	static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

	static byte[] Concat(params byte[][] parts) => [.. parts.SelectMany(part => part)];

	/// <summary>
	/// The step with its limits a few hundred bytes wide: LONG_LINE (a quarter of MAX_PIECE_BYTES) is 150. MAX_BATCHES stays, as the
	/// Review steps read an output set for each of its batches.
	/// </summary>
	static readonly WorkflowStep Small = new (string Name, int Value)[]
	{
		("MAX_PIECE_BYTES", 600), ("MAX_PIECE_LINES", 20), ("MAX_READ_PIECES", 2), ("MAX_READ_BYTES", 1000),
		("MAX_CONTEXT_PIECES", 2), ("MAX_CONTEXT_BYTES", 1200), ("MAX_TOTAL_BYTES", 2000), ("MAX_CHANGED_FILE_BYTES", 900),
	}
		.Aggregate(Step, (step, limit) => WithConstant(limit.Name, limit.Value, step));

	/// <summary>A recorded run of the step for repo's base...head.</summary>
	static DiffSplit Run(DiffRepo repo, string head, WorkflowStep? step = null, IReadOnlyDictionary<string, string>? extra = null) =>
		repo.Split(repo.Base, head, extra, step, recorded: true);

	static Dictionary<string, string> KindsOf(DiffSplit split) =>
		FilesOf(split.Folder).ToDictionary(file => file.Key, file => file.Value.Kind, StringComparer.Ordinal);

	static string IndexText(DiffSplit split) => File.ReadAllText(Path.Combine(split.Folder, "INDEX"), Encoding.UTF8);

	static string ContextText(DiffSplit split) => string.Concat(ContextOf(split).Values);

	static int Size(DiffSplit split, string name) => (int)new FileInfo(Path.Combine(split.Folder, name)).Length;

	/// <summary>(the context's bytes, the files left out of it, the biggest batch's bytes), from the step's log.</summary>
	static (int Context, int LeftOut, int Biggest) ContextLog(DiffSplit split)
	{
		var found = Regex.Match(split.Log, @"Wrote \d+ context piece\(s\) of whole files \((\d+) bytes\); left out (\d+) file\(s\)");
		var biggest = Regex.Match(split.Log, @"\(at most (\d+) bytes in one\)");
		Assert.True(found.Success && biggest.Success, split.Log);
		return (int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(found.Groups[2].Value, CultureInfo.InvariantCulture),
			int.Parse(biggest.Groups[1].Value, CultureInfo.InvariantCulture));
	}

	// Whether this process can still read file: a probe, since what a mode denies depends on who runs the tests, not on a user name.
	static bool Readable(string file)
	{
		try
		{
			using var _ = File.OpenRead(file);
			return true;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}
	}

	static void Executable(DiffRepo repo, string path) =>
		File.SetUnixFileMode(Path.Combine(repo.Path, path), File.GetUnixFileMode(Path.Combine(repo.Path, path)) | UnixFileMode.UserExecute);

	/// <summary>Points path at a gitlink to a commit of digit, staged alone, and commits it.</summary>
	static string Gitlink(DiffRepo repo, string path, char digit)
	{
		repo.Git("update-index", "--add", "--cacheinfo", $"160000,{new string(digit, 40)},{path}");
		repo.Git("commit", "-q", "-m", "gitlink");
		return repo.Head;
	}

	static string Pointer(char oid) => $"version https://git-lfs.github.com/spec/v1\noid sha256:{new string(oid, 64)}\nsize 42\n";

	// ── Kinds, and the test-path regex ──

	[Fact]
	public void Parity_TheTestPathRegex_EachAlternativeAndANearMiss()
	{
		// TEST is (^|/)(tests?|__tests__|spec)/ | (^|/)test_[^/]*$ | [._-](test|spec)\.[^/]+$ | tests?\.cs$, on the lowered path.
		var kinds = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			// (^|/)(tests?|__tests__|spec)/
			["tests/a.py"] = "test",
			["test/b.py"] = "test",
			["__tests__/c.js"] = "test",
			["spec/d.rb"] = "test",
			["src/tests/e.py"] = "test",
			["src/__tests__/f.js"] = "test",
			["src/spec/g.rb"] = "test",
			["Tests/Upper.py"] = "test",
			["latest/a.py"] = "source",
			["mytests/b.py"] = "source",
			["specs/c.rb"] = "source",
			["__tests/d.js"] = "source",
			["x__tests__/e.js"] = "source",
			["respec/f.rb"] = "source",
			// (^|/)test_[^/]*$
			["test_g.py"] = "test",
			["src/test_h.py"] = "test",
			["test_dir/i.py"] = "source",
			["mytest_j.py"] = "source",
			["contest_k.py"] = "source",
			// [._-](test|spec)\.[^/]+$
			["l.test.js"] = "test",
			["m_spec.rb"] = "test",
			["n-test.ts"] = "test",
			["o.spec.ts"] = "test",
			["src/p.test.tsx"] = "test",
			["q-spec.js"] = "test",
			["r_test.go"] = "test",
			["s.test"] = "source",
			["gtest.js"] = "source",
			["u.test/v.py"] = "source",
			["u.test.d/v.py"] = "source",
			["w.testx.js"] = "source",
			["xspec.js"] = "source",
			["y+test.js"] = "source",
			// tests?\.cs$
			["NTests.cs"] = "test",
			["OTest.cs"] = "test",
			["src/PTests.cs"] = "test",
			["QTest.csx"] = "source",
			["RTests.cs.bak"] = "source",
			["STest.c"] = "source",
			// Which kind wins: workflow, then test, then docs, then script.
			[".github/workflows/test_wf.yml"] = "workflow",
			["tests/action.yml"] = "workflow",
			["tests/notes.md"] = "test",
			[".github/tests/run.sh"] = "test",
			["spec/readme.txt"] = "test",
			["docs/build.sh"] = "docs",
		};
		using var repo = new DiffRepo();
		var head = repo.Commit(kinds.Keys.ToDictionary(path => path, path => (object?)$"x = '{path}'\n"));

		var split = Run(repo, head);

		Assert.Equal(kinds.OrderBy(pair => pair.Key, StringComparer.Ordinal), KindsOf(split).OrderBy(pair => pair.Key, StringComparer.Ordinal));
	}

	[Fact]
	public void Parity_TheWorkflowDocsAndScriptKinds_EachAlternativeAndANearMiss()
	{
		var kinds = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			// WORKFLOW: ^\.github/(workflows|actions)/ | (^|/)action\.ya?ml$
			[".github/workflows/a.yml"] = "workflow",
			[".github/actions/b/run.sh"] = "workflow",
			["x/action.yml"] = "workflow",
			["action.yaml"] = "workflow",
			["x/myaction.yml"] = "source",
			["x/.github/workflows/a.yml"] = "source",
			[".github/workflowsx/a.yml"] = "script",
			["action.yml.bak"] = "source",
			// DOCS: (^|/)docs?/ | \.(md|mdx|markdown|rst|txt|adoc)$ | (^|/)(license|notice|changelog)[^/]*$
			["docs/a.py"] = "docs",
			["doc/b.py"] = "docs",
			["x/docs/c.py"] = "docs",
			["c.md"] = "docs",
			["d.mdx"] = "docs",
			["e.markdown"] = "docs",
			["f.rst"] = "docs",
			["g.txt"] = "docs",
			["h.adoc"] = "docs",
			["LICENSE"] = "docs",
			["notice.py"] = "docs",
			["CHANGELOG"] = "docs",
			["x/license-mit"] = "docs",
			["mydocs/a.py"] = "source",
			["docsx/b.py"] = "source",
			["e.mdx.py"] = "source",
			["licenses/x.py"] = "source",
			["unlicense.py"] = "source",
			["f.md5"] = "source",
			// SCRIPT: ^\.github/ | (^|/)\.?(git)?hooks/ | (^|/)\.husky/ | \.(sh|bash|ps1|psm1)$ | (^|/)(makefile|dockerfile)$
			[".github/x.json"] = "script",
			["hooks/pre"] = "script",
			[".githooks/a"] = "script",
			["githooks/b"] = "script",
			[".hooks/c"] = "script",
			["x/.husky/d"] = "script",
			["e.sh"] = "script",
			["f.bash"] = "script",
			["g.ps1"] = "script",
			["h.psm1"] = "script",
			["Makefile"] = "script",
			["x/Dockerfile"] = "script",
			["myhooks/a"] = "source",
			["x.github/b"] = "source",
			["husky/c"] = "source",
			["e.shx"] = "source",
			["makefile.am"] = "source",
			["Dockerfile.dev"] = "source",
			["mymakefile"] = "source",
		};
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["tests/old_test.py"] = "old\n", ["docs/gone.md"] = "gone\n" });
		var files = kinds.Keys.ToDictionary(path => path, path => (object?)$"x = '{path}'\n");
		files["tests/old_test.py"] = null;
		files["docs/gone.md"] = null;
		var head = repo.Commit(files);

		var split = Run(repo, head);

		kinds["tests/old_test.py"] = kinds["docs/gone.md"] = "deleted";
		Assert.Equal(kinds.OrderBy(pair => pair.Key, StringComparer.Ordinal), KindsOf(split).OrderBy(pair => pair.Key, StringComparer.Ordinal));
	}

	// ── Copilot's exclusions, and the files that hold the merge ──

	[Fact]
	public void Parity_CopilotsExclusions_EachNameAndGlobShapeAndTheIncludedOnes()
	{
		string[] excluded = [
			"deps/yarn.lock", "GPR", "a.svg", "x/y.log", "dist/a.js", "a/dist/b/c.js", "node_modules/m/i.js", "w/a.min.js", "b.d.ts",
			"coverage/x.json", "out/o.txt", "vendor/v.go", "src/generated/g.cs", "t/generated-sources/A.java", "bin/x.py", "x/go.sum",
			"n.ipynb.raw.html", "w/app.bundle.js", "s.js.map", "deps/\u00e9.log", "z.lock", "src/App/bin/Release/x.json",
		];
		string[] reviewed = [
			"deps/yarn.lock.bak", "gpr", "w/amin.js", "w/a.min.jsx", "distx/a.js", "my-dist/a.js", "bin/x.rs", "a/bin/b/c.rs",
			"hybris/bin/custom/x.py", "a.log.txt", "a.ts", "a.d.tsx", "go.summary", "binx/a.py",
		];
		using var repo = new DiffRepo();
		var head = repo.Commit(excluded.Concat(reviewed).ToDictionary(path => path, path => (object?)$"x = '{path}'\n"));

		var split = Run(repo, head);

		Assert.Equal(excluded.Select(path => path == "deps/\u00e9.log" ? "\"deps/\\303\\251.log\"" : path).Order(StringComparer.Ordinal),
			ExcludedOf(split.Folder).Order(StringComparer.Ordinal));
		Assert.Equal(reviewed.Order(StringComparer.Ordinal), FilesOf(split.Folder).Keys.Order(StringComparer.Ordinal));
	}

	[Fact]
	public void Parity_EveryChangedFileExcluded_LeavesNothingToRead()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["yarn.lock"] = "lock\n", ["logs/a.log"] = "log\n" });

		var split = Run(repo, head);

		Assert.Equal("(none: every changed file is one Copilot code review excludes)", split.Pieces);
		Assert.Equal(2, split.Held);
	}

	[Fact]
	public void Parity_DeletedFiles_HoldOnlyWhenExcludedCodeOrUnderDotGithub()
	{
		string[] files = [
			"logs/a.log", "x/b.map", "img/c.svg", ".github/d.log", "deps/yarn.lock", "coverage/lcov.info", "coverage/sub/cobertura-x.xml",
			"coverage/r.lcov", "coverage/coverage-final.json", "coverage/other.json", "src/e.py", "dist/f.js", "coverage/cobertura-a/b.xml",
		];
		using var repo = new DiffRepo();
		var old = files.ToDictionary(path => path, path => (object?)$"x = '{path}'\n");
		// A deleted binary holds nothing either.
		old["src/old.dat"] = Raw("\0\u0001");
		repo.Base = repo.Commit(old);
		var head = repo.Commit(old.Keys.ToDictionary(path => path, _ => (object?)null));

		var split = Run(repo, head);

		Assert.Equal(new Dictionary<string, string>
		{
			[".github/d.log"] = "excluded",
			["deps/yarn.lock"] = "excluded",
			["coverage/other.json"] = "excluded",
			["dist/f.js"] = "excluded",
			["coverage/cobertura-a/b.xml"] = "excluded",
		}.OrderBy(pair => pair.Key, StringComparer.Ordinal), HeldOf(split.Folder).OrderBy(pair => pair.Key, StringComparer.Ordinal));
	}

	[Fact]
	public void Parity_BinariesMediaAndLfsPointers()
	{
		var oid = new string('d', 64);
		var files = new Dictionary<string, object?>(StringComparer.Ordinal)
		{
			// Binaries: media holds nothing, anything else holds.
			["a.png"] = Raw("\0\u0001png"),
			["c.PNG"] = Raw("\0\u0001png"),
			["b.dat"] = Raw("\0\u0001dat"),
			["noext"] = Raw("\0\u0001"),
			["d.png.bin"] = Raw("\0\u0001bin"),
			// Pointers git-lfs reads.
			["e.bin"] = Pointer('a'),
			["f.txt"] = "version https://hawser.github.com/spec/v1\nsize 3\n",
			["g"] = "version http://git-media.io/v/2\nsize 3\n",
			["i.dat"] = "\n\n" + Pointer('c'),
			["l"] = Pointer('e').Replace("\n", "\r\n", StringComparison.Ordinal),
			["m"] = $"\u00a0oid sha256:{oid}\n size 3\n",
			["o"] = $"version https://git-lfs.github.com/spec/v1\next-0-foo sha256:{oid}\noid sha256:{new string('f', 64)}\nsize 1\n",
			["q"] = $"version https://example.com/spec/v1\noid sha256:{oid}\nsize 1\n",
			["s"] = "version https://git-lfs.github.com/spec/v1.extra\nsize 1\n",
			["sb"] = "version https://git-lfs.github.com/spec/v2\nsize 1\n",
			["u"] = $"\u001coid sha256:{oid}\n\u2003size 4\u3000\n",
			["w"] = $"oid sha256:{oid}xyz\n",
			["aA9"] = $"oid sha256:{string.Concat(Enumerable.Repeat("aA9", 22))[..64]}\n",
			["oe"] = $"version https://git-lfs.github.com/spec/v1\next-0-caf\u00e9 sha256:{oid}\noid sha256:{oid}\nsize 1\n",
			// Text that isn't a pointer.
			["h.md"] = "A pointer looks like this:\n" + Pointer('b'),
			["j"] = "size 1\nversion https://git-lfs.github.com/spec/v1\n",
			["k"] = $"version https://git-lfs.github.com/spec/v1\noid sha256:{oid}\nsize x\n",
			["n.png"] = Pointer('g'),
			["p"] = $"oid sha256:{oid[..63]}\nsize 1\n",
			["r"] = "version https://example.com/spec/v1\nsize 1\n",
			["pa"] = $"version https://git-lfs.github.com/spec/v1 extra\noid sha256:{oid}\nsize 1\n",
			["t"] = "",
			["v"] = "\n\n",
			["x"] = $"oid sha256:{oid[..30]}-{oid[..33]}\n",
			["y"] = Concat(Raw("\u00ff"), Utf8($"oid sha256:{oid}\n")),
			["z"] = $"OID sha256:{oid}\n",
			// U+001F, which \S doesn't match in Python, and a combining accent, which \w doesn't.
			["ua"] = $"version https://git-lfs.github.com/spec/v1\u001fx\noid sha256:{oid}\nsize 1\n",
			["oc"] = $"version https://git-lfs.github.com/spec/v1\next-0-cafe\u0301 sha256:{oid}\noid sha256:{oid}\nsize 1\n",
		};
		using var repo = new DiffRepo();
		var head = repo.Commit(files);

		var split = Run(repo, head);

		Assert.Equal(new Dictionary<string, string>
		{
			["b.dat"] = "binary",
			["noext"] = "binary",
			["d.png.bin"] = "binary",
			["e.bin"] = "lfs",
			["f.txt"] = "lfs",
			["g"] = "lfs",
			["i.dat"] = "lfs",
			["l"] = "lfs",
			["m"] = "lfs",
			["o"] = "lfs",
			["q"] = "lfs",
			["s"] = "lfs",
			["sb"] = "lfs",
			["u"] = "lfs",
			["w"] = "lfs",
			["aA9"] = "lfs",
			["oe"] = "lfs",
		}.OrderBy(pair => pair.Key, StringComparer.Ordinal), HeldOf(split.Folder).OrderBy(pair => pair.Key, StringComparer.Ordinal));
	}

	[Fact]
	public void Parity_AModifiedPointerAndADeletedOne()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["tools/Tool.dll"] = Pointer('a'), ["tools/Old.dll"] = Pointer('b'), ["tools/Doc.dll"] = "\n" + Pointer('c') });
		var head = repo.Commit(new() { ["tools/Tool.dll"] = Pointer('c'), ["tools/Old.dll"] = null, ["tools/Doc.dll"] = "x\n" + Pointer('c') });

		var split = Run(repo, head);

		Assert.Equal(new Dictionary<string, string> { ["tools/Tool.dll"] = "lfs" }, HeldOf(split.Folder));
	}

	[Fact]
	public void Parity_SubmodulesAndSymlinks()
	{
		using var repo = new DiffRepo();
		repo.Commit(new() { ["target.py"] = "t\n", ["swap.py"] = "s\n", ["old_name.py"] = "renamed = 1\n" });
		repo.Link("link_old.py", "target.py");
		repo.Link("unlink.py", "target.py");
		repo.Link("lnk", "a");
		repo.Commit(new());
		repo.Base = Gitlink(repo, "libs/old", '1');
		// The head: new links, one at an excluded path, a link's new target, a file that becomes a link, and the old ones gone.
		repo.Link("link.py", "target.py");
		repo.Link("deps/x.map", "a");
		File.Delete(Path.Combine(repo.Path, "lnk"));
		repo.Link("lnk", "b");
		File.Delete(Path.Combine(repo.Path, "swap.py"));
		repo.Link("swap.py", "target.py");
		File.Delete(Path.Combine(repo.Path, "link_old.py"));
		// A link that becomes a file (a type change, not an add), and a file moved whole (an add, as git doesn't follow renames here).
		File.Delete(Path.Combine(repo.Path, "unlink.py"));
		File.WriteAllText(Path.Combine(repo.Path, "unlink.py"), "u = 1\n");
		File.Move(Path.Combine(repo.Path, "old_name.py"), Path.Combine(repo.Path, "new_name.py"));
		repo.Git("add", "--", "link.py", "deps/x.map", "lnk", "swap.py", "link_old.py", "unlink.py", "old_name.py", "new_name.py");
		repo.Git("update-index", "--force-remove", "libs/old");
		var head = Gitlink(repo, "libs/new", '2');

		var split = Run(repo, head);

		Assert.Equal(new Dictionary<string, string>
		{
			["deps/x.map"] = "symlink",
			["libs/new"] = "submodule",
			["link.py"] = "symlink",
			["lnk"] = "symlink",
			["swap.py"] = "symlink",
		}.OrderBy(pair => pair.Key, StringComparer.Ordinal), HeldOf(split.Folder).OrderBy(pair => pair.Key, StringComparer.Ordinal));
		Assert.Equal(["new_name.py (changed in this PR)"], Headers(split));

		// A bump: only its index line names the mode.
		repo.Base = head;
		var bumped = Gitlink(repo, "libs/new", '3');
		Assert.Equal(new Dictionary<string, string> { ["libs/new"] = "submodule" }, HeldOf(Run(repo, bumped).Folder));

		// A submodule at an excluded path holds as a submodule.
		repo.Base = bumped;
		Assert.Equal(new Dictionary<string, string> { ["dist/sub"] = "submodule" }, HeldOf(Run(repo, Gitlink(repo, "dist/sub", '4')).Folder));
	}

	// ── Paths ──

	[Fact]
	public void Parity_PathsGitQuotesOrEndsWithATab()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["old space.py"] = "gone\n", ["x b/y.sh"] = "echo y\n", ["plain.sh"] = "echo p\n" });
		Executable(repo, "x b/y.sh");
		Executable(repo, "plain.sh");
		repo.Bash("printf 'x = 1\\n' > \"$(printf 'bad\\377.py')\"");
		var head = repo.Commit(new()
		{
			["old space.py"] = null,
			["with space.py"] = "a = 1\n",
			["tab\there.py"] = "# uses lib/s.py\n",
			["\u00e9.py"] = "e = 1\n",
			["quote\"d.py"] = "q = 1\n",
			["back\\slash.py"] = "b = 1\n",
			["nl\nname.py"] = "n = 1\n",
			["ctl\u0001.py"] = "c = 1\n",
			["bin\tary.dat"] = Raw("\0\u0001"),
			["p b/q.bin"] = Raw("\0\u0002"),
			["lib/s.py"] = "s = 1\n",
		});

		var split = Run(repo, head);

		var files = KindsOf(split);
		Assert.Equal("deleted", files["old space.py"]);
		Assert.Equal("script", files["x b/y.sh"]);
		Assert.Equal("source", files["\"bad\\377.py\""]);
		Assert.Equal("source", files["\"nl\\nname.py\""]);
		Assert.Equal(new Dictionary<string, string> { ["\"bin\\tary.dat\""] = "binary", ["p b/q.bin"] = "binary" }, HeldOf(split.Folder));
	}

	[Fact]
	public void Parity_ContextPaths_AreEscapedAsPythonPrintsThem()
	{
		// Context paths come raw from git (core.quotePath=false), so each character Python won't print is written as repr writes it:
		// a control, a separator, a format character, a private use one and an unassigned one; NBSP, U+3000 and an emoji print.
		string[] names = [
			"u\u0085.py", "ls\u2028.py", "ps\u2029.py", "shy\u00ad.py", "pua\ue000.py", "nbsp\u00a0.py", "emoji\U0001F600.py",
			"zw\u200b.py", "rtl\u202e.py", "ideo\u3000.py", "del\u007f.py", "un\u0378.py", "tag\U000E0001.py", "max\U0010FFFF.py",
			"surr\U0001D11E.py", "tab\there.py",
			// Before emoji\U0001F600.py in UTF-8 (and code point) order, after it in UTF-16's; a log name that ends in a newline, which *.log
			// doesn't match.
			"emoji\uff5e.py", "nl.log\n",
		];
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["lib/s.py"] = "s = 1\n" });
		var head = repo.Commit(names.ToDictionary(name => name, name => (object?)"# uses lib/s.py\n"));

		var split = Run(repo, head);

		Assert.Contains("==> tab\\there.py (changed in this PR) <==", ContextText(split), StringComparison.Ordinal);
		Assert.Contains("==> u\\x85.py (changed in this PR) <==", ContextText(split), StringComparison.Ordinal);
		Assert.Contains("==> nl.log\\n (changed in this PR) <==", ContextText(split), StringComparison.Ordinal);
		Assert.True(ContextText(split).IndexOf("emoji\uff5e.py", StringComparison.Ordinal) < ContextText(split).IndexOf("emoji\U0001F600.py", StringComparison.Ordinal));
	}

	[Fact]
	public void Parity_AModeOnlyChange_IsNamedFromItsDiffGitLine()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["x b/y.sh"] = "echo y\n", ["plain.sh"] = "echo p\n", ["\u00e9 b/\u00e9.sh"] = "echo e\n" });
		foreach (var path in (string[])["x b/y.sh", "plain.sh", "\u00e9 b/\u00e9.sh"])
			Executable(repo, path);
		var head = repo.Commit(new());

		var split = Run(repo, head);

		Assert.Equal(["\"\\303\\251 b/\\303\\251.sh\"", "plain.sh", "x b/y.sh"], KindsOf(split).Keys.Order(StringComparer.Ordinal));
	}

	// ── Lines, parts and pieces ──

	[Fact]
	public void Parity_LongLines_AreCutAtCharacterStarts()
	{
		var removed = Utf8("keep\n" + new string('r', 300) + "\n");
		var added = Concat(
			Utf8("keep\n" + new string('a', 400) + "\n" + string.Concat(Enumerable.Repeat("\u00e9", 200)) + "\n"),
			// U+00FF, C3 BF: the cut falls on its last byte, the highest a continuation byte can be.
			Utf8(string.Concat(Enumerable.Repeat("\u00ff", 100)) + "\n"),
			Utf8(string.Concat(Enumerable.Repeat("\U0001F600", 100)) + "\n" + "\u20ac" + string.Concat(Enumerable.Repeat("\u20ac", 120)) + "\n"),
			[.. Enumerable.Repeat((byte)0x80, 300)], Utf8("\n" + new string('b', 149) + "\n" + new string('c', 148) + "\n"),
			Utf8(new string('d', 200)));
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["src/long.py"] = removed });
		var head = repo.Commit(new() { ["src/long.py"] = added });

		var split = Run(repo, head, Small);

		Assert.Contains("\\~ ", string.Concat(Index(split.Folder).Keys.Select(name => DiffStep.Bytes(Path.Combine(split.Folder, name)))), StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_AFileTooBigForAPart_IsSplitBetweenHunksOrInsideOne()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new()
		{
			["src/big.py"] = Lines(120, n => $"line {n}\n"),
			["src/wide.py"] = Lines(40, n => $"w{n:D2} {new string('.', 46)}\n"),
			["src/one.py"] = new string('x', 800) + "\n",
			["src/exact_hunk.py"] = Lines(80, n => $"line {n}\n"),
			["src/over_hunk.py"] = Lines(80, n => $"line {n}\n"),
		});
		var head = repo.Commit(new()
		{
			// One line, so its hunk header has no counts: the parts after the first resume from its numbers.
			["src/one.py"] = new string('y', 800) + "\n",
			// Its second hunk, of 16 lines, doesn't fit beside the first, and fits a part of its own exactly with the 4 header lines.
			["src/exact_hunk.py"] = Lines(80, n => n switch
			{
				10 => Lines(3, i => $"a{i}\n") + $"line {n}\n",
				50 => Lines(9, i => $"b{i}\n") + $"line {n}\n",
				_ => $"line {n}\n",
			}),
			// The same with a line more in the second hunk: 21 lines with the header, so it starts in the part the first hunk is in.
			["src/over_hunk.py"] = Lines(80, n => n switch
			{
				10 => Lines(3, i => $"a{i}\n") + $"line {n}\n",
				50 => Lines(10, i => $"b{i}\n") + $"line {n}\n",
				_ => $"line {n}\n",
			}),
			["src/big.py"] = Lines(120, n => n switch
			{
				5 or 40 or 41 or 80 => $"changed {n}\n",
				100 => Lines(30, i => $"inserted {i}\n") + $"line {n}\n",
				_ => $"line {n}\n",
			}),
			["src/wide.py"] = Lines(40, n => n is >= 10 and < 22 ? $"W{n:D2} {new string('=', 46)}\n" : $"w{n:D2} {new string('.', 46)}\n"),
			["src/s1.py"] = "s = 1\n",
			["src/s2.py"] = "s = 2\n",
			["src/s3.py"] = "s = 3\n",
			["src/s4.py"] = "s = 4\n",
			["src/l1.py"] = Lines(8, n => $"{n}\n"),
			["src/l2.py"] = Lines(8, n => $"{n}\n"),
		});

		var split = Run(repo, head, Small);

		Assert.Contains("src/big.py (part 1 of ", IndexText(split), StringComparison.Ordinal);
		Assert.Contains("src/wide.py (part 1 of ", IndexText(split), StringComparison.Ordinal);
		Assert.Contains("src/exact_hunk.py (part 2 of 2)", IndexText(split), StringComparison.Ordinal);
		Assert.Contains("@@ -48,6 +51,16 @@", DiffStep.Bytes(Path.Combine(split.Folder, PieceOf(split, "src/over_hunk.py (part 1 of 2)"))),
			StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_AHunkTooBigForAPartOfItsOwn_StartsAtTheNextLineThatDoesntFit()
	{
		// The diff's 4 header lines and the first hunk (its @@ line, 9 added lines and 6 of context) fill a part's 20 lines, so the
		// second hunk's @@ line, of a hunk too big for a part of its own, fits beside them neither whole nor alone.
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["src/h.py"] = Lines(80, n => $"line {n}\n") });
		var head = repo.Commit(new()
		{
			["src/h.py"] = Lines(80, n => n switch
			{
				10 => Lines(9, i => $"first {i}\n") + $"line {n}\n",
				50 => Lines(30, i => $"second {i}\n") + $"line {n}\n",
				_ => $"line {n}\n",
			}),
		});

		var split = Run(repo, head, Small);

		Assert.Equal("001.diff\t20 lines", IndexText(split).Split('\n').First(line => line.StartsWith("001.diff", StringComparison.Ordinal))[..17]);
	}

	[Fact]
	public void Parity_AnEmptyDiff_SaysSo()
	{
		using var repo = new DiffRepo();

		var split = Run(repo, repo.Commit(new()));

		Assert.Equal("(none: the diff is empty)", split.Pieces);
	}

	[Fact]
	public void Parity_Pieces_TakePartsUpToExactlyTheirBytesAndLines()
	{
		// New files whose diffs are 300 bytes (125 of header and hunk header, then two lines), so two fill a piece's 600 bytes exactly;
		// then two of 10 lines (6 of header, 4 added), which fill its 20 lines exactly.
		using var repo = new DiffRepo();
		var head = repo.Commit(new()
		{
			["src/p1.py"] = new string('a', 85) + "\n" + new string('b', 86) + "\n",
			["src/p2.py"] = new string('c', 85) + "\n" + new string('d', 86) + "\n",
			["src/q1.py"] = "1\n2\n3\n4\n",
			["src/q2.py"] = "5\n6\n7\n8\n",
		});

		var split = Run(repo, head, Small);

		Assert.Equal(600, Size(split, "001.diff"));
		Assert.Equal(20, File.ReadAllBytes(Path.Combine(split.Folder, "002.diff")).Count(b => b == '\n'));
		Assert.Equal(["001.diff", "002.diff"], Index(split.Folder).Keys);
	}

	/// <summary>A file whose numbered context, as a changed file, is exactly 300 bytes, in two lines.</summary>
	static string Exactly300(string path)
	{
		var header = $"==> {path} (changed in this PR) <==\n".Length;
		const int first = 120;
		return new string('x', first) + "\n" + new string('y', 300 - header - 16 - first) + "\n";
	}

	[Fact]
	public void Parity_ContextPieces_TakeFilesUpToExactlyTheirBytes()
	{
		// Two changed files whose numbered context is 300 bytes each, so together they fill one context piece's 600 bytes exactly.
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/c1.py"] = Exactly300("src/c1.py"), ["src/c2.py"] = Exactly300("src/c2.py") });

		var split = Run(repo, head, Small);

		Assert.Equal([600], ContextOf(split).Values.Select(text => Encoding.UTF8.GetByteCount(text)));
	}

	[Fact]
	public void Parity_SmallLimits_TheContextFillsExactlyItsBytesAndPieces()
	{
		// Four files of 300 bytes fill MAX_CONTEXT_BYTES and MAX_CONTEXT_PIECES exactly, so a fifth, however small, is left out.
		// MAX_TOTAL_BYTES raised to 3,000, so the diff's batches leave all of MAX_CONTEXT_BYTES.
		using var repo = new DiffRepo();
		var files = Enumerable.Range(1, 4).ToDictionary(i => $"src/c{i}.py", i => (object?)Exactly300($"src/c{i}.py"));
		files["src/c5.py"] = "c = 5\n";
		var head = repo.Commit(files);

		var split = Run(repo, head, WithConstant("MAX_TOTAL_BYTES", 3000, Small));

		Assert.Equal([600, 600], ContextOf(split).Values.Select(text => Encoding.UTF8.GetByteCount(text)));
		Assert.Equal((1200, 1), (ContextLog(split).Context, ContextLog(split).LeftOut));
	}

	[Fact]
	public void Parity_SmallLimits_AFileExactlyAtAPartsLines_StaysWhole()
	{
		// New files of 14 and 15 lines: with their 6 header lines, 20 lines fit one part, 21 don't.
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/a.py"] = Lines(14, n => $"a{n}\n"), ["src/b.py"] = Lines(15, n => $"b{n}\n") });

		var split = Run(repo, head, Small);

		Assert.DoesNotContain("src/a.py (part", IndexText(split), StringComparison.Ordinal);
		Assert.Contains("src/b.py (part 2 of 2)", IndexText(split), StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_SmallLimits_AChangedFileExactlyAtItsBytes_GoesIntoTheContext()
	{
		// MAX_CHANGED_FILE_BYTES lowered to 300, with room for both files: exactly 300 bytes goes in, 301 doesn't.
		using var repo = new DiffRepo();
		var head = repo.Commit(new()
		{
			["src/exact.py"] = Lines(2, n => new string((char)('a' + n), 99) + "\n") + new string('z', 99) + "\n",
			["src/over.py"] = Lines(2, n => new string((char)('a' + n), 99) + "\n") + new string('z', 100) + "\n",
		});

		var split = Run(repo, head, WithConstant("MAX_CHANGED_FILE_BYTES", 300, Small));

		Assert.Equal(["src/exact.py (changed in this PR)"], Headers(split));
	}

	[Fact]
	public void Parity_SmallLimits_ABatchExactlyAtItsBytes()
	{
		// MAX_READ_PIECES raised to 4, so bytes end each batch: pieces of 500, 500 | 500 | 501, 200; 1,000 bytes fit, 1,001 don't.
		using var repo = new DiffRepo();
		int[] sizes = [500, 500, 500, 501, 200];
		var head = repo.Commit(Enumerable.Range(0, sizes.Length).ToDictionary(i => $"docs/f{i}.md",
			i => (object?)ExactDiff($"docs/f{i}.md", sizes[i], sizes[i] > 300 ? 6 : 2, sizes[i] > 300 ? 60 : 30, (char)('a' + i))));

		var split = Run(repo, head, WithConstant("MAX_READ_PIECES", 4, Small));

		Assert.Equal(sizes, Index(split.Folder).Keys.Select(name => Size(split, name)));
		Assert.Equal([2, 1, 2], split.ListedByBatch.Take(3).Select(batch => batch.Length));
	}

	[Fact]
	public void Parity_TheUsersGrep_ManyStemsInOneGrep()
	{
		// Many changed modules, whose users sit in a path with a colon, a binary file (read as text) and one line naming several.
		using var repo = new DiffRepo();
		var modules = Enumerable.Range(0, 12).Select(i => $"module_{(char)('a' + i)}").ToList();
		repo.Base = repo.Commit(new()
		{
			["lib/with:colon.py"] = "import module_a\n",
			["lib/binary.py"] = Concat(Raw("\0\u0001"), Utf8("module_b\n")),
			["lib/many.py"] = string.Join(", ", modules.Skip(2)) + "\n",
		});
		var head = repo.Commit(modules.ToDictionary(module => $"src/{module}.py", module => (object?)$"{module} = 1\n"));
		// The recording holds the grep's arguments and its stems file (its lines sorted, as the Python writes a set), so one grep a stem
		// doesn't match it.
		using var shim = new GitShim();

		var split = Run(repo, head, extra: shim.Env);

		Assert.Contains("lib/with:colon.py (names src/module_a.py)", Headers(split));
		Assert.Single(shim.Greps());
		Assert.Equal(modules.ToHashSet(StringComparer.Ordinal), Assert.Single(shim.Stems()));
	}

	// ── Batches ──

	[Fact]
	public void Parity_Batches_EndAtTheirCountOrBytes_AndPastTheLastNoneIsRead()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new()
		{
			// A small workflow piece, then pieces of about 450, 450, 560 and 560 bytes, twice, and a small one: batches end at their count
			// or their bytes, and past the last batch the small piece, which would fit, stays unread with the one before it.
			["docs/b1.md"] = Lines(12, n => $"b1 {n} {new string('.', 24)}\n"),
			["docs/b2.md"] = Lines(12, n => $"b2 {n} {new string('.', 24)}\n"),
			["docs/b3.md"] = Lines(15, n => $"b3 {n} {new string('.', 24)}\n"),
			["docs/b4.md"] = Lines(15, n => $"b4 {n} {new string('.', 24)}\n"),
			["docs/b5.md"] = Lines(12, n => $"b5 {n} {new string('.', 24)}\n"),
			["docs/b6.md"] = Lines(12, n => $"b6 {n} {new string('.', 24)}\n"),
			["docs/b7.md"] = Lines(15, n => $"b7 {n} {new string('.', 24)}\n"),
			["docs/b8.md"] = Lines(15, n => $"b8 {n} {new string('.', 24)}\n"),
			["docs/b9.md"] = "b9\n",
			[".github/workflows/w.yml"] = "on: push\n",
			["yarn.lock"] = "lock\n",
		});

		var split = Run(repo, head, Small);

		Assert.Equal(MaxBatches, split.Batches);
		Assert.NotEqual("", split.Skipped);
		Assert.Contains("Not asked for", split.Pieces, StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_OneBatch_IsRead_AndTwoAreReadInTheirBatches()
	{
		using var repo = new DiffRepo();
		var one = repo.Commit(new()
		{
			["docs/b1.md"] = Lines(6, n => $"b1 {n} {new string('.', 24)}\n"),
			["docs/b2.md"] = Lines(6, n => $"b2 {n} {new string('.', 24)}\n"),
		});
		Assert.Equal(1, Run(repo, one, Small).Batches);

		var two = repo.Commit(new() { ["docs/b3.md"] = Lines(12, n => $"b3 {n} {new string('.', 24)}\n") });
		var split = Run(repo, two, Small);

		Assert.Equal(2, split.Batches);
		Assert.NotEqual("", split.Outputs["note_2"]);
	}

	// ── Context: the files around the change ──

	[Fact]
	public void Parity_Context_NamesAndUsersOfTheChangedFiles()
	{
		using var repo = new DiffRepo();
		var unchanged = new Dictionary<string, object?>(StringComparer.Ordinal)
		{
			["scripts/a.sh"] = "echo a\n",
			["lib/b.py"] = "b = 1\n",
			["c/d.py"] = "d = 1\n",
			["src/helper.py"] = "h = 1\n",
			["x/util.py"] = "u = 1\n",
			["lib/.py"] = "dot = 1\n",
			["lib/doc_only.py"] = "d = 1\n",
			["lib/s5_user.py"] = "import stem5\n",
			["lib/shadowed.py"] = "module_one-x\n",
			["y/util.py"] = "u = 2\n",
			["config/settings.json"] = "{}\n",
			["docs/guide.md"] = "guide\n",
			["lib/user_one.py"] = "import module_one\n",
			["tests/test_user.py"] = "from module_one import x\n",
			["lib/new\nline.py"] = "import module_one\n",
			["lib/blob.py"] = Raw("\0module_one\n"),
			["lib/abc_user.py"] = "import abc\n",
			["lib/conf_user.py"] = "import config\n",
			["lib/data_user.json"] = "config\n",
			["lib/both.py"] = "module_one-common_name\n",
			["lib/four_user.py"] = "import four\n",
			// A basename two files have, neither named by its path.
			["p/twin.py"] = "t = 1\n",
			["q/twin.py"] = "t = 2\n",
			// Paths whose characters Python's \w and .NET's differ on: a combining accent, which only .NET's matches, so Python names no
			// file; ñ and ², which only Python's and ñ only, so Python names the whole path; K, the Kelvin sign, which lowers to k.
			["lib/cafe\u0301.py"] = "c = 1\n",
			["tests/q.\u00f1\u00b2"] = "q = 1\n",
			["lib/u.\u212at"] = "k = 1\n",
			// Kinds of raw paths (core.quotePath=false), on the path as Python lowers it: the Kelvin sign makes hooks/, so the file is
			// followed; \u0130 lowers to i and a combining dot, so .g\u0130thub/ isn't .github/ and .sw\u0130ft isn't code.
			["hoo\u212as/run.dat"] = "r = 1\n",
			[".g\u0130thub/x.dat"] = "g = 1\n",
			["lib/x.sw\u0130ft"] = "s = 1\n",
			// Names both stems below: credited to the changed file git lists first.
			["lib/cred_user.py"] = "\ufffdcred1 \u00e9cred2\n",
			// A stem of 3 characters but 5 UTF-16 units, too short to look for.
			["lib/emoji_user.py"] = "import a\U0001F600\U0001F600\n",
			// A user of a changed script's stem and a changed source file's: credited to the script, which comes first by kind.
			["lib/order_user.py"] = "zbuild\nwidget\n",
		};
		// common_name has exactly MAX_CONTEXT_USERS users besides itself: it names its own stem, and u0 names it twice, so counting either
		// takes it over the limit and loses lib/both.py.
		foreach (var n in Enumerable.Range(0, 7))
			unchanged[$"users/u{n}.py"] = n == 0 ? "import common_name\ncommon_name.run()\n" : "import common_name\n";
		foreach (var n in Enumerable.Range(0, 9))
			unchanged[$"crowd/c{n}.py"] = "import crowded_name\n";
		repo.Base = repo.Commit(unchanged);
		// Not UTF-8, so its stem reads as \ufffdcred1: git lists it by its byte 0x80, before \u00e9, though U+FFFD comes after \u00e9.
		repo.Bash("printf 'c = 1\\n' > \"src/$(printf '\\200cred1.py')\"");
		var head = repo.Commit(new()
		{
			["src/app.py"] = "# uses ./scripts/a.sh ../lib/b.py /c/d.py helper.py util.py x/util.py *.py config/settings.json docs/guide.md src/app.py "
				+ "nothere/x.py .github and x.py ./../src/helper.py twin.py lib/cafe\u0301.py tests/q.\u00f1\u00b2 lib/u.\u212at\n"
				+ "# and hoo\u212as/run.dat .g\u0130thub/x.dat lib/x.sw\u0130ft\n",
			["src/\u00e9cred2.py"] = "c = 2\n",
			["src/a\U0001F600\U0001F600.py"] = "e = 1\n",
			["src/widget.py"] = "w = 1\n",
			["tools/zbuild.sh"] = "echo z\n",
			// A script only with the Kelvin sign lowered to k, and a source file only with \u0130 lowered to i and a combining dot: each after
			// src/app.py in git's order, so the first comes before it and the second after it.
			["tools/Ma\u212aefile"] = "all:\n",
			["tools/Makef\u0130le"] = "all:\n",
			["src/module_one.py"] = "x = 1\n",
			["src/abc.py"] = "a = 1\n",
			["src/common_name.py"] = "common_name = 1\n",
			["src/crowded_name.py"] = "c = 2\n",
			// A stem one short of the 5 characters a stem needs.
			["src/four.py"] = "f = 4\n",
			["a/config.json"] = "{}\n",
			["z/config.py"] = "c = 3\n",
			["docs/notes.md"] = "see lib/doc_only.py\n",
			["src/stem5.py"] = "s = 5\n",
			["src/nl\nmodule_one-x.py"] = "n = 1\n",
			["tests/test_app.py"] = "import app\n",
			[".github/workflows/ci.yml"] = "on: push\njobs: {}\n",
		});

		var split = Run(repo, head);

		var headers = Headers(split);
		Assert.Contains("lib/both.py (names src/common_name.py)", headers);
		Assert.Contains("lib/s5_user.py (names src/stem5.py)", headers);
		Assert.Contains("lib/shadowed.py (names src/module_one.py)", headers);
		Assert.DoesNotContain(headers, header => header.StartsWith("crowd/", StringComparison.Ordinal));
		Assert.DoesNotContain(headers, header => header.StartsWith("lib/four_user.py", StringComparison.Ordinal));
		Assert.DoesNotContain(headers, header => header.Contains("/twin.py", StringComparison.Ordinal));
		Assert.Contains("lib/conf_user.py (names z/config.py)", headers);
		Assert.Contains("tests/q.\u00f1\u00b2 (named by src/app.py)", headers);
		Assert.Contains("lib/u.\u212at (named by src/app.py)", headers);
		Assert.Contains("lib/order_user.py (names tools/zbuild.sh)", headers);
		Assert.DoesNotContain(headers, header => header.StartsWith("lib/cafe", StringComparison.Ordinal) || header.StartsWith("lib/emoji_user", StringComparison.Ordinal));
		var app = headers.IndexOf("src/app.py (changed in this PR)");
		Assert.InRange(headers.IndexOf("tools/MaKefile (changed in this PR)"), 0, app - 1);
		Assert.True(headers.IndexOf("tools/Makefİle (changed in this PR)") > app, string.Join("\n", headers));
		Assert.Contains("hooKs/run.dat (named by src/app.py)", headers);
		Assert.DoesNotContain(headers, header => header.StartsWith(".gİthub/", StringComparison.Ordinal) || header.StartsWith("lib/x.sw", StringComparison.Ordinal));
		Assert.Contains("lib/cred_user.py (names src/�cred1.py)", headers);
	}

	[Fact]
	public void Parity_Context_LeavesOutLinksBinariesPointersAndUnreadableFiles()
	{
		using var repo = new DiffRepo();
		repo.Link("src/link.py", "../secret.txt");
		repo.Bash("printf 'x = 1\\n' > \"src/$(printf 'bad\\377.py')\"");
		var head = repo.Commit(new()
		{
			["src/exec.sh"] = "echo run\n",
			["src/nul.py"] = Raw("a\0b\n"),
			["src/lfs.py"] = Pointer('a'),
			["package-lock.json"] = "{}\n",
			["L\u0130CENSE.py"] = "l = 1\n",
			["src/plain.py"] = "p = 1\n",
		});
		Executable(repo, "src/exec.sh");
		head = repo.Commit(new());

		var split = Run(repo, head);

		Assert.Contains("src/exec.sh (changed in this PR)", Headers(split));
		Assert.DoesNotContain(Headers(split), header => header.StartsWith("src/nul.py", StringComparison.Ordinal));
	}

	[Fact]
	public void Parity_Context_IsNumberedCutAndSplit_WithinItsBytesAndPieces()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["lib/r.py"] = Lines(10, n => $"r{n} {new string('.', 66)}\n"), ["lib/s.py"] = "s = 1\n" });
		var head = repo.Commit(new()
		{
			["src/a.py"] = "# uses lib/r.py lib/s.py\n" + Lines(25, n => $"a{n}\n") + new string('L', 200) + "\nx\r\ny\rz\nw\r\r\n",
			["src/b.py"] = Lines(19, n => $"b{n} {new string('.', 45)}\n"),
			["src/c.py"] = "c = 1",
			["src/d.py"] = Lines(15, n => $"d{n}\n"),
		});

		var split = Run(repo, head, Small);

		Assert.Contains("[line cut here]", ContextText(split), StringComparison.Ordinal);
		Assert.True(ContextLog(split).LeftOut > 0, split.Log);
	}

	[Fact]
	public void Parity_Context_GetsWhatTheBiggestBatchLeavesOfTheTotal()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new()
		{
			// The two docs pieces make the biggest batch, over MAX_TOTAL_BYTES - MAX_CONTEXT_BYTES.
			["docs/big1.md"] = Lines(11, n => $"big {n} {new string('.', 24)}\n"),
			["docs/big2.md"] = Lines(11, n => $"big {n} {new string('.', 24)}\n"),
			["src/a.py"] = Lines(20, n => $"a{n} {new string('.', 20)}\n"),
			["src/b.py"] = Lines(10, n => $"b{n} {new string('.', 20)}\n"),
			["src/c.py"] = "c = 1\n",
		});

		var split = Run(repo, head, Small);

		var (context, _, biggest) = ContextLog(split);
		Assert.True(context <= 2000 - biggest && 2000 - biggest < 1200, split.Log);
	}

	[Fact]
	public void Parity_TheUsersGrep_FindingNone()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/lonely_module.py"] = "x = 1\n" });

		Assert.Equal(["src/lonely_module.py (changed in this PR)"], Headers(Run(repo, head)));
	}

	[Fact]
	public void Parity_TheUsersGrep_Failing()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["lib/user.py"] = "import module_one\n" });
		var head = repo.Commit(new() { ["src/module_one.py"] = "# uses lib/user.py\n" });
		using var shim = new GitShim("fail");

		var split = Run(repo, head, extra: shim.Env);

		Assert.Contains("::warning::Couldn't find the files that name the changed ones (RuntimeError)", split.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_TheUsersGrep_TimingOut()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["lib/user.py"] = "import module_one\n" });
		var head = repo.Commit(new() { ["src/module_one.py"] = "x = 1\n" });
		using var shim = new GitShim("hang");

		var split = Run(repo, head, WithConstant("USERS_TIMEOUT", 1), shim.Env);

		Assert.Contains("(TimeoutExpired)", split.Log, StringComparison.Ordinal);
	}

	[Fact]
	public void Parity_TheTreeListing_Failing_LeavesTheContextEmpty()
	{
		using var repo = new DiffRepo();
		var head = repo.Commit(new() { ["src/module_one.py"] = "x = 1\n" });
		using var shim = new GitShim("fail-ls-tree");

		var split = Run(repo, head, extra: shim.Env);

		Assert.Empty(ContextOf(split));
	}

	[Fact]
	public void Parity_DiffPrefixesFromTheRepoConfig_LeaveOnlyTheDiffGitLineToNameAFile()
	{
		// Prefixes of different lengths: the +++ path has no b/ to take off, and the diff --git line's halves aren't equal.
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["src/old.py"] = "o = 1\n", ["plain.sh"] = "echo p\n" });
		Executable(repo, "plain.sh");
		var head = repo.Commit(new() { ["src/old.py"] = "o = 2\n", ["src/new.py"] = "n = 1\n", ["b.dat"] = Raw("\0\u0001") });
		repo.Git("config", "diff.srcPrefix", "a/");
		repo.Git("config", "diff.dstPrefix", "bb/");

		var split = Run(repo, head);

		Assert.Contains("a/src/new.py bb/src/new.py", KindsOf(split).Keys);

		// No prefixes at all: a mode-only change's diff --git line then names no path the step can take.
		repo.Git("config", "--unset", "diff.srcPrefix");
		repo.Git("config", "--unset", "diff.dstPrefix");
		repo.Git("config", "diff.noprefix", "true");
		Assert.Contains("(no path)", KindsOf(Run(repo, head)).Keys);
	}

	[Fact]
	public void Parity_OnlyDocsChanged_TheContextHoldsTheDocsAlone()
	{
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(new() { ["src/named.py"] = "n = 1\n" });
		var head = repo.Commit(new() { ["docs/a.md"] = "# A\n\nsee src/named.py\n", ["GUIDE.md"] = "guide\n", ["notes.txt"] = "n\n" });

		var split = Run(repo, head);

		Assert.Equal(["GUIDE.md (changed in this PR)", "docs/a.md (changed in this PR)", "notes.txt (changed in this PR)"],
			Headers(split).Order(StringComparer.Ordinal));
	}

	// ── Context: the pinned actions' gatekeeping source ──

	/// <summary>Lays out an action in the runner's _actions, as it downloads one: owner/repo/ref, holding files.</summary>
	static void Action(DiffRepo repo, string owner, string name, string @ref, Dictionary<string, string> files)
	{
		var root = Path.Combine(repo.Work, "_actions", owner, name, @ref);
		foreach (var (path, content) in files)
		{
			var at = Path.Combine(root, path);
			Directory.CreateDirectory(Path.GetDirectoryName(at)!);
			File.WriteAllText(at, content);
		}
	}

	[Fact]
	public void Parity_PinnedActions_AddTheirGatekeepingSource()
	{
		using var repo = new DiffRepo();
		var root = repo.RunnerActions(new()
		{
			["action.yml"] = "runs: {}\n",
			["sub/action.yaml"] = "runs: {}\n",
			["src/validation.ts"] = "v\n",
			["src/permissions.js"] = "p\n",
			["src/authorize.ts"] = "a\n",
			["src/git-auth-helper.ts"] = "h\n",
			["src/actor.mjs"] = "a\n",
			["src/trigger.cjs"] = "t\n",
			["src/token.py"] = "t\n",
			["src/token.sh"] = "t\n",
			["src/tokens.rb"] = "t\n",
			["tests/token.ts"] = "t\n",
			["test/actor.ts"] = "t\n",
			["node_modules/x/token.js"] = "t\n",
			["dist/token.js"] = "t\n",
			["lib/token.js"] = "t\n",
			["examples/token.js"] = "t\n",
			["example/actor.ts"] = "t\n",
			["__tests__/actor.ts"] = "t\n",
			["src/token.test.ts"] = "t\n",
			["src/token.d.ts"] = "t\n",
			["src/token.spec.js"] = "t\n",
			["libs/actor.ts"] = "t\n",
			["src/big_token.ts"] = new string('b', 40_001),
			["src/edge_token.ts"] = new string('e', 39_999) + "\n",
			["src/token.json"] = "t\n",
			["src/actor.tsx"] = "t\n",
			// Names past ASCII, files and folders, which the walk sorts as Python's strings: é, then the name that isn't UTF-8 (below),
			// then U+FF21, which sorts between that name's U+DC80 and the U+FFFD a replace reading gives it, and after it in UTF-8's bytes.
			["src/tokené.js"] = "e\n",
			["src/tokenＡ.js"] = "f\n",
			["src/dé/token.js"] = "e\n",
			["src/dＡ/token.js"] = "f\n",
		});
		// A file and a folder whose names aren't UTF-8, which os.walk reads with surrogateescape: the header escapes each U+DC80, and
		// the file is read.
		repo.Bash($"cd '{root}/src' && printf 'raw\\n' > \"$(printf 'token\\200.js')\" && mkdir \"$(printf 'd\\200')\""
			+ " && printf 'raw\\n' > \"$(printf 'd\\200')/token.js\"");
		File.CreateSymbolicLink(Path.Combine(root, "src", "link_token.ts"), "token.py");
		// A file the step can't open: left out of the context, as a file it can't read.
		File.WriteAllText(Path.Combine(root, "src", "denied_token.ts"), "d\n");
		File.SetUnixFileMode(Path.Combine(root, "src", "denied_token.ts"), UnixFileMode.None);
		// Root, as in a container, reads a file whatever its mode, so the step reads this one too, and its run isn't the one recorded.
		if (Readable(Path.Combine(root, "src", "denied_token.ts")))
		{
			Assert.Skip("the file is still readable after chmod 000 (the tests run as root)");
			return;
		}
		Action(repo, "anthropics", "dot.repo", "v1.2", new() { ["action.yml"] = "runs: {}\n", ["src/actor.ts"] = "a\n" });
		// Pinned on the line after uses:, and pinned only through a .. segment, which pins nothing.
		Action(repo, "anthropics", "next", "v1", new() { ["action.yml"] = "runs: {}\n", ["src/actor.ts"] = "n\n" });
		Action(repo, "anthropics", "dotdot", "v1", new() { ["action.yml"] = "runs: {}\n", ["x/keep.txt"] = "k\n", ["src/actor.ts"] = "d\n" });
		var outside = repo.Folder("outside");
		File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(outside, "v1")).FullName, "token.ts"), "leak\n");
		File.CreateSymbolicLink(Path.Combine(Directory.CreateDirectory(Path.Combine(repo.Work, "_actions", "evil")).FullName, "act"), outside);
		// Symlinks at every other level, each to a folder outside the action whose path starts with the folder it escapes, so a check
		// without its trailing / lets it through. The whole action through a link to that link:
		File.CreateSymbolicLink(Path.Combine(repo.Work, "_actions", "evil", "again"), Path.Combine(repo.Work, "_actions", "evil", "act"));
		// The owner's folder, to a sibling of _actions:
		Action(repo, "x", "act", "v1", new() { ["src/token.ts"] = "owner-leak\n" });
		Directory.Move(Path.Combine(repo.Work, "_actions", "x"), Path.Combine(repo.Work, "_actions.evil"));
		File.CreateSymbolicLink(Path.Combine(repo.Work, "_actions", "evilowner"), Path.Combine(repo.Work, "_actions.evil"));
		// The subfolder a pin names, so its action.yml is a regular file outside the action, and a link to that link:
		Action(repo, "anthropics", "act", "v1-outside", new() { ["action.yml"] = "subfolder-leak\n" });
		File.CreateSymbolicLink(Path.Combine(root, "linkdir"), Path.Combine(repo.Work, "_actions", "anthropics", "act", "v1-outside"));
		File.CreateSymbolicLink(Path.Combine(root, "linklink"), "linkdir");
		// A folder the walk passes, which it doesn't follow, and a file linked to a link.
		File.CreateSymbolicLink(Path.Combine(root, "src", "linked"), Path.Combine(repo.Work, "_actions", "anthropics", "act", "v1-outside"));
		File.WriteAllText(Path.Combine(repo.Work, "_actions", "anthropics", "act", "v1-outside", "walk_token.ts"), "walk-leak\n");
		File.CreateSymbolicLink(Path.Combine(root, "src", "link2_token.ts"), "link_token.ts");
		const string pins = "jobs:\n  b:\n    steps:\n      - uses: anthropics/act@v1\n      - uses: 'anthropics/act/sub@v1'\n"
			+ "      - uses:\n          other/missing@v2\n      - uses: evil/act@v1\n      - uses: ./local\n      - uses: \"anthropics/dot.repo@v1.2\"\n"
			+ "      - uses: anthropics/act/../..@v1\n      -   uses:   anthropics/act@v1\n      - uses: anthropics/act/nosub@v1\n"
			+ "      - uses:\n          anthropics/next@v1\n      - uses: anthropics/dotdot/x/..@v1\n      - uses: evil/again@v1\n"
			+ "      - uses: evilowner/act@v1\n      - uses: anthropics/act/linkdir@v1\n      - uses: anthropics/act/linklink@v1\n"
			// Two pins after the rest, in reverse alphabetical order, one with a letter past ASCII: followed as the workflow has them.
			+ "      - uses: o/z@v1\n      - uses: o/r\u00e9@v1\n";
		Action(repo, "o", "z", "v1", new() { ["action.yml"] = "runs: {}\n", ["src/token.ts"] = "z\n" });
		Action(repo, "o", "r\u00e9", "v1", new() { ["action.yml"] = "runs: {}\n", ["src/token.ts"] = "r\n" });
		var head = repo.Commit(new()
		{
			[".github/workflows/ci.yml"] = pins + "      - run: echo ci\n",
			[".github/workflows/lint.yml"] = "jobs:\n  l:\n    steps:\n      - uses: anthropics/act@v1\n",
			["src/app.py"] = "a = 1\n",
			["docs/readme.md"] = "r\n",
		});

		var split = Run(repo, head);

		Assert.Contains("_actions/anthropics/act/v1/src/validation.ts (source of anthropics/act, which .github/workflows/ci.yml pins)", Headers(split));
		// None of leak, owner-leak, subfolder-leak and walk-leak.
		Assert.DoesNotContain("leak", ContextText(split), StringComparison.Ordinal);
		Assert.Contains("_actions/anthropics/next/v1/src/actor.ts (source of anthropics/next, which .github/workflows/ci.yml pins)", Headers(split));
		Assert.DoesNotContain(Headers(split), header => header.Contains("dotdot", StringComparison.Ordinal));
		Assert.Equal(["o/z", "o/r\u00e9"], Headers(split).Where(header => header.StartsWith("_actions/o/", StringComparison.Ordinal)
			&& header.Contains("/src/", StringComparison.Ordinal)).Select(header => string.Join('/', header.Split('/')[1..3])));
		const string why = " (source of anthropics/act, which .github/workflows/ci.yml pins)";
		Assert.Contains($"==> _actions/anthropics/act/v1/src/token\\udc80.js{why} <==\n     1\traw\n", ContextText(split), StringComparison.Ordinal);
		Assert.Contains($"==> _actions/anthropics/act/v1/src/d\\udc80/token.js{why} <==\n     1\traw\n", ContextText(split), StringComparison.Ordinal);
		string[] pastAscii = ["token\u00e9.js", "token\\udc80.js", "token\uff21.js", "d\u00e9/token.js", "d\\udc80/token.js", "d\uff21/token.js"];
		Assert.Equal(pastAscii, Headers(split).Where(header => header.EndsWith(why, StringComparison.Ordinal))
			.Select(header => header[..^why.Length].Replace("_actions/anthropics/act/v1/src/", "", StringComparison.Ordinal))
			.Where(pastAscii.Contains));
	}

	[Fact]
	public void Parity_WhetherAWorkflowEditChangesMoreThanComments()
	{
		// Each workflow pins an action of its own, so the actions the context follows say which edits counted.
		const string jobs = "jobs:\n  b:\n    steps:\n";
		(string Old, string New)[] cases = [
			// 0 a comment-only edit, and 1 a blank line: no change.
			("      # old\n", "      # new\n"),
			("      - run: a\n", "      - run: a\n\n"),
			// 2 a change.
			("      - run: a\n", "      - run: b\n"),
			// 3 to 9: a # line inside a block scalar, whatever its header.
			("      - run: |\n          # old\n          x\n", "      - run: |\n          # new\n          x\n"),
			("      - with:\n          s: >-\n            #a\n", "      - with:\n          s: >-\n            #b\n"),
			("      - with:\n          p: |2\n              deep\n            # a\n", "      - with:\n          p: |2\n              deep\n            # b\n"),
			("      - with:\n          p: &p |\n            # a\n", "      - with:\n          p: &p |\n            # b\n"),
			("      - with:\n          s: !!str >\n            # a\n", "      - with:\n          s: !!str >\n            # b\n"),
			("      - run: | # note\n          # a\n", "      - run: | # note\n          # b\n"),
			("      - with:\n          s: |-2\n            # a\n", "      - with:\n          s: |-2\n            # b\n"),
			// 10 a sequence of block scalars.
			("      - with:\n          l:\n            - |\n              # a\n", "      - with:\n          l:\n            - |\n              # b\n"),
			// 11 not a header: a token after the indicator, so the # line is a comment.
			("      - run: | x\n        # a\n", "      - run: | x\n        # b\n"),
			// 12 a comment after the block ended, at a sibling key.
			("      - run: |\n          x\n        # a\n", "      - run: |\n          x\n        # b\n"),
			// 13 CRLF, inside a block.
			("      - run: |\r\n          # a\r\n", "      - run: |\r\n          # b\r\n"),
			// 14 a # line removed from a block: only the base side has it.
			("      - run: |\n          x\n          # a\n      # end\n", "      - run: |\n          x\n      # end\n"),
			// 15 a removed document marker.
			("---\n      # a\n", "      # a\n"),
			// 16 an indicator that isn't one, 17 a deeper first line, 18 a tab before the comment, 19 an indicator after a value, not
			// a key.
			("      - run: |3x\n          # a\n", "      - run: |3x\n          # b\n"),
			("      - with:\n          p: >\n               first\n            # a\n", "      - with:\n          p: >\n               first\n            # b\n"),
			("      - run: x\t# a\n", "      - run: x\t# b\n"),
			("      - run: echo |\n          # a\n", "      - run: echo |\n          # b\n"),
			// 20 a comment after U+3000 and U+001F, both of which strip() strips; 21 a line of U+001F alone, blank, so the block goes on;
			// 22 a block indented in tabs; 23 a header that ends in two CRs, of which only one goes, so no header; 24 a NUL, which
			// --text reads as text.
			("      \u3000\u001f# a\n", "      \u3000\u001f# b\n"),
			("      - run: |\n          x\n\u001f\n          # a\n", "      - run: |\n          x\n\u001f\n          # b\n"),
			("      - run: |\n\t\t\t\t\t\t\t# a\n", "      - run: |\n\t\t\t\t\t\t\t# b\n"),
			("      - run: |\r\r\n          # a\r\r\n", "      - run: |\r\r\n          # b\r\r\n"),
			("      # a\0\n", "      # b\0\n"),
		];
		using var repo = new DiffRepo();
		repo.RunnerActions(new() { ["action.yml"] = "runs: {}\n" });
		var old = new Dictionary<string, object?>(StringComparer.Ordinal);
		var updated = new Dictionary<string, object?>(StringComparer.Ordinal);
		for (var n = 0; n < cases.Length; n++)
		{
			Action(repo, "o", $"a{n}", "v1", new() { ["action.yml"] = "runs: {}\n", ["src/token.ts"] = $"t{n}\n" });
			var pin = $"      - uses: o/a{n}@v1\n";
			old[$".github/workflows/w{n:D2}.yml"] = jobs + pin + cases[n].Old;
			updated[$".github/workflows/w{n:D2}.yml"] = jobs + pin + cases[n].New;
		}
		old[".github/workflows/mode.yml"] = jobs + "      - uses: o/mode@v1\n";
		Action(repo, "o", "mode", "v1", new() { ["action.yml"] = "runs: {}\n", ["src/token.ts"] = "m\n" });
		repo.Base = repo.Commit(old);
		Executable(repo, ".github/workflows/mode.yml");
		var head = repo.Commit(updated);

		var split = Run(repo, head);

		var followed = Headers(split).Where(header => header.Contains("/src/token.ts (source of o/", StringComparison.Ordinal))
			.Select(header => header.Split('/')[2]).ToList();
		Assert.Contains("mode", followed);
		Assert.Contains("a2", followed);
		Assert.DoesNotContain("a0", followed);
		Assert.Equal(["a21", "a22"], Enumerable.Range(20, 5).Select(n => $"a{n}").Intersect(followed));
	}

	static int MaxChangedFileBytes => DiffStep.Constant("MAX_CHANGED_FILE_BYTES");

	static int MaxContextBytes => DiffStep.Constant("MAX_CONTEXT_BYTES");

	// ── At the real limits ──

	/// <summary>
	/// A new file whose diff is exactly bytes long, in lines of width characters but the last, which ends in ten é (20 bytes): the diff's
	/// header, its hunk header, and "+" and a newline on each line. Git abbreviates the blob to 7 characters in a repo this small; the run
	/// checks each piece's size.
	/// </summary>
	static string ExactDiff(string path, int bytes, int lines, int width, char fill, bool deleted = false)
	{
		var header = $"diff --git a/{path} b/{path}\n{(deleted ? "deleted" : "new")} file mode 100644\nindex 0000000..1234567\n--- /dev/null\n"
			+ $"+++ b/{path}\n@@ -0,0 +1,{lines} @@\n";
		var last = bytes - header.Length - (lines - 1) * (width + 2) - 2;
		Assert.InRange(last, 21, 9_999);
		return Lines(lines - 1, n => $"{path} {n}".PadRight(width, fill) + "\n") + new string(fill, last - 20) + new string('\u00e9', 10) + "\n";
	}

	/// <summary>The name of INDEX's piece that holds path, as INDEX gives it.</summary>
	static string PieceOf(DiffSplit split, string path) =>
		Index(split.Folder).First(piece => piece.Value.Files.Any(file => file.Path == path)).Key;

	/// <summary>
	/// A file of 4,000 lines, then the same with its first line changed and 1,000 lines added at its end, the last ending in ten é: a
	/// diff of two hunks, the second exactly size bytes with the diff's header. The new file is over MAX_CHANGED_FILE_BYTES, so it stays
	/// out of the context.
	/// </summary>
	static (string Base, string Head) TwoHunks(string path, int size)
	{
		var kept = Lines(3_999, n => $"# {n + 2:D5} {new string('k', 24)}\n");
		var head = $"diff --git a/{path} b/{path}\nindex 1234567..1234567 100644\n--- a/{path}\n+++ b/{path}\n@@ -3998,3 +3998,1003 @@\n";
		// Its 3 lines of context, then 999 added of 30 characters and the last.
		var last = size - head.Length - 3 * 34 - 999 * 32 - 2;
		return ("# 00001 old\n" + kept, "# 00001 new\n" + kept + Lines(999, n => $"{path} {n}".PadRight(30, 'h') + "\n") + new string('h', last - 20)
			+ new string('\u00e9', 10) + "\n");
	}

	[Fact]
	public void Parity_AtTheRealLimits_BatchesEndExactlyAtTheirCountAndBytes_AndPastTheLastNoneIsRead()
	{
		// MAX_READ_PIECES * MAX_BATCHES + 1 pieces of exactly MAX_READ_BYTES / MAX_READ_PIECES bytes, but the one that would end the second
		// batch, a byte bigger: the first batch ends exactly at its count and its bytes, the second and third a byte past their bytes, a
		// piece short of their count, and the last three pieces are past the last batch.
		var count = MaxReadPieces * MaxBatches + 1;
		var size = MaxReadBytes / MaxReadPieces;
		var bigger = 2 * MaxReadPieces - 1;
		using var repo = new DiffRepo();
		var head = repo.Commit(Enumerable.Range(0, count).ToDictionary(i => $"docs/f{i:D2}.md",
			i => (object?)ExactDiff($"docs/f{i:D2}.md", size + (i == bigger ? 1 : 0), 1000, 30, (char)('a' + (i % 26)))));

		var split = Run(repo, head);

		Assert.All(Index(split.Folder).Keys, name => Assert.Equal(name == $"{bigger + 1:D3}.diff" ? size + 1 : size, Size(split, name)));
		Assert.Equal(MaxBatches, split.Batches);
		Assert.Equal(MaxReadPieces, split.ListedByBatch[0].Length);
		Assert.Equal(MaxReadPieces - 1, split.ListedByBatch[1].Length);
		Assert.Equal(MaxReadPieces - 1, split.ListedByBatch[2].Length);
		Assert.Equal($"{count - 2:D3}.diff {count - 1:D3}.diff {count:D3}.diff", split.Skipped);
	}

	[Fact]
	public void Parity_AtTheRealLimits_APieceExactlyAtItsBytesAndLines_LongLinesAndTheBiggestChangedFile()
	{
		var longLine = MaxPieceBytes / 4;
		using var repo = new DiffRepo();
		string[] pair = ["src/exact_a.py", "src/exact_b.py", "src/exact_c.py"];
		repo.Base = repo.Commit(new()
		{
			// Deleted, so only their diffs count, not the context: one exactly MAX_PIECE_BYTES, one a byte over it, so in two parts, and one
			// exactly MAX_PIECE_LINES.
			["src/exact.py"] = ExactDiff("src/exact.py", MaxPieceBytes, 1000, 30, 'x', deleted: true),
			["src/over_part.py"] = ExactDiff("src/over_part.py", MaxPieceBytes + 1, 1000, 30, 'o', deleted: true),
			["src/lines.py"] = Lines(MaxPieceLines - 6, _ => "x\n"),
			// Parts that together are a byte over a piece, then exactly one.
			[pair[0]] = ExactDiff(pair[0], MaxPieceBytes / 2 + 1, 500, 30, 'a', deleted: true),
			[pair[1]] = ExactDiff(pair[1], MaxPieceBytes / 2, 500, 30, 'b', deleted: true),
			[pair[2]] = ExactDiff(pair[2], MaxPieceBytes / 2, 500, 30, 'c', deleted: true),
			// A line cut exactly at LONG_LINE, and one cut back to the start of a character.
			["src/longline.py"] = new string('a', longLine - 1) + "bc\n" + new string('d', longLine - 2) + "\u00e9z\n",
		});
		var head = repo.Commit(new()
		{
			["src/exact.py"] = null,
			["src/over_part.py"] = null,
			["src/lines.py"] = null,
			[pair[0]] = null,
			[pair[1]] = null,
			[pair[2]] = null,
			["src/longline.py"] = null,
			// A changed file one byte over MAX_CHANGED_FILE_BYTES stays out of the context; a line of LONG_LINE stays whole, one more is cut.
			["src/over_changed.py"] = Lines(11, n => new string((char)('a' + n), longLine) + "\n") + new string('y', 120_000 - 11 * (longLine + 1)) + "\n",
			// Cut: a line a byte over LONG_LINE; one with an é across byte LONG_LINE, which the cut splits; one of fewer characters than
			// LONG_LINE, but more bytes.
			["src/cut.py"] = new string('c', longLine + 1) + "\n" + new string('c', longLine - 1) + "\u00e9z\n" + new string('\u00e9', longLine / 2 + 1) + "\n",
		});

		var split = Run(repo, head);

		Assert.Equal([MaxPieceBytes, MaxPieceBytes / 2 + 1, MaxPieceBytes, MaxPieceBytes],
			pair.Prepend("src/exact.py").Select(path => Size(split, PieceOf(split, path))));
		Assert.Contains("src/over_part.py (part 2 of 2)", IndexText(split), StringComparison.Ordinal);
		Assert.DoesNotContain("src/over_changed.py (changed in this PR)", Headers(split));
		Assert.Contains($"{new string('c', longLine)} [line cut here]", ContextText(split), StringComparison.Ordinal);
		// Room for it, numbered, were it a byte smaller.
		var (context, _, biggest) = ContextLog(split);
		Assert.True(context + MaxChangedFileBytes + 2_000 <= Math.Min(MaxContextBytes, DiffStep.Constant("MAX_TOTAL_BYTES") - biggest), split.Log);

		// Exactly MAX_CHANGED_FILE_BYTES goes in, in a run of its own, as the context of the first has no room for both. A hunk that is
		// exactly MAX_PIECE_BYTES with the diff's header starts a part of its own; a byte more, and it starts in the part before it.
		var (on, over) = (TwoHunks("src/own_on.py", MaxPieceBytes), TwoHunks("src/own_over.py", MaxPieceBytes + 1));
		repo.Base = repo.Commit(new() { ["src/own_on.py"] = on.Base, ["src/own_over.py"] = over.Base });
		var exact = repo.Commit(new()
		{
			["src/max_changed.py"] = Lines(11, n => new string((char)('a' + n), longLine) + "\n") + new string('z', MaxChangedFileBytes - 11 * (longLine + 1) - 1) + "\n",
			["src/own_on.py"] = on.Head,
			["src/own_over.py"] = over.Head,
		});
		var second = Run(repo, exact);
		Assert.Contains("src/max_changed.py (changed in this PR)", Headers(second));
		Assert.Equal(MaxPieceBytes, Size(second, PieceOf(second, "src/own_on.py (part 2 of 2)")));
		Assert.Contains("@@ -3998,3 +3998,1003 @@", DiffStep.Bytes(Path.Combine(second.Folder, PieceOf(second, "src/own_over.py (part 1 of 2)"))),
			StringComparison.Ordinal);
	}

	/// <summary>
	/// The size of each part numbered gives a file of lines, none over LONG_LINE: its header, then each line after its number, in parts
	/// within MAX_PIECE_BYTES and MAX_PIECE_LINES, each after the first with its continued header. In bytes, as the step counts them.
	/// </summary>
	static List<int> NumberedParts(string path, string why, List<string> lines)
	{
		var continued = Encoding.UTF8.GetByteCount($"==> {path} (continued) <==\n");
		List<int> parts = [];
		int part = Encoding.UTF8.GetByteCount($"==> {path} ({why}) <==\n"), count = 1;
		for (var n = 1; n <= lines.Count; n++)
		{
			var row = $"{n,6}\t".Length + Encoding.UTF8.GetByteCount(lines[n - 1]) + 1;
			if (part + row > MaxPieceBytes || count + 1 > MaxPieceLines)
			{
				parts.Add(part);
				(part, count) = (continued, 1);
			}
			part += row;
			count++;
		}
		return [.. parts, part];
	}

	/// <summary>A line of bytes UTF-8 bytes, fill but the é it ends in, so a count of its characters comes out short of its bytes.</summary>
	static string Filled(int bytes, char fill) => new string(fill, bytes - 2) + "\u00e9";

	const int RelatedCount = 6;

	const string Named = "named by src/app.py";

	/// <summary>src/app.py, which names lib/r0.py to lib/r6.py (with lib/r_over.py after the first), lib/r_x.py and lib/r_after.py.</summary>
	static readonly string App = "# uses lib/r0.py lib/r_over.py " + string.Join(' ', Enumerable.Range(1, RelatedCount).Select(i => $"lib/r{i}.py"))
		+ " lib/r_x.py lib/r_after.py\n";

	/// <summary>Lines of 999 bytes but the last, whose numbered context is exactly size bytes in one part.</summary>
	static List<string> LinesNumberedTo(string path, int size, char fill)
	{
		// A row is the line, its number in 6 columns, a tab and a newline.
		var rest = size - $"==> {path} ({Named}) <==\n".Length;
		var full = rest / 1007;
		var tail = rest - full * 1007;
		if (tail < 10)
			(full, tail) = (full - 1, tail + 1007);
		return [.. Enumerable.Repeat(Filled(999, fill), full), Filled(tail - 8, fill)];
	}

	/// <summary>
	/// The unchanged files App names, whose context with the app's comes to exactly budget bytes: lib/r0.py, exactly
	/// MAX_RELATED_FILE_BYTES, its first part exactly MAX_PIECE_BYTES; lib/r_over.py, a byte past MAX_RELATED_FILE_BYTES; lib/r1.py,
	/// whose next row would take its first part a byte past MAX_PIECE_BYTES, and whose first part is a byte too big for the piece
	/// lib/r0.py's second starts; lib/r2.py, which fills the piece lib/r1.py's second starts exactly; lib/r3.py to lib/r6.py; lib/r_x.py,
	/// a byte too big for what's left; and lib/r_after.py, which fills it.
	/// </summary>
	static Dictionary<string, object?> RelatedFiles(int budget)
	{
		static string Text(IEnumerable<string> lines) => string.Concat(lines.Select(line => line + "\n"));
		var files = new Dictionary<string, object?>(StringComparer.Ordinal);
		List<int> Add(string path, List<string> lines)
		{
			files[path] = Text(lines);
			return NumberedParts(path, Named, lines);
		}
		var r0 = LinesNumberedTo("lib/r0.py", MaxPieceBytes, '0');
		r0.Add(Filled(MaxPieceBytes - Encoding.UTF8.GetByteCount(Text(r0)) - 1, '0'));
		var first = Add("lib/r0.py", r0);
		var r1 = LinesNumberedTo("lib/r1.py", MaxPieceBytes + 1 - first[1], '1');
		r1.Add(Filled(first[1] - 8, '1'));
		var second = Add("lib/r1.py", r1);
		var third = Add("lib/r2.py", LinesNumberedTo("lib/r2.py", MaxPieceBytes - second[1], '2'));
		Assert.Equal(new[] { MaxPieceBytes, MaxPieceBytes, 2, MaxPieceBytes + 1, 2, MaxPieceBytes },
			new[] { Encoding.UTF8.GetByteCount((string)files["lib/r0.py"]!), first[0], first.Count, first[1] + second[0], second.Count, second[1] + third.Single() });
		files["lib/r_over.py"] = new string('o', MaxPieceBytes) + "\n";
		var after = Add("lib/r_after.py", ["after = 1"]).Sum();
		Add("lib/r_x.py", [Filled(after + 1 - $"==> lib/r_x.py ({Named}) <==\n".Length - 8, 'x')]);
		var rest = budget - NumberedParts("src/app.py", "changed in this PR", [App[..^1]]).Sum() - first.Sum() - second.Sum() - third.Sum() - after;
		for (var i = 3; i <= RelatedCount; i++)
		{
			var path = $"lib/r{i}.py";
			rest -= Add(path, LinesNumberedTo(path, rest / (RelatedCount - i + 1), (char)('a' + i))).Sum();
		}
		Assert.Equal(0, rest);
		return files;
	}

	[Fact]
	public void Parity_AtTheRealLimits_TheContextFillsExactlyMaxContextBytes()
	{
		var budget = DiffStep.Constant("MAX_CONTEXT_BYTES");
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(RelatedFiles(budget));
		var head = repo.Commit(new() { ["src/app.py"] = App });

		var split = Run(repo, head);

		Assert.Equal((budget, 2), (ContextLog(split).Context, ContextLog(split).LeftOut));
		Assert.Equal([$"lib/r_after.py ({Named})"], Headers(split).Where(header => header.StartsWith("lib/r_", StringComparison.Ordinal)));
	}

	[Fact]
	public void Parity_AtTheRealLimits_TheContextFillsExactlyWhatTheBiggestBatchLeavesOfMaxTotalBytes()
	{
		// A diff whose one batch is over MAX_TOTAL_BYTES - MAX_CONTEXT_BYTES, so what's left of the total is the context's budget.
		var docs = Lines(2700, n => $"doc {n} {new string('.', 90)}\n");
		// The same new files in a repo of their own give the same diff, so the same biggest batch.
		int biggest;
		using (var measure = new DiffRepo())
			biggest = ContextLog(measure.Split(measure.Base, measure.Commit(new() { ["docs/big.md"] = docs, ["src/app.py"] = App }))).Biggest;
		var budget = DiffStep.Constant("MAX_TOTAL_BYTES") - biggest;
		Assert.True(budget < DiffStep.Constant("MAX_CONTEXT_BYTES"), $"{biggest}");
		using var repo = new DiffRepo();
		repo.Base = repo.Commit(RelatedFiles(budget));
		var head = repo.Commit(new() { ["docs/big.md"] = docs, ["src/app.py"] = App });

		var split = Run(repo, head);

		Assert.Equal((budget, 3, biggest), ContextLog(split));
		Assert.Equal([$"lib/r_after.py ({Named})"], Headers(split).Where(header => header.StartsWith("lib/r_", StringComparison.Ordinal)));
	}

	[Fact]
	public void Parity_AtTheRealLimits_TheContextTakesExactlyMaxContextPieces()
	{
		// Files of 1,400 short lines, no two of which share a piece, by lines, but for the second, whose lines with the first's come to a
		// line past MAX_PIECE_LINES, and the fifth, whose lines with the fourth's come to it exactly: so the one past MAX_CONTEXT_PIECES is
		// left out, well within the bytes.
		var pieces = DiffStep.Constant("MAX_CONTEXT_PIECES");
		using var repo = new DiffRepo();
		var head = repo.Commit(Enumerable.Range(0, pieces + 2).ToDictionary(i => $"src/m{i:D2}.py",
			i => (object?)Lines(i switch { 1 => MaxPieceLines - 1401, 4 => MaxPieceLines - 1402, _ => 1400 }, n => $"{i}\n")));

		var split = Run(repo, head);

		Assert.Equal(pieces, ContextOf(split).Count);
		Assert.Equal(1, ContextLog(split).LeftOut);
		Assert.Contains("==> src/m04.py", ContextOf(split).Values.ElementAt(3), StringComparison.Ordinal);
	}
}
