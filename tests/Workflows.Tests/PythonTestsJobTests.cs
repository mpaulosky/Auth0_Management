using Workflows.Tests.Support;

namespace Workflows.Tests;

// ci.yml's python-tests job, interim until #6 removes it: its Run pytest step passes pytest's exit 5 (nothing collected) only while
// .github/scripts/tests holds no Python test file, by the glob the pre-push hook's 78-pytest.sh step skips on. Exit 5 with a test file
// there means pytest stopped finding it (a rename, a collection-path mistake), so the step fails. With no folder at all, the step passes
// without running pytest, which would exit 4.
public class PythonTestsJobTests
{
	// The step's python is a fake on PATH that exits with $PYTEST_STATUS, beside the system's folders for bash's own commands.
	static ProcessResult Run(int pytestStatus, params string[] testFiles) => Run(pytestStatus, folder: true, testFiles);

	static ProcessResult Run(int pytestStatus, bool folder, params string[] testFiles)
	{
		using var scratch = new TempFolder();
		var bin = scratch.Folder("bin");
		var python = Path.Combine(bin, "python");
		File.WriteAllText(python, "#!/bin/sh\nexit \"$PYTEST_STATUS\"\n");
		File.SetUnixFileMode(python, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		var root = scratch.Folder("root");
		if (folder)
		{
			var tests = Directory.CreateDirectory(Path.Combine(root, ".github", "scripts", "tests")).FullName;
			File.WriteAllText(Path.Combine(tests, "conftest.py"), "");
			foreach (var name in testFiles)
				File.WriteAllText(Path.Combine(tests, name), "def test_x():\n    pass\n");
		}

		return Steps.RunStep(WorkflowFiles.Step("ci.yml", "Run pytest"),
			new Dictionary<string, string> { ["PATH"] = $"{bin}:/usr/bin:/bin", ["PYTEST_STATUS"] = $"{pytestStatus}" }, workingDirectory: root);
	}

	[Fact]
	public void RunPytest_NothingCollectedAndNoTestFileLeft_Passes()
	{
		var done = Run(5);

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
	}

	// Once git drops the emptied folder, pytest exits 4 (no such path): with no folder there are no tests either, so the step passes.
	[Fact]
	public void RunPytest_NoTestsFolder_Passes()
	{
		var done = Run(4, folder: false);

		Assert.True(done.ExitCode == 0, done.Stdout + done.Stderr);
		Assert.Contains("no .github/scripts/tests", done.Stdout, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("test_check.py")]
	[InlineData("check_test.py")]
	public void RunPytest_NothingCollectedWithATestFileLeft_Fails(string testFile)
	{
		var done = Run(5, testFile);

		Assert.True(done.ExitCode == 5, done.Stdout + done.Stderr);
		Assert.Contains(testFile, done.Stdout + done.Stderr, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(0, 0)]
	[InlineData(1, 1)]
	[InlineData(2, 2)]
	public void RunPytest_AnyOtherStatus_IsTheStepsStatus(int pytestStatus, int expected)
	{
		Assert.Equal(expected, Run(pytestStatus, "test_check.py").ExitCode);
		Assert.Equal(expected, Run(pytestStatus).ExitCode);
	}
}
