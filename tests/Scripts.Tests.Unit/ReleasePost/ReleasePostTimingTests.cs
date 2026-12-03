using System.Runtime.InteropServices;

namespace Baseline.Tests;

// ReleasePost's tests that the scanning stays linear: by nesting depth and length, in the code finding, and in RepoLinks.
// They run alone, after the parallel tests, so the suite's other tests don't share the machine with them. The collection is the suite's
// one for timing tests: CheckCentralPinsTimingTests and PostClaudeReviewTimingTests join it too.
[CollectionDefinition(nameof(ReleasePostTimingTests), DisableParallelization = true)]
public sealed class ReleasePostTimingCollection;

[Collection(nameof(ReleasePostTimingTests))]
public sealed class ReleasePostTimingTests
{
	// The scans are mostly regular expressions, so there's no seam to count their steps through: the tests bound a scaling ratio
	// instead (docs/PROCESS.md, S7). Each round scans the shape at n, then at 2n, and takes the ratio of the two costs; the median of
	// Rounds rounds has to be under 3. A linear scan's ratio is about 2, a quadratic one's 4.
	//
	// The cost is the thread's own CPU time, not the wall clock: wall-clock time counts the time the thread waits for a core, and on a
	// loaded machine every run of one size could wait and none of the other (the old wall-clock test failed 12 of 360 checks under 48
	// busy processes on 24 hardware threads, #242). The thread is pinned to one CPU while it measures (CpuPin). CPU time still changes
	// from one moment to the next (a sibling core gets busy, the clock speed moves), so the two runs of a ratio are taken back to back,
	// and the median of the ratios drops a round caught by a change, where the best of each size would pair one lucky run with ordinary
	// ones (on the same runs, best of 7 reached 3.19 where the median stayed under 2.4).
	const int N = 2_000, Rounds = 7;

	static void AssertLinear(Func<int, string> shape, Action<string> scan)
	{
		using var pin = CpuPin.ToThisCpu();
		string small = shape(N), large = shape(2 * N);
		scan(small);
		scan(large);
		List<double> ratios = [];
		for (var round = 0; round < Rounds; round++)
		{
			var smallCost = Cost(() => scan(small));
			ratios.Add(Cost(() => scan(large)) / smallCost);
		}
		ratios.Sort();

		var median = ratios[Rounds / 2];
		Assert.True(median < 3, $"at 2n the scan cost a median {median:F2} times its cost at n (ratios {string.Join(", ", ratios.Select(r => r.ToString("F2")))})");
	}

	// The CPU time one run takes on this thread (nanoseconds, or cycles on Windows), started on a collected heap so the run's own
	// collections are the same each time.
	static double Cost(Action run)
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		var start = ThreadCpuTime();
		run();
		return ThreadCpuTime() - start;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct TimeSpec
	{
		public long Seconds;
		public long Nanoseconds;
	}

	[DllImport("libc", EntryPoint = "clock_gettime", SetLastError = true)]
	[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
	static extern int ClockGetTime(int clock, out TimeSpec time);

	[DllImport("kernel32")]
	[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
	static extern nint GetCurrentThread();

	[DllImport("kernel32", SetLastError = true)]
	[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool QueryThreadCycleTime(nint thread, out ulong cycles);

	// CLOCK_THREAD_CPUTIME_ID is 3 on Linux and 16 on macOS. Windows counts the thread's CPU cycles instead, a unit just as good for a
	// ratio of two costs on one thread.
	static double ThreadCpuTime()
	{
		if (OperatingSystem.IsWindows())
		{
			if (!QueryThreadCycleTime(GetCurrentThread(), out var cycles))
				throw new InvalidOperationException($"QueryThreadCycleTime failed: error {Marshal.GetLastPInvokeError()}");
			return cycles;
		}
		if (ClockGetTime(OperatingSystem.IsMacOS() ? 16 : 3, out var time) != 0)
			throw new InvalidOperationException($"clock_gettime failed: errno {Marshal.GetLastPInvokeError()}");
		return time.Seconds * 1e9 + time.Nanoseconds;
	}

	// Keeps the thread on the CPU it's on until disposed, then lets it go where it could before. A machine with fast and slow cores
	// (Intel's P- and E-cores) runs the same scan 2 to 3 times slower on a slow one, and the scheduler moves an idle machine's thread
	// between them from one run to the next. Linux only: elsewhere the thread isn't pinned.
	sealed class CpuPin : IDisposable
	{
		// A cpu_set_t: 1024 bits.
		const int MaskWords = 16;
		readonly ulong[]? previous;

		CpuPin(ulong[]? previous) => this.previous = previous;

		public static CpuPin ToThisCpu()
		{
			if (!OperatingSystem.IsLinux())
				return new(null);
			var previous = new ulong[MaskWords];
			if (SchedGetAffinity(0, MaskWords * sizeof(ulong), previous) != 0)
				throw new InvalidOperationException($"sched_getaffinity failed: errno {Marshal.GetLastPInvokeError()}");
			var cpu = SchedGetCpu();
			if (cpu < 0 || cpu >= MaskWords * 64)
				throw new InvalidOperationException($"sched_getcpu gave {cpu}: errno {Marshal.GetLastPInvokeError()}");
			var only = new ulong[MaskWords];
			only[cpu / 64] = 1UL << (cpu % 64);
			SetAffinity(only);
			return new(previous);
		}

		public void Dispose()
		{
			if (previous is not null)
				SetAffinity(previous);
		}

		// pid 0 is the calling thread.
		static void SetAffinity(ulong[] mask)
		{
			if (SchedSetAffinity(0, MaskWords * sizeof(ulong), mask) != 0)
				throw new InvalidOperationException($"sched_setaffinity failed: errno {Marshal.GetLastPInvokeError()}");
		}

		[DllImport("libc", EntryPoint = "sched_getcpu", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		static extern int SchedGetCpu();

		[DllImport("libc", EntryPoint = "sched_getaffinity", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		static extern int SchedGetAffinity(int pid, nint size, [Out] ulong[] mask);

		[DllImport("libc", EntryPoint = "sched_setaffinity", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		static extern int SchedSetAffinity(int pid, nint size, ulong[] mask);
	}

	[Theory]
	[MemberData(nameof(ReleasePostTests.SectionShapeIndexes), MemberType = typeof(ReleasePostTests))]
	public void NestHeadings_DeepNestingAndLength_StaysLinear(int shape) =>
		AssertLinear(ReleasePostTests.Shapes[shape], text => ReleasePost.NestHeadings(text));

	[Theory]
	[MemberData(nameof(ReleasePostTests.CodeFindingShapeIndexes), MemberType = typeof(ReleasePostTests))]
	public void SanitizeAndRebase_FindingCode_StaysLinear(int shape) =>
		AssertLinear(ReleasePostTests.CodeFindingShapes[shape], text =>
		{
			ReleasePost.SanitizeMarkdown(text);
			ReleasePost.RebaseReadmeLinks(text);
		});

	// RepoLinks reads the Commits section too, and a commit subject has no length bound. Each link's "]" has to find the "[" it pairs with,
	// to tell an image: with no "[" before it ("](x " repeated), or many, nested or not, that has to stay one pass over the paragraph.
	public static readonly TheoryData<int> LinkShapeIndexes = [0, 1, 2, 3];
	static readonly Func<int, string>[] LinkShapes =
	[
		n => string.Concat(Enumerable.Repeat("](x ", n)),
		n => new string('[', n) + string.Concat(Enumerable.Repeat("](x)", n)),
		n => string.Concat(Enumerable.Repeat("![a](x) ", n)),
		n => string.Concat(Enumerable.Repeat("\\[", n)) + string.Concat(Enumerable.Repeat("](x ", n)),
	];

	[Theory]
	[MemberData(nameof(LinkShapeIndexes))]
	public void RepoLinks_ManyLinkClosersInOneParagraph_StaysLinear(int shape) =>
		AssertLinear(LinkShapes[shape], text => ReleasePost.RepoLinks(text, Path.GetTempPath(), "https://github.com/o/r"));
}
