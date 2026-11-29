using System.Diagnostics;

using static Baseline.Tests.CheckCentralPinsTests;

namespace Baseline.Tests;

// CheckCentralPinsTests' two tests that hold the check to a wall-clock limit: a large file read in linear time, and a global.json at its
// cap read in bounded time and memory. They run alone, in ReleasePostTimingTests' collection, after the parallel tests: beside them, the
// suite's other tests (and their garbage collections, which pause every thread) can stretch one run past its limit on a loaded machine.
[Collection(nameof(ReleasePostTimingTests))]
public sealed class CheckCentralPinsTimingTests : IDisposable
{
	// A folder of the test's own, resolved as the script resolves --root (a temp folder may be under a symlink, /tmp on macOS).
	readonly string tmp = PyPath.Resolve(Directory.CreateTempSubdirectory("check-central-pins.").FullName);

	public void Dispose() => Directory.Delete(tmp, true);

	[Fact]
	public void Check_LargeText_ReadsItInLinearTime()
	{
		// Adding each chunk of text to a string took minutes on a file this size, in the Python.
		Central(tmp, "<PackageVersion Include=\"A\" Version=\"1.0.0\" />");
		Write(Path.Join(tmp, "Text.props"), "<Project><PropertyGroup><P>" + string.Concat(Enumerable.Repeat("a\n&amp;", (Defaults.MaxBytes - 100) / 7)) + "</P></PropertyGroup></Project>");

		Assert.True(new FileInfo(Path.Join(tmp, "Text.props")).Length < Defaults.MaxBytes);
		var started = Stopwatch.StartNew();
		var problems = Check(tmp).Problems;

		Assert.True(started.Elapsed < TimeSpan.FromSeconds(10), $"took {started.Elapsed}");
		Assert.Empty(problems);
	}

	[Theory]
	[InlineData("x", 70000)]
	[InlineData("\\n", 35000)]
	[InlineData("\"a\",", 17000)]
	[InlineData("/**/", 17000)]
	[InlineData("1, ", 23000)]
	public void Check_GlobalJsonAtItsCap_ReadsItInBoundedTimeAndMemory(string piece, int count)
	{
		// The bodies: a string of x or of \n escapes left open (the first two), and the rest as they are.
		var body = (piece is "x" or "\\n" ? "\"" : "") + string.Concat(Enumerable.Repeat(piece, count));
		var text = ("{\"msbuild-sdks\": {\"S\": \"1\"}, \"x\": [" + body)[..Defaults.MaxGlobalJsonBytes];
		Write(Path.Join(tmp, "global.json"), text);
		Check(tmp);
		var allocated = GC.GetAllocatedBytesForCurrentThread();
		var started = Stopwatch.StartNew();

		Check(tmp);

		Assert.Equal(Defaults.MaxGlobalJsonBytes, text.Length);
		Assert.True(started.Elapsed < TimeSpan.FromSeconds(2), $"took {started.Elapsed}");
		// Each pass copies the text once, so the run allocates a small multiple of it, never one copy per character.
		Assert.True(GC.GetAllocatedBytesForCurrentThread() - allocated < 4 * 1024 * 1024, $"allocated {GC.GetAllocatedBytesForCurrentThread() - allocated} bytes");
	}
}
