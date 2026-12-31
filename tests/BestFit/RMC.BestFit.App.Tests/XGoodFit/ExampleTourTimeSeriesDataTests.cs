using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>XGoodFit addition: the <see cref="ExampleTour"/> of examples/1-time-series-data.</summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class ExampleTourTimeSeriesDataTests
    {
        [TestMethod]
        [TestCategory(ExampleTour.Category)]
        [DataRow("abom-download-example")]
        [DataRow("chmn-download-example")]
        [DataRow("ghcn-download-example")]
        [DataRow("hec-dss-import-example")]
        [DataRow("manual-entry-example")]
        [DataRow("usgs-download-example")]
        public void EveryElement_OpensItsDocumentAndProperties_AndChangesNothing(string example) =>
            HeadlessSession.Run(() => { ExampleTour.Run(example); });
    }
}
