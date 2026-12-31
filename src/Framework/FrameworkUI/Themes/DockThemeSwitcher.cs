using System;
using Avalonia.Controls;
using AvalonDock;

namespace FrameworkUI
{
    /// <summary>
    /// Gives a docking manager the VS2013 dock theme of <see cref="ThemeManager"/>'s theme colour, and
    /// swaps it when <see cref="ThemeManager.ThemeChanged"/> is raised.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition: the manager's Theme (see <see cref="Vs2013DockTheme"/>) in place of the dictionary
    /// upstream's MainWindow swapped in its resources, which floating windows don't share in Avalonia.
    /// </remarks>
    public sealed class DockThemeSwitcher : IDisposable
    {
        private readonly DockingManager _manager;
        private bool _disposed;

        /// <summary>
        /// Gives a docking manager the dock theme of the current theme colour, and follows its changes
        /// until disposed of.
        /// </summary>
        /// <param name="manager">The docking manager to theme.</param>
        public DockThemeSwitcher(DockingManager manager)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            Apply(manager, ThemeManager.CurrentThemeColor);
            ThemeManager.ThemeChanged += ThemeChanged;
        }

        /// <summary>
        /// Creates the VS2013 dock theme of a theme colour.
        /// </summary>
        /// <param name="themeColor">The theme colour.</param>
        /// <returns>The dock theme, or null for a colour without one.</returns>
        public static Vs2013DockTheme? CreateTheme(ThemeColor themeColor)
        {
            switch (themeColor)
            {
                case ThemeColor.Blue:
                case ThemeColor.Dark:
                case ThemeColor.Light:
                    return new Vs2013DockTheme(themeColor);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Gives a docking manager the VS2013 dock theme of a theme colour, replacing its theme. As upstream,
        /// an unknown colour keeps the current theme.
        /// </summary>
        /// <param name="manager">The docking manager to theme.</param>
        /// <param name="themeColor">The theme colour.</param>
        public static void Apply(DockingManager manager, ThemeColor themeColor)
        {
            ArgumentNullException.ThrowIfNull(manager);
            if (CreateTheme(themeColor) is { } theme)
            {
                manager.Theme = theme;
            }
        }

        /// <summary>
        /// Stops following theme changes. The manager keeps its current theme.
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                ThemeManager.ThemeChanged -= ThemeChanged;
            }
        }

        private void ThemeChanged(ResourceDictionary newThemeDictionary, ThemeColor newThemeColor) =>
            Apply(_manager, newThemeColor);
    }
}
