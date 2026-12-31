using System.Collections.Generic;
using System.Linq;
using FrameworkInterfaces;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using FrameworkUI;
using FrameworkUI.ProjectExplorer;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OxyPlot.Wpf;
using OxyPlotControls;
using RMC.BestFit.UI;
using RMC_BestFit;
using WpfCompat;
using static RMC.BestFit.App.Tests.XGoodFit.BestFitShell;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Univariate and Bulletin 17C analysis views in the main window, as MainProjectNode opens
    /// them from the explorer, with their properties beside them, their plots' properties, closing and opening them
    /// again, and the Estimate button.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class UnivariateAnalysisShellTests : AnalysisShellTestBase
    {
        private const string Example = "sinnemahoning-move3-b17c";
        private static readonly ThemeColor[] Themes = { ThemeColor.Light, ThemeColor.Dark, ThemeColor.Blue };

        [TestMethod]
        public void TheDocuments_ShowTheAnalyses_AndTheirProperties_AndOpenAgainAfterClosing() => BestFitShell.Run(Example, (window, node, project) =>
        {
            var univariate = Analysis<UnivariateAnalysis>(project, "LPIII - No Extension");
            var b17c = Analysis<B17CAnalysis>(project, "B17C - LPIII - No Extension");
            foreach (IElement element in new IElement[] { univariate, b17c })
                for (int opened = 0; opened < 2; opened++)
                    ShowAndClose(window, node, element);
            Assert.IsFalse(project.IsDirty, "the project is unchanged");

            // Format Axis shows a diagnostic plot's properties too, once its menu has closed. (As upstream, showing an
            // axis without a number format gives it an empty one, a change.)
            window.DoubleClick(ElementNode.FindElementNode(univariate, node).NodeHeader);
            UnivariateAnalysisTesting.Select(Shown<UnivariateAnalysisControl>(window).KernelDensityTabItem);
            Plot density = univariate.BayesianPlots.KernelDensityPlot;
            OxyPlot.OxyRect area = density.ActualModel.PlotArea;
            Point leftAxis = density.TranslatePoint(new Point(area.Left - 12, area.Center.Y), window).Value;
            window.MouseDown(leftAxis, MouseButton.Right);
            window.MouseUp(leftAxis, MouseButton.Right);
            BestFitShell.Frame();
            ContextMenu menu = window.GetVisualDescendants().OfType<ContextMenu>().Single(m => m.IsOpen);
            window.Click(menu.Items.OfType<MenuItem>().Single(m => (string)m.Header == "Format Axis: Density"));
            Assert.AreSame(density, Shown<OxyPlotPropertiesControl>(window).Plot);
        });

        [TestMethod]
        public void Estimate_RunsTheB17CAnalysis_AndItsSeedGivesTheSavedFit() => BestFitShell.Run(Example, (window, node, project) =>
        {
            // Upstream's Estimate button disables the main window's menus and panes while the analysis runs.
            Application.Current.MainWindow = window;
            var b17c = Analysis<B17CAnalysis>(project, "B17C - LPIII - No Extension");
            window.DoubleClick(ElementNode.FindElementNode(b17c, node).NodeHeader);
            var properties = Shown<B17CAnalysisPropertiesControl>(window);
            var saved = b17c.AnalysisResults;
            double[] mode = (double[])saved.ModeCurve.Clone(), mean = (double[])saved.MeanCurve.Clone();
            double[,] intervals = (double[,])saved.ConfidenceIntervals.Clone();

            Estimate(properties.EstimateButton, properties.CancelButton, properties.PropertiesExpander);

            // The panel and shell are back, and the view shows the new results: the saved settings and seed
            // give the saved fit again.
            Assert.AreEqual(Visibility.Hidden, properties.ProgressBar.Visibility);
            Assert.IsTrue(b17c.IsEstimated);
            var results = b17c.AnalysisResults;
            Assert.AreNotSame(saved, results, "a new run");
            for (int i = 0; i < mode.Length; i++)
            {
                UnivariateAnalysisTesting.AssertClose(mode[i], results.ModeCurve[i], "the computed curve at " + i);
                UnivariateAnalysisTesting.AssertClose(mean[i], results.MeanCurve[i], "the expected probability curve at " + i);
                UnivariateAnalysisTesting.AssertClose(intervals[i, 0], results.ConfidenceIntervals[i, 0], "the lower limit at " + i);
                UnivariateAnalysisTesting.AssertClose(intervals[i, 1], results.ConfidenceIntervals[i, 1], "the upper limit at " + i);
            }
            BestFitShell.Frame();
            var points = ((IEnumerable<Avalonia.Point>)b17c.FrequencyPlot.Series.Single(s => s.Name == "PosteriorMode").ItemsSource).ToList();
            Assert.AreEqual(results.ModeCurve[0], points[0].Y, "the view shows the new run");
            Assert.IsNull(WpfCompat.Input.Mouse.OverrideCursor, "the wait cursor is gone");
        });

        [TestMethod]
        public void Estimate_RunsTheBayesianAnalysis_AndItsSeedGivesTheSavedFit() => BestFitShell.Run(Example, (window, node, project) =>
        {
            var univariate = Analysis<UnivariateAnalysis>(project, "LPIII - No Extension");
            EstimateAgain(window, node, univariate);
        });

        /// <summary>
        /// Captures the main window with a Bulletin 17C fit open in the Light, Dark and Blue themes, in
        /// artifacts/screenshots/univariate-main-b17c-{theme}.png. (BootstrapCaptures has a Bayesian fit's.)
        /// </summary>
        [TestMethod]
        [TestCategory("Capture")]
        public void CaptureTheMainWindow_WithTheB17CAnalysisOpen_InEveryTheme() =>
            CaptureInEveryTheme(Example, "B17C - LPIII - No Extension", "univariate-main-b17c");

        private static T Analysis<T>(BestFitProject project, string name) where T : IElement =>
            project.ElementCollections.OfType<UnivariateAnalysisCollection>().Single().OfType<T>().Single(e => e.Name == name);
    }
}
