namespace Workflows.Tests.Support;

// A step that runs from a root of its own gets a copy of the repo's folders there, and never writes into the checkout.
public class FoldersTests
{
	[Fact]
	public void Copy_AFolder_CopiesEveryFileAndFolderUnderItWithTheirModes()
	{
		using var from = new TempFolder();
		using var to = new TempFolder();
		File.WriteAllText(from.File("a.sh"), "a\n");
		File.SetUnixFileMode(from.File("a.sh"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		File.WriteAllText(Path.Combine(from.Folder("sub"), "b.txt"), "b\n");
		var target = Path.Combine(to.Path, "copy");

		Folders.Copy(from.Path, target);

		Assert.Equal("a\n", File.ReadAllText(Path.Combine(target, "a.sh")));
		Assert.True((File.GetUnixFileMode(Path.Combine(target, "a.sh")) & UnixFileMode.UserExecute) != 0);
		Assert.Equal("b\n", File.ReadAllText(Path.Combine(target, "sub", "b.txt")));
	}

	[Fact]
	public void Copy_IntoTheCheckout_Throws()
	{
		using var from = new TempFolder();

		Assert.Throws<ArgumentException>(() => Folders.Copy(from.Path, Repo.Path("obj", "never-written")));
	}
}
