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
	// Rounds rounds has to be under Bound. A linear scan's ratio is about 2, a quadratic one's 4.
	//
	// The cost is the thread's own CPU time, not the wall clock: wall-clock time counts the time the thread waits for a core, and on a
	// loaded machine every run of one size could wait and none of the other (#242). The thread is pinned to one CPU while it measures
	// (CpuPin). CPU time still changes from one moment to the next (a sibling core gets busy, the clock speed moves), so the two runs
	// of a ratio are taken back to back, and the median of the ratios drops a round caught by a change, where the best of each size
	// would pair one lucky run with ordinary ones.
	const int N = 2_000, Rounds = 7;
	const double Bound = 3;

	static void AssertLinear(Func<int, string> shape, Action<string> scan)
	{
		using var pin = CpuPin.ToThisCpu();
		string small = shape(N), large = shape(2 * N);
		scan(small);
		scan(large);
		List<(double Small, double Large)> rounds = [];
		for (var round = 0; round < Rounds; round++)
		{
			var smallCost = Cost(() => scan(small));
			rounds.Add((smallCost, Cost(() => scan(large))));
		}

		var median = MedianRatio(rounds);
		Assert.True(IsLinear(median), $"at 2n the scan cost a median {median:F2} times its cost at n (ratios {string.Join(", ", rounds.Select(r => (r.Large / r.Small).ToString("F2")))})");
	}

	static bool IsLinear(double medianRatio) => medianRatio < Bound;

	// The median of the rounds' large-over-small ratios. A run at n that cost nothing measurable can't anchor a ratio.
	static double MedianRatio(IReadOnlyList<(double Small, double Large)> rounds)
	{
		if (rounds.Count % 2 == 0)
			throw new ArgumentException($"{rounds.Count} rounds have no middle one", nameof(rounds));
		var ratios = rounds
			.Select(r => r.Small > 0 ? r.Large / r.Small : throw new InvalidOperationException($"a run at n cost {r.Small}: too little to time"))
			.Order()
			.ToList();
		return ratios[ratios.Count / 2];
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

	// A struct timespec: a time_t and a long, each the word size on every Unix .NET runs on.
	[StructLayout(LayoutKind.Sequential)]
	struct TimeSpec
	{
		public nint Seconds;
		public nint Nanoseconds;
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
	// ratio of two costs on one thread. CI runs Linux only, so the macOS and Windows paths are unverified.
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
	// between them from one run to the next. Pinning only steadies the measure, so where it can't be done (not Linux, a sandbox that
	// refuses the calls, more CPUs than the mask holds) the thread runs unpinned, and a failed restore leaves it as it is.
	sealed class CpuPin : IDisposable
	{
		// A cpu_set_t: 1024 bits.
		internal const int MaskWords = 16;
		readonly ulong[]? previous;
		readonly int maskWords;

		CpuPin(ulong[]? previous, int maskWords) => (this.previous, this.maskWords) = (previous, maskWords);

		public bool IsPinned => previous is not null;

		public static CpuPin ToThisCpu(int maskWords = MaskWords)
		{
			if (!OperatingSystem.IsLinux())
				return new(null, maskWords);
			var previous = new ulong[maskWords];
			if (SchedGetAffinity(0, maskWords * sizeof(ulong), previous) != 0)
				return new(null, maskWords);
			var cpu = SchedGetCpu();
			if (cpu < 0 || cpu >= maskWords * 64)
				return new(null, maskWords);
			var only = new ulong[maskWords];
			only[cpu / 64] = 1UL << (cpu % 64);
			return SchedSetAffinity(0, maskWords * sizeof(ulong), only) == 0 ? new(previous, maskWords) : new(null, maskWords);
		}

		public void Dispose()
		{
			if (previous is not null)
				_ = SchedSetAffinity(0, maskWords * sizeof(ulong), previous);
		}

		// pid 0 is the calling thread.
		[DllImport("libc", EntryPoint = "sched_getcpu", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		internal static extern int SchedGetCpu();

		[DllImport("libc", EntryPoint = "sched_getaffinity", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		internal static extern int SchedGetAffinity(int pid, nint size, [Out] ulong[] mask);

		[DllImport("libc", EntryPoint = "sched_setaffinity", SetLastError = true)]
		[DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
		internal static extern int SchedSetAffinity(int pid, nint size, ulong[] mask);
	}

	// The measure itself: a linear scan passes, a quadratic one fails, time the thread spends waiting isn't counted, and the median and
	// the bound are the ones the comments name.
	static long sink;

	static string Letters(int n) => new('a', n);

	static void LinearScan(string text)
	{
		foreach (var c in text)
			for (var k = 0; k < 500; k++)
				sink += c ^ k;
	}

	[Fact]
	public void AssertLinear_LinearScan_Passes() => AssertLinear(Letters, LinearScan);

	[Fact]
	public void AssertLinear_QuadraticScan_Fails() =>
		Assert.Throws<Xunit.Sdk.TrueException>(() => AssertLinear(Letters, text =>
		{
			for (var i = 0; i < text.Length; i++)
				for (var j = 0; j < i; j++)
					sink += text[j] ^ i;
		}));

	// On the wall clock this scan costs over 10 times as much at 2n; the thread's CPU time doesn't count the sleep.
	[Fact]
	public void AssertLinear_TimeTheThreadWaits_IsNotCounted() => AssertLinear(Letters, text =>
	{
		LinearScan(text);
		if (text.Length > N)
			Thread.Sleep(20);
	});

	[Theory]
	[InlineData(2.99, true)]
	[InlineData(3.00, false)]
	[InlineData(3.01, false)]
	public void IsLinear_IsUnderTheBound(double median, bool linear) => Assert.Equal(linear, IsLinear(median));

	[Fact]
	public void MedianRatio_TakesTheMiddleRatioOfLargeOverSmall() =>
		Assert.Equal(2.5, MedianRatio([(1, 9), (1, 2), (2, 5), (4, 12), (1, 1)]));

	[Fact]
	public void MedianRatio_EvenRounds_Throws() => Assert.Throws<ArgumentException>(() => MedianRatio([(1, 2), (1, 3)]));

	[Theory]
	[InlineData(0.0)]
	[InlineData(-1.0)]
	public void MedianRatio_SmallRunCostNothing_Throws(double small) =>
		Assert.Throws<InvalidOperationException>(() => MedianRatio([(1, 2), (small, 3), (1, 2)]));

	[Fact]
	public void CpuPin_PinsToOneCpu_AndRestoresTheMask()
	{
		Assert.SkipUnless(OperatingSystem.IsLinux(), "pinning is Linux only");
		var original = Affinity();
		try
		{
			// Start from two CPUs the kernel lets this thread use, whatever an earlier test left, so a pin that's never undone shows.
			var here = CpuPin.SchedGetCpu();
			var two = Enumerable.Range(0, CpuPin.MaskWords * 64).Where(cpu => cpu != here)
				.Select(cpu => Mask(here, cpu)).FirstOrDefault(mask => SetAffinity(mask));
			Assert.SkipWhen(two is null, "this thread may run on one CPU only");
			using (var pin = CpuPin.ToThisCpu())
			{
				Assert.True(pin.IsPinned);
				Assert.Equal(1, Affinity().Sum(word => (int)ulong.PopCount(word)));
			}
			Assert.Equal(two, Affinity());
		}
		finally
		{
			SetAffinity(original);
		}
	}

	static ulong[] Mask(params int[] cpus)
	{
		var mask = new ulong[CpuPin.MaskWords];
		foreach (var cpu in cpus)
			mask[cpu / 64] |= 1UL << (cpu % 64);
		return mask;
	}

	static bool SetAffinity(ulong[] mask) => CpuPin.SchedSetAffinity(0, CpuPin.MaskWords * sizeof(ulong), mask) == 0;

	// A mask too small for the machine: sched_getaffinity refuses it, and the thread runs unpinned instead of the test failing.
	[Fact]
	public void CpuPin_CallRefused_LeavesTheThreadUnpinned()
	{
		Assert.SkipUnless(OperatingSystem.IsLinux(), "pinning is Linux only");
		var before = Affinity();
		using (var pin = CpuPin.ToThisCpu(maskWords: 0))
			Assert.False(pin.IsPinned);
		Assert.Equal(before, Affinity());
	}

	static ulong[] Affinity()
	{
		var mask = new ulong[CpuPin.MaskWords];
		Assert.Equal(0, CpuPin.SchedGetAffinity(0, CpuPin.MaskWords * sizeof(ulong), mask));
		return mask;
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
