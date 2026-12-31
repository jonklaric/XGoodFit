using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>XGoodFit addition: the <see cref="ExampleTour"/> of examples/6-rating-curve-analysis.</summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class ExampleTourRatingCurveTests
    {
        [TestMethod]
        [TestCategory(ExampleTour.Category)]
        [DataRow("synthetic-rating-curve-examples")]
        [DataRow("usgs-07024175-mississippi-rating-curve")]
        public void EveryElement_OpensItsDocumentAndProperties_AndChangesNothing(string example) =>
            HeadlessSession.Run(() => { ExampleTour.Run(example); });
    }
}
