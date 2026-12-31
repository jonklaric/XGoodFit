using System.Linq;
using Avalonia.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTesting;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTimeSeriesTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the USGS records walkthrough
    /// (examples/1-time-series-data/1-usgs-download/usgs-download-example.md), followed through the main window. See
    /// docs/walkthrough-coverage/time-series-input-bivariate.md.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class WalkthroughUsgsDownloadTests : WalkthroughDownloadTestBase
    {
        private const string Folder = "1-time-series-data/1-usgs-download/";
        private const string Daily = "USGS - 01134500 - Daily Discharge";
        private static readonly WalkthroughSession Session = new WalkthroughSession("usgs-download-example");

        /// <summary>The walkthrough's inventory ("Source and saved records").</summary>
        private static readonly Record[] Records =
        {
            new(Daily, "Flow (cfs)", "1947-01-01", "2026-07-14", 29050, 0),
            new("USGS - 07010000 - Daily Stage", "Value", "1982-10-01", "2026-07-15", 15994, 197),
            new("USGS - 01646500 - Instantaneous Discharge", "Flow (cfs)", "1972-06-09", "2026-07-15", 1272826, 0),
            new("USGS - 01646500 - Instantaneous Stage", "Stage (ft)", "2007-10-01", "2026-07-15", 723856, 0),
            new("USGS - 01570500 - Measured Discharge", "Flow (cfs)", "1897-03-31", "2026-07-15", 412, 0),
            new("USGS - 01570500 - Measured Stage", "Stage (ft)", "1897-03-31", "2026-07-15", 939, 0),
            new("USGS - 01614000 - Peak Discharge", "Flow (cfs)", "1929-04-17", "2025-05-14", 69, 0),
            new("USGS - 01614000 - Peak Stage", "Stage (ft)", "1929-04-17", "2025-05-14", 69, 0),
        };

        public WalkthroughUsgsDownloadTests()
            : base(Session, Folder + "screenshots/usgs-", Records, new("Back Creek Peaks", "USGS", "01614000", "Peak Discharge", e => e.USGSSiteNumber,
                Records.Single(r => r.Element == "USGS - 01614000 - Peak Discharge")))
        {
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void CloseExample() => Session.Close();

        /// <summary>The inventory's instantaneous records (723,856 and 1,272,826 ordinates), whose views take over a gigabyte.</summary>
        [TestMethod]
        [TestCategory("Large")]
        public void LargestRecords_AreTheInventorys()
        {
            RequireLarge();
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = Session.Open();
                foreach (Record record in Records.Where(r => r.Ordinates > LargeRecord))
                {
                    AssertRecord(session, record);
                    // Step 5: the instantaneous records resolve times within a day.
                    var view = session.OpenDocument<TimeSeriesControl>(record.Element);
                    var grid = Table(view);
                    Show(view, "Time Series");
                    var times = Enumerable.Range(0, 3).Select(i => TableDate(grid, i)).ToList();
                    Assert.IsTrue(times[1] - times[0] < System.TimeSpan.FromDays(1), record.Element + ": timestamps within a day, " + string.Join(", ", times));
                    session.CloseDocuments();
                }
            });
        }

        /// <summary>
        /// "Work through the example", steps 1-3, and the limits: the St. Louis stage's generic Value label (its saved height
        /// unit is feet, a setting the properties don't show). The dates and counts are <see cref="WalkthroughDownloadTestBase.SavedRecords_AreTheInventorys"/>'s.
        /// </summary>
        [TestMethod]
        public void WorkThroughTheExample_TheRecordsAreWhatTheStepsSay()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = Session.Open();

                // Step 1: daily mean discharges, in cfs, in the table and the chronological plot.
                var daily = session.OpenDocument<TimeSeriesControl>(Daily);
                Show(daily, "Time Series");
                Assert.AreEqual("Flow (cfs)", daily.TimeSeriesPlot.Axes.Single(a => a.Key == "Yaxis").Title);
                Assert.AreEqual("Date", daily.TimeSeriesPlot.Axes.Single(a => a.Key == "Xaxis").Title);
                var grid = Table(daily);
                Assert.AreEqual(1, (TableDate(grid, 1) - TableDate(grid, 0)).TotalDays, "a value a day");

                // Step 2: the seasonality groups the observations by month.
                AssertSeasonality(daily);
                session.CloseDocuments();

                // Step 3: 69 annual peaks, with the file they came from.
                var peaks = session.OpenDocument<TimeSeriesControl>("USGS - 01614000 - Peak Discharge");
                Show(peaks, "Time Series");
                Assert.AreEqual(69, Table(peaks).Items.Count);
                AssertTabs(peaks, usgsText: true);
                session.CloseDocuments();

                // The limits: St. Louis's stage keeps the generic label Value, and its height unit is feet.
                var stage = session.OpenDocument<TimeSeriesControl>("USGS - 07010000 - Daily Stage");
                Assert.AreEqual("Value", stage.TimeSeriesPlot.Axes.Single(a => a.Key == "Yaxis").Title, "the saved axis label");
                Assert.AreEqual(Numerics.Data.TimeSeriesDownload.HeightUnit.Feet, session.Element<TimeSeriesElement>("USGS - 07010000 - Daily Stage").HeightUnit,
                    "the saved height unit, which RMC-BestFit's properties don't show");
                session.CloseDocuments();
                session.AssertUnchanged(Records.Where(r => r.Ordinates <= LargeRecord).Select(r => r.Element).ToArray());
            });
        }

        private protected override void AssertDownloaded(WalkthroughSession session, TimeSeriesElement element)
        {
            var view = session.OpenDocument<TimeSeriesControl>(element);
            Assert.AreEqual(element.TimeSeries.Count.ToString("N0", Us), SummaryStatistics(view)["Record Length"]);
        }
    }
}
