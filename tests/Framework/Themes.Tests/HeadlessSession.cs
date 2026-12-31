namespace Themes.Tests;

/// <summary>Locates the repository, so tests can compare the port with the vendored upstream files.</summary>
public static class RepoPaths
{
    /// <summary>The repository root: the first folder above the test binaries that holds upstream.lock.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The vendored WPF-Framework sources.</summary>
    public static string UpstreamFrameworkSrc => Path.Combine(Root, "upstream", "WPF-Framework", "src");

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "upstream.lock")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Could not find the repository root (upstream.lock).");
    }
}
