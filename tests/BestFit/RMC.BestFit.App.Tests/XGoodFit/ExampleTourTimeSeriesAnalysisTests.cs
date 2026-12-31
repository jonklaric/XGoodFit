using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>XGoodFit addition: the <see cref="ExampleTour"/> of examples/7-time-series-analysis.</summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class ExampleTourTimeSeriesAnalysisTests
    {
        [TestMethod]
        [TestCategory(ExampleTour.Category)]
        [DataRow("classic-time-series-examples")]
        [DataRow("synthetic-time-series-examples")]
        [DataRow("time-series-regression-example")]
        public void EveryElement_OpensItsDocumentAndProperties_AndChangesNothing(string example) =>
            HeadlessSession.Run(() => { ExampleTour.Run(example); });
    }
}
