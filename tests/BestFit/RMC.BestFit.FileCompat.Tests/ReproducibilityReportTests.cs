using Reproducibility;

namespace RMC.BestFit.FileCompat.Tests;

/// <summary>XGoodFit addition: when tools/Reproducibility's compare step fails (its exit code is <see cref="Report.HasUnexplained"/>).</summary>
[TestClass]
public sealed class ReproducibilityReportTests
{
    private const string RmcBestFit = "RMC-BestFit 2.0.1";

    [TestMethod]
    public void AMonteCarloDifference_FailsOnlyBetweenThePortAndRmcBestFitOnOnePlatform()
    {
        Assert.IsTrue(Fails(Run("win-x64", Runner.XGoodFit, 100), Run("win-x64", RmcBestFit, 101)), "the port must compute exactly what RMC-BestFit does");
        Assert.IsFalse(Fails(Run("win-x64", Runner.XGoodFit, 100), Run("win-x64", RmcBestFit, 100), Run("linux-x64", Runner.XGoodFit, 101)), "another OS's maths library may change the draws");
        Assert.IsFalse(Fails(Run("linux-x64", Runner.XGoodFit, 100), Run("win-x64", RmcBestFit, 101)), "so may it without the port's Windows run");
        Assert.IsTrue(Fails("linux-x64", Run("win-x64", Runner.XGoodFit, 100), Run("win-x64", RmcBestFit, 101), Run("linux-x64", Runner.XGoodFit, 101)), "whichever run is the baseline");
    }

    [TestMethod]
    public void AnAnalysisOnlySomeRunsReadAsEstimated_Fails()
    {
        RunFile unread = Run("win-x64", Runner.XGoodFit, 0) with
        {
            Analyses = [new AnalysisRecord("example.bestfit", "", "MCMC", "", "", AnalysisStatus.NotEstimated, null, null, null)],
        };
        Assert.IsTrue(Fails(unread, Run("win-x64", RmcBestFit, 100)), "the port lost the saved results");
        Assert.IsFalse(Fails(unread, unread with { Environment = unread.Environment with { Application = RmcBestFit } }), "the project has none");
    }

    private static RunFile Run(string platform, string application, double limit) => new(
        RunFile.CurrentFormat, new EnvironmentInfo(application, platform, "", "", "", 1, "", "", null), "examples", [], 1,
        [new AnalysisRecord("example.bestfit", "", "MCMC", "", "", AnalysisStatus.Rerun, null, 1, [new ResultValue("limit", ValueRole.MonteCarlo, null, limit)])]);

    private static bool Fails(params RunFile[] runs) => Fails(null, runs);

    private static bool Fails(string? baseline, params RunFile[] runs)
    {
        string folder = Directory.CreateTempSubdirectory("xgf-reproducibility-").FullName;
        try
        {
            for (int i = 0; i < runs.Length; i++)
                runs[i].Write(Path.Combine(folder, i + ".json"));
            Report report = Report.Read([folder], baseline);
            report.Write();
            return report.HasUnexplained;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
