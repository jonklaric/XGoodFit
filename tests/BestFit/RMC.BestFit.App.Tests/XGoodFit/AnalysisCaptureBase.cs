using System.Collections.Generic;
using Avalonia.Controls;
using FrameworkUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static RMC.BestFit.App.Tests.XGoodFit.SharedControlsTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: what the classes that capture the analysis views and their properties panels share: the
    /// themes, the application's value format, the panel's captures and the clean-up.
    /// </summary>
    public abstract class AnalysisCaptureBase
    {
        private string _valueFormat;

        /// <summary>Shows values in the application's default format, two decimal places, as the main window does.</summary>
        [TestInitialize]
        public void UseDefaultValueFormat()
        {
            _valueFormat = UserSettings.ValueStringFormat;
            UserSettings.DefaultValueDigits = 2;
        }

        /// <summary>Removes the application's resources, and sets the Light theme and the value format back.</summary>
        [TestCleanup]
        public void Cleanup()
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            ReleaseAppResources();
            UserSettings.ValueStringFormat = _valueFormat;
        }

        /// <summary>Sets each theme in turn, and gives the end of its captures' names, for instance "-light".</summary>
        protected static IEnumerable<string> EveryTheme()
        {
            foreach (ThemeColor theme in SharedControlsTesting.Themes)
            {
                UseAppResources(theme);
                OverlayPopups();
                yield return "-" + theme.ToString().ToLowerInvariant();
            }
        }

        /// <summary>Captures a properties panel as the main window's properties pane shows it: its first tab, then the tabs given.</summary>
        protected static void CapturePanel(Control properties, string name, string suffix, TabItem options = null, TabItem output = null)
        {
            Window window = Show(properties, 420, 1000);
            Capture(window, name + "-general" + suffix);
            if (options != null)
            {
                UnivariateAnalysisTesting.Select(options);
                Capture(window, name + "-options" + suffix);
            }
            if (output != null)
            {
                UnivariateAnalysisTesting.Select(output);
                Capture(window, name + "-output" + suffix);
            }
            CloseDocument(window);
        }
    }
}
