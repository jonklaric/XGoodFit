using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace WpfCompat.Media;

/// <summary>
/// WPF's <c>System.Windows.FontWeights</c>: the named weights, as Avalonia's <see cref="FontWeight"/>
/// values, and the names WPF shows for them.
/// </summary>
/// <remarks>
/// Avalonia's <see cref="FontWeight"/> is an enum with several names for some weights, and .NET names 600
/// "DemiBold" where WPF's <c>FontWeight.ToString()</c> says "SemiBold". <see cref="ToString(FontWeight)"/>
/// and <see cref="NameConverter"/> give WPF's names.
/// </remarks>
public static class FontWeights
{
    /// <summary>Weight 100.</summary>
    public static FontWeight Thin => FontWeight.Thin;

    /// <summary>Weight 200.</summary>
    public static FontWeight ExtraLight => FontWeight.ExtraLight;

    /// <summary>Weight 300.</summary>
    public static FontWeight Light => FontWeight.Light;

    /// <summary>Weight 400.</summary>
    public static FontWeight Normal => FontWeight.Normal;

    /// <summary>Weight 500.</summary>
    public static FontWeight Medium => FontWeight.Medium;

    /// <summary>Weight 600.</summary>
    public static FontWeight SemiBold => FontWeight.SemiBold;

    /// <summary>Weight 700.</summary>
    public static FontWeight Bold => FontWeight.Bold;

    /// <summary>Weight 800.</summary>
    public static FontWeight ExtraBold => FontWeight.ExtraBold;

    /// <summary>Weight 900.</summary>
    public static FontWeight Heavy => FontWeight.Heavy;

    /// <summary>Weight 950.</summary>
    public static FontWeight ExtraBlack => FontWeight.ExtraBlack;

    /// <summary>A converter from a <see cref="FontWeight"/> to WPF's name for it.</summary>
    public static IValueConverter NameConverter { get; } = new FuncValueConverter<FontWeight, string>(ToString);

    /// <summary>
    /// WPF's name for <paramref name="weight"/>, as WPF's <c>FontWeight.ToString()</c>: the name of a
    /// standard weight, or else the number.
    /// </summary>
    public static string ToString(FontWeight weight) => FontWeightConverter.ToString(weight, CultureInfo.CurrentCulture);
}
