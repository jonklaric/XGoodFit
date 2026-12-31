using Microsoft.VisualStudio.TestTools.UnitTesting;
using static RMC.BestFit.App.Tests.XGoodFit.PointProcessMixtureTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Point Process and Mixture analysis views in the main window, as MainProjectNode opens them
    /// from the explorer, with their properties beside them, their plots' properties, closing and opening them again,
    /// and the Estimate button.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class PointProcessMixtureShellTests : AnalysisShellTestBase
    {
        private const string PointProcessProject = "point-process-examples";
        private const string MixtureProject = "mixture-distribution-examples";

        /// <summary>
        /// The explorer opens the analysis's document with its properties, twice (a closed document opens again), and
        /// closing it changes nothing; then the Estimate button reruns the analysis, and its saved seed gives the saved
        /// fit again (the walkthroughs' DIC, curves and limits).
        /// </summary>
        [TestMethod]
        [DataRow(PointProcessProject, BigBear)]
        [DataRow(MixtureProject, TwoNormals)]
        public void TheDocument_ShowsTheAnalysis_AndOpensAgain_AndEstimateGivesTheSavedFit(string example, string name) =>
            OpenTwiceAndEstimate(example, name);

        /// <summary>
        /// Captures the main window with the Point Process and Mixture fits open in the Light, Dark and Blue themes, in
        /// artifacts/screenshots/{point-process,mixture}-main-{theme}.png.
        /// </summary>
        [TestMethod]
        [TestCategory("Capture")]
        [DataRow(PointProcessProject, Seasonal, "point-process")]
        [DataRow(MixtureProject, TwoNormals, "mixture")]
        public void CaptureTheMainWindow_WithTheAnalysisOpen_InEveryTheme(string example, string name, string prefix) =>
            CaptureInEveryTheme(example, name, prefix + "-main");
    }
}
