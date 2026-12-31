using System;
using System.Collections.Generic;
using System.Linq;
using AvalonDock;
using AvalonDock.Layout;
using FrameworkInterfaces;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using FrameworkUI;
using FrameworkUI.ProjectExplorer;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OxyPlotControls;
using RMC.BestFit.UI;
using RMC_BestFit;
using WpfCompat;
using static RMC.BestFit.App.Tests.XGoodFit.BestFitShell;
using static RMC.BestFit.App.Tests.XGoodFit.UnivariateAnalysisTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Bivariate Distribution Analysis view in the main window, as MainProjectNode opens it
    /// from the explorer, with its properties beside it, its plots' properties, and the Estimate button.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class BivariateAnalysisShellTests
    {
        private static readonly ThemeColor[] Themes = { ThemeColor.Light, ThemeColor.Dark, ThemeColor.Blue };

        [TestMethod]
        public void TheDocument_ShowsTheAnalysis_ItsPropertiesAndItsPlotsProperties_AndClosingItChangesNothing() => BestFitShell.Run("bivariate-distribution-examples", (window, node, project) =>
        {
            var amh = Analysis(project, "AMH Copula");
            window.DoubleClick(ElementNode.FindElementNode(amh, node).NodeHeader);
            var view = Shown<BivariateAnalysisControl>(window);
            Assert.AreSame(amh, view.Element);
            Assert.AreSame(amh, Shown<BivariateAnalysisPropertiesControl>(window).Element);
            Assert.AreSame(amh.CopulaPlot, view.GetCurrentPlot());
            Assert.AreEqual(2, amh.CopulaPlot.Series.Count, "the simulated and observed points");

            // The plot toolbar's Properties button shows the plot's properties in the panel, and closes them
            // again, which gives the analysis its properties back.
            var plotProperties = view.CopulaPlotToolbar.FindControl<Button>("PropertiesButton");
            Click(plotProperties);
            Assert.AreSame(amh.CopulaPlot, Shown<OxyPlotPropertiesControl>(window).Plot);
            Assert.IsFalse(amh.IsDirty, "showing the plot's properties changes nothing: " + (amh.UndoManager.CanUndo ? amh.UndoManager.UndoDescription : ""));
            Click(plotProperties);
            Assert.IsFalse(window.GetVisualDescendants().OfType<OxyPlotPropertiesControl>().Any(c => c.IsEffectivelyVisible), "the plot's properties closed");
            Assert.AreSame(amh, Shown<BivariateAnalysisPropertiesControl>(window).Element);

            // A diagnostic plot's toolbar shows its plot's properties.
            Select(view.KernelDensityTabItem);
            Click(view.KernelDensityControl.PlotToolbar.FindControl<Button>("PropertiesButton"));
            Assert.AreSame(amh.BayesianPlots.KernelDensityPlot, Shown<OxyPlotPropertiesControl>(window).Plot);

            // Every tab, then the document closes: the analysis is as it was.
            Select(TabularResults(view.CopulaResultsTabItem));
            foreach (TabItem tab in ((TabControl)view.DistributionResultsTabItem.Parent).Items.Cast<TabItem>())
                Select(tab);
            // An unsaved analysis would be asked about: close the question, and fail below.
            using (WindowAnswers.WhenOpened<Window>(dialog => dialog.Close()))
                Documents(window).Single(d => d.Content == view).Close();
            BestFitShell.Frame();
            Assert.IsFalse(window.GetVisualDescendants().OfType<BivariateAnalysisControl>().Any(), "the document closed");
            Assert.IsFalse(amh.IsDirty, "the analysis is unchanged");
            Assert.IsFalse(amh.UndoManager.CanUndo, "and has nothing to undo");
            Assert.IsFalse(project.IsDirty, "the project is unchanged");
        });

        [TestMethod]
        public void Estimate_RunsTheAnalysis_WithProgress_AndTheViewShowsTheResults() => BestFitShell.Run("bivariate-distribution-examples", (window, node, project) =>
        {
            // Upstream's Estimate button disables the main window's menus and panes while the analysis runs.
            Application.Current.MainWindow = window;
            var amh = Analysis(project, "AMH Copula");
            window.DoubleClick(ElementNode.FindElementNode(amh, node).NodeHeader);
            var view = Shown<BivariateAnalysisControl>(window);
            var properties = Shown<BivariateAnalysisPropertiesControl>(window);
            double savedDic = amh.AnalysisResults.DIC;
            var savedResults = amh.AnalysisResults;

            Estimate(properties.EstimateButton, properties.CancelButton, properties.PropertiesExpander);

            // The panel and shell are back, and the view shows the new results: the saved settings and seed
            // give the saved fit again.
            Assert.AreEqual(Visibility.Hidden, properties.ProgressBar.Visibility);
            Assert.IsTrue(amh.IsEstimated);
            Assert.AreNotSame(savedResults, amh.AnalysisResults, "a new run");
            Assert.AreEqual(savedDic, amh.AnalysisResults.DIC, Math.Abs(savedDic) * 1E-9, "the saved seed's fit");
            BestFitShell.Frame();
            Select(TabularResults(view.CopulaResultsTabItem));
            var dic = view.SummaryStatisticsTable.Items.Cast<SummaryStatistic>().Single(s => s.Name == "DIC");
            Assert.AreEqual(amh.AnalysisResults.DIC, dic.Value);
            BestFitShell.Frame();
            Assert.IsNull(WpfCompat.Input.Mouse.OverrideCursor, "the wait cursor is gone");
        });

        /// <summary>
        /// Captures the main window with the AMH fit open in the Light, Dark and Blue themes, in
        /// artifacts/screenshots/bivariate-main-amh-{theme}.png.
        /// </summary>
        [TestMethod]
        [TestCategory("Capture")]
        public void CaptureTheMainWindow_WithTheAnalysisOpen_InEveryTheme() => BestFitShell.Run("bivariate-distribution-examples", (window, node, project) =>
        {
            IElement amh = project.ElementCollections.OfType<BivariateAnalysisCollection>().Single().First(e => e.Name == "AMH Copula");
            window.DoubleClick(ElementNode.FindElementNode(amh, node).NodeHeader);
            foreach (ThemeColor theme in Themes)
            {
                UserSettings.ColorTheme = theme.ToString();
                ThemeManager.SetTheme(theme);
                ElementNode.FindElementNode(amh, node).IsSelected = true;
                SharedControlsTesting.Capture(window, "bivariate-main-amh-" + theme.ToString().ToLowerInvariant());
            }
        }, capture: true);

        private static BivariateAnalysis Analysis(BestFitProject project, string name) =>
            project.ElementCollections.OfType<BivariateAnalysisCollection>().Single().OfType<BivariateAnalysis>().Single(e => e.Name == name);
    }
}
