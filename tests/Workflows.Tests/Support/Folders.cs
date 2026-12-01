namespace Workflows.Tests.Support;

/// <summary>Copies of the repo's folders, for a step that runs from a root of its own.</summary>
internal static class Folders
{
	/// <summary>Copies from, every file and folder under it, to to, which can't be in the checkout. File modes are kept.</summary>
	public static void Copy(string from, string to)
	{
		ArgumentNullException.ThrowIfNull(from);
		ArgumentNullException.ThrowIfNull(to);
		Processes.RejectInRepo(to, nameof(to));
		Directory.CreateDirectory(to);
		foreach (var file in Directory.EnumerateFiles(from))
			File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
		foreach (var folder in Directory.EnumerateDirectories(from))
			Copy(folder, Path.Combine(to, Path.GetFileName(folder)));
	}
}
