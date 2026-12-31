using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Media;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using WpfCompat.Input;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;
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
