using System.Runtime.Versioning;

// The workflows' steps run on Linux runners, and the tests run them with bash and set Unix file modes, so they run on Linux and macOS.
[assembly: SupportedOSPlatform("linux")]
[assembly: SupportedOSPlatform("macos")]
