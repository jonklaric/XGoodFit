namespace Reproducibility;

/// <summary>
/// Differences the check found and explained as upstream issues (IssuesToRaise/), by analysis and platform. Their
/// unexplained values are classed <see cref="ValueClass.Known"/>, so the weekly run reports them, with their issue,
/// without failing. Remove an entry when its issue is fixed.
/// </summary>
public static class KnownIssues
{
    /// <summary>The known cases: the example (its file name, without .bestfit), the analysis, the platform, and the issue.</summary>
    public static readonly IReadOnlyList<(string Example, string Analysis, string Platform, string Issue)> All = new (string, string, string, string)[]
    {
        // None now. The one there was, a Bulletin 17C fit of Blakely Mountain Dam's that ended at a wrong answer on macOS
        // x64, came from a fault in Numerics 2.2.0 that 2.3.0 fixes
        // (IssuesToRaise/RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md). An entry looks like this:
        // ("blakely-mountain-dam-b17c-metric", "Systematic + Historical + QPen", "osx-x64", "IssuesToRaise/….md"),
    };

    /// <summary>The issue that explains an analysis's unexplained values on a platform, or null.</summary>
    public static string? For(string example, string analysis, string platform) =>
        All.FirstOrDefault(k => k.Platform == platform && k.Analysis == analysis &&
            string.Equals(Path.GetFileNameWithoutExtension(example), k.Example, StringComparison.Ordinal)).Issue;
}
