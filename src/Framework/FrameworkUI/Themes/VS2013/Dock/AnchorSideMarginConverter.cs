using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace FrameworkUI
{
    /// <summary>
    /// Gives a root dock's panel the margin of the VS2013 dock's empty auto-hide sides: 4 pixels around a
    /// docking manager's panes, none in a floating window.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition (see Themes/VS2013/Dock/Generic.axaml): Dock hides its empty sides with a binding a
    /// style can't override. The value is the root dock's window, which only floating windows' root docks have.
    /// </remarks>
    public sealed class AnchorSideMarginConverter : IValueConverter
    {
        /// <summary>Gets the converter.</summary>
        public static AnchorSideMarginConverter Instance { get; } = new();

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is null ? new Thickness(4) : new Thickness(0);

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
