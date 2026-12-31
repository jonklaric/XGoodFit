using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OxyPlotControls;
using RMC.BestFit.App.Tests.GUI.Support;
using RMC_BestFit;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: what the tests that show the examples' views with <see cref="ViewTesting"/> set up and release:
    /// upstream's shared resources, the theme's defaults and the examples' culture.
    /// </summary>
    public abstract class ExampleViewTestBase
    {
        private IDisposable _themeDefaults;

        private IDisposable _culture;

        [TestInitialize]
        public void Initialize()
        {
            OxyPlotThemeManager.SuppressThemeChangeWarning = true;
            // avares://XGoodFit resolves to the first loaded assembly whose name starts with XGoodFit: load the application's.
            _ = typeof(InputDataControl).Assembly;
            WpfTestHost.EnsureResources();
            _themeDefaults = ViewTesting.ApplyThemeDefaults();
            _culture = ViewTesting.UseExamplesCulture();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _culture?.Dispose();
            _themeDefaults?.Dispose();
            WpfTestHost.ReleaseResources();
        }
    }
}
