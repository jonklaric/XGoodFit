using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.VisualTree;
using FrameworkUI.ProjectExplorer;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Input Data walkthroughs' common steps (examples/2-input-data/*/*.md), through the main window:
    /// the data frame's grid, statistics and plots as a user reads them, the walkthroughs' figures, and new inputs.
    /// </summary>
    internal static class WalkthroughInputDataTesting
    {
        /// <summary>The Input Data view's left-hand tabs.</summary>
        internal static TabControl MainTabs(InputDataControl view) => view.FindControl<TabControl>("MainTabControl");

        /// <summary>The Data Frame tab's tabs: Exact, Uncertain, Interval and Threshold Data.</summary>
        internal static TabControl DataTabs(InputDataControl view) => view.FindControl<TabControl>("DataTabControl");

        /// <summary>The Exact Data grid, with the Data Frame and Exact Data tabs shown.</summary>
        internal static ValidationDataGrid ExactData(InputDataControl view)
        {
            Select(Tab(MainTabs(view), "Data Frame"));
            Select(Tab(DataTabs(view), "Exact Data"));
            return view.FindControl<ValidationDataGrid>("ExactDataGrid");
        }

        /// <summary>The rows the Threshold Data grid shows.</summary>
        internal static int ThresholdRows(InputDataControl view)
        {
            Select(Tab(MainTabs(view), "Data Frame"));
            Select(Tab(DataTabs(view), "Threshold Data"));
            int rows = view.FindControl<ValidationDataGrid>("ThresholdDataGrid").Items.Count;
            Select(Tab(DataTabs(view), "Exact Data"));
            return rows;
        }

        /// <summary>The Summary Statistics tab's measures of the exact data, as it shows them, by name.</summary>
        internal static Dictionary<string, string> SummaryStatistics(InputDataControl view)
        {
            Select(Tab(MainTabs(view), "Summary Statistics"));
            Dictionary<string, string> shown = Statistics(view.FindControl<CopyPasteDataGrid>("SummaryStatisticsDataGrid"));
            Select(Tab(MainTabs(view), "Data Frame"));
            return shown;
        }

        /// <summary>
        /// Shows a plot as a user picks it: the Data Frame's Chronology Plot or Frequency Plot, or the POT Diagnostics' Mean
        /// Residual Life, Modified Scale or Shape (the radio buttons below the plots).
        /// </summary>
        internal static OxyPlot.Wpf.Plot ShowPlot(InputDataControl view, string choice)
        {
            (string tab, string radio) = choice switch
            {
                "Chronology Plot" => ("Data Frame", "ChronologyPlotRadioButton"),
                "Frequency Plot" => ("Data Frame", "FrequencyPlotRadioButton"),
                "Mean Residual Life" => ("POT Diagnostics", "MRLPlotRadioButton"),
                "Modified Scale" => ("POT Diagnostics", "ModifiedScalePlotRadioButton"),
                "Shape" => ("POT Diagnostics", "ShapePlotRadioButton"),
                _ => throw new ArgumentException(choice),
            };
            Select(Tab(MainTabs(view), tab));
            var button = view.FindControl<RadioButton>(radio);
            Assert.AreEqual(choice, button.Content as string, "the selector's label");
            Assert.IsTrue(button.IsEffectivelyVisible, choice + " is offered below the plot");
            button.IsChecked = true;
            BestFitShell.Frame();
            return view.GetCurrentPlot();
        }

        /// <summary>The (index, value) points a plot's series shows, by its title.</summary>
        internal static List<(double X, double Y)> Series(OxyPlot.Wpf.Plot plot, string title) =>
            Points(plot.Series.Single(s => s.Title == title).InternalSeries, "ActualPoints");

        /// <summary>
        /// Each figure of a walkthrough (images/*.plotspec.json.gz beside the example, of an Input Data element) is what the
        /// view of its element shows with the figure's plot chosen, series by series and point by point.
        /// </summary>
        /// <returns>The figures compared, by file name.</returns>
        internal static List<string> AssertFigures(WalkthroughSession session, string folder, string prefix) =>
            AssertFigures<InputDataControl>(session, folder + "images/", prefix, (view, plotId, file) => ShowPlot(view, plotId switch
            {
                "input_data.chronology" => "Chronology Plot",
                "input_data.frequency" => "Frequency Plot",
                "input_data.mean_residual_life" => "Mean Residual Life",
                "input_data.modified_scale" => "Modified Scale",
                "input_data.shape" => "Shape",
                _ => throw new AssertFailedException(file + ": a figure of " + plotId),
            }));

        /// <summary>
        /// A native export of a time series' plot beside an Input Data example (screenshots/*-native.json.gz) is what the
        /// series' Time Series tab shows.
        /// </summary>
        internal static void AssertNativeTimeSeries(WalkthroughSession session, string folder, string capture)
        {
            JsonElement native = SharedControlsTesting.NativePlot(folder + "screenshots/" + capture);
            var view = session.OpenDocument<TimeSeriesControl>(native.GetProperty("element").GetString());
            try
            {
                WalkthroughTimeSeriesTesting.Show(view, "Time Series");
                Assert.AreSame(view.TimeSeriesPlot, view.GetCurrentPlot());
                NativeCaptures.AssertPlotMatches(view.TimeSeriesPlot, native, 1E-12);
            }
            finally
            {
                session.CloseDocuments();
            }
        }

        /// <summary>Adds an input (see <see cref="NewElement{TCollection, TElement, TView}"/>).</summary>
        internal static InputData NewInputData(WalkthroughSession session, string name) =>
            NewElement<InputDataCollection, InputData, InputDataControl>(session, "New Input Data...", name);

        /// <summary>Whether a properties row's check box (the Multiple Grubbs-Beck Test's) is ticked.</summary>
        internal static bool IsTicked(BooleanPropertyControl row) => row.GetVisualDescendants().OfType<CheckBox>().Single().IsChecked == true;

        /// <summary>Presses a properties panel's Process (or Download) button and waits for it to finish.</summary>
        internal static void Process(InputDataPropertiesControl properties)
        {
            var button = properties.FindControl<Button>("ProcessDataButton");
            Click(button);
            BestFitShell.WaitUntil(() => button.IsEnabled && WpfCompat.Input.Mouse.OverrideCursor == null, TimeSpan.FromMinutes(2), "the processing");
            BestFitShell.Frame();
        }
    }
}
