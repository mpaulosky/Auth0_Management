using System.Text;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// The #197 pin reads README.md, docs/README.md and docs/index.html without the blocks a release writes (#213), so where it finds those blocks
// has to agree with where ReleasePost does, in every layout: Zoe's F1 was a docs/index.html whose BLOGS_HTML START followed a RELEASES_HTML
// END on its line, which the pin's first version stripped and ReleasePost doesn't. Each case below is a layout of one of those files naming
// the instructions file. It runs the real pin (config-pins.test.sh --releases-only) over it, then the real release (UpdateTables), then the
// pin again, and checks that the pin fails exactly when the release leaves the name in place: so a change to either side's matching that
// makes them disagree fails here. {p} is the path; {r}, {h}, {b} and {l} open a RELEASES, RELEASES_HTML, BLOGS_HTML and legacy BLOG block
// as the release writes them (the HTML ones indented), and {/r}, {/h}, {/b} and {/l} close them.
public sealed partial class ReleasePostTests
{
	// What a release does to a name in the layout. Overwritten: it writes over it, so the pin passes before and after. Kept: it leaves it,
	// so the pin fails before and after. Dropped: it deletes it without writing anything in its place, as it does a legacy BLOG block or
	// a docs/README.md that isn't README.md's copy; the pin still fails before, as text a release didn't write, and passes after.
	public enum ReleaseFate { Overwritten, Kept, Dropped }

	static string Layout(string layout) => layout
			.Replace("{p}", CopilotInstructions, StringComparison.Ordinal)
			.Replace("{r}", "<!-- RELEASES_START -->", StringComparison.Ordinal)
			.Replace("{/r}", "<!-- RELEASES_END -->", StringComparison.Ordinal)
			.Replace("{h}", "        <!-- RELEASES_HTML_START -->", StringComparison.Ordinal)
			.Replace("{/h}", "        <!-- RELEASES_HTML_END -->", StringComparison.Ordinal)
			.Replace("{b}", "        <!-- BLOGS_HTML_START -->", StringComparison.Ordinal)
			.Replace("{/b}", "        <!-- BLOGS_HTML_END -->", StringComparison.Ordinal)
			.Replace("{l}", "<!-- BLOG_START -->", StringComparison.Ordinal)
			.Replace("{/l}", "<!-- BLOG_END -->", StringComparison.Ordinal);

	// The pin's own pattern, read from config-pins.test.sh's one *_SYNC_PATTERN line, so this file holds none of it, not even the
	// variable's name, which the pin forbids too. A method, not a static field: if the line can't be read, only the tests that use it
	// fail, rather than the type initializer and with it every test in this partial class.
	static Regex SyncPinPattern() => new(
			Regex.Matches(File.ReadAllText(Path.Join(global::Repo.Root, ".github", "ci", "tests", "config-pins.test.sh")),
					"^[A-Z]+_SYNC_PATTERN='([^']+)'$", RegexOptions.Multiline).Single().Groups[1].Value,
			RegexOptions.CultureInvariant);

	// config-pins.test.sh --releases-only over root, after git add -A: 0 when the pin passes and 1 when it fails.
	static int ReleasePins(string root)
	{
		var (added, error) = Bash(root, "git -c core.autocrlf=false add -A");
		Assert.True(added == 0, error);
		var (code, output) = Bash(root, "bash \"$1\" --releases-only .", Path.Join(global::Repo.Root, ".github", "ci", "tests", "config-pins.test.sh"));
		Assert.True(code is 0 or 1, output);
		return code;
	}

	[Theory]
	// README.md: every RELEASES block, wherever its START is on its line, two on one line, and with \r\n line breaks.
	[InlineData("README.md", "# A\n{r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "# A\n{r}\nx\n{/r}\nmid\n{r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "Intro {r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "{r} x {/r}{r} | v1 | Remove {p} | {/r}\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "# A\r\n{r}\r\n| v1 | Remove {p} |\r\n{/r}\r\n", ReleaseFate.Overwritten)]
	// The markers stay between the text either side of a block, so it doesn't join into a name.
	[InlineData("README.md", "copilot{r}\nx\n{/r}-sync\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "copilot{r}\nx\n{/r}sync\n", ReleaseFate.Overwritten)]
	// Outside a block, between two, after a START nested in a block (it ends at the first END), a START with no END, an END before its
	// START, and the other file's block.
	[InlineData("README.md", "# A\nRemove {p}\n{r}\nx\n{/r}\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{r}\nx\n{/r}\nRemove {p}\n{r}\nx\n{/r}\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{r}\nx\n{r}\ny\n{/r}\nRemove {p}\n{/r}\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{r}\n| v1 | Remove {p} |\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{/r}\nRemove {p}\n{r}\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{h}\n<td>Remove {p}</td>\n{/h}\n", ReleaseFate.Kept)]
	// UpdateReadme drops each legacy BLOG block, with a "## Dev Blog" heading and the spaces after it (Unicode ones too), before it looks
	// for RELEASES blocks: a START inside one starts none, and the text either side of one joins.
	[InlineData("README.md", "{l}\nold\n{/l}\n{r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Overwritten)]
	[InlineData("README.md", "{l}\n{r}\n{/l}\nRemove {p}\n{/r}\n", ReleaseFate.Kept)]
	[InlineData("README.md", "copilot{l}\nx\n{/l}\n-sync\n", ReleaseFate.Kept)]
	[InlineData("README.md", "{l}\nRemove {p}\n{/l}\n", ReleaseFate.Dropped)]
	[InlineData("README.md", "{r}\n{l}\nRemove {p}\n{/l}\n{/r}\n", ReleaseFate.Dropped)]
	[InlineData("README.md", "## Dev Blog {p}\n\n{l}\nx\n{/l}\n", ReleaseFate.Dropped)]
	[InlineData("README.md", "{r}\n## Dev Blog {p}\n\u00a0{l}\nx\n{/l}\n{/r}\n", ReleaseFate.Dropped)]
	[InlineData("README.md", "{r}\n## Dev Blog {p}\n\u001f{l}\nx\n{/l}\n{/r}\n", ReleaseFate.Dropped)]
	// docs/README.md is read as README.md is, and the release rewrites all of it as README.md's copy.
	[InlineData("docs/README.md", "# A\n{r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Overwritten)]
	[InlineData("docs/README.md", "# A\nRemove {p}\n", ReleaseFate.Dropped)]
	// docs/index.html: the first RELEASES_HTML block whose START begins a line (after spaces or tabs; \r\n and a lone \r are line breaks),
	// then the first BLOGS_HTML one in what that leaves. The END can be anywhere.
	[InlineData("docs/index.html", "<main>\n{h}\n<td>Remove {p}</td>\n{/h}\n{b}\n<p>Removes {p}.</p>\n{/b}\n</main>\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "{b}\n<p>Removes {p}.</p>\n{/b}\n{b}\nx\n{/b}\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "<main>\r\n{b}\r\n<p>Removes {p}.</p>\r\n{/b}\r\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "<p>x</p>\r{b}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "\t<!-- BLOGS_HTML_START -->\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "  <!-- BLOGS_HTML_START -->\n<p>Removes {p}.</p> <!-- BLOGS_HTML_END --> tail\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "{b}\n{h}\nx\n{/h}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Overwritten)]
	[InlineData("docs/index.html", "{b}\n{h}\nx\n{/b}\n<td>Remove {p}</td>\n{/h}\n", ReleaseFate.Overwritten)]
	// A second block, a START after other text on its line (after the END of a block the release replaced, Zoe's F1, in either order),
	// after a no-break space or a byte order mark, a START nested in a block, a BLOGS_HTML START inside the RELEASES_HTML block the
	// release replaces first, a START with no END, text after an END on its line, and the README's block.
	[InlineData("docs/index.html", "{b}\nx\n{/b}\n{b}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{h}\nx\n{/h}\n{h}\n<td>Remove {p}</td>\n{/h}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "<p>See <!-- BLOGS_HTML_START --> {p} <!-- BLOGS_HTML_END --></p>\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{h}\nx\n{/h} {b}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{b}\nx\n{/b} {h}\n<td>Remove {p}</td>\n{/h}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "<p>x</p>\r{b}\nx\n{/b}\n{b}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "\u00a0<!-- BLOGS_HTML_START -->\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "\uFEFF<!-- BLOGS_HTML_START -->\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{b}\nx\n{b}\ny\n{/b}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{h}\n{b}\nx\n{/h}\n<p>Removes {p}.</p>\n{/b}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{b}\n<p>Removes {p}.</p>\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{b}\nx\n<!-- BLOGS_HTML_END --> {p}\n", ReleaseFate.Kept)]
	[InlineData("docs/index.html", "{r}\n| v1 | Remove {p} |\n{/r}\n", ReleaseFate.Kept)]
	public void UpdateTables_ALayoutOfAFileItWrites_TheReleasePinFailsExactlyWhenTheNameIsntWrittenOver(string file, string layout, ReleaseFate fate)
	{
		var root = Path.Join(tmp, "repo");
		var path = Path.Join(root, file);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		Directory.CreateDirectory(Path.Join(root, "docs", "blogs"));
		File.WriteAllBytes(path, ReleasePost.Utf8.GetBytes(Layout(layout)));
		var (init, error) = Bash(root, "git init -q");
		Assert.True(init == 0, error);

		var before = ReleasePins(root);
		var named = Release(root);
		// The file as the release left it, read by the pin and released again, as the next release would: they agree too. A README START
		// with no END is one where the second differs from the first: the release adds a Releases section, whose END closes that block.
		var after = ReleasePins(root);
		var namedAgain = Release(root);

		var expected = fate switch
		{
			ReleaseFate.Overwritten => (Pin: 0, Named: false),
			ReleaseFate.Kept => (Pin: 1, Named: true),
			_ => (Pin: 1, Named: false),
		};
		Assert.Equal(expected, (before, named));
		Assert.Equal(after == 1, namedAgain);
	}

	// The pin prints a file that isn't strict UTF-8 as it is, with no block exempt, because the release can't have written it (#218):
	// ReadText refuses the same bytes, so UpdateTables stops before it writes. Both sides are run on the bytes .NET's decoder and perl's
	// lenient one disagree on (a surrogate, a code point past U+10FFFF, a 5-byte sequence) and on a lone 0xff, so a ReadText that began
	// to replace bad bytes, and so let the release write over the block the pin still fails, fails here.
	[Theory]
	[InlineData("README.md", new byte[] { 0xff })]
	[InlineData("README.md", new byte[] { 0xed, 0xa0, 0x80 })]
	[InlineData("README.md", new byte[] { 0xf4, 0x90, 0x80, 0x80 })]
	[InlineData("README.md", new byte[] { 0xf8, 0x88, 0x80, 0x80, 0x80 })]
	[InlineData("docs/index.html", new byte[] { 0xff })]
	[InlineData("docs/index.html", new byte[] { 0xed, 0xa0, 0x80 })]
	public void UpdateTables_AFileThatIsntUtf8_StopsTheRelease_AndTheReleasePinFailsBeforeAndAfter(string file, byte[] bad)
	{
		var (root, path) = RepoWith(file, bad);
		var written = File.ReadAllBytes(path);

		var before = ReleasePins(root);
		var stopped = Record.Exception(() => Release(root));
		var after = ReleasePins(root);

		Assert.Equal((1, 1), (before, after));
		Assert.IsType<DecoderFallbackException>(stopped);
		Assert.Throws<DecoderFallbackException>(() => ReleasePost.ReadText(path));
		Assert.Equal(written, File.ReadAllBytes(path));
	}

	// The control: a noncharacter (U+FFFE) is strict UTF-8 to both, so the block is the release's to write and the pin passes.
	[Theory]
	[InlineData("README.md")]
	[InlineData("docs/index.html")]
	public void UpdateTables_AFileWithANoncharacter_IsReleased_AndTheReleasePinPasses(string file)
	{
		var (root, _) = RepoWith(file, [0xef, 0xbf, 0xbe]);

		var before = ReleasePins(root);
		var named = Release(root);

		Assert.Equal((0, false), (before, named));
		Assert.Equal(0, ReleasePins(root));
	}

	// A repo whose file holds the bytes, then a block the release writes over that names the instructions file.
	(string Root, string Path) RepoWith(string file, byte[] bytes)
	{
		var root = Path.Join(tmp, "repo");
		var path = Path.Join(root, file);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		Directory.CreateDirectory(Path.Join(root, "docs", "blogs"));
		var block = file == "README.md" ? "\n{r}\n| v1 | Remove {p} |\n{/r}\n" : "\n{b}\n<p>Removes {p}.</p>\n{/b}\n";
		File.WriteAllBytes(path, [.. bytes, .. ReleasePost.Utf8.GetBytes(Layout(block))]);
		var (init, error) = Bash(root, "git init -q");
		Assert.True(init == 0, error);
		return (root, path);
	}

	// Runs the release's UpdateTables over root: true when README.md, docs/README.md or docs/index.html still names the tooling after it.
	static bool Release(string root)
	{
		ReleasePost.UpdateTables(Repo, new FakeGitHub(), root, log: new StringWriter());
		var pattern = SyncPinPattern();
		return new[] { "README.md", "docs/README.md", "docs/index.html" }
				.Any(name => File.Exists(Path.Join(root, name)) && pattern.IsMatch(ReleasePost.ReadText(Path.Join(root, name))));
	}
}
