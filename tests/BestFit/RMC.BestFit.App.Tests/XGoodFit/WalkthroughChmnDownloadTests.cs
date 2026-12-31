using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Numerics.Data;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTesting;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTimeSeriesTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the Canadian hydrometric records walkthrough
    /// (examples/1-time-series-data/3-chmn-download/chmn-download-example.md), followed through the main window. See
    /// docs/walkthrough-coverage/time-series-input-bivariate.md.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class WalkthroughChmnDownloadTests : WalkthroughDownloadTestBase
    {
        private const string Folder = "1-time-series-data/3-chmn-download/";
        private const string Daily = "CHMN - 08MG005 - Daily Discharge";
        private static readonly WalkthroughSession Session = new WalkthroughSession("chmn-download-example");

        private static readonly Record[] Records =
        {
            new(Daily, "Flow (cms)", "1914-01-01", "2025-02-20", 40594, 2656),
            new("CHMN - 08MG005 - Daily Stage", "Stage (m)", "2011-03-10", "2025-02-20", 5097, 159),
            new("CHMN - 08MG005 - Instantaneous Discharge", "Flow (cms)", "2025-01-15", "2026-07-15", 157213, 0),
            new("CHMN - 08MG005 - Instantaneous Stage", "Stage (m)", "2025-01-15", "2026-07-15", 157213, 0),
            new("CHMN - 08MG005 - Peak Discharge", "Flow (cms)", "1949-08-17", "2024-01-30", 64, 0),
            new("CHMN - 08MG005 - Peak Stage", "Stage (m)", "2012-07-17", "2024-01-30", 13, 0),
        };

        public WalkthroughChmnDownloadTests()
            : base(Session, Folder + "screenshots/chmn-", Records, new("Lillooet Peaks", "CHMN", "08MG005", "Peak Discharge", e => e.CHMNSiteNumber,
                Records.Single(r => r.Element == "CHMN - 08MG005 - Peak Discharge")))
        {
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void CloseExample() => Session.Close();

        /// <summary>
        /// Steps 3-5: the instantaneous records' five-minute interval and its gaps, the peak counts, and the daily
        /// discharge's seasonality.
        /// </summary>
        [TestMethod]
        public void WorkThroughTheExample_IntervalsPeaksAndSeasonality()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = Session.Open();
                foreach (string name in new[] { "CHMN - 08MG005 - Instantaneous Discharge", "CHMN - 08MG005 - Instantaneous Stage" })
                {
                    var element = session.Element<TimeSeriesElement>(name);
                    Assert.AreEqual(TimeInterval.FiveMinute, element.TimeSeries.TimeInterval, name + ": the saved interval, which the CHMN properties don't show");
                    var view = session.OpenDocument<TimeSeriesControl>(element);
                    var grid = Table(view);
                    (DateTime first, DateTime last) = Dates(view);
                    Assert.AreEqual(TimeSpan.FromMinutes(5), TableDate(grid, 1) - TableDate(grid, 0), name + ": five minutes apart");
                    double grid5 = (last - first).TotalMinutes / 5 + 1;
                    Assert.IsTrue(grid.Items.Count < grid5, $"{name}: {grid.Items.Count} ordinates, fewer than the {grid5} of a full five-minute grid");
                    session.CloseDocuments();
                }

                var counts = new[] { "CHMN - 08MG005 - Peak Discharge", "CHMN - 08MG005 - Peak Stage" }.Select(name =>
                {
                    var view = session.OpenDocument<TimeSeriesControl>(name);
                    string count = SummaryStatistics(view)["Record Length"];
                    session.CloseDocuments();
                    return count;
                }).ToList();
                CollectionAssert.AreEqual(new[] { "64", "13" }, counts);

                var daily = session.OpenDocument<TimeSeriesControl>(Daily);
                AssertSeasonality(daily);
                session.CloseDocuments();
                session.AssertUnchanged(Records.Select(r => r.Element).ToArray());
            });
        }
    }
}
