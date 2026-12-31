using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Simple;
using AvalonDock.Themes;
using Themes;

namespace XGoodFit.Testing;

/// <summary>The headless Avalonia application the tests run in, with the dock theme and GenericControls'.</summary>
public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
        Styles.Add(new AvalonDockTheme());
        // As upstream's applications: GenericControls' theme in the application's resources, before the
        // themes ThemeManager.SetTheme adds.
        Resources.MergedDictionaries.Add(new ResourceInclude(new Uri("avares://FrameworkUI.Tests/"))
        {
            Source = new Uri("avares://GenericControls/Themes/GenericControlsTheme.axaml"),
        });
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .UseThemeFonts()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
