namespace WpfCompat;

/// <summary>Windows' rule for file names, for names that must work on every OS.</summary>
public static class FileNames
{
    /// <summary>
    /// What <c>Path.GetInvalidFileNameChars()</c> returns on Windows, in its order; elsewhere .NET's list has
    /// only NUL and '/'.
    /// </summary>
    public static char[] InvalidCharacters { get; } =
        ['"', '<', '>', '|', .. Enumerable.Range(0, 32).Select(i => (char)i), ':', '*', '?', '\\', '/'];
}
