using Avalonia.Controls;
using FrameworkUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: captures of the Coincident Frequency Analysis view and its properties panel in the Light,
    /// Dark and Blue themes, on the sum-of-two-Normals example's near-zero correlation analysis, in
    /// <c>artifacts/screenshots/coincident-*-{theme}.png</c>.
    /// </summary>
    /// <remarks>
    /// Compare with RMC-BestFit's native export of that analysis,
    /// <c>sample-data/RMC-BestFit/examples/5-bivariate-distribution-analysis/2-coincident-frequency/screenshots/sum-near-zero-response.png</c>,
    /// and the walkthrough's figure of it, <c>images/sum-two-normals-near-zero-response.png</c>, as UnivariateAnalysisCaptures says.
    /// </remarks>
    [TestClass]
    [DoNotParallelize]
    public sealed class CoincidentFrequencyCaptures : AnalysisCaptureBase
    {
        [STATestMethod]
        [TestCategory("Capture")]
        public void CaptureTheView_InEveryTheme()
        {
            var project = Open(CoincidentFrequencyViewTests.SumOfNormals);
            try
            {
                foreach (string suffix in EveryTheme())
                {
                    var element = Element<CoincidentFrequencyAnalysis>(project, CoincidentFrequencyViewTests.NearZero);
                    var view = new CoincidentFrequencyControl { Element = element };
                    Window window = Show(view, 1185, 760);
                    Capture(window, "coincident-response-grid" + suffix);
                    CoincidentFrequencyViewTests.Select(view, 1);
                    Capture(window, "coincident-frequency" + suffix);
                    CoincidentFrequencyViewTests.Select(view, 2);
                    Capture(window, "coincident-tables" + suffix);
                    CloseDocument(window);

                    // The properties panel, on each tab, as the shell's properties pane shows it.
                    var properties = new CoincidentFrequencyPropertiesControl { Element = element };
                    CapturePanel(properties, "coincident-properties", suffix, output: properties.Output_TabItem);
                    properties.Element = null;
                }
            }
            finally
            {
                Close(project);
            }
        }
    }
}
