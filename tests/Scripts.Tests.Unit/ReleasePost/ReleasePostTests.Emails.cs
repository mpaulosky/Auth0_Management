using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Baseline.Tests;

// The AI summary's email redaction (#57): every match of pin_email's pattern that its allowlist doesn't cover becomes "[email address removed]",
// in the summary only. The pattern is read from .github/ci/tests/config-pins.test.sh, so these tests copy the repo's own file into the run's
// folder. The addresses outside the allowlist are put together at run time, so this file holds none for pin_email to find.
public sealed partial class ReleasePostTests
{
	static readonly string Outside = "someone" + "@" + "mail.example.co.uk";
	static readonly string OtherOutside = "a.b" + "@" + "example.co.uk";

	// The repo's own config-pins.test.sh, copied to where WritePost reads it under root.
	static void CopyEmailPin(string root)
	{
		var target = Path.Join(root, ReleasePost.EmailPinFile);
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		File.Copy(global::Repo.Path(ReleasePost.EmailPinFile), target);
	}

	// pin_email's pattern, as the shell script defines it.
	static string PinEmailPattern()
	{
		var line = File.ReadLines(global::Repo.Path(ReleasePost.EmailPinFile)).Single(line => line.StartsWith("EMAIL_OUTSIDE_ALLOWLIST='", StringComparison.Ordinal));
		return line["EMAIL_OUTSIDE_ALLOWLIST='".Length..^1];
	}

	static UrlOpen SummaryOf(string text) => (_, _) =>
			FakeResponse(new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }) }.ToJsonString());

	// The post's ## Summary section, up to the PR description.
	static string SummarySection(string post) => post[Index(post, "## Summary")..Index(post, "## PR description")];

	[Fact]
	public void EmailPattern_TheRepoPinSource_IsPinEmailsPattern()
	{
		var pattern = ReleasePost.EmailPattern(ReleasePost.ReadText(global::Repo.Path(ReleasePost.EmailPinFile)));

		Assert.Equal(PinEmailPattern(), pattern.ToString());
		Assert.Matches(pattern, $"Contact {Outside}.");
		Assert.DoesNotMatch(pattern, "Contact dev@example.com or 12345+someone@users.noreply.github.com.");
	}

	[Theory]
	[InlineData("pin_email() { unmatched \"$OTHER\" x; }\nEMAIL_OUTSIDE_ALLOWLIST='a@b'\n")]
	[InlineData("EMAIL_OUTSIDE_ALLOWLIST='a@b'\n")]
	[InlineData("pin_email() { unmatched \"$EMAIL_OUTSIDE_ALLOWLIST\" x; }\nEMAIL_OUTSIDE_ALLOWLIST='a'\nEMAIL_OUTSIDE_ALLOWLIST='b'\n")]
	public void EmailPattern_NoSingleDefinition_Throws(string source) =>
			Assert.Throws<InvalidDataException>(() => ReleasePost.EmailPattern(source));

	[Fact]
	public void RedactEmails_AnAddressOutsideTheAllowlist_ReplacesTheWholeAddress()
	{
		var pattern = ReleasePost.EmailPattern(ReleasePost.ReadText(global::Repo.Path(ReleasePost.EmailPinFile)));

		var redacted = ReleasePost.RedactEmails($"Ask {Outside}, {OtherOutside} or dev@example.com.", pattern, out var count);

		Assert.Equal("Ask [email address removed], [email address removed] or dev@example.com.", redacted);
		Assert.Equal(2, count);
	}

	[Fact]
	public void Run_SummaryHoldsAnAddressOutsideTheAllowlist_ReplacesItAndLogsOnlyTheCount()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf($"Mail {Outside} or {OtherOutside} for access."));
		var summary = SummarySection(PostText(tmp));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), PostText(tmp));
		Assert.DoesNotContain("someone", summary);
		Assert.DoesNotContain("example.co.uk", summary);
		Assert.Equal(2, Count(summary, "email address removed"));
		Assert.Contains("::notice::Replaced 2 email addresses in the AI summary.", output);
		Assert.DoesNotContain("example.co.uk", output);
		Assert.DoesNotContain("someone", output);
	}

	[Fact]
	public void Run_SummaryHoldsOnlyAllowedAddresses_KeepsThemAndLogsNothing()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		const string Text = "Thanks to 12345+someone@users.noreply.github.com, noreply@anthropic.com and dev@example.com.";

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf(Text));

		Assert.Contains(Text, SummarySection(PostText(tmp)));
		Assert.DoesNotContain("email address", output);
	}

	[Fact]
	public void Run_DescriptionHoldsAnAddress_LeavesItForThePrDescriptionCheck()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);
		FakeGitHub gh = new();
		gh.Pulls[42]["body"] = $"Ask {Outside} for access.";

		Run(tmp, gh: gh, apiKey: "sk-test", urlopen: SummaryOf($"Ask {Outside}."));
		var post = PostText(tmp);

		Assert.Contains($"Ask {Outside} for access.", post);
		Assert.DoesNotContain(Outside, SummarySection(post));
	}

	[Fact]
	public void Run_SummaryHoldsAnAddressAsAnEntity_LeavesNoAddressInThePost()
	{
		MakeRepo(tmp);
		CopyEmailPin(tmp);

		Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("Mail someone&#64;mail.example.co.uk or a.b&commat;example.co.uk."));

		Assert.DoesNotMatch(new Regex(PinEmailPattern()), PostText(tmp));
	}

	[Fact]
	public void Run_NoPinSource_WritesThePostWithoutTheSummary()
	{
		MakeRepo(tmp);

		var output = Run(tmp, apiKey: "sk-test", urlopen: SummaryOf("This release adds a dark theme."));
		var post = PostText(tmp);

		Assert.DoesNotContain("## Summary", post);
		Assert.Contains("No AI summary.", post);
		Assert.Contains($"::warning::Could not read pin_email's pattern from {ReleasePost.EmailPinFile}", output);
	}
}
