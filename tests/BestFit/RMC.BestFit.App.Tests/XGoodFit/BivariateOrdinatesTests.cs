using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using FrameworkUI;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Numerics.Data;
using Numerics.Distributions;
using Numerics.Distributions.Copulas;
using RMC.BestFit.Models;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: a bivariate analysis's X-Y ordinates, edited in the properties panel's table with the mouse
    /// and keyboard: undoing a change to the model keeps them and the table's link to them, they come back when the
    /// project is opened again, and the view's results table copes with more rows than results.
    /// </summary>
    /// <remarks>
    /// Upstream has a bug in each (IssuesToRaise/RMC-BestFit-bivariate-undo-detaches-xy-editor.md,
    /// RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md and
    /// RMC-BestFit-bivariate-adding-xy-rows-during-reprocess-crashes.md), which XGoodFit fixes.
    /// </remarks>
    [TestClass]
    [DoNotParallelize]
    public sealed class BivariateOrdinatesTests
    {
        private const string Amh = "AMH Copula";
        private const string EditOrdinates = "Edit XY ordinates";
        // Three rows, as text to paste and as Rows gives them.
        private const string ThreeRowsText = "100\t200\r\n200\t400\r\n300\t600";
        private const string ThreeRows = "100, 200 | 200, 400 | 300, 600";

        private readonly List<Window> _windows = new List<Window>();
        private readonly List<BestFitProject> _projects = new List<BestFitProject>();
        private readonly List<BestFitProject> _reopened = new List<BestFitProject>();

        /// <summary>Closes the windows and projects a test opened, and removes the application's resources.</summary>
        [TestCleanup]
        public void Cleanup()
        {
            // Lets a recalculation a failed test left waiting go on.
            PausingValue.Release();
            foreach (var window in _windows) window.Close();
            _windows.Clear();
            foreach (var project in _reopened) project.Close();
            _reopened.Clear();
            foreach (var project in _projects) Close(project);
            _projects.Clear();
            WpfCompat.Input.Mouse.OverrideCursor = null;
            ReleaseAppResources();
        }

        /// <summary>
        /// An X-Y edit made after undoing a change to the model is in the table, the analysis and the undo stack, however
        /// the edit is ended. Upstream loses it: the undo gives the analysis new ordinates and the table keeps the old.
        /// </summary>
        [STATestMethod]
        [DataRow("Enter")]
        [DataRow("Tab")]
        [DataRow("Leaving the row")]
        [DataRow("Paste")]
        public void AfterUndoingAModelChange_TheNextEditIsKept(string end)
        {
            var (amh, properties, table) = ShowOrdinates(OpenExample());
            Paste(table, ThreeRowsText);
            Assert.AreEqual(ThreeRows, Rows(amh));

            ChangeCopula(properties, CopulaType.Clayton);
            amh.UndoManager.Undo();
            Settle();
            Assert.AreEqual(CopulaType.AliMikhailHaq, amh.BivariateDistribution.CopulaType);
            Assert.AreEqual(ThreeRows, Rows(amh), "undoing the copula leaves the rows alone");

            switch (end)
            {
                case "Paste":
                    Paste(table, "150");
                    break;
                case "Enter":
                    Enter(table, 0, 0, "150");
                    break;
                case "Tab":
                    // Tab leaves the cell in edit in this panel, with or without an undo before it, so the click ends
                    // the edit. Once Tab moves to the next cell, the click ends the edit of that one.
                    Type(table, 0, 0, "150");
                    _windows.Last().KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                    Settle();
                    Click(_windows.Last(), CellCentre(table, 2, 1));
                    break;
                case "Leaving the row":
                    Type(table, 0, 0, "150");
                    Click(_windows.Last(), CellCentre(table, 2, 1));
                    break;
            }

            Assert.AreEqual("150, 200 | 200, 400 | 300, 600", Rows(amh), "the edit is in the analysis");
            Assert.AreEqual("150, 200 | 200, 400 | 300, 600", Shown(table), "and in the table");
            Assert.AreEqual(EditOrdinates, amh.UndoManager.UndoDescription, "and can be undone");
            amh.UndoManager.Undo();
            Settle();
            Assert.AreEqual(ThreeRows, Rows(amh));
            Assert.AreEqual(ThreeRows, Shown(table));
            amh.UndoManager.Redo();
            Settle();
            Assert.AreEqual("150, 200 | 200, 400 | 300, 600", Rows(amh));
            Assert.AreEqual("150, 200 | 200, 400 | 300, 600", Shown(table));
        }

        /// <summary>
        /// Rows added and deleted after undoing a change to the model are added to and deleted from the analysis. In
        /// upstream the table and the analysis then have different numbers of rows, and the next Add Row throws.
        /// </summary>
        [STATestMethod]
        public void AfterUndoingAModelChange_RowsCanBeAddedAndDeleted()
        {
            var (amh, properties, table) = ShowOrdinates(OpenExample());
            ChangeCopula(properties, CopulaType.Clayton);
            amh.UndoManager.Undo();
            Settle();

            table.AddRows(1);
            Settle();
            Assert.AreEqual("0, 0 | 0, 0", Rows(amh));
            Assert.AreEqual("0, 0 | 0, 0", Shown(table));
            table.AddRows(1);
            Settle();
            Assert.AreEqual("0, 0 | 0, 0 | 0, 0", Rows(amh));
            Assert.AreEqual("0, 0 | 0, 0 | 0, 0", Shown(table));
            Click(_windows.Last(), CellCentre(table, 1, 0));
            table.DeleteRows();
            Settle();
            Assert.AreEqual("0, 0 | 0, 0", Rows(amh));
            Assert.AreEqual("0, 0 | 0, 0", Shown(table));
        }

        /// <summary>
        /// Undoing back past a change to the model, and redoing it all, gives the rows each step had: those edited before
        /// the change, and after it.
        /// </summary>
        [STATestMethod]
        public void UndoAndRedo_AcrossAModelChange_GiveTheRowsOfEachStep()
        {
            var (amh, properties, table) = ShowOrdinates(OpenExample());
            string[] rows = { "0, 0", "5, 0", "5, 7", "5, 7", "5, 8" };
            string[] steps = { EditOrdinates, EditOrdinates, "Change CopulaType", EditOrdinates };
            Assert.AreEqual(rows[0], Rows(amh));
            Enter(table, 0, 0, "5");
            Enter(table, 0, 1, "7");
            ChangeCopula(properties, CopulaType.Clayton);
            Enter(table, 0, 1, "8");
            Assert.AreEqual(rows[4], Rows(amh));

            for (int round = 0; round < 2; round++)
            {
                for (int step = steps.Length; step > 0; step--)
                {
                    Assert.AreEqual(steps[step - 1], amh.UndoManager.UndoDescription, $"step {step}");
                    amh.UndoManager.Undo();
                    Settle();
                    AssertStep(step - 1, "undone to");
                }
                Assert.IsFalse(amh.UndoManager.CanUndo, "nothing else was recorded");
                for (int step = 1; step <= steps.Length; step++)
                {
                    Assert.AreEqual(steps[step - 1], amh.UndoManager.RedoDescription, $"step {step}");
                    amh.UndoManager.Redo();
                    Settle();
                    AssertStep(step, "redone to");
                }
                Assert.IsFalse(amh.UndoManager.CanRedo);
            }

            void AssertStep(int step, string what)
            {
                Assert.AreEqual(rows[step], Rows(amh), $"{what} step {step}: the analysis");
                Assert.AreEqual(rows[step], Shown(table), $"{what} step {step}: the table");
                Assert.AreEqual(step >= 3 ? CopulaType.Clayton : CopulaType.AliMikhailHaq, amh.BivariateDistribution.CopulaType, $"{what} step {step}");
            }
        }

        /// <summary>
        /// Validating the analysis, as each edit does, leaves the marginals' data alone, so a recalculation that's reading
        /// them goes on. Upstream sorts them in place: the recalculation fails, and the fit is no longer estimated.
        /// </summary>
        [STATestMethod]
        public void ValidatingTheAnalysis_DoesntDisturbARecalculationReadingTheMarginals()
        {
            var (amh, _, table) = ShowOrdinates(OpenExample());
            amh.ClearResults();
            using var x = amh.BivariateDistribution.MarginalX.DataFrame.ExactSeries.GetEnumerator();
            using var y = amh.BivariateDistribution.MarginalY.DataFrame.ExactSeries.GetEnumerator();
            Assert.IsTrue(x.MoveNext() && y.MoveNext());

            Enter(table, 0, 0, "5");
            Assert.AreEqual("5, 0", Rows(amh));
            Assert.IsTrue(amh.IsValid);
            Assert.IsTrue(x.MoveNext() && y.MoveNext(), "still reading");
        }

        /// <summary>
        /// The analysis counts the marginals' paired data as the model does: all of them in the example, and those left
        /// when some are low outliers or have an index the other marginal doesn't.
        /// </summary>
        [STATestMethod]
        public void Validation_CountsThePairedDataAsTheModelDoes()
        {
            var (amh, _, _) = ShowOrdinates(OpenExample());
            amh.ClearResults();
            var x = amh.BivariateDistribution.MarginalX.DataFrame.ExactSeries;
            var y = amh.BivariateDistribution.MarginalY.DataFrame.ExactSeries;
            int all = x.Count;
            Assert.AreEqual((all, all, all), Counts());

            ((ExactData)x[1]).IsLowOutlier = true;
            ((ExactData)y[4]).IsLowOutlier = true;
            y[^1].Index += 1000;
            Assert.AreEqual((all - 1, all - 1, all - 3), Counts());

            // The element's counts, which must be the model's.
            (int, int, int) Counts()
            {
                var counts = ((int, int, int))typeof(BivariateAnalysis).GetMethod("CountSampleData", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(amh, null);
                Assert.AreEqual(amh.BivariateDistribution.GetSampleDataAlignmentCounts(), counts);
                return counts;
            }
        }

        /// <summary>
        /// A copula chosen while another thread validates the analysis, as the end of a recalculation does, is chosen
        /// completely, with its own parameter and a step that can be undone. Upstream's validation can throw then, which the
        /// binding hides: the analysis is left with the new copula, the old one's parameter and limits, and no step to undo.
        /// </summary>
        [STATestMethod]
        public void ACopulaChosenAsARecalculationEnds_IsChosenCompletely()
        {
            var (amh, properties, _) = ShowOrdinates(OpenExample());
            var recalculations = new Recalculations(amh);
            CopulaType[] types = { CopulaType.Clayton, CopulaType.Frank, CopulaType.Gumbel, CopulaType.Joe, CopulaType.Normal };
            var expected = types.ToDictionary(type => type, type => new BivariateDistribution(amh.BivariateDistribution.MarginalX, amh.BivariateDistribution.MarginalY, type).ToXElement().ToString());

            using var stop = new CancellationTokenSource();
            var validating = new Thread(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    // It can fail: it reads the model as the UI thread changes it. In the application that's in a task,
                    // which ends with the exception, and nothing else does.
                    try { recalculations.RaiseResults(); }
                    catch (Exception) { }
                }
            }) { IsBackground = true };
            validating.Start();
            try
            {
                foreach (var type in types.Concat(types))
                {
                    int steps = amh.UndoManager.UndoStack.Count;
                    ChangeCopula(properties, type);
                    Assert.AreEqual(expected[type], amh.BivariateDistribution.ToXElement().ToString(), $"{type}'s own parameter");
                    Assert.AreEqual(steps + 1, amh.UndoManager.UndoStack.Count, $"{type} can be undone");
                }
            }
            finally
            {
                stop.Cancel();
                validating.Join();
            }
        }

        /// <summary>
        /// A row deleted during a recalculation makes it fail, and the analysis is no longer estimated, so rows added
        /// after that aren't calculated: more rows than results. Coming back to the document then leaves the results
        /// table empty, where upstream's application closes.
        /// </summary>
        [STATestMethod]
        public void ARowDeletedDuringARecalculation_ThenAnother_DoesntStopTheDocumentComingBack()
        {
            var (amh, _, table) = ShowOrdinates(OpenExample());
            var view = Host(new BivariateAnalysisControl { Element = amh });
            var recalculations = new Recalculations(amh);
            Paste(table, ThreeRowsText);
            recalculations.WaitForAll();
            Assert.AreEqual(3, view.FrequencyCurveTable.Items.Count);

            // A recalculation that has got to the second row, and the third row deleted meanwhile.
            PausingValue.Arm();
            amh.XYOrdinates[1] = new UncertainOrdinate(200, new PausingValue(450));
            PausingValue.WaitUntilReached();
            Click(_windows[0], CellCentre(table, 2, 0));
            table.DeleteRows();
            PausingValue.Release();
            recalculations.WaitForAll();
            Assert.IsFalse(amh.IsEstimated, "the recalculation failed");
            Assert.IsTrue(amh.BayesianAnalysis.IsEstimated);
            Assert.AreEqual(2, amh.AnalysisResults.ModeCurve.Length, "the next one still ran");

            table.AddRows(1);
            Settle();
            Assert.AreEqual(3, amh.XYOrdinates.Count);
            Assert.AreEqual(2, amh.AnalysisResults.ModeCurve.Length, "nothing is calculated any more");
            LeaveAndComeBack(view);
            Assert.AreEqual(0, view.FrequencyCurveTable.Items.Count, "no results for these rows");
        }

        /// <summary>
        /// While the rows and the results differ, as when a row is added just as a recalculation ends, the results table
        /// is empty, whether the view refreshes or the document comes back, and it fills once the results are those of
        /// the rows. Upstream's application closes if there are more rows than results.
        /// </summary>
        [STATestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ARowAddedOrDeletedAsARecalculationEnds_LeavesTheTableEmpty_UntilTheNextEnds(bool added)
        {
            var (amh, _, table) = ShowOrdinates(OpenExample());
            var view = Host(new BivariateAnalysisControl { Element = amh });
            var recalculations = new Recalculations(amh);
            Paste(table, ThreeRowsText);
            recalculations.WaitForAll();

            // A recalculation at the last of its three rows, whose results the view can already see.
            PausingValue.Arm();
            amh.XYOrdinates[2] = new UncertainOrdinate(300, new PausingValue(650));
            PausingValue.WaitUntilReached();
            if (added)
            {
                table.AddRows(1);
            }
            else
            {
                Click(_windows[0], CellCentre(table, 0, 0));
                table.DeleteRows();
            }
            Assert.AreEqual(3, amh.AnalysisResults.MeanCurve.Length);
            Assert.IsTrue(amh.IsEstimated);
            // The refresh of the recalculation before, as the UI thread gets to it.
            recalculations.RaiseResults();
            Settle();
            Assert.AreEqual(0, view.FrequencyCurveTable.Items.Count, "refreshed");
            LeaveAndComeBack(view);
            Assert.AreEqual(0, view.FrequencyCurveTable.Items.Count, "come back");

            PausingValue.Release();
            if (added)
            {
                recalculations.WaitForAll();
                Assert.IsTrue(amh.IsEstimated);
                Assert.AreEqual(4, view.FrequencyCurveTable.Items.Count, "the next recalculation's results");
            }
        }

        /// <summary>
        /// The rows come back when the project is opened again, and stay in the file when the analysis is saved again.
        /// Upstream opens the analysis with a single (0, 0) row, which the next save writes over the rows.
        /// </summary>
        [STATestMethod]
        public void RowsComeBack_WhenTheProjectIsOpenedAgain()
        {
            var project = OpenExample();
            var (amh, _, table) = ShowOrdinates(project);
            var recalculations = new Recalculations(amh);
            Paste(table, ThreeRowsText);
            recalculations.WaitForAll();
            double[] mode = amh.AnalysisResults.ModeCurve;
            amh.Save();
            project.Save();
            Assert.AreEqual(ThreeRows, SavedRows(project), "the saved file");

            var reopened = Reopen(project);
            var again = Element<BivariateAnalysis>(reopened, Amh);
            Assert.AreEqual(ThreeRows, Rows(again), "opened again");
            Assert.IsTrue(again.IsEstimated);
            CollectionAssert.AreEqual(mode, again.AnalysisResults.ModeCurve, "the saved results, not recalculated ones");
            Assert.IsFalse(again.IsDirty);
            Assert.IsFalse(again.UndoManager.CanUndo);

            // The views show them, and an edit and its undo work on them.
            var view = Host(new BivariateAnalysisControl { Element = again });
            Assert.AreEqual(3, view.FrequencyCurveTable.Items.Count);
            var (_, _, tableAgain) = ShowOrdinates(reopened);
            Assert.AreEqual(ThreeRows, Shown(tableAgain));
            Assert.IsFalse(again.IsDirty, "showing them changes nothing");

            again.Description = "Saved again";
            again.Save();
            reopened.Save();
            Assert.AreEqual(ThreeRows, SavedRows(reopened), "saved again");
        }

        /// <summary>
        /// The rows come back too from a file without some of what the analysis is rebuilt from, which Open handles
        /// apart: an older file, without the analysis's own XML; one with no Bayesian settings either; and one whose
        /// marginals haven't been chosen.
        /// </summary>
        [STATestMethod]
        [DataRow("AnalysisXml", true)]
        [DataRow("AnalysisXml, BayesianAnalysis", false)]
        [DataRow("MarginalX, MarginalY", false)]
        public void RowsComeBack_FromAFileWithoutTheseColumns(string columns, bool estimated)
        {
            var project = OpenExample();
            var (amh, _, table) = ShowOrdinates(project);
            var recalculations = new Recalculations(amh);
            Paste(table, ThreeRowsText);
            recalculations.WaitForAll();
            amh.Save();
            project.Save();
            Clear(project, columns.Split(", "));

            var reopened = Reopen(project);
            var again = Element<BivariateAnalysis>(reopened, Amh);
            Assert.AreEqual(ThreeRows, Rows(again), "opened again");
            Assert.AreEqual(estimated, again.IsEstimated);
            Assert.IsFalse(again.UndoManager.CanUndo);

            again.Save();
            reopened.Save();
            Assert.AreEqual(ThreeRows, SavedRows(reopened), "saved again");
        }

        #region Driving the table

        private BestFitProject OpenExample()
        {
            UseAppResources(ThemeColor.Light);
            var project = Open(BivariateAnalysisViewTests.Examples);
            _projects.Add(project);
            return project;
        }

        // Opens the project's saved file on an instance of its own, as when the application starts again. The first
        // instance stays open.
        private BestFitProject Reopen(BestFitProject project)
        {
            var reopened = (BestFitProject)Activator.CreateInstance(typeof(BestFitProject), nonPublic: true);
            reopened.FullFileName = project.FullFileName;
            reopened.Open();
            _reopened.Add(reopened);
            return reopened;
        }

        // The AMH analysis's properties panel on its Output tab, with the table of its ordinates.
        private (BivariateAnalysis Analysis, BivariateAnalysisPropertiesControl Properties, CopyPasteDataGrid Table) ShowOrdinates(BestFitProject project)
        {
            var amh = Element<BivariateAnalysis>(project, Amh);
            var properties = Host(new BivariateAnalysisPropertiesControl { Element = amh }, 420, 1100);
            BivariateAnalysisViewTests.Select(properties.Output_TabItem);
            return (amh, properties, properties.OrderedDataGridControl.FindControl<CopyPasteDataGrid>("ValidationGrid"));
        }

        private T Host<T>(T control, double width = 1300, double height = 850) where T : Control
        {
            _windows.Add(Show(control, width, height));
            return control;
        }

        // Another document in the view's place, then the view again.
        private static void LeaveAndComeBack(Control view)
        {
            var document = (Border)view.Parent;
            document.Child = null;
            Settle();
            document.Child = view;
            Settle();
        }

        // Chooses the copula as a user does, on the General tab, and goes back to the Output tab.
        private static void ChangeCopula(BivariateAnalysisPropertiesControl properties, CopulaType type)
        {
            BivariateAnalysisViewTests.Select(properties.General_TabItem);
            ((ComboBox)properties.Copula.InnerContent).SelectedItem = properties.CopulaList.Single(item => item.Value == type);
            Settle();
            Assert.AreEqual(type, properties.Element.BivariateDistribution.CopulaType);
            BivariateAnalysisViewTests.Select(properties.Output_TabItem);
        }

        private static Avalonia.Point CellCentre(CopyPasteDataGrid table, int row, int column) =>
            Centre(WindowOf(table), table.GetCell(row, column));

        private static Window WindowOf(Control control) => (Window)TopLevel.GetTopLevel(control);

        // Clicks a cell and types over its value, leaving it in edit.
        private static void Type(CopyPasteDataGrid table, int row, int column, string text)
        {
            Window window = WindowOf(table);
            Click(window, CellCentre(table, row, column));
            window.KeyPressQwerty(PhysicalKey.F2, RawInputModifiers.None);
            Settle();
            var editor = (TextBox)table.GetCell(row, column).Content;
            editor.SelectAll();
            foreach (char c in text) window.KeyTextInput(c.ToString());
            Settle();
        }

        private static void Enter(CopyPasteDataGrid table, int row, int column, string text)
        {
            Type(table, row, column, text);
            WindowOf(table).KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Settle();
        }

        // Pastes at the first cell with Ctrl+V.
        private static void Paste(CopyPasteDataGrid table, string text)
        {
            Window window = WindowOf(table);
            Click(window, CellCentre(table, 0, 0));
            WpfCompat.Clipboard.SetText(text);
            window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control);
            window.KeyReleaseQwerty(PhysicalKey.V, RawInputModifiers.Control);
            Settle();
        }

        private static string Rows(BivariateAnalysis analysis) => Rows(analysis.XYOrdinates);

        private static string Rows(UncertainOrderedPairedData ordinates) =>
            string.Join(" | ", ordinates.Select(o => string.Format(CultureInfo.InvariantCulture, "{0}, {1}", o.X, o.Y.Mean)));

        // The text the table's cells show, as numbers.
        private static string Shown(CopyPasteDataGrid table) =>
            string.Join(" | ", Enumerable.Range(0, table.Items.Count).Select(row => $"{Cell(table, row, 0)}, {Cell(table, row, 1)}"));

        private static string Cell(CopyPasteDataGrid table, int row, int column) =>
            table.GetCell(row, column)?.Content is TextBlock text
                ? double.Parse(text.Text, CultureInfo.GetCultureInfo("en-US")).ToString(CultureInfo.InvariantCulture)
                : "(in edit)";

        // The rows in the project's file, which are stored twice: the same in both.
        private static string SavedRows(BestFitProject project)
        {
            using var connection = new SQLiteConnection($"Data Source={project.FullFileName};Read Only=True");
            connection.Open();
            using var command = new SQLiteCommand($"SELECT XYOrdinates, AnalysisXml FROM [{BivariateAnalysis.CollectionName}] WHERE Name = '{Amh}'", connection);
            using var reader = command.ExecuteReader();
            Assert.IsTrue(reader.Read());
            string column = Rows(new UncertainOrderedPairedData(XElement.Parse(reader.GetString(0))));
            string analysis = Rows(new UncertainOrderedPairedData(XElement.Parse(reader.GetString(1)).Element(nameof(UncertainOrderedPairedData))));
            Assert.AreEqual(column, analysis);
            return column;
        }

        // Empties columns of the analysis's row in the project's file.
        private static void Clear(BestFitProject project, string[] columns)
        {
            using var connection = new SQLiteConnection($"Data Source={project.FullFileName}");
            connection.Open();
            string values = string.Join(", ", columns.Select(column => $"[{column}] = NULL"));
            using var command = new SQLiteCommand($"UPDATE [{BivariateAnalysis.CollectionName}] SET {values} WHERE Name = '{Amh}'", connection);
            Assert.AreEqual(1, command.ExecuteNonQuery());
        }

        #endregion

        #region Recalculations

        /// <summary>
        /// Counts an analysis's recalculations: each edit of its ordinates starts one while it's estimated, which raises
        /// AnalysisResults once as it ends, on its own thread, whether it finished or failed.
        /// </summary>
        private sealed class Recalculations
        {
            private readonly RMC.BestFit.Analyses.AnalysisBase _analysis;
            private int _started;
            private int _ended;

            public Recalculations(BivariateAnalysis analysis)
            {
                _analysis = (RMC.BestFit.Analyses.AnalysisBase)analysis.InnerAnalysis;
                analysis.PropertyChanged += (sender, e) =>
                {
                    if (e.PropertyName == nameof(BivariateAnalysis.XYOrdinates) && analysis.IsEstimated) _started++;
                };
                _analysis.PropertyChanged += (sender, e) =>
                {
                    if (e.PropertyName == nameof(BivariateAnalysis.AnalysisResults) && !Dispatcher.UIThread.CheckAccess()) Interlocked.Increment(ref _ended);
                };
            }

            /// <summary>Waits until every one that has started has ended, and lets the views refresh.</summary>
            public void WaitForAll()
            {
                BestFitShell.WaitUntil(() => Volatile.Read(ref _ended) >= _started, TimeSpan.FromMinutes(1), "the recalculations to end");
                Settle();
            }

            /// <summary>Raises AnalysisResults on the UI thread, as when it gets to the refresh a recalculation posted.</summary>
            public void RaiseResults()
            {
                try
                {
                    typeof(RMC.BestFit.Analyses.AnalysisBase).GetMethod("RaisePropertyChange", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(_analysis, new object[] { nameof(BivariateAnalysis.AnalysisResults) });
                }
                catch (TargetInvocationException exception)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                }
            }
        }

        /// <summary>
        /// An ordinate's Y value that holds up the recalculation that reads it, once, until it's released: a recalculation
        /// at a known row, for as long as a test needs.
        /// </summary>
        private sealed class PausingValue : Deterministic
        {
            private static readonly ManualResetEventSlim Reached = new ManualResetEventSlim(false);
            private static readonly ManualResetEventSlim Released = new ManualResetEventSlim(true);

            public PausingValue(double value) : base(value)
            {
            }

            /// <summary>Has the next recalculation wait at this value.</summary>
            public static void Arm()
            {
                Reached.Reset();
                Released.Reset();
            }

            public static void WaitUntilReached() =>
                Assert.IsTrue(Reached.Wait(TimeSpan.FromSeconds(30)), "the recalculation didn't get to the row");

            public static void Release() => Released.Set();

            public override double Mean
            {
                get
                {
                    // The UI thread reads it too (validation, the tables), and mustn't wait.
                    if (!Dispatcher.UIThread.CheckAccess() && !Released.IsSet)
                    {
                        Reached.Set();
                        Released.Wait(TimeSpan.FromMinutes(1));
                    }
                    return base.Mean;
                }
            }
        }

        #endregion
    }
}
