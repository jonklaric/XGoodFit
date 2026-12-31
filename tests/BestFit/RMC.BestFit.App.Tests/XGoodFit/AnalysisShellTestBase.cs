using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using FrameworkInterfaces;
using FrameworkUI;
using FrameworkUI.ProjectExplorer;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Numerics.Distributions;
using OxyPlotControls;
using RMC.BestFit.UI;
using RMC_BestFit;
using WpfCompat;
using static RMC.BestFit.App.Tests.XGoodFit.BestFitShell;
using static RMC.BestFit.App.Tests.XGoodFit.UnivariateAnalysisTesting;
using Wpf = OxyPlot.Wpf;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the main-window tests that the analyses with diagnostic plots share (Univariate, Bulletin 17C,
    /// Point Process, Mixture, Rating Curve and Time Series): opening an analysis from the explorer, its plots'
    /// properties, closing it, and the Estimate button.
    /// </summary>
    public abstract class AnalysisShellTestBase
    {
        private const string FrequencySeries = "CredibleIntervals,PosteriorPredictive,PosteriorMode,ExactData";

        // What the tests use of an open analysis: its view, its main plot and the series that shows, and its properties.
        private sealed record OpenAnalysis(Control View, TabItem ResultsTab, OxyPlotToolbar Toolbar, KernelDensityControl Density, CopyPasteDataGrid Statistics,
            Wpf.Plot Plot, string Series, Wpf.Plot DensityPlot, Func<UncertaintyAnalysisResults> Results, Button Estimate, Button Cancel, Control Settings);

        /// <summary>
        /// Lets the example go, which the shell's project otherwise keeps until the next test opens another
        /// (<see cref="BestFitShell.Close"/> leaves it open), and collects it.
        /// </summary>
        [TestCleanup]
        public void ReleaseExample() => HeadlessSession.Run(() =>
        {
            BestFitProject.GetInstance().Close();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        });

        /// <summary>
        /// Opens the analysis's document twice (a closed document opens again), then reruns the analysis with its Estimate
        /// button.
        /// </summary>
        protected static void OpenTwiceAndEstimate(string example, string name) => Run(example, (window, node, project) =>
        {
            var element = SharedControlsTesting.Element<IElement>(project, name);
            for (int opened = 0; opened < 2; opened++)
                ShowAndClose(window, node, element);
            Assert.IsFalse(project.IsDirty, "the project is unchanged");
            EstimateAgain(window, node, element);
        });

        /// <summary>
        /// Opens the element's document from the explorer, shows its plots' properties and every tab, and closes it, which
        /// changes nothing.
        /// </summary>
        protected static void ShowAndClose(MainWindow window, MainProjectNode node, IElement element)
        {
            OpenAnalysis open = OpenDocument(window, node, element);
            Assert.AreEqual(open.Series, string.Join(",", open.Plot.Series.Select(s => s.Name)));

            // The plot toolbar's Properties button shows the plot's properties in the panel, and closes them again,
            // which gives the analysis its properties back.
            var plotProperties = open.Toolbar.FindControl<Button>("PropertiesButton");
            Click(plotProperties);
            Assert.AreSame(open.Plot, Shown<OxyPlotPropertiesControl>(window).Plot);
            Assert.IsFalse(element.IsDirty, "showing the plot's properties changes nothing");
            Click(plotProperties);
            Assert.IsFalse(window.GetVisualDescendants().OfType<OxyPlotPropertiesControl>().Any(c => c.IsEffectivelyVisible), "the plot's properties closed");

            // A diagnostic plot's toolbar shows its plot's properties.
            List<TabItem> tabs = ((TabControl)open.ResultsTab.Parent).Items.Cast<TabItem>().ToList();
            Select(tabs.Single(t => (string)t.Header == "Kernel Density"));
            var densityProperties = open.Density.PlotToolbar.FindControl<Button>("PropertiesButton");
            Click(densityProperties);
            Assert.AreSame(open.DensityPlot, Shown<OxyPlotPropertiesControl>(window).Plot);
            Click(densityProperties);

            // Every tab, then the document closes: the analysis is as it was.
            foreach (TabItem tab in tabs) Select(tab);
            using (WindowAnswers.WhenOpened<Window>(dialog => dialog.Close()))
                Documents(window).Single(d => d.Content == open.View).Close();
            Frame();
            Assert.IsFalse(window.GetVisualDescendants().Any(v => v == open.View), "the document closed");
            Assert.IsFalse(element.IsDirty, element.Name + " is unchanged");
            Assert.IsFalse(((ElementBase)element).UndoManager.CanUndo, element.Name + " has nothing to undo");
        }

        /// <summary>
        /// Opens the element's document and runs its analysis with the Estimate button: the saved sampler settings and seed
        /// give the saved fit, which the view shows.
        /// </summary>
        protected static void EstimateAgain(MainWindow window, MainProjectNode node, IElement element)
        {
            // Upstream's Estimate button disables the main window's menus and panes while the analysis runs.
            Application.Current.MainWindow = window;
            OpenAnalysis open = OpenDocument(window, node, element);
            var saved = open.Results();
            double dic = saved.DIC;
            double[] mode = (double[])saved.ModeCurve.Clone();
            double[,] intervals = (double[,])saved.ConfidenceIntervals.Clone();
            Estimate(open.Estimate, open.Cancel, open.Settings);

            Assert.IsTrue(((IAnalysisElement)element).IsEstimated);
            var run = open.Results();
            Assert.AreNotSame(saved, run, "a new run");
            AssertClose(dic, run.DIC, "the DIC");
            Assert.AreEqual(mode.Length, run.ModeCurve.Length);
            for (int i = 0; i < mode.Length; i++)
                AssertClose(mode[i], run.ModeCurve[i], "the point estimate's curve at " + i);
            // The lower and upper limits, after a rating curve's stages or a time series' indexes.
            for (int i = 0; i < intervals.GetLength(0); i++)
                for (int column = 0; column < intervals.GetLength(1); column++)
                    AssertClose(intervals[i, column], run.ConfidenceIntervals[i, column], $"the interval's column {column} at {i}");
            Frame();
            Assert.AreEqual(open.Series, string.Join(",", open.Plot.Series.Select(s => s.Name)));
            var point = ((IEnumerable<OxyPlot.DataPoint>)open.Plot.Series.Single(s => s.Name == "PosteriorMode").ItemsSource).First();
            Assert.AreEqual(run.ModeCurve[0], element is RatingCurveAnalysis ? point.X : point.Y, "the view shows the new run");
            Assert.AreEqual(run.DIC, open.Statistics.Items.Cast<SummaryStatistic>().Single(s => s.Name == "DIC").Value, "the summary statistics show the new run");
            Assert.IsNull(WpfCompat.Input.Mouse.OverrideCursor, "the wait cursor is gone");
        }

        /// <summary>
        /// Captures the main window with an analysis open in every theme, in
        /// artifacts/screenshots/<paramref name="prefix"/>-{theme}.png.
        /// </summary>
        protected static void CaptureInEveryTheme(string example, string name, string prefix) => Run(example, (window, node, project) =>
        {
            var element = SharedControlsTesting.Element<IElement>(project, name);
            window.DoubleClick(ElementNode.FindElementNode(element, node).NodeHeader);
            InEveryTheme(theme =>
            {
                ElementNode.FindElementNode(element, node).IsSelected = true;
                SharedControlsTesting.Capture(window, prefix + "-" + theme);
            });
        }, capture: true);

        // The explorer opens the document, with the element's properties beside it; a closed one opens again (upstream's
        // MainProjectNode leaves the closed view holding its element).
        private static OpenAnalysis OpenDocument(MainWindow window, MainProjectNode node, IElement element)
        {
            window.DoubleClick(ElementNode.FindElementNode(element, node).NodeHeader);
            switch (element)
            {
                case UnivariateAnalysis a:
                {
                    var (view, panel) = (Shown<UnivariateAnalysisControl>(window), Shown<UnivariateAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.FrequencyPlot, view.FrequencyPlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.DistributionResultsTabItem, view.FrequencyPlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.FrequencyPlot, FrequencySeries, a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.QuantilePriorsExpander);
                }
                case B17CAnalysis a:
                {
                    var (view, panel) = (Shown<B17CAnalysisControl>(window), Shown<B17CAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.FrequencyPlot, view.FrequencyPlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.DistributionResultsTabItem, view.FrequencyPlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.FrequencyPlot, FrequencySeries, a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.PropertiesExpander);
                }
                case PointProcessAnalysis a:
                {
                    var (view, panel) = (Shown<PointProcessAnalysisControl>(window), Shown<PointProcessAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.FrequencyPlot, view.FrequencyPlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.DistributionResultsTabItem, view.FrequencyPlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.FrequencyPlot, FrequencySeries + ",AMSExactData", a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.PropertiesExpander);
                }
                case MixtureAnalysis a:
                {
                    var (view, panel) = (Shown<MixtureAnalysisControl>(window), Shown<MixtureAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.FrequencyPlot, view.FrequencyPlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.DistributionResultsTabItem, view.FrequencyPlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.FrequencyPlot, FrequencySeries, a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.MixtureOptionsExpander);
                }
                case RatingCurveAnalysis a:
                {
                    var (view, panel) = (Shown<RatingCurveAnalysisControl>(window), Shown<RatingCurveAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.RatingCurvePlot, view.RatingCurvePlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.ResultsTabItem, view.PlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.RatingCurvePlot, "CredibleIntervals,PosteriorPredictive,PosteriorMode,StageDischargeData", a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.PropertiesExpander);
                }
                default:
                {
                    var a = (TimeSeriesAnalysis)element;
                    var (view, panel) = (Shown<TimeSeriesAnalysisControl>(window), Shown<TimeSeriesAnalysisPropertiesControl>(window));
                    AssertShown(view.Element, panel.Element, a.TimeSeriesPlot, view.TimeSeriesPlotHost.Content, view.GetCurrentPlot());
                    return new(view, view.ResultsTabItem, view.PlotToolbar, view.KernelDensityControl, view.SummaryStatisticsTable,
                        a.TimeSeriesPlot, "TrainingCredibleIntervals,PredictionCredibleIntervals,PosteriorPredictive,PosteriorMode,TimeSeries", a.BayesianPlots.KernelDensityPlot, () => a.AnalysisResults, panel.EstimateButton, panel.CancelButton, panel.PropertiesExpander);
                }
            }

            void AssertShown(object ofView, object ofPanel, Wpf.Plot plot, object hosted, Wpf.Plot current)
            {
                Assert.AreSame(element, ofView);
                Assert.AreSame(element, ofPanel);
                Assert.AreSame(plot, hosted);
                Assert.AreSame(plot, current);
            }
        }
    }
}
