using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using FrameworkInterfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: opens RMC-BestFit's example projects and shows views of their elements headlessly,
    /// for the tests of the ported views.
    /// </summary>
    /// <remarks>
    /// Examples open as tests/BestFit/RMC.BestFit.FileCompat.Tests opens them: a copy in a temporary folder,
    /// on a project instance of its own (not the application's singleton). They come from sample-data/
    /// (scripts/fetch-sample-data.sh RMC-BestFit); without them the tests are inconclusive, or fail where CI
    /// requires them (XGOODFIT_REQUIRE_HECDSS=1).
    /// </remarks>
    internal static class ViewTesting
    {
        /// <summary>Opens a copy of an example. Dispose the result to close it and delete the copy.</summary>
        /// <param name="relativePath">The example's path under the examples folder.</param>
        internal static OpenedProject Open(string relativePath) => new OpenedProject(relativePath);

        /// <summary>
        /// Adds what the application's ThemeService adds and WpfTestHost doesn't: the theme's window defaults
        /// (Themes' Resources/Defaults.axaml: Segoe UI 12, WPF's shape strokes) to the application's styles, and
        /// Themes' control templates after the components' themes, which ThemeService merges after App.axaml's
        /// dictionaries (so Themes' PropertiesTabItemStyle wins over OxyPlotControls', as in the application).
        /// </summary>
        /// <returns>Dispose it to remove them.</returns>
        internal static IDisposable ApplyThemeDefaults()
        {
            var defaults = new StyleInclude(new Uri("avares://Themes/")) { Source = new Uri("avares://Themes/Resources/Defaults.axaml") };
            Application.Current.Styles.Add(defaults);
            var source = new Uri("avares://Themes/Resources/Controls/Merged.axaml");
            var templates = new ResourceInclude(source) { Source = source };
            Application.Current.Resources.MergedDictionaries.Add(templates);
            return new Removal(() =>
            {
                Application.Current.Resources.MergedDictionaries.Remove(templates);
                Application.Current.Styles.Remove(defaults);
            });
        }

        /// <summary>
        /// Sets the thread's culture to en-US, in which the examples were saved, as the file-compatibility tests do:
        /// upstream reads saved dates in the current culture (a project saved in en-US loses its dates in en-AU).
        /// </summary>
        /// <returns>Dispose it to restore the culture.</returns>
        internal static IDisposable UseExamplesCulture() => new CultureScope("en-US");

        /// <summary>Runs an action once, when disposed.</summary>
        internal sealed class Removal : IDisposable
        {
            private Action _remove;

            internal Removal(Action remove) => _remove = remove;

            public void Dispose()
            {
                _remove?.Invoke();
                _remove = null;
            }
        }

        /// <summary>Shows a control in a window of the given size, and lets layout, bindings and rendering settle.</summary>
        /// <returns>The window; close it in a finally block.</returns>
        internal static Window Show(Control content, double width = 1200, double height = 800)
        {
            var window = new Window { Width = width, Height = height, Content = content };
            ReleaseContentOnClose(window);
            window.Show();
            Settle();
            return window;
        }

        /// <summary>
        /// Takes a window's content out once the window is closed: a closed window still in memory goes on receiving the
        /// application's resource changes, and would resolve every resource of its closed views again.
        /// </summary>
        internal static void ReleaseContentOnClose(Window window) => window.Closed += (_, _) => window.Content = null;

        /// <summary>
        /// Lets the views a test closed go, and collects them, so that a run of every test stays small. A control closed right
        /// after a state change stays with the animation clock until a render tick with real time elapsed, and the garbage
        /// collector's own full collections come late.
        /// </summary>
        internal static void Collect()
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(50);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
        }

        /// <summary>Runs the dispatcher's queued work and renders a frame, twice, so posted work and layout settle.</summary>
        internal static void Settle()
        {
            for (int i = 0; i < 2; i++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>Records the property changes an object raises.</summary>
        /// <returns>The names of the changed properties, as they are raised.</returns>
        internal static List<string> RecordChanges(INotifyPropertyChanged source)
        {
            var names = new List<string>();
            source.PropertyChanged += (_, e) => names.Add(e.PropertyName);
            return names;
        }

        /// <summary>An opened copy of an example project.</summary>
        internal sealed class OpenedProject : IDisposable
        {
            internal OpenedProject(string example) => Project = SharedControlsTesting.Open(example);

            internal BestFitProject Project { get; }

            /// <summary>The project's elements of a type.</summary>
            internal IEnumerable<T> Elements<T>() => SharedControlsTesting.Elements(Project).OfType<T>();

            /// <summary>The project's element of a type with a name.</summary>
            internal T Element<T>(string name) where T : IElement => Elements<T>().Single(e => e.Name == name);

            /// <summary>Closes the project, deletes the copy, and collects the views on it.</summary>
            public void Dispose()
            {
                SharedControlsTesting.Close(Project);
                Collect();
            }
        }
    }
}
