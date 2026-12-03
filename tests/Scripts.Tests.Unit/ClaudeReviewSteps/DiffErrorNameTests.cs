using System.ComponentModel;
using System.Runtime.Versioning;

using Baseline.ReviewSteps;

namespace Scripts.Tests.Unit.ClaudeReviewSteps;

// The Python error name the diff step's warnings give for an exception (#7 part C2): the name of the OSError subclass Python raises
// for the same failure, so a warning reads as the Python's does.
[SupportedOSPlatform("linux")]
public sealed class DiffErrorNameTests
{
	[Theory]
	[InlineData(2, "FileNotFoundError")]
	[InlineData(1, "PermissionError")]
	[InlineData(13, "PermissionError")]
	[InlineData(20, "NotADirectoryError")]
	[InlineData(21, "IsADirectoryError")]
	[InlineData(5, "OSError")]
	[InlineData(8, "OSError")]
	public void OsErrorName_IsTheSubclassPythonRaisesForTheErrno(int errno, string name) => Assert.Equal(name, Fs.OsErrorName(errno));

	public static TheoryData<Exception, string> Errors => new()
	{
		{ new Win32Exception(13), "PermissionError" },
		{ new Win32Exception(2), "FileNotFoundError" },
		{ new FileNotFoundException("x"), "FileNotFoundError" },
		{ new DirectoryNotFoundException("x"), "FileNotFoundError" },
		{ new UnauthorizedAccessException("x"), "PermissionError" },
		{ new IOException("x"), "OSError" },
		{ new AggregateException(new Win32Exception(20)), "NotADirectoryError" },
		{ new AggregateException(new IOException("a"), new IOException("b")), "AggregateException" },
		{ new KeyNotFoundException("x"), "KeyError" },
		{ new InvalidOperationException("x"), "InvalidOperationException" },
	};

	[Theory]
	[MemberData(nameof(Errors))]
	public void ErrorName_IsThePythonErrorTheExceptionStandsFor(Exception error, string name) => Assert.Equal(name, Diff.ErrorName(error));
}
