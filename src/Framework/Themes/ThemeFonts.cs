using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace Themes;

/// <summary>
/// XGoodFit addition: the fonts the VS2013 theme draws with, configured on the application's
/// <see cref="AppBuilder"/> (docs/migration-plan.md §6, typography).
/// </summary>
/// <remarks>
/// Upstream's XAML names Segoe UI and a few other fonts that ship with Windows only. Elsewhere Avalonia
/// would draw them, and text that names no font, in the platform's own default font: different on every
/// OS, and missing on minimal systems (such as CI runners), where text then fails to lay out. So the theme
/// embeds open-source <see cref="Substitutes"/>. On Windows the platform's fonts are used, as in WPF.
/// </remarks>
public static class ThemeFonts
{
    /// <summary>Selawik, Segoe UI's substitute, as a font family name the font manager resolves.</summary>
    public const string Selawik = "fonts:Themes#Selawik";

    /// <summary>The Windows fonts upstream names, and the substitute each gets outside Windows.</summary>
    public static IReadOnlyDictionary<string, string> Substitutes { get; } = new Dictionary<string, string>
    {
        ["Segoe UI"] = Selawik, // metric-compatible
        ["Consolas"] = "fonts:Themes#Cascadia Mono", // monospaced, so columns stay aligned
        ["Cambria"] = "fonts:Themes#Caladea", // metric-compatible, with the italic of the f(x) icons
        ["Calibri"] = "fonts:Themes#Carlito", // metric-compatible
    };

    /// <summary>
    /// Registers the theme's fonts and, outside Windows, makes Selawik the default font family and each
    /// substitute the stand-in for its Windows font. Call it on every application's builder, as the
    /// theme's other defaults (<see cref="ThemeService"/>) assume it.
    /// </summary>
    /// <param name="builder">The application's builder.</param>
    /// <returns>The builder.</returns>
    public static AppBuilder UseThemeFonts(this AppBuilder builder)
    {
        builder.ConfigureFonts(manager =>
            manager.AddFontCollection(new EmbeddedFontCollection(new Uri("fonts:Themes", UriKind.Absolute), new Uri("avares://Themes/Assets/Fonts", UriKind.Absolute))));
        if (OperatingSystem.IsWindows())
        {
            return builder;
        }

        return builder.With(new FontManagerOptions
        {
            DefaultFamilyName = Selawik,
            FontFamilyMappings = Substitutes.ToDictionary(pair => pair.Key, pair => new FontFamily(pair.Value)),
        });
    }
}
