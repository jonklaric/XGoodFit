using Avalonia.Controls;
using FrameworkUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;
using static RMC.BestFit.App.Tests.XGoodFit.UnivariateAnalysisTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: captures of the Composite Analysis view and its properties panel in the Light, Dark and
    /// Blue themes, on the composite example's competing-risks maximum and fixed-weight mixture, in
    /// <c>artifacts/screenshots/composite-*-{theme}.png</c>.
    /// </summary>
    /// <remarks>
    /// Compare with RMC-BestFit's native export of the competing-risks composite,
    /// <c>sample-data/RMC-BestFit/examples/4-univariate-distribution-analysis/5-composite-analysis/screenshots/mixed-population-frequency.png</c>,
    /// and the walkthrough's figures of both, <c>images/mixed-population-examples-{competing-maximum,fixed-mixture}.png</c>,
    /// as UnivariateAnalysisCaptures says.
    /// </remarks>
    [TestClass]
    [DoNotParallelize]
    public sealed class CompositeAnalysisCaptures : AnalysisCaptureBase
    {
        [STATestMethod]
        [TestCategory("Capture")]
        public void CaptureTheView_InEveryTheme()
        {
            var project = Open(CompositeAnalysisViewTests.Example);
            try
            {
                foreach (string suffix in EveryTheme())
                {
                    var competing = Element<CompositeAnalysis>(project, CompositeAnalysisViewTests.Competing);
                    var view = new CompositeAnalysisControl { Element = competing };
                    Window window = Show(view, 1185, 760);
                    Capture(window, "composite-frequency" + suffix);
                    view.ShowFilterToggleButton.IsChecked = true;
                    Settle();
                    Capture(window, "composite-frequency-alternatives" + suffix);
                    view.ShowFilterToggleButton.IsChecked = false;
                    Select(CompositeAnalysisViewTests.Tab(view, 1));
                    Capture(window, "composite-tables" + suffix);
                    Select(CompositeAnalysisViewTests.Tab(view, 0));
                    CloseDocument(window);

                    var mixture = Element<CompositeAnalysis>(project, CompositeAnalysisViewTests.Mixture);
                    window = Show(new CompositeAnalysisControl { Element = mixture }, 1185, 760);
                    Capture(window, "composite-mixture-frequency" + suffix);
                    CloseDocument(window);

                    // The properties panel, on each tab, as the shell's properties pane shows it: the competing-risks
                    // composite's options, and the mixture's weights.
                    var properties = new CompositeAnalysisPropertiesControl { Element = competing };
                    CapturePanel(properties, "composite-properties", suffix, properties.Options_TabItem);
                    properties.Element = null;
                    properties = new CompositeAnalysisPropertiesControl { Element = mixture };
                    window = Show(properties, 420, 1000);
                    Capture(window, "composite-properties-mixture" + suffix);
                    CloseDocument(window);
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
