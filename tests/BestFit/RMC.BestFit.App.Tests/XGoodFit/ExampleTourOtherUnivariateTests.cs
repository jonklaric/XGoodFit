using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>XGoodFit addition: the <see cref="ExampleTour"/> of examples/4-univariate-distribution-analysis/3-5.</summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class ExampleTourOtherUnivariateTests
    {
        [TestMethod]
        [TestCategory(ExampleTour.Category)]
        [DataRow("point-process-examples")]
        [DataRow("mixture-distribution-examples")]
        [DataRow("mixed-population-examples")]
        public void EveryElement_OpensItsDocumentAndProperties_AndChangesNothing(string example) =>
            HeadlessSession.Run(() => { ExampleTour.Run(example); });
    }
}
