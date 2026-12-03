using System.Numerics;
using System.Text;

namespace Baseline.PostReview.Tests;

// The answer check's parts (post_claude_review.cs answer, #7 part D), each as Python reads it: json.loads and json.dumps (PyValue), the
// posixpath functions read_whole matches a Read's path with (PosixPath), str.isdigit() and str.split(), and the comparison that finds a
// quoted secret. The workflow tests hold the whole step's runs to the Python's (AnswerPortTests).
public sealed partial class PostClaudeReviewTests
{
	static OrderedDictionary<string, object?> Object(object? value) => Assert.IsType<OrderedDictionary<string, object?>>(value);

	static string ErrorName(Action action) => Assert.Throws<PyError>(action).Name;

	[Theory]
	[InlineData("NaN")]
	[InlineData("Infinity")]
	[InlineData("-Infinity")]
	[InlineData("1.0")]
	[InlineData("1e2")]
	[InlineData("-0.5E-3")]
	[InlineData("1e400")]
	public void Loads_ANumberWithAFractionOrExponentOrAConstant_IsAFloat(string text) =>
		Assert.Equal(double.Parse(text.Replace("1e400", "Infinity", StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture),
			Assert.IsType<double>(PyValue.Loads(text)));

	[Theory]
	[InlineData("0", "0")]
	[InlineData("-0", "0")]
	[InlineData("12345678901234567890123", "12345678901234567890123")]
	public void Loads_AnIntegerWithoutAFraction_IsAnInt(string text, string value) =>
		Assert.Equal(BigInteger.Parse(value, System.Globalization.CultureInfo.InvariantCulture), Assert.IsType<BigInteger>(PyValue.Loads(text)));

	[Fact]
	public void Loads_AnIntegerOf4300Digits_IsReadAndOneOf4301IsAValueError()
	{
		Assert.IsType<BigInteger>(PyValue.Loads("-" + new string('9', 4300)));

		Assert.Equal("ValueError", ErrorName(() => PyValue.Loads(new string('9', 4301))));
	}

	[Fact]
	public void Loads_ASurrogateEscape_StaysAloneUnlessPaired()
	{
		Assert.Equal("a\ud800b", PyValue.Loads("\"a\\ud800b\""));
		Assert.Equal("\udc00\ud800", PyValue.Loads("\"\\udc00\\ud800\""));
		Assert.Equal("\U0001F600", PyValue.Loads("\"\\ud83d\\ude00\""));
	}

	[Fact]
	public void Loads_ARepeatedKey_KeepsItsFirstPlaceAndTakesItsLastValue()
	{
		var dict = Object(PyValue.Loads("""{"a": 1, "b": 2, "a": 3}"""));

		Assert.Equal(["a", "b"], dict.Keys);
		Assert.Equal(new BigInteger(3), dict["a"]);
	}

	[Theory]
	[InlineData("\uFEFF{}")]
	[InlineData("\"a\u0001\"")]
	[InlineData("\"\\x\"")]
	[InlineData("\"\\u12g4\"")]
	[InlineData("[1,]")]
	[InlineData("{\"a\": 1,}")]
	[InlineData("{1: 2}")]
	[InlineData("01")]
	[InlineData("1.")]
	[InlineData("-")]
	[InlineData("nan")]
	[InlineData("\f1")]
	[InlineData("[] []")]
	[InlineData("")]
	[InlineData("\"a")]
	public void Loads_TextPythonsJsonRefuses_IsAJsonDecodeError(string text) =>
		Assert.Equal("JSONDecodeError", ErrorName(() => PyValue.Loads(text)));

	[Fact]
	public void Loads_NestingPastMaxDepth_IsARecursionError()
	{
		Assert.IsType<List<object?>>(PyValue.Loads(new string('[', PyValue.MaxDepth) + new string(']', PyValue.MaxDepth)));

		Assert.Equal("RecursionError", ErrorName(() => PyValue.Loads(new string('[', PyValue.MaxDepth + 1) + new string(']', PyValue.MaxDepth + 1))));
	}

	[Fact]
	public void Dumps_WritesAsciiWithPythonsSeparatorsAndEscapes()
	{
		var value = PyValue.Of(("a", new List<object?> { null, true, false, new BigInteger(-12) }), ("\u00e9", "\"\\/\b\f\n\r\t\u0001\u007f\ud800\U0001F600~"));

		Assert.Equal("""{"a": [null, true, false, -12], "\u00e9": "\"\\/\b\f\n\r\t\u0001\u007f\ud800\ud83d\ude00~"}""", PyValue.Dumps(value));
	}

	[Theory]
	[InlineData("", ".")]
	[InlineData("/", "/")]
	[InlineData("//", "//")]
	[InlineData("///", "/")]
	[InlineData("//a//b/", "//a/b")]
	[InlineData("///a/./b", "/a/b")]
	[InlineData("a/../..", "..")]
	[InlineData("../a/../../b", "../../b")]
	[InlineData("/../a", "/a")]
	[InlineData("./", ".")]
	[InlineData("a/b/..", "a")]
	public void NormPath_MatchesPosixpath(string path, string normal) => Assert.Equal(normal, PosixPath.NormPath(path));

	[Theory]
	[InlineData("a/b", "a", "b")]
	[InlineData("a//b", "a", "b")]
	[InlineData("//b", "//", "b")]
	[InlineData("/b", "/", "b")]
	[InlineData("b", "", "b")]
	[InlineData("a/b/", "a/b", "")]
	public void DirNameAndBaseName_MatchPosixpath(string path, string head, string tail)
	{
		Assert.Equal(head, PosixPath.DirName(path));
		Assert.Equal(tail, PosixPath.BaseName(path));
	}

	[Theory]
	[InlineData(".", "INDEX", "./INDEX")]
	[InlineData("/", "INDEX", "/INDEX")]
	[InlineData("a", "INDEX", "a/INDEX")]
	public void Join_MatchesPosixpath(string folder, string name, string path) => Assert.Equal(path, PosixPath.Join(folder, name));

	[Fact]
	public void Hash_EqualKeysAreTheOnesPythonsDictFindsAlike()
	{
		Assert.Equal(PyValue.Hash(BigInteger.One), PyValue.Hash(1.0));
		Assert.Equal(PyValue.Hash(BigInteger.One), PyValue.Hash(true));
		Assert.Equal(PyValue.Hash(BigInteger.Zero), PyValue.Hash(false));
		Assert.Equal(PyValue.Hash(BigInteger.Pow(10, 16)), PyValue.Hash(1e16));
		Assert.Equal(PyValue.Hash(double.NaN), PyValue.Hash(double.NaN));
		Assert.NotEqual(PyValue.Hash("1"), PyValue.Hash(BigInteger.One));
		Assert.NotEqual(PyValue.Hash(1.5), PyValue.Hash(BigInteger.One));
		Assert.NotEqual(PyValue.Hash(null), PyValue.Hash(""));
		Assert.Equal("TypeError", ErrorName(() => PyValue.Hash(new List<object?>())));
		Assert.Equal("TypeError", ErrorName(() => PyValue.Hash(PyValue.Of())));
	}

	[Fact]
	public void Truthy_IsPythonsBool()
	{
		Assert.All(new object?[] { null, false, BigInteger.Zero, 0.0, "", new List<object?>(), PyValue.Of() }, value => Assert.False(PyValue.Truthy(value)));
		Assert.All(new object?[] { true, BigInteger.MinusOne, double.NaN, " ", new List<object?> { null }, PyValue.Of(("a", null)) },
			value => Assert.True(PyValue.Truthy(value)));
	}

	[Fact]
	public void GetOrEmpty_ATrueValueThatIsntADict_IsAnAttributeError()
	{
		Assert.Empty(PyValue.GetOrEmpty(""));
		Assert.Empty(PyValue.GetOrEmpty(BigInteger.Zero));

		Assert.Equal("AttributeError", ErrorName(() => PyValue.GetOrEmpty("text")));
		Assert.Equal("AttributeError", ErrorName(() => PyValue.GetOrEmpty(new List<object?> { 1 })));
	}

	[Theory]
	[InlineData("123", true)]
	[InlineData("\u00b2", true)]
	[InlineData("\u0662", true)]
	[InlineData("\U0001D7CE", true)]
	[InlineData("", false)]
	[InlineData("1a", false)]
	[InlineData("-1", false)]
	[InlineData(" 1", false)]
	[InlineData("\u2155", false)]
	public void IsDigit_IsPythonsStrIsdigit(string text, bool digit) => Assert.Equal(digit, AnswerCheck.IsDigit(text));

	[Fact]
	public void Split_SplitsAtEachRunOfPythonsWhitespace() =>
		Assert.Equal(["a", "b", "c", "d"], AnswerCheck.Split(" \ta\u3000\u3000b\u001cc\u0085d \n"));

	[Fact]
	public void LettersAndDigits_NormalizesBetweenSurrogatesAndKeepsAsciiLettersAndDigits()
	{
		List<int> points = ['\uFF21', 'b', 0xD800, 'c', '\u0301', '-', '1', 0x1D7CE, 0xDFFF];

		Assert.Equal("Ab10", AnswerCheck.LettersAndDigits(points, NormalizationForm.FormKC));
		Assert.Equal("Abc10", AnswerCheck.LettersAndDigits(points, NormalizationForm.FormKD));
		Assert.Equal("", AnswerCheck.LettersAndDigits(['\u00e9'], NormalizationForm.FormKC));
		Assert.Equal("e", AnswerCheck.LettersAndDigits(['\u00e9'], NormalizationForm.FormKD));
	}

	const string LeakSecret = "sk-ant-" + "oat01-" + "u8jzPde0IgxL4GncfBA3pTJSXKhoY6HNbrMQ7VRCFsWwOv29DilytaqE1Z5kUm";

	[Theory]
	// Sixteen characters in a row of the secret's body are a quote; fifteen aren't.
	[InlineData(13, 16, true)]
	[InlineData(13, 15, false)]
	[InlineData(50, 16, true)]
	// The token's public prefix isn't secret.
	[InlineData(0, 15, false)]
	public void QuotesASecret_SixteenCharactersOfItsSecretPart(int start, int length, bool quotes)
	{
		var answer = PyValue.Of(("summary", "x " + LeakSecret.Substring(start, length) + " y"), ("findings", new List<object?>()));

		Assert.Equal(quotes, AnswerCheck.QuotesASecret(answer, [LeakSecret]));
	}

	[Fact]
	public void QuotesASecret_ASecretWithoutATokensShape_IsComparedStripped()
	{
		var secret = "  plain-secret-value-0123456789  ";

		Assert.True(AnswerCheck.QuotesASecret(PyValue.Of(("summary", "secretvalue01234")), [secret]));
		Assert.False(AnswerCheck.QuotesASecret(PyValue.Of(("summary", "secretvalue0123")), [secret]));
	}

	[Fact]
	public void QuotesASecret_ReadsKeysAndFindingsLinesAsCharacters()
	{
		var window = LeakSecret.Substring(13, 16);
		var findings = window.Select(c => (object?)PyValue.Of(("path", "a"), ("line", new BigInteger(c)), ("body", "b"))).ToList();

		Assert.True(AnswerCheck.QuotesASecret(PyValue.Of((window, "v")), [LeakSecret]));
		Assert.True(AnswerCheck.QuotesASecret(PyValue.Of(("summary", "s"), ("findings", findings)), [LeakSecret]));
	}

	[Fact]
	public void QuotesASecret_AJwtsSignatureIsItsSecretPart()
	{
		var jwt = "eyJ" + "hbGciOiJIUzI1NiJ9" + "." + "eyJ" + "zdWIiOiIxMjM0NTY3ODkwIn0" + "." + "C3J2XD9GLml6EONZg8tjfIcMzSkaHedb";

		Assert.False(AnswerCheck.QuotesASecret(PyValue.Of(("summary", jwt[..^32])), [jwt]));
		Assert.True(AnswerCheck.QuotesASecret(PyValue.Of(("summary", jwt[^16..])), [jwt]));
	}

	[Theory]
	[InlineData(100, 100)]
	[InlineData(10_000, 10_000)]
	public void QuotedWithin_TextThatFits_IsKept(int length, int share) =>
		Assert.Equal(new string('a', length), AnswerCheck.QuotedWithin(new string('a', length), share));

	[Fact]
	public void QuotedWithin_CutsAtALinesEndAsAQuoteClosingAnOpenComment()
	{
		var text = "one <!-- x\r\ntwo\rthree\n\n" + new string('z', 400);

		var cut = AnswerCheck.QuotedWithin(text, 230);

		Assert.StartsWith("> one <!-- x\n> two\n> three\n>", cut, StringComparison.Ordinal);
		Assert.Contains(" -->\n\n_This batch's text was cut here", cut, StringComparison.Ordinal);
		Assert.DoesNotContain("zzz", cut, StringComparison.Ordinal);
	}

	[Fact]
	public void QuotedWithin_ALongFirstLine_IsCutInCodePoints()
	{
		var cut = AnswerCheck.QuotedWithin(string.Concat(Enumerable.Repeat("\U0001F600", 300)), 200);
		var quote = cut[..cut.IndexOf("\n\n", StringComparison.Ordinal)];

		// The budget, 200 less the note and the comment's closer, counts each emoji once, and none is split.
		Assert.Equal("> " + string.Concat(Enumerable.Repeat("\U0001F600", 200 - 102 - 4 - 2)), quote);
	}

	[Theory]
	[InlineData(1024, 0)]
	[InlineData(1025, 1)]
	public void RedactPath_ALongRunWithACredentialStart_IsKeptUpToMaxPath(int length, int count)
	{
		var name = "tests/test_eyJ" + new string('a', 130) + ".py";
		var path = name + new string('b', length - name.Length);

		Assert.Equal((count == 0 ? path : "tests/" + PostClaudeReview.Redacted, count), PostClaudeReview.RedactPath(path));
	}

	// The same name RedactPath keeps up to MaxPath, RedactCredentials replaces at any length: its eyJ run is past MaxTokenRun, so the
	// test above holds RedactPath to a rule of its own, not to a name neither rule would touch.
	[Theory]
	[InlineData(1023)]
	[InlineData(1024)]
	[InlineData(1025)]
	public void RedactCredentials_TheLongRunRedactPathKeeps_IsReplacedAtAnyLength(int length)
	{
		var name = "tests/test_eyJ" + new string('a', 130) + ".py";
		var path = name + new string('b', length - name.Length);

		Assert.Equal(("tests/" + PostClaudeReview.Redacted, 1), PostClaudeReview.RedactCredentials(path));
	}
}
