using System.Diagnostics;
using System.Globalization;

namespace Workflows.Tests.Support;

// Every process a test starts has one deadline, over its exit, both its outputs and the write of its stdin. Past it the test fails,
// even when a process the step left behind holds its output open, or the step never reads its stdin.
// The class is also the suite's one collection for wall-clock tests, WallClock: they run alone, so a busy machine running other
// tests beside them doesn't stretch what they time. Any test that times something joins it with [Collection(DeadlineTests.WallClock)].
// The definition is this test class rather than an empty one of its own: xUnit needs it public (xUnit1027), and an empty public
// class is one CA1515 asks to make internal.
[CollectionDefinition(WallClock, DisableParallelization = true)]
[Collection(WallClock)]
public sealed class DeadlineTests
{
	/// <summary>The collection that runs its tests alone, for any test that times something.</summary>
	public const string WallClock = nameof(WallClock);

	static WorkflowStep Step(string run) => new("test.yml", "test", "Test step", run, new Dictionary<string, string>());

	static readonly TimeSpan Deadline = TimeSpan.FromSeconds(2);
	static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(60);

	[Fact]
	public void WallClock_ItsTests_RunInItsDefinitionAlone()
	{
		// xUnit applies DisableParallelization only when it finds the definition; a name it can't match makes an ordinary collection.
		var collection = TestContext.Current.TestCollection;

		Assert.NotNull(collection);
		Assert.Equal(typeof(DeadlineTests).FullName, collection.TestCollectionClassName);
	}

	[Fact]
	public void RunStep_PastItsDeadline_FailsAndKillsTheStepAndItsChildren()
	{
		using var folder = new TempFolder();
		var pidFile = folder.File("child.pid");
		var watch = Stopwatch.StartNew();

		var failure = Record.Exception(() => Steps.RunStep(Step("sleep 300 &\necho $! > \"$PID_FILE\"\nwait\n"),
			new Dictionary<string, string> { ["PID_FILE"] = pidFile }, deadline: Deadline));

		Assert.NotNull(failure);
		Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
		Assert.True(watch.Elapsed < Ceiling, $"it took {watch.Elapsed} to stop");
		var child = ReadPid(pidFile);
		Assert.False(IsRunning(child), $"the step's child {child} is still running");
	}

	[Fact]
	public void RunStep_AnOrphanHoldingStdout_FailsAtTheDeadlineAndKillsTheOrphan()
	{
		using var folder = new TempFolder();
		var pidFile = folder.File("orphan.pid");
		try
		{
			var watch = Stopwatch.StartNew();

			// The subshell exits at once, so its sleep is reparented out of the step's process tree, but it stays in the step's process
			// group and still holds stdout: the deadline kills the group, so the orphan goes with it.
			var failure = Record.Exception(() => Steps.RunStep(Step("(sleep 300 & echo $! > \"$PID_FILE\")\necho done\n"),
				new Dictionary<string, string> { ["PID_FILE"] = pidFile }, deadline: Deadline));

			Assert.True(watch.Elapsed < Ceiling, $"it took {watch.Elapsed} to stop");
			Assert.NotNull(failure);
			Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
			var orphan = ReadPid(pidFile);
			Assert.False(IsRunning(orphan), $"the step's orphan {orphan} is still running");
		}
		finally
		{
			// A fallback, so a regression doesn't leave the orphan running for five minutes.
			if (File.Exists(pidFile))
				Kill(ReadPid(pidFile));
		}
	}

	[Fact]
	public void RunStep_AChildInASessionOfItsOwn_FailsAtTheDeadlineAndKillsTheChild()
	{
		using var folder = new TempFolder();
		var pidFile = folder.File("child.pid");
		try
		{
			var watch = Stopwatch.StartNew();

			// The child leaves the step's session and process group but stays the step's child, holding its stdout. Killing the group
			// first would kill the step, the child's parent, and the child, reparented, would drop out of the step's process tree.
			var failure = Record.Exception(() => Steps.RunStep(
				Step("python3 -c 'import os, time; os.setsid(); time.sleep(300)' &\necho $! > \"$PID_FILE\"\nwait\n"),
				new Dictionary<string, string> { ["PID_FILE"] = pidFile }, deadline: Deadline));

			Assert.True(watch.Elapsed < Ceiling, $"it took {watch.Elapsed} to stop");
			Assert.NotNull(failure);
			Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
			var child = ReadPid(pidFile);
			Assert.False(IsRunning(child), $"the step's child {child}, in a session of its own, is still running");
		}
		finally
		{
			// A fallback, so a regression doesn't leave the child running for five minutes.
			if (File.Exists(pidFile))
				Kill(ReadPid(pidFile));
		}
	}

	[Fact]
	public void RunStep_StdinThatIsNeverRead_FailsAtTheDeadline()
	{
		using var folder = new TempFolder();
		var pidFile = folder.File("step.pid");
		var watch = Stopwatch.StartNew();

		// 1 MiB, far past a pipe's buffer, so a write that waits for the step to read it never ends.
		var failure = Record.Exception(() => Steps.RunStep(Step("echo $$ > \"$PID_FILE\"\nexec sleep 300\n"),
			new Dictionary<string, string> { ["PID_FILE"] = pidFile }, new string('x', 1 << 20), deadline: Deadline));

		Assert.True(watch.Elapsed < Ceiling, $"it took {watch.Elapsed} to stop");
		Assert.NotNull(failure);
		Assert.Contains("deadline", failure.Message, StringComparison.Ordinal);
		var step = ReadPid(pidFile);
		Assert.False(IsRunning(step), $"the step {step} is still running");
	}

	static int ReadPid(string file) => int.Parse(File.ReadAllText(file).Trim(), CultureInfo.InvariantCulture);

	static bool IsRunning(int pid)
	{
		try
		{
			using var process = Process.GetProcessById(pid);
			return !process.WaitForExit(TimeSpan.FromSeconds(5));
		}
		catch (ArgumentException)
		{
			return false;
		}
	}

	static void Kill(int pid)
	{
		try
		{
			using var process = Process.GetProcessById(pid);
			process.Kill();
		}
		catch (ArgumentException)
		{
			// Already gone.
		}
		catch (InvalidOperationException)
		{
			// Already gone.
		}
	}
}
