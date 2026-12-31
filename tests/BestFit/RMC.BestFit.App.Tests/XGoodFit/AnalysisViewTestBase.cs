using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using FrameworkInterfaces;
using FrameworkUI;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using WpfCompat.Input;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;
using static RMC.BestFit.App.Tests.XGoodFit.UnivariateAnalysisTesting;
using Wpf = OxyPlot.Wpf;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: what the tests of the analysis views share: the example projects and windows a test opens,
    /// which are closed after it, and the checks that several views get.
    /// </summary>
    public abstract class AnalysisViewTestBase
    {
        protected static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

        protected readonly List<Window> _windows = new List<Window>();
        private readonly List<BestFitProject> _projects = new List<BestFitProject>();

        /// <summary>
        /// Closes the windows and projects a test opened, and removes the application's resources, which also collects
        /// the closed views. The lists let go of them, as MSTest keeps the test class's instance.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            foreach (var window in _windows) CloseDocument(window);
            _windows.Clear();
            foreach (var project in _projects) Close(project);
            _projects.Clear();
            ReleaseAppResources();
            Mouse.OverrideCursor = null;
        }

        protected BestFitProject OpenProject(string relative)
        {
            var project = Open(relative);
            _projects.Add(project);
            return project;
        }

        protected T Host<T>(T control, double width = 1300, double height = 850) where T : Control
        {
            _windows.Add(Show(control, width, height));
            return control;
        }

        protected static string CellText(CopyPasteDataGrid grid, int row, int column) =>
            (grid.GetCell(row, column)?.Content as TextBlock)?.Text;

        /// <summary>
        /// A machine whose culture writes decimal commas, with the application's default settings (values with two decimal
        /// places), until it's disposed of: the tables keep WPF's binding culture, en-US.
        /// </summary>
        protected sealed class GermanMachine : IDisposable
        {
            private readonly CultureScope _culture = new CultureScope("de-DE");
            private readonly string _valueFormat = UserSettings.ValueStringFormat;

            public GermanMachine() => UserSettings.DefaultValueDigits = 2;

            public void Dispose()
            {
                UserSettings.ValueStringFormat = _valueFormat;
                _culture.Dispose();
            }
        }

        // A value as the tables show it: in the user's value format.
        protected static string Value(double value) => string.Format(Us, "{0:" + UserSettings.ValueStringFormat + "}", value);

        // A summary statistic as the table shows it: upstream's F4, through its N/A converter.
        private static string Statistic(double value) =>
            double.IsNaN(value) ? "N/A" : double.IsPositiveInfinity(value) ? "+∞" : double.IsNegativeInfinity(value) ? "-∞" : value.ToString("F4", Us);

        protected static void AssertRow(string name, CopyPasteDataGrid table, int row, params string[] expected)
        {
            for (int column = 0; column < expected.Length; column++)
                Assert.AreEqual(expected[column], CellText(table, row, column), $"{name}: row {row}, column {column}");
        }

        // The interval columns' headers, as upstream writes them: the percentages in the code's (machine) culture.
        protected static void AssertIntervalHeaders(CopyPasteDataGrid table, double width, int upper = 1)
        {
            double alpha = (1 - width) / 2;
            Assert.AreEqual(((1 - alpha) * 100).ToString("F1") + "% CI", table.Columns[upper].Header);
            Assert.AreEqual((alpha * 100).ToString("F1") + "% CI", table.Columns[upper + 1].Header);
        }

        /// <summary>Checks a frequency table: one row per probability ordinate, the probability and then the curves in the user's value format.</summary>
        protected static void AssertFrequencyTable(IUnivariate element, CopyPasteDataGrid table)
        {
            var results = element.AnalysisResults;
            Assert.AreEqual(element.ProbabilityOrdinates.Count, table.Items.Count);
            for (int i = 0; i < element.ProbabilityOrdinates.Count; i++)
                AssertRow(element.Name, table, i, element.ProbabilityOrdinates[i].ToString(Us),
                    Value(results.ConfidenceIntervals[i, 1]), Value(results.ConfidenceIntervals[i, 0]), Value(results.MeanCurve[i]), Value(results.ModeCurve[i]));
            AssertIntervalHeaders(table, element.BayesianAnalysis.CredibleIntervalWidth);
        }

        /// <summary>Checks a summary statistics table: its names and values, and the rules above the statistics named.</summary>
        protected static void AssertStatistics(string name, CopyPasteDataGrid table, IReadOnlyList<(string Name, double Value)> rows, params string[] ruled)
        {
            Assert.AreEqual(rows.Count, table.Items.Count, name);
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.AreEqual(rows[i].Name, CellText(table, i, 0), name);
                Assert.AreEqual(Statistic(rows[i].Value), CellText(table, i, 1), $"{name}: {rows[i].Name}");
                Assert.AreEqual(new Thickness(0, ruled.Contains(rows[i].Name) ? 2 : 0, 0, 0), table.GetRow(i).BorderThickness, $"{name}: {rows[i].Name}");
            }
        }

        /// <summary>
        /// Sets the credible interval to 99% and undoes it: the table's headers change at once, and the curves once the
        /// element has reprocessed them (on a worker thread, as upstream's model layer does), with the wait cursor until then.
        /// </summary>
        /// <param name="plot">The plot of the curves.</param>
        /// <param name="table">The table of the curves, on the selected tab.</param>
        /// <param name="titleEnd">What the interval's series says after its percentage and "Credible Intervals".</param>
        protected static void AssertCredibleIntervalChanges(IAnalysisElement element, Wpf.Plot plot, CopyPasteDataGrid table, string titleEnd = "")
        {
            // The last row's upper value (a rating's lowest stages have limits of zero), or null while the element is
            // reprocessing its results.
            double? Upper() => element.AnalysisResults?.ConfidenceIntervals is double[,] intervals && intervals.GetLength(0) > 0
                ? intervals[intervals.GetLength(0) - 1, intervals.GetLength(1) - 1] : null;
            string Title() => plot.Series.FirstOrDefault(s => s.Name.EndsWith("CredibleIntervals", StringComparison.Ordinal))?.Title;
            // The view redraws on the reprocessed results' notification, which it posts to the UI thread; the shared
            // diagnostic controls also clear the wait cursor, so the test waits for the view's own update too.
            void WaitFor(Func<double, bool> expected, string title, string what)
            {
                BestFitShell.WaitUntil(() => Upper() is double upper && expected(upper) && Mouse.OverrideCursor == null && Title() == title
                    && table.Items.Cast<FrequencyCurvePoint>().Last().Upper == upper, TimeSpan.FromSeconds(60), what);
                Settle();
                var intervals = element.AnalysisResults.ConfidenceIntervals;
                foreach (int row in new[] { 0, table.Items.Count - 1 })
                    Assert.AreEqual(Value(intervals[row, intervals.GetLength(1) - 1]), CellText(table, row, 1), $"{what}: row {row}");
            }

            double saved = Upper().Value;
            string savedTitle = Title();
            Assert.AreEqual("90% Credible Intervals" + titleEnd, savedTitle);
            element.BayesianAnalysis.CredibleIntervalWidth = 0.99;
            AssertIntervalHeaders(table, 0.99);
            WaitFor(upper => upper != saved, savedTitle.Replace("90%", "99%"), "the reprocessed curves");
            ((ElementBase)element).UndoManager.Undo();
            AssertIntervalHeaders(table, 0.9);
            // Not bit for bit: the projects were saved with Numerics 2.2.0, whose root finder stopped at slightly different
            // points from 2.3.0's, which moves a mixture's reprocessed curves by up to about 1e-12 of their value.
            WaitFor(upper => Math.Abs(upper - saved) <= 1e-9 * Math.Abs(saved), savedTitle, "the curves back");
        }

        /// <summary>Chooses another input in a properties panel, which clears the fit's results as upstream's element does, and undoes it.</summary>
        /// <param name="input">The element's input.</param>
        protected static void AssertInputChanges(IAnalysisElement element, ComboBox box, object another, Func<object> input)
        {
            object saved = input();
            box.SelectedItem = another;
            Settle();
            Assert.AreSame(another, input());
            Assert.IsFalse(element.IsEstimated);
            ((ElementBase)element).UndoManager.Undo();
            Settle();
            Assert.AreSame(saved, input());
            Assert.AreSame(saved, box.SelectedItem);
        }

        /// <summary>
        /// Clicks a view's plot, then presses on its toolbar and releases away from it (so no tool runs), and checks what
        /// the view told the shell of each.
        /// </summary>
        /// <param name="clicks">The view's PreviewControlClicked events so far.</param>
        protected static void AssertPreviewClicks(Window window, Wpf.Plot plot, Control toolbar, Func<bool> plotClicked, List<(bool Plot, bool Toolbar, Wpf.Plot Clicked)> clicks)
        {
            Click(window, Centre(window, plot));
            Assert.AreEqual((true, false, plot), clicks.Last());
            Assert.IsTrue(plotClicked());

            Point point = HitPoint(window, toolbar);
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(new Point(1, 1), MouseButton.Left);
            Settle();
            Assert.AreEqual((false, true, plot), clicks.Last());
            Assert.IsFalse(plotClicked());
        }

        /// <summary>
        /// The plot of a diagnostic tab that a native export or figure shows, its tab selected so the view lays it out. An
        /// unknown plot fails the test, so a new export can't pass unchecked.
        /// </summary>
        protected static Wpf.Plot DiagnosticPlot(Control view, string plotId, string file)
        {
            T Shown<T>() where T : Control
            {
                T control = Diagnostic<T>(view);
                Select(control.FindLogicalAncestorOfType<TabItem>());
                return control;
            }
            return plotId switch
            {
                "shared_diagnostics.kde" => Shown<KernelDensityControl>().Plot,
                "shared_diagnostics.trace" => Shown<MarkovChainTraceControl>().Plot,
                "shared_diagnostics.acf" => Shown<AutocorrelationControl>().Plot,
                _ => throw new AssertFailedException(file + ": a plot this test doesn't know, " + plotId),
            };
        }

        protected static void AssertHostsDiagnosticPlots(string name, Control view, BayesianController plots)
        {
            Assert.AreSame(plots.KernelDensityPlot, Diagnostic<KernelDensityControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.HistogramPlot, Diagnostic<HistogramControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.BivariateHeatMapPlot, Diagnostic<BivariateHeatMapControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.MeanLikelihoodPlot, Diagnostic<MeanLikelihoodControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.AutocorrelationPlot, Diagnostic<AutocorrelationControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.MarkovChainTracePlot, Diagnostic<MarkovChainTraceControl>(view).PlotHost.Content, name);
            Assert.AreSame(plots.InfluenceDiagnosticsPlot, Diagnostic<InfluenceDiagnosticsControl>(view).PlotHost.Content, name);
        }

        private static T Diagnostic<T>(Control view) where T : Control => view.GetLogicalDescendants().OfType<T>().Single();

        /// <summary>Shows a properties panel and selects the tabs given, in turn.</summary>
        protected static void ShowPanel(Control properties, params TabItem[] tabs)
        {
            Window window = Show(properties, 420, 1100);
            foreach (TabItem tab in tabs) Select(tab);
            CloseDocument(window);
        }

        /// <summary>Records the property changes of the objects given, as "Type.Property".</summary>
        /// <param name="sources">The objects; those that don't notify are skipped.</param>
        protected static void Watch(List<string> changes, params object[] sources)
        {
            foreach (object source in sources)
                if (source is INotifyPropertyChanged notifier)
                    notifier.PropertyChanged += (sender, e) => changes.Add(sender.GetType().Name + "." + e.PropertyName);
        }

        // Upstream builds the formats with Environment.NewLine, and a series keeps a saved format that differs only
        // in its line breaks (OxyPlot.Wpf's Series), so off Windows a series read from a project keeps its CRLFs.
        protected static void AssertTrackerFormat(string expected, Wpf.Series series) =>
            Assert.AreEqual(expected.Replace("\r\n", "\n"), series.TrackerFormatString?.Replace("\r\n", "\n"), series.Name);

        // The plot's title, and its axes' titles, formats and ranges, as RMC-BestFit's export recorded them.
        protected static void AssertPlot(JsonElement native, Wpf.Plot plot)
        {
            Assert.AreEqual(native.GetProperty("title").GetString(), plot.Title);
            foreach (JsonElement axis in native.GetProperty("axes").EnumerateArray())
            {
                string position = axis.GetProperty("position").GetString();
                var actual = plot.ActualModel.Axes.Single(a => a.Position.ToString() == position);
                double minimum = axis.GetProperty("ActualMinimum").GetDouble();
                double maximum = axis.GetProperty("ActualMaximum").GetDouble();
                double tolerance = (maximum - minimum) * 1E-9;
                Assert.AreEqual(axis.GetProperty("Title").GetString(), actual.Title, position);
                if (axis.TryGetProperty("StringFormat", out JsonElement format) && format.ValueKind == JsonValueKind.String)
                    Assert.AreEqual(format.GetString(), actual.StringFormat, position);
                Assert.AreEqual(minimum, actual.ActualMinimum, tolerance, position);
                Assert.AreEqual(maximum, actual.ActualMaximum, tolerance, position);
            }
        }

        protected static string Hex(Color color) => $"#{color.A:x2}{color.R:x2}{color.G:x2}{color.B:x2}";
    }
}
