namespace Workflows.Tests.Support;

/// <summary>A folder under the system's temp folder, outside the checkout, removed with everything in it when disposed.</summary>
internal sealed class TempFolder : IDisposable
{
	public TempFolder() => Path = Directory.CreateTempSubdirectory("workflows-tests-").FullName;

	public string Path { get; }

	/// <summary>The path of name under the folder, which isn't created.</summary>
	public string File(string name) => System.IO.Path.Combine(Path, name);

	/// <summary>The folder name under this one, created.</summary>
	public string Folder(string name) => Directory.CreateDirectory(System.IO.Path.Combine(Path, name)).FullName;

	public void Dispose()
	{
		try
		{
			Directory.Delete(Path, recursive: true);
		}
		catch (IOException)
		{
			// A process a test left behind may still be writing there; the system's temp cleanup takes it.
		}
		catch (UnauthorizedAccessException)
		{
			// The same, for a file a test made read-only.
		}
	}
}
