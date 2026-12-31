using Avalonia;
using Avalonia.Input;

namespace WpfCompat.Input;

/// <summary>
/// The standard application commands the ported code uses, with WPF's names, texts and key gestures:
/// WPF's <c>System.Windows.Input.ApplicationCommands</c>.
/// </summary>
/// <remarks>
/// Gestures use the platform's command key: Ctrl on Windows and Linux, Cmd on macOS. The commands are
/// created on first use, after the application has started, so the platform is known.
/// </remarks>
public static class ApplicationCommands
{
    private static readonly Dictionary<string, Lazy<RoutedUICommand>> Commands = new(StringComparer.Ordinal)
    {
        ["Copy"] = Command("Copy", "Copy", Key.C, Key.Insert),
        ["Undo"] = Command("Undo", "Undo", Key.Z),
        ["Redo"] = Command("Redo", "Redo", Key.Y),
        ["New"] = Command("New", "New", Key.N),
        ["Open"] = Command("Open", "Open", Key.O),
        ["Save"] = Command("Save", "Save", Key.S),
        ["SaveAs"] = Command("SaveAs", "Save As"),
        ["Close"] = Command("Close", "Close"),
    };

    /// <summary>Copy: Ctrl+C or Ctrl+Insert.</summary>
    public static RoutedUICommand Copy => Commands["Copy"].Value;

    /// <summary>Undo: Ctrl+Z.</summary>
    public static RoutedUICommand Undo => Commands["Undo"].Value;

    /// <summary>Redo: Ctrl+Y.</summary>
    public static RoutedUICommand Redo => Commands["Redo"].Value;

    /// <summary>New: Ctrl+N.</summary>
    public static RoutedUICommand New => Commands["New"].Value;

    /// <summary>Open: Ctrl+O.</summary>
    public static RoutedUICommand Open => Commands["Open"].Value;

    /// <summary>Save: Ctrl+S.</summary>
    public static RoutedUICommand Save => Commands["Save"].Value;

    /// <summary>Save As: no gesture.</summary>
    public static RoutedUICommand SaveAs => Commands["SaveAs"].Value;

    /// <summary>Close: no gesture.</summary>
    public static RoutedUICommand Close => Commands["Close"].Value;

    /// <summary>Finds a command by name, as WPF's command converter does for <c>Command="Save"</c>.</summary>
    public static RoutedUICommand? FromName(string name) =>
        Commands.TryGetValue(name, out Lazy<RoutedUICommand>? command) ? command.Value : null;

    // Each gesture is a key with the platform's command key.
    private static Lazy<RoutedUICommand> Command(string name, string text, params Key[] keys) =>
        new(() => new RoutedUICommand(text, name, typeof(ApplicationCommands), keys.Select(key => new KeyGesture(key, CommandKey()))));

    /// <summary>The platform's command key: Ctrl, or Cmd on macOS.</summary>
    public static KeyModifiers CommandKey() =>
        Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
}
