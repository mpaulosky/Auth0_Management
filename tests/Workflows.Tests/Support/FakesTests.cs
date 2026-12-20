namespace Workflows.Tests.Support;

// The fakes are bash scripts, so a PATH with one on it needs bash too. Without bash a Python step's call to the fake fails as an API
// failure would, and a test expecting that failure would pass with the tool missing.
public class FakesTests
{
	[Theory]
	[InlineData("RoutedGh")]
	[InlineData("PullDescription")]
	[InlineData("ThreadPages")]
	[InlineData("RenderingGh")]
	public void OnPath_WithNoBashOnPath_FailsNamingBashAndHowToInstallIt(string fake)
	{
		var failure = Record.Exception(() => Fakes.OnPath(fake, "/nonexistent/workflows-tests"));

		Assert.NotNull(failure);
		Assert.Contains("bash is required and isn't on PATH", failure.Message, StringComparison.Ordinal);
		Assert.Contains("install", failure.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void OnPath_WithBashOnPath_PutsTheFakesFolderFirst()
	{
		var path = Fakes.OnPath("RoutedGh", Environment.GetEnvironmentVariable("PATH"));

		Assert.StartsWith(Fakes.Folder("RoutedGh") + System.IO.Path.PathSeparator, path, StringComparison.Ordinal);
	}
}
