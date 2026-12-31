using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Simple;
using DatabaseControls;
using Themes;

namespace XGoodFit.Testing;

/// <summary>
/// The headless Avalonia application the tests run in, with the resources RMC-BestFit's
/// App.xaml merges for these controls: GenericControls', OxyPlotControls' and DatabaseControls' themes,
/// then the theme palettes and control themes that ThemeService adds after them.
/// </summary>
public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
        // Avalonia's asset loader takes the first loaded assembly whose file name starts with an avares://
        // authority, shortest first: until DatabaseControls.dll is loaded, "DatabaseControls" finds this
        // test assembly, and the loader caches that. Loading DatabaseControls first avoids it.
        _ = typeof(TableViewer).Assembly;
        foreach (string theme in new[]
        {
            "avares://GenericControls/Themes/GenericControlsTheme.axaml",
            "avares://OxyPlotControls/Themes/OxyPlotControlsTheme.axaml",
            "avares://DatabaseControls/Themes/DatabaseControlsTheme.axaml",
        })
        {
            Resources.MergedDictionaries.Add(new ResourceInclude(new Uri("avares://DatabaseControls.Tests")) { Source = new Uri(theme) });
        }
        ThemeService.Instance.Initialize(Theme.Light);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .UseThemeFonts()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
