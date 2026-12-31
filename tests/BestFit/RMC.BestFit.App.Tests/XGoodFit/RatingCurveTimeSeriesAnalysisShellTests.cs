using Microsoft.VisualStudio.TestTools.UnitTesting;
using static RMC.BestFit.App.Tests.XGoodFit.RatingCurveTimeSeriesTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Rating Curve and Time Series Analysis views in the main window, as MainProjectNode opens them
    /// from the explorer, with their properties beside them, their plots' properties, closing and opening them again,
    /// and the Estimate button.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class RatingCurveTimeSeriesAnalysisShellTests : AnalysisShellTestBase
    {
        private const string MississippiProject = "usgs-07024175-mississippi-rating-curve";
        private const string ClassicProject = "classic-time-series-examples";

        /// <summary>
        /// The explorer opens the analysis's document with its properties, twice (a closed document opens again), and
        /// closing it changes nothing; then the Estimate button reruns the analysis, and its saved seed gives the saved
        /// fit again (the walkthroughs' DIC, curves and limits).
        /// </summary>
        [TestMethod]
        [DataRow(MississippiProject, NewMadrid)]
        [DataRow(ClassicProject, Nile)]
        public void TheDocument_ShowsTheAnalysis_AndOpensAgain_AndEstimateGivesTheSavedFit(string example, string name) =>
            OpenTwiceAndEstimate(example, name);

        /// <summary>
        /// Captures the main window with the Rating Curve and Time Series analyses open in the Light, Dark and Blue themes,
        /// in artifacts/screenshots/{rating-curve,time-series-analysis}-main-{theme}.png.
        /// </summary>
        [TestMethod]
        [TestCategory("Capture")]
        [DataRow(MississippiProject, NewMadrid, "rating-curve")]
        [DataRow(ClassicProject, Airline, "time-series-analysis")]
        public void CaptureTheMainWindow_WithTheAnalysisOpen_InEveryTheme(string example, string name, string prefix) =>
            CaptureInEveryTheme(example, name, prefix + "-main");
    }
}
