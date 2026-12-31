using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Simple;
using Themes;

namespace XGoodFit.Testing;

/// <summary>
/// The Avalonia application the tests run in: headless, but rendering with Skia so tests can capture frames.
/// A project that needs another has its own TestApp.cs.
/// </summary>
public sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new SimpleTheme());

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .UseThemeFonts()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
