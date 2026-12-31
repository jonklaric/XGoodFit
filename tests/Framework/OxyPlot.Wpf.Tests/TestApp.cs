using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Simple;

namespace XGoodFit.Testing;

/// <summary>The headless Avalonia application the tests run in, without Themes' fonts.</summary>
public sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new SimpleTheme());

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseSkia()
            .UseHarfBuzz()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
