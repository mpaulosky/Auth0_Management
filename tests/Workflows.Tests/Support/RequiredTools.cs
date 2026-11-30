namespace Workflows.Tests.Support;

/// <summary>The tools the tests run. A missing one fails the test; it's never skipped.</summary>
internal static class RequiredTools
{
	/// <summary>
	/// The full path of tool on path (this process's PATH when null). Fails the test, naming the tool and how to install it,
	/// when it isn't there.
	/// </summary>
	public static string Require(string tool, string? path = null) => throw new NotImplementedException();
}
