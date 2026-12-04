using System.Globalization;
using System.Runtime.InteropServices;

namespace Baseline.Tests;

// ReleasePost's tests that the scanning stays linear: by nesting depth and length, in the code finding, and in RepoLinks.
// They run alone, after the parallel tests, so the suite's other tests don't share the machine with them. The collection is the suite's
// one for timing tests, and other classes join it.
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

	static void AssertLinear(Func<int, string> shape, Action<string> scan) => AssertLinear(shape, scan, ThreadCpuTime);

	// One scan at each size warms up first, before the pin, so no thread the first runs start inherits the one-CPU mask. The clock is a
	// seam so a test can see the order of the runs and their pin without the ratio depending on the machine.
	static void AssertLinear(Func<int, string> shape, Action<string> scan, Func<double> clock)
	{
		string small = shape(N), large = shape(2 * N);
		scan(small);
		scan(large);
		using var pin = CpuPin.ToThisCpu();
		List<(double Small, double Large)> rounds = [];
		for (var round = 0; round < Rounds; round++)
		{
			var smallCost = Cost(() => scan(small), clock);
			rounds.Add((smallCost, Cost(() => scan(large), clock)));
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
	// collections are the same each time. The clock is a seam so a test can see what the heap is like when it's first read.
	static double Cost(Action run, Func<double> clock)
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		var start = clock();
		run();
		return clock() - start;
	}

	// A struct timespec: a time_t and a long, each the word size on 64-bit Unix (CI runs Linux x64).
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
		return CpuTime(OperatingSystem.IsMacOS() ? 16 : 3);
	}

	// The real read of one clock, in nanoseconds. A test hands it a clock id the kernel rejects, so a failed read's result and errno
	// are checked on the real path, not only on the seam below.
	static double CpuTime(int clockId) => CpuTime(() => ReadClock(clockId));

	static (int Result, int Errno, TimeSpec Time) ReadClock(int clockId)
	{
		var result = ClockGetTime(clockId, out var time);
		return (result, Marshal.GetLastPInvokeError(), time);
	}

	// One clock_gettime read, in nanoseconds. The read is a seam, so a test can hand it any timespec, or a failure and its errno.
	static double CpuTime(Func<(int Result, int Errno, TimeSpec Time)> read)
	{
		var (result, errno, time) = read();
		if (result != 0)
			throw new InvalidOperationException($"clock_gettime failed: errno {errno}");
		return time.Seconds * 1e9 + time.Nanoseconds;
	}

	// Keeps the thread on one CPU until disposed, then lets it go where it could before. A machine with fast and slow cores (Intel's P-
	// and E-cores) runs the same scan 2 to 3 times slower on a slow one, and the scheduler moves an idle machine's thread between them
	// from one run to the next. A slow core also runs it at two speeds of its own, switching every few runs at the same clock and the
	// same instruction count (measured in #318). So on a hybrid machine the thread is pinned to a fast core its mask allows, and
	// elsewhere to the CPU it's on. Pinning only steadies the measure, so where it can't be done (not Linux, a sandbox that refuses the
	// calls, more CPUs than the mask holds) the thread runs unpinned, and a failed restore leaves it as it is.
	sealed class CpuPin : IDisposable
	{
		// A cpu_set_t: 1024 bits.
		internal const int MaskWords = 16;

		// The kernel calls CpuPin makes, as a seam so the tests can refuse each one. GetAffinity and SetAffinity return 0 on success, GetCpu
		// the CPU the thread is on, or -1. FastCpus is the kernel's list of the fast cores on a hybrid machine, or null where there's none;
		// FastCpusFile is the file it reads, so a test can see which one the real kernel was built with on a machine that has no such file.
		internal sealed record Calls(Func<ulong[], int> GetAffinity, Func<int> GetCpu, Func<ulong[], int> SetAffinity, Func<string?>? FastCpus = null,
			string? FastCpusFile = null);

		// Intel's hybrid machines list their P-cores here (and their E-cores in /sys/devices/cpu_atom/cpus); other machines have no file.
		internal const string FastCpusPath = "/sys/devices/cpu_core/cpus";

		// pid 0 is the calling thread.
		internal static readonly Calls Kernel = KernelWith(FastCpusPath);

		// The real calls, reading the fast-core list at fastCpusPath; a test hands it a file of its own.
		internal static Calls KernelWith(string fastCpusPath) => new(
			mask => SchedGetAffinity(0, MaskWords * sizeof(ulong), mask),
			SchedGetCpu,
			mask => SchedSetAffinity(0, MaskWords * sizeof(ulong), mask),
			() => ReadFastCpus(fastCpusPath),
			fastCpusPath);

		// The file's text, or null when it's missing or can't be read: a list the pin can't read leaves the thread where it is.
		static string? ReadFastCpus(string path)
		{
			try
			{
				return File.ReadAllText(path);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				return null;
			}
		}

		// A kernel CPU list ("0-15", "0-3,8,10-11"), sorted, or null when it's empty or malformed or names a CPU the mask can't hold.
		internal static int[]? ParseCpuList(string? text)
		{
			// An empty list splits to one empty CPU, which TryParseCpu refuses.
			var list = text?.Trim();
			if (list is null)
				return null;
			List<int> cpus = [];
			foreach (var range in list.Split(','))
			{
				var ends = range.Split('-');
				if (ends.Length > 2 || !TryParseCpu(ends[0], out var first))
					return null;
				var last = first;
				if (ends.Length == 2 && !TryParseCpu(ends[1], out last))
					return null;
				if (last < first)
					return null;
				for (var cpu = first; cpu <= last; cpu++)
					cpus.Add(cpu);
			}
			return [.. cpus.Distinct().Order()];
		}

		// ASCII digits only (no sign, space or other script's digits), and a CPU the mask holds.
		static bool TryParseCpu(string text, out int cpu) =>
			int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out cpu) && cpu < MaskWords * 64;

		// The CPU to pin to: the one the thread is on, unless the machine is hybrid, the thread is on a slow core, and its mask allows a
		// fast one; then the lowest fast one the mask allows.
		static int PinTarget(int cpu, ulong[] allowed, int[]? fastCpus)
		{
			if (fastCpus is null || fastCpus.Contains(cpu))
				return cpu;
			foreach (var fast in fastCpus)
				if (((allowed[fast / 64] >> (fast % 64)) & 1) == 1)
					return fast;
			return cpu;
		}

		// The process's mask, as the process id names its main thread, which no test pins.
		internal static int GetProcessAffinity(ulong[] mask) => SchedGetAffinity(Environment.ProcessId, MaskWords * sizeof(ulong), mask);

		readonly Calls calls;
		readonly ulong[]? previous;

		CpuPin(Calls calls, ulong[]? previous) => (this.calls, this.previous) = (calls, previous);

		public bool IsPinned => previous is not null;

		public static CpuPin ToThisCpu() => OperatingSystem.IsLinux() ? ToThisCpu(Kernel) : new(Kernel, null);

		internal static CpuPin ToThisCpu(Calls calls)
		{
			var previous = new ulong[MaskWords];
			if (calls.GetAffinity(previous) != 0)
				return new(calls, null);
			var cpu = calls.GetCpu();
			if (cpu < 0 || cpu >= MaskWords * 64)
				return new(calls, null);
			cpu = PinTarget(cpu, previous, ParseCpuList(calls.FastCpus?.Invoke()));
			var only = new ulong[MaskWords];
			only[cpu / 64] = 1UL << (cpu % 64);
			return new(calls, calls.SetAffinity(only) == 0 ? previous : null);
		}

		public void Dispose()
		{
			if (previous is not null)
				_ = calls.SetAffinity(previous);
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

	// On the wall clock the sleep makes this scan cost far more at 2n; the thread's CPU time doesn't count it.
	[Fact]
	public void AssertLinear_TimeTheThreadWaits_IsNotCounted() => AssertLinear(Letters, text =>
	{
		LinearScan(text);
		if (text.Length > N)
			Thread.Sleep(20);
	});

	// The first timed run at 2n burns ten more scans' CPU, as a round caught by a busy sibling core or a clock change would. The median
	// of Rounds rounds drops that round; one round, their mean or their worst would fail the linear scan.
	[Fact]
	public void AssertLinear_OneRoundCostsFarMore_TakesTheMedian()
	{
		var largeRuns = 0;
		AssertLinear(Letters, text =>
		{
			LinearScan(text);
			if (text.Length > N && ++largeRuns == 2)
				for (var extra = 0; extra < 10; extra++)
					LinearScan(text);
		});
	}

	// Cost starts the clock on a collected heap: what earlier code left behind is collected and finalized before the first read, not
	// during the run. The finalizer sleeps so a run that doesn't wait for it starts before it's done.
	static volatile bool finalized;

	sealed class Finalizable
	{
		~Finalizable()
		{
			Thread.Sleep(50);
			finalized = true;
		}
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	static void LeaveGarbage() => _ = new Finalizable();

	[Fact]
	public void Cost_StartsTheClockOnACollectedHeap()
	{
		finalized = false;
		LeaveGarbage();
		var collections = GC.CollectionCount(2);
		List<(int Collections, bool Finalized)> reads = [];
		Cost(() => { }, () =>
		{
			reads.Add((GC.CollectionCount(2), finalized));
			return 0;
		});
		Assert.Equal(2, reads.Count);
		Assert.True(reads[0].Collections > collections, "the clock started before a full collection");
		Assert.True(reads[0].Finalized, "the clock started before the finalizers ran");
	}

	[Theory]
	[InlineData(2.99, true)]
	[InlineData(3.00, false)]
	[InlineData(3.01, false)]
	public void IsLinear_IsUnderTheBound(double median, bool linear) => Assert.Equal(linear, IsLinear(median));

	// Ratios 2.5, 9, 2, 3 and 1, and the same reversed: the middle of each list as given is 2, so only a sorted pick gives 2.5.
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void MedianRatio_TakesTheMiddleRatioOfLargeOverSmall(bool reversed)
	{
		List<(double, double)> rounds = [(2, 5), (1, 9), (1, 2), (4, 12), (1, 1)];
		if (reversed)
			rounds.Reverse();
		Assert.Equal(2.5, MedianRatio(rounds));
	}

	// The two warm-up scans, then Rounds = 7 rounds, each timing n and then 2n back to back: every Cost reads the clock just before its
	// one scan and just after it.
	[Fact]
	public void AssertLinear_WarmsUpThenTimesSevenBackToBackRounds()
	{
		List<string> events = [];
		var now = 0.0;
		AssertLinear(Letters, text => events.Add(text.Length == N ? "n" : "2n"), () =>
		{
			events.Add("clock");
			return now++;
		});
		string[] round = ["clock", "n", "clock", "clock", "2n", "clock"];
		Assert.Equal(["n", "2n", .. Enumerable.Repeat(round, 7).SelectMany(r => r)], events);
	}

	// Another thread's CPU time isn't this thread's: a process clock would count the other thread's spin while this one waits for it.
	[Fact]
	public void ThreadCpuTime_AnotherThreadsCpu_IsNotCounted()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows counts cycles, not nanoseconds");
		var start = ThreadCpuTime();
		var other = new Thread(() =>
		{
			var spun = System.Diagnostics.Stopwatch.StartNew();
			while (spun.ElapsedMilliseconds < 200)
				Interlocked.Increment(ref sink);
		});
		other.Start();
		other.Join();
		var cost = ThreadCpuTime() - start;
		Assert.True(cost < 10e6, $"waiting for a thread that spun 200 ms cost this thread {cost / 1e6:F1} ms of CPU");
	}

	// This thread's CPU time, in nanoseconds: a thread can't spend more CPU time than wall-clock time, so 20 ms of it takes 20 ms or more.
	[Fact]
	public void ThreadCpuTime_ThisThreadsCpu_IsCountedInNanoseconds()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows counts cycles, not nanoseconds");
		var wall = System.Diagnostics.Stopwatch.StartNew();
		var start = ThreadCpuTime();
		double cost;
		while ((cost = ThreadCpuTime() - start) < 20e6 && wall.ElapsedMilliseconds < 5_000)
			sink++;
		var elapsed = wall.Elapsed.TotalMilliseconds;
		Assert.True(cost >= 20e6, $"5 s of spinning counted {cost / 1e6:F3} ms of CPU");
		Assert.True(elapsed >= 20, $"20 ms of CPU counted in {elapsed:F3} ms of wall-clock time");
	}

	[Fact]
	public void MedianRatio_EvenRounds_Throws() => Assert.Throws<ArgumentException>(() => MedianRatio([(1, 2), (1, 3)]));

	[Theory]
	[InlineData(0.0)]
	[InlineData(-1.0)]
	public void MedianRatio_SmallRunCostNothing_Throws(double small) =>
		Assert.Throws<InvalidOperationException>(() => MedianRatio([(1, 2), (small, 3), (1, 2)]));

	// Which call the fake kernel refuses: Get is sched_getaffinity, Set the first sched_setaffinity (the pin), Restore the second.
	public enum Refuse { None, Get, Set, Restore }

	// A kernel that lets the thread run on every CPU the mask holds (or only on allowed), has it on cpu, refuses the call refuse names,
	// and lists fastCpus as its fast cores (null: not a hybrid machine).
	sealed class FakeKernel(int cpu, Refuse refuse = Refuse.None, int[]? allowed = null, string? fastCpus = null)
	{
		public static ulong[] EveryCpu => Enumerable.Repeat(ulong.MaxValue, CpuPin.MaskWords).ToArray();

		public List<ulong[]> Sets { get; } = [];

		public List<int> Results { get; } = [];

		public CpuPin.Calls Calls => new(
			mask =>
			{
				if (refuse == Refuse.Get)
					return -1;
				(allowed is null ? EveryCpu : MaskOf(allowed)).CopyTo(mask, 0);
				return 0;
			},
			() => cpu,
			mask =>
			{
				Sets.Add((ulong[])mask.Clone());
				Results.Add(refuse == (Sets.Count == 1 ? Refuse.Set : Refuse.Restore) ? -1 : 0);
				return Results[^1];
			},
			() => fastCpus);
	}

	static ulong[] Mask(int cpu)
	{
		var mask = new ulong[CpuPin.MaskWords];
		mask[cpu / 64] = 1UL << (cpu % 64);
		return mask;
	}

	static ulong[] MaskOf(int[] cpus)
	{
		var mask = new ulong[CpuPin.MaskWords];
		foreach (var cpu in cpus)
			mask[cpu / 64] |= 1UL << (cpu % 64);
		return mask;
	}

	static List<int> Cpus(ulong[] mask) =>
		Enumerable.Range(0, mask.Length * 64).Where(cpu => ((mask[cpu / 64] >> (cpu % 64)) & 1) == 1).ToList();

	[Theory]
	[InlineData(0)]
	[InlineData(63)]
	[InlineData(64)]
	[InlineData(1023)]
	public void CpuPin_PinsToTheCpuItRunsOn_AndRestoresTheMask(int cpu)
	{
		var kernel = new FakeKernel(cpu);
		using (var pin = CpuPin.ToThisCpu(kernel.Calls))
		{
			Assert.True(pin.IsPinned);
			Assert.Equal([Mask(cpu)], kernel.Sets);
		}
		Assert.Equal(FakeKernel.EveryCpu, Assert.Single(kernel.Sets.Skip(1)));
	}

	// On a hybrid machine an E-core runs the same scan at two speeds (see CpuPin), so a timed round can pair a fast run with a slow one.
	// The pin moves the thread to the lowest P-core its mask allows, in any of the mask's words. Off a hybrid machine, with a list it
	// can't read, or with no P-core in the mask, it pins where the thread is.
	[Theory]
	[InlineData(18, new[] { 0, 1, 15, 16, 18, 23 }, "0-15\n", 0)]
	[InlineData(18, new[] { 4, 5, 18 }, "0-15\n", 4)]
	[InlineData(16, new[] { 3, 16 }, "0-15\n", 3)]
	[InlineData(5, new[] { 0, 5, 18 }, "0-15\n", 5)]
	[InlineData(15, new[] { 0, 15, 16 }, "0-15\n", 15)]
	[InlineData(18, new[] { 16, 18, 23 }, "0-15\n", 18)]
	[InlineData(100, new[] { 60, 70, 100 }, "64-79\n", 70)]
	[InlineData(100, new[] { 60, 100 }, "64-79\n", 100)]
	[InlineData(18, new[] { 0, 18 }, null, 18)]
	[InlineData(18, new[] { 0, 18 }, "", 18)]
	[InlineData(18, new[] { 0, 18 }, "\n", 18)]
	[InlineData(18, new[] { 0, 18 }, "0-x\n", 18)]
	public void CpuPin_OnAHybridMachine_PinsToAFastCpuTheMaskAllows(int cpu, int[] allowed, string? fastCpus, int pinned)
	{
		var kernel = new FakeKernel(cpu, allowed: allowed, fastCpus: fastCpus);
		using (var pin = CpuPin.ToThisCpu(kernel.Calls))
		{
			Assert.True(pin.IsPinned);
			Assert.Equal([Mask(pinned)], kernel.Sets);
		}
		Assert.Equal(MaskOf(allowed), Assert.Single(kernel.Sets.Skip(1)));
	}

	[Theory]
	[InlineData("0-15\n", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 })]
	[InlineData("16", new[] { 16 })]
	[InlineData("0-3,8,10-11", new[] { 0, 1, 2, 3, 8, 10, 11 })]
	[InlineData("0,2,4-7", new[] { 0, 2, 4, 5, 6, 7 })]
	[InlineData("62-65", new[] { 62, 63, 64, 65 })]
	[InlineData("64", new[] { 64 })]
	[InlineData("5,3,3-4", new[] { 3, 4, 5 })]
	[InlineData("1023", new[] { 1023 })]
	[InlineData("1022-1023", new[] { 1022, 1023 })]
	public void ParseCpuList_ReadsTheKernelsList(string text, int[] cpus) => Assert.Equal(cpus, CpuPin.ParseCpuList(text));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("\n")]
	[InlineData(" ")]
	[InlineData("abc")]
	[InlineData("3-1")]
	[InlineData("0-")]
	[InlineData("-1")]
	[InlineData(",")]
	[InlineData("0,,1")]
	[InlineData("0-1-2")]
	[InlineData("1024")]
	[InlineData("0-1024")]
	[InlineData("0 - 3")]
	[InlineData("+1")]
	[InlineData("0x1")]
	[InlineData("٣")]
	public void ParseCpuList_EmptyOrMalformed_IsNull(string? text) => Assert.Null(CpuPin.ParseCpuList(text));

	// The kernel's calls read the list file's text as it is, and a file that's missing or can't be read (a directory) gives null, not a
	// throw. A file of the test's own, so the read is checked on every machine, hybrid or not.
	[Fact]
	public void CpuPin_KernelWith_ReadsTheListFile_OrNull()
	{
		var dir = Directory.CreateTempSubdirectory("cpupin-");
		try
		{
			var file = Path.Combine(dir.FullName, "cpus");
			File.WriteAllText(file, "0-15\n");
			Assert.Equal("0-15\n", CpuPin.KernelWith(file).FastCpus!());
			Assert.Equal(file, CpuPin.KernelWith(file).FastCpusFile);
			Assert.Null(CpuPin.KernelWith(Path.Combine(dir.FullName, "missing")).FastCpus!());
			Assert.Null(CpuPin.KernelWith(dir.FullName).FastCpus!());
		}
		finally
		{
			dir.Delete(recursive: true);
		}
	}

	// The real kernel reads Intel's hybrid list: the file it was built with is checked by name, as reading it shows nothing on a machine
	// without one, where every path reads as null.
	[Fact]
	public void CpuPin_Kernel_ReadsIntelsHybridList()
	{
		Assert.Equal("/sys/devices/cpu_core/cpus", CpuPin.FastCpusPath);
		Assert.Equal("/sys/devices/cpu_core/cpus", CpuPin.Kernel.FastCpusFile);
		Assert.Equal(CpuPin.KernelWith(CpuPin.FastCpusPath).FastCpus!(), CpuPin.Kernel.FastCpus!());
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(1024)]
	public void CpuPin_CpuOutsideTheMask_RunsUnpinned(int cpu)
	{
		var kernel = new FakeKernel(cpu);
		using (var pin = CpuPin.ToThisCpu(kernel.Calls))
			Assert.False(pin.IsPinned);
		Assert.Empty(kernel.Sets);
	}

	[Theory]
	[InlineData(Refuse.Get, 0)]
	[InlineData(Refuse.Set, 1)]
	public void CpuPin_CallRefused_RunsUnpinned(Refuse refused, int sets)
	{
		var kernel = new FakeKernel(2, refused);
		using (var pin = CpuPin.ToThisCpu(kernel.Calls))
			Assert.False(pin.IsPinned);
		Assert.Equal(sets, kernel.Sets.Count);
	}

	[Fact]
	public void CpuPin_RestoreRefused_DoesNotThrow()
	{
		var kernel = new FakeKernel(2, Refuse.Restore);
		var pin = CpuPin.ToThisCpu(kernel.Calls);
		Assert.Null(Record.Exception(pin.Dispose));
		Assert.Equal([0, -1], kernel.Results);
	}

	// The real-kernel tests check what they can before they pin. Off CI a test skips where the kernel refuses a call as a sandbox does
	// (EPERM, ENOSYS), which ToThisCpu tolerates; on CI, where pinning works, and for any other error it fails, so a wrong argument can't
	// pass as a refusal. Then PinCheck decides from the masks. CI is set when the variable isn't empty, as the repo's other tests read it.
	const int EPERM = 1, ENOSYS = 38;

	static bool IsCi(string? value) => !string.IsNullOrEmpty(value);

	static bool OnCi => IsCi(Environment.GetEnvironmentVariable("CI"));

	static ulong[] RealMaskOfTwoCpusOrMore()
	{
		Assert.SkipUnless(OperatingSystem.IsLinux(), "pinning is Linux only");
		return Enforce(RealCheck(OnCi));
	}

	// Turns a check into the test's skip or failure; on Run it hands back what the check found (this thread's mask, or its CPUs).
	static T Enforce<T>((Outcome Outcome, string Reason, T Found) check)
	{
		Assert.SkipWhen(check.Outcome == Outcome.Skip, check.Reason);
		if (check.Outcome == Outcome.Fail)
			Assert.Fail(check.Reason);
		return check.Found;
	}

	static (Outcome Outcome, string Reason, ulong[] Mask) RealCheck(bool onCi) =>
		CheckPinning(CpuPin.Kernel, CpuPin.GetProcessAffinity, Marshal.GetLastPInvokeError, onCi);

	// This thread's mask, set back unchanged to show the kernel lets it be set, then the process's; errno is read after each call.
	static (Outcome Outcome, string Reason, ulong[] Mask) CheckPinning(CpuPin.Calls thread, Func<ulong[], int> process, Func<int> errno, bool onCi)
	{
		var mask = new ulong[CpuPin.MaskWords];
		var processMask = new ulong[CpuPin.MaskWords];
		var (outcome, reason) = KernelAllows(thread.GetAffinity(mask), errno(), "sched_getaffinity", onCi);
		if (outcome == Outcome.Run)
			(outcome, reason) = KernelAllows(thread.SetAffinity((ulong[])mask.Clone()), errno(), "sched_setaffinity", onCi);
		if (outcome == Outcome.Run)
			(outcome, reason) = KernelAllows(process(processMask), errno(), "sched_getaffinity on the process", onCi);
		if (outcome != Outcome.Run)
			return (outcome, reason, mask);
		var processCpus = Cpus(processMask).Count;
		return PinCheck(processCpus, Cpus(mask).Count, onCi) switch
		{
			Outcome.Run => (Outcome.Run, "", mask),
			var check when processCpus > 1 => (check, "this thread is held to one CPU: an earlier pin wasn't let go", mask),
			var check => (check, "this process may run on one CPU only" + (onCi ? ", so on CI the pin would check nothing" : ""), mask),
		};
	}

	static (Outcome Outcome, string Reason) KernelAllows(int result, int errno, string call, bool onCi) =>
		result == 0 ? (Outcome.Run, "")
		: !onCi && errno is EPERM or ENOSYS ? (Outcome.Skip, $"the kernel refuses {call} here (errno {errno})")
		: (Outcome.Fail, $"{call} failed: errno {errno}");

	// What a real-kernel test makes of the CPUs the masks allow: the process's (its main thread's, which no test pins) and this thread's.
	// Environment.ProcessorCount can't tell: it follows the cgroup quota and DOTNET_PROCESSOR_COUNT, not the masks. A thread allowed two
	// or more runs the test. A process allowed one CPU (taskset -c 3) skips it off CI, where a pin changes nothing, and fails it on CI,
	// where the test would otherwise pass checking nothing. A thread held to one CPU in a process allowed more is a pin that leaked.
	public enum Outcome { Run, Skip, Fail }

	static Outcome PinCheck(int processCpus, int threadCpus, bool onCi) =>
		threadCpus > 1 ? Outcome.Run : processCpus > 1 ? Outcome.Fail : onCi ? Outcome.Fail : Outcome.Skip;

	[Theory]
	[InlineData(2, 2, false, Outcome.Run)]
	[InlineData(2, 2, true, Outcome.Run)]
	[InlineData(24, 24, true, Outcome.Run)]
	[InlineData(1, 1, false, Outcome.Skip)]
	[InlineData(1, 1, true, Outcome.Fail)]
	[InlineData(2, 1, false, Outcome.Fail)]
	[InlineData(2, 1, true, Outcome.Fail)]
	[InlineData(24, 1, true, Outcome.Fail)]
	public void PinCheck_FromTheMasksCpus_RunsSkipsOrFails(int processCpus, int threadCpus, bool onCi, Outcome outcome) =>
		Assert.Equal(outcome, PinCheck(processCpus, threadCpus, onCi));

	// listed is the hybrid file (null: it's missing; "unreadable": it's there but can't be read), mask the thread's CPUs.
	[Theory]
	[InlineData(null, "0-23", false, Outcome.Skip, "this machine lists no P-cores (no /sys/devices/cpu_core/cpus)")]
	[InlineData(null, "0-23", true, Outcome.Skip, "this machine lists no P-cores (no /sys/devices/cpu_core/cpus)")]
	[InlineData("0-15\n", "0-23", false, Outcome.Run, "")]
	[InlineData("0-15\n", "0-23", true, Outcome.Run, "")]
	[InlineData("0-15\n", "4,5,18", true, Outcome.Run, "")]
	[InlineData("unreadable", "0-23", false, Outcome.Skip, "the P-core list in /sys/devices/cpu_core/cpus can't be read")]
	[InlineData("unreadable", "0-23", true, Outcome.Fail, "the P-core list in /sys/devices/cpu_core/cpus can't be read")]
	[InlineData("0-x\n", "0-23", false, Outcome.Skip, "the P-core list in /sys/devices/cpu_core/cpus can't be read")]
	[InlineData("0-x\n", "0-23", true, Outcome.Fail, "the P-core list in /sys/devices/cpu_core/cpus can't be read")]
	[InlineData("", "0-23", true, Outcome.Fail, "the P-core list in /sys/devices/cpu_core/cpus can't be read")]
	[InlineData("0-15\n", "16-23", false, Outcome.Skip, "this thread's mask holds no P-core")]
	[InlineData("0-15\n", "16-23", true, Outcome.Fail, "this thread's mask holds no P-core")]
	[InlineData("0-15\n", "0-15", false, Outcome.Skip, "this thread's mask holds no E-core to move from")]
	[InlineData("0-15\n", "0-15", true, Outcome.Fail, "this thread's mask holds no E-core to move from")]
	public void HybridCheck_OnAFakeTopology_RunsSkipsOrFails(string? listed, string mask, bool onCi, Outcome outcome, string reason)
	{
		var cpus = CpuPin.ParseCpuList(mask)!;
		var check = HybridCheck(listed is not null, listed == "unreadable" ? null : listed, MaskOf(cpus), onCi);
		Assert.Equal((outcome, reason), (check.Outcome, check.Reason));
		if (outcome == Outcome.Run)
		{
			var fast = CpuPin.ParseCpuList(listed)!;
			Assert.Equal(cpus.Intersect(fast), check.Found.Fast);
			Assert.Equal(cpus.Except(fast), check.Found.Slow);
		}
	}

	[Theory]
	[InlineData(null, false)]
	[InlineData("", false)]
	[InlineData("true", true)]
	[InlineData("1", true)]
	public void IsCi_SetAndNotEmpty(string? value, bool ci) => Assert.Equal(ci, IsCi(value));

	const int EACCES = 13;

	static ulong[] FirstCpus(int count)
	{
		var mask = new ulong[CpuPin.MaskWords];
		foreach (var cpu in Enumerable.Range(0, count))
			mask[cpu / 64] |= 1UL << (cpu % 64);
		return mask;
	}

	// threadCpus is this thread's mask, processCpus the process's. refused names the call that returns -1 with errno.
	[Theory]
	[InlineData(4, 4, "", 0, false, Outcome.Run, "")]
	[InlineData(4, 4, "", 0, true, Outcome.Run, "")]
	[InlineData(1, 4, "", 0, false, Outcome.Fail, "this thread is held to one CPU: an earlier pin wasn't let go")]
	[InlineData(1, 4, "", 0, true, Outcome.Fail, "this thread is held to one CPU: an earlier pin wasn't let go")]
	[InlineData(4, 1, "", 0, true, Outcome.Run, "")]
	[InlineData(1, 1, "", 0, false, Outcome.Skip, "this process may run on one CPU only")]
	[InlineData(1, 1, "", 0, true, Outcome.Fail, "this process may run on one CPU only, so on CI the pin would check nothing")]
	[InlineData(4, 4, "get", EPERM, false, Outcome.Skip, "the kernel refuses sched_getaffinity here (errno 1)")]
	[InlineData(4, 4, "get", ENOSYS, false, Outcome.Skip, "the kernel refuses sched_getaffinity here (errno 38)")]
	[InlineData(4, 4, "get", EPERM, true, Outcome.Fail, "sched_getaffinity failed: errno 1")]
	[InlineData(4, 4, "get", EACCES, false, Outcome.Fail, "sched_getaffinity failed: errno 13")]
	[InlineData(4, 4, "set", EPERM, false, Outcome.Skip, "the kernel refuses sched_setaffinity here (errno 1)")]
	[InlineData(4, 4, "set", EPERM, true, Outcome.Fail, "sched_setaffinity failed: errno 1")]
	[InlineData(4, 4, "set", EACCES, false, Outcome.Fail, "sched_setaffinity failed: errno 13")]
	[InlineData(4, 4, "process", EPERM, false, Outcome.Skip, "the kernel refuses sched_getaffinity on the process here (errno 1)")]
	[InlineData(4, 4, "process", EPERM, true, Outcome.Fail, "sched_getaffinity on the process failed: errno 1")]
	[InlineData(4, 4, "process", EACCES, false, Outcome.Fail, "sched_getaffinity on the process failed: errno 13")]
	public void CheckPinning_OnAFakeKernel_RunsSkipsOrFails(int threadCpus, int processCpus, string refused, int errno, bool onCi, Outcome outcome,
		string reason)
	{
		List<ulong[]> sets = [];
		var last = 0;
		int Call(string name, Action act)
		{
			if (refused == name)
			{
				last = errno;
				return -1;
			}
			act();
			last = 0;
			return 0;
		}
		var thread = new CpuPin.Calls(
			mask => Call("get", () => FirstCpus(threadCpus).CopyTo(mask, 0)),
			() => 0,
			mask => Call("set", () => sets.Add((ulong[])mask.Clone())));
		var check = CheckPinning(thread, mask => Call("process", () => FirstCpus(processCpus).CopyTo(mask, 0)), () => last, onCi);
		Assert.Equal((outcome, reason), (check.Outcome, check.Reason));
		if (outcome == Outcome.Run)
		{
			Assert.Equal(FirstCpus(threadCpus), check.Mask);
			Assert.Equal([FirstCpus(threadCpus)], sets);
		}
	}

	// Run hands back the mask; Skip and Fail throw the test's skip and failure with the reason. The test reads what was thrown as text,
	// so a caught skip can't be reported as this test's own.
	[Theory]
	[InlineData(Outcome.Run, "returned the mask")]
	[InlineData(Outcome.Skip, "SkipException: why")]
	[InlineData(Outcome.Fail, "FailException: why")]
	public void Enforce_EachOutcome_ReachesTheTest(Outcome outcome, string reached)
	{
		var mask = FirstCpus(2);
		string result;
		try
		{
			result = ReferenceEquals(Enforce((outcome, "why", mask)), mask) ? "returned the mask" : "returned another mask";
		}
		catch (Exception thrown)
		{
			result = $"{thrown.GetType().Name}: {thrown.Message.Replace("$XunitDynamicSkip$", "")}";
		}
		Assert.Equal(reached, result);
	}

	// A timespec's seconds and nanoseconds, in nanoseconds.
	[Theory]
	[InlineData(0, 5, 5)]
	[InlineData(1, 0, 1e9)]
	[InlineData(2, 999_999_999, 2_999_999_999)]
	public void CpuTime_ReadsTheSecondsAndNanoseconds(long seconds, long nanoseconds, double total) =>
		Assert.Equal(total, CpuTime(() => (0, 0, new TimeSpec { Seconds = (nint)seconds, Nanoseconds = (nint)nanoseconds })));

	[Fact]
	public void CpuTime_ClockTheKernelRejects_ThrowsWithItsErrno()
	{
		Assert.SkipUnless(OperatingSystem.IsLinux(), "the clock ids are Linux's");
		// clock_gettime rejects an unknown clock id with EINVAL, 22.
		var thrown = Assert.Throws<InvalidOperationException>(() => CpuTime(-1));
		Assert.Equal("clock_gettime failed: errno 22", thrown.Message);
	}

	[Fact]
	public void CpuTime_ReadFails_ThrowsWithTheErrno()
	{
		var thrown = Assert.Throws<InvalidOperationException>(() => CpuTime(() => (-1, 22, new TimeSpec { Seconds = 1 })));
		Assert.Equal("clock_gettime failed: errno 22", thrown.Message);
	}

	// On the real kernel: a thread held to one CPU in a process allowed more is a pin that leaked, on CI or off it, so the check the
	// real-kernel tests start with fails them. What it throws is read as text, as in Enforce's test.
	[Fact]
	public void RealMaskOfTwoCpusOrMore_ThisThreadHeldToOneCpu_FailsAsALeakedPin()
	{
		var before = RealMaskOfTwoCpusOrMore();
		string result;
		try
		{
			Assert.Equal(0, CpuPin.Kernel.SetAffinity(Mask(Cpus(before)[^1])));
			result = $"returned {Cpus(RealMaskOfTwoCpusOrMore()).Count} CPUs";
		}
		catch (Exception thrown)
		{
			result = $"{thrown.GetType().Name}: {thrown.Message.Replace("$XunitDynamicSkip$", "")}";
		}
		finally
		{
			_ = CpuPin.Kernel.SetAffinity(before);
		}
		Assert.Equal("FailException: this thread is held to one CPU: an earlier pin wasn't let go", result);
	}

	static ulong[] RealMask()
	{
		var mask = new ulong[CpuPin.MaskWords];
		Assert.Equal(0, CpuPin.Kernel.GetAffinity(mask));
		return mask;
	}

	// With one CPU in the thread's mask, the pin holds it there, P-core or not: on a hybrid machine the highest CPU is an E-core and the
	// mask holds no P-core, so this is the fallback. The CPU isn't CPU 0 as the mask holds two or more, so a pin to CPU 0, or to any CPU
	// but the one the thread is on, fails the mask check rather than being right by chance.
	[Fact]
	public void CpuPin_OnLinux_MaskOfOneCpu_PinsThisThreadToIt()
	{
		var before = RealMaskOfTwoCpusOrMore();
		var cpu = Cpus(before)[^1];
		try
		{
			Assert.Equal(0, CpuPin.Kernel.SetAffinity(Mask(cpu)));
			using (var pin = CpuPin.ToThisCpu())
			{
				Assert.True(pin.IsPinned);
				Assert.Equal(Mask(cpu), RealMask());
			}
			Assert.Equal(Mask(cpu), RealMask());
		}
		finally
		{
			_ = CpuPin.Kernel.SetAffinity(before);
		}
	}

	// On a hybrid machine, a thread on an E-core is pinned to its mask's lowest P-core, then let go. The kernel's affinity calls are real;
	// only the CPU the thread is on is fixed, to the mask's highest E-core, as the scheduler may move it before the pin asks. HybridCheck
	// decides whether the machine can show it.
	[Fact]
	public void CpuPin_OnAHybridLinuxMachine_PinsToTheMasksLowestPCore()
	{
		var before = RealMaskOfTwoCpusOrMore();
		var (fast, slow) = Enforce(HybridCheck(File.Exists(CpuPin.FastCpusPath), CpuPin.Kernel.FastCpus!(), before, OnCi));
		try
		{
			using (var pin = CpuPin.ToThisCpu(CpuPin.Kernel with { GetCpu = () => slow[^1] }))
			{
				Assert.True(pin.IsPinned);
				Assert.Equal(Mask(fast[0]), RealMask());
			}
			Assert.Equal(before, RealMask());
		}
		finally
		{
			_ = CpuPin.Kernel.SetAffinity(before);
		}
	}

	// What the hybrid test makes of the machine. With no P-core list (not an Intel hybrid machine, CI's runners) it skips, on CI or off.
	// With a list it runs, whatever CI says, unless the list can't be read or parsed, or the thread's mask lacks a P-core or an E-core
	// to move from: then it skips off CI and fails on CI, as CheckPinning does. On Run it hands back the mask's P-cores and E-cores.
	static (Outcome Outcome, string Reason, (int[] Fast, int[] Slow) Found) HybridCheck(bool listExists, string? list, ulong[] mask,
		bool onCi)
	{
		if (!listExists)
			return (Outcome.Skip, $"this machine lists no P-cores (no {CpuPin.FastCpusPath})", ([], []));
		var cpus = Cpus(mask);
		var listed = CpuPin.ParseCpuList(list);
		var fast = listed is null ? [] : cpus.Intersect(listed).ToArray();
		var slow = listed is null ? [] : cpus.Except(listed).ToArray();
		var reason = listed is null ? $"the P-core list in {CpuPin.FastCpusPath} can't be read"
			: fast.Length == 0 ? "this thread's mask holds no P-core"
			: slow.Length == 0 ? "this thread's mask holds no E-core to move from"
			: "";
		return (reason == "" ? Outcome.Run : onCi ? Outcome.Fail : Outcome.Skip, reason, (fast, slow));
	}

	// The warm-ups run on the thread's own mask and every timed run on one CPU; then the thread is let go. The clock is a counter, so the
	// ratio is 1 and only the pin is checked.
	[Fact]
	public void AssertLinear_PinsTheThreadWhileItMeasures_AndLetsItGo()
	{
		var before = RealMaskOfTwoCpusOrMore();
		List<int> cpus = [];
		ulong[] after;
		var now = 0.0;
		try
		{
			AssertLinear(Letters, _ => cpus.Add(Cpus(RealMask()).Count), () => now++);
		}
		finally
		{
			after = RealMask();
			_ = CpuPin.Kernel.SetAffinity(before);
		}
		Assert.Equal([.. Enumerable.Repeat(Cpus(before).Count, 2), .. Enumerable.Repeat(1, 14)], cpus);
		Assert.Equal(before, after);
	}

	// On a hybrid machine, AssertLinear's own pin (ToThisCpu() with the real kernel, P-core list and all) times every run on a P-core of
	// the thread's mask, though the thread starts on an E-core: it's moved to the mask's highest E-core, then given its whole mask back,
	// so only the pin's move takes it to a P-core. HybridCheck decides whether the machine can show it, as for the pin's own test.
	[Fact]
	public void AssertLinear_OnAHybridLinuxMachine_TimesEveryRunOnAPCore()
	{
		var before = RealMaskOfTwoCpusOrMore();
		var (fast, slow) = Enforce(HybridCheck(File.Exists(CpuPin.FastCpusPath), CpuPin.Kernel.FastCpus!(), before, OnCi));
		List<int> timed = [];
		var scans = 0;
		var now = 0.0;
		try
		{
			Assert.Equal(0, CpuPin.Kernel.SetAffinity(Mask(slow[^1])));
			Assert.Equal(0, CpuPin.Kernel.SetAffinity(before));
			AssertLinear(Letters, _ =>
			{
				// The first two scans are the warm-ups, before the pin.
				if (scans++ >= 2)
					timed.Add(CpuPin.Kernel.GetCpu());
			}, () => now++);
		}
		finally
		{
			_ = CpuPin.Kernel.SetAffinity(before);
		}
		Assert.Equal(2 * Rounds, timed.Count);
		Assert.All(timed, cpu => Assert.Contains(cpu, fast));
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
