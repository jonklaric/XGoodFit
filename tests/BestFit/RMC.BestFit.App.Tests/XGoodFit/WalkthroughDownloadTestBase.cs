using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTesting;
using static RMC.BestFit.App.Tests.XGoodFit.WalkthroughTimeSeriesTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: what the four download walkthroughs (USGS, GHCN, CHMN and ABOM) have in common: finding the
    /// controls, the inventory of saved records, and a new source set up and downloaded. Each class gives its walkthrough's
    /// data, and tests the rest of its walkthrough itself.
    /// </summary>
    public abstract class WalkthroughDownloadTestBase
    {
        /// <summary>The new source a walkthrough sets up in its last step.</summary>
        /// <param name="Method">Its Data Entry Method.</param>
        /// <param name="SiteNumber">The element's site number for that method.</param>
        /// <param name="Saved">The example's record of the same data: a download has at least its ordinates.</param>
        internal sealed record NewSource(string Name, string Method, string Site, string DataType, Func<TimeSeriesElement, string> SiteNumber, Record Saved, string DepthUnit = null);

        private readonly WalkthroughSession _example;
        private readonly string _captures;
        private readonly Record[] _records;
        private readonly NewSource _source;

        /// <summary>Gives the walkthrough's data.</summary>
        /// <param name="example">The example, which the class closes in its class cleanup.</param>
        /// <param name="captures">What the paths of the walkthrough's captures start with, under the examples folder.</param>
        /// <param name="records">The walkthrough's inventory ("Source and saved records"), the record its captures show first.</param>
        private protected WalkthroughDownloadTestBase(WalkthroughSession example, string captures, Record[] records, NewSource source) =>
            (_example, _captures, _records, _source) = (example, captures, records, source);

        /// <summary>
        /// "Find the controls": the explorer and the properties panel, as the walkthrough's captures show them.
        /// </summary>
        [TestMethod]
        public void FindTheControls_TheExplorerPropertiesAndTabsAreTheWalkthroughs()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = _example.Open();
                AssertExplorer(session, _captures + "project-explorer-current.json.gz");
                Assert.AreEqual(_records.Length, session.Project.ElementCollections.OfType<TimeSeriesCollection>().Single().Count, "the inventory's records, and no other");
                var view = session.OpenDocument<TimeSeriesControl>(_records[0].Element);
                Assert.IsInstanceOfType<TimeSeriesPropertiesControl>(session.Properties);
                AssertPanel(session.Properties, _captures + "properties-panel-current.json.gz");
                AssertTabs(view);
                session.AssertUnchanged(_records[0].Element);
            });
        }

        /// <summary>The inventory's records of up to 200,000 ordinates: units, first and last dates, ordinates and missing values.</summary>
        [TestMethod]
        public void SavedRecords_AreTheInventorys()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = _example.Open();
                Record[] records = _records.Where(r => r.Ordinates <= LargeRecord).ToArray();
                foreach (Record record in records)
                    AssertRecord(session, record);
                session.AssertUnchanged(records.Select(r => r.Element).ToArray());
            });
        }

        /// <summary>
        /// The walkthrough's last step: a new source in a working copy is a new time series with the provider as its Data
        /// Entry Method, a site number and a series type; its Download button is then ready.
        /// </summary>
        [TestMethod]
        public void NewSource_IsSetUpForADownload()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = _example.Open();
                var (element, _) = NewDownload(session, _source.Name, _source.Method, _source.Site, _source.DataType, _source.DepthUnit);
                Assert.AreEqual(_source.Method, element.EntryMethod.ToString());
                Assert.AreEqual(_source.Site, _source.SiteNumber(element));
                session.Remove(element);
                session.AssertUnchanged();
            });
        }

        /// <summary>The last step's Download, from the provider's live service: the record arrives, at least the saved ordinates.</summary>
        [TestMethod]
        [TestCategory("External")]
        public void NewSource_Downloads()
        {
            HeadlessSession.Run(() =>
            {
                WalkthroughSession session = _example.Open();
                var (element, properties) = NewDownload(session, _source.Name, _source.Method, _source.Site, _source.DataType, _source.DepthUnit);
                Download(session, properties);
                Assert.IsTrue(element.TimeSeries.Count >= _source.Saved.Ordinates, $"at least the {_source.Saved.Ordinates} saved ordinates, {element.TimeSeries.Count}");
                AssertDownloaded(session, element);
                session.Remove(element);
            });
        }

        /// <summary>What else a walkthrough's test checks of its download.</summary>
        private protected virtual void AssertDownloaded(WalkthroughSession session, TimeSeriesElement element)
        {
        }
    }
}
