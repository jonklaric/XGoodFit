using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.VisualTree;
using FrameworkInterfaces;
using FrameworkUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.App.Tests.GUI.Support;
using RMC.BestFit.UI;
using RMC_BestFit;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: the contents, order and type filter of the shared AlternativeControl's list
    /// (GUI/Support/Controls). Upstream's AlternativeControlRefreshTests checks its refreshes.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class AlternativeControlTests
    {
        [TestCleanup]
        public void Cleanup() => WpfTestHost.ReleaseResources();

        [STATestMethod]
        public void List_ShowsTheOtherAnalyses_AsUpstreamOrdersThem()
        {
            UseAppResources(ThemeColor.Light);
            try
            {
                using var fixture = new Fixture("Zeta", "Alpha", "Mid");
                var window = Show(fixture.Selector, 220, 200);
                try
                {
                    // Upstream sorts by "Name", a property its items don't have, so they keep the collection's order
                    // (an upstream quirk, kept: the time series selector sorts by Alternative.Name).
                    var list = fixture.Selector.AlternativeListBox;
                    CollectionAssert.AreEqual(new[] { "Zeta", "Alpha", "Mid" }, list.Items.Cast<AnalysisAlternativeItem>().Select(i => i.Alternative.Name).ToList());
                    Assert.IsFalse(fixture.Selector.AnalysisList.Any(i => i.Alternative == fixture.Selector.Element), "the analysis itself isn't an alternative");
                    var boxes = list.GetVisualDescendants().OfType<CheckBox>().ToList();
                    Assert.AreEqual(3, boxes.Count);
                    // Upstream binds IsEnabled to Alternative.Analysis.IsEstimated, a path analysis elements don't have:
                    // the binding fails and every box stays enabled, estimated or not (an upstream bug, kept).
                    Assert.IsTrue(boxes.All(b => b.IsEnabled));
                    Assert.IsTrue(fixture.Selector.AnalysisList.All(i => !i.Alternative.IsEstimated));
                    Assert.IsNull(list.SelectedItem, "nothing is selected (upstream moves the view's current item before the first)");

                    // A new analysis of the collection joins the list; checking and unchecking add and remove it.
                    var added = fixture.AddAnalysis("Beta");
                    Assert.AreEqual("Zeta,Alpha,Mid,Beta", string.Join(",", list.Items.Cast<AnalysisAlternativeItem>().Select(i => i.Alternative.Name)));
                    var events = new List<string>();
                    fixture.Selector.AnalysisAdded += i => events.Add("added " + i.Alternative.Name);
                    fixture.Selector.AnalysisRemoved += i => events.Add("removed " + i.Alternative.Name);
                    var beta = fixture.Selector.AnalysisList.Single(i => i.Alternative == added);
                    beta.IsChecked = true;
                    fixture.Selector.AddAllChecked();
                    fixture.Selector.RemoveAll();
                    beta.IsChecked = false;
                    CollectionAssert.AreEqual(new[] { "added Beta", "added Beta", "removed Zeta", "removed Alpha", "removed Mid", "removed Beta", "removed Beta" }, events);
                }
                finally
                {
                    window.Close();
                }
            }
            finally
            {
                ReleaseAppResources();
            }
        }

        [STATestMethod]
        public void FilterType_KeepsOnlyAnalysesOfThatType()
        {
            var project = BestFitProject.GetInstance();
            var collection = new UnivariateAnalysisCollection(project);
            var owner = new CompositeAnalysis("Current", collection, false);
            Fixture.Store(collection, new MixtureAnalysis("Mixture", collection, false), new CompositeAnalysis("Composite", collection, false));
            var selector = new AlternativeControl { AlternativeFilterType = typeof(CompositeAnalysis), Element = owner };
            CollectionAssert.AreEqual(new[] { "Composite" }, selector.AnalysisList.Select(i => i.Alternative.Name).ToList());
            selector.Element = null;
        }

        /// <summary>
        /// A selector on an analysis whose collection holds others (stored without SQLite, as upstream's test does).
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            internal Fixture(params string[] alternatives)
            {
                WpfTestHost.EnsureResources();
                Collection = new UnivariateAnalysisCollection(BestFitProject.GetInstance());
                var owner = new MixtureAnalysis("Current", Collection, false);
                var stored = alternatives.Select(name => (IElement)new MixtureAnalysis(name, Collection, false)).ToArray();
                Store(Collection, stored);
                Selector = new AlternativeControl { Element = owner };
                Assert.AreEqual(stored.Length, Selector.AnalysisList.Count);
            }

            internal ElementCollectionBase Collection { get; }

            internal AlternativeControl Selector { get; }

            internal static void Store(ElementCollectionBase collection, params IElement[] elements)
            {
                var list = (List<IElement>)typeof(ElementCollectionBase)
                    .GetField("ElementList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(collection);
                list.AddRange(elements);
            }

            // Adds an analysis as the collection does, raising ElementAdded, without saving it.
            internal IAnalysisElement AddAnalysis(string name)
            {
                var analysis = new MixtureAnalysis(name, Collection, false);
                Store(Collection, analysis);
                typeof(ElementCollectionBase).GetMethod("RaiseElementAddedEvent", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(Collection, new object[] { analysis });
                return analysis;
            }

            public void Dispose()
            {
                Selector.Element = null;
                WpfTestHost.DrainDispatcher();
            }
        }
    }
}
