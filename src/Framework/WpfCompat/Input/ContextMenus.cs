using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace WpfCompat.Input;

/// <summary>Makes Avalonia's context menus open and close as WPF's do. <see cref="CommandManager"/> starts it.</summary>
/// <remarks>
/// <list type="bullet">
/// <item>A menu closes before its item's click handlers run. Avalonia closes it after them, and the focus it
/// then gives back is taken from whatever they opened.</item>
/// <item>One menu is open at a time. Avalonia keeps the one before open below the new one.</item>
/// <item>A menu opens in the current theme's colours. Avalonia doesn't tell a closed menu of a control that the
/// application's resources changed.</item>
/// </list>
/// </remarks>
internal static class ContextMenus
{
    private static readonly WeakReference<ContextMenu?> _open = new(null);

    static ContextMenus()
    {
        MenuItem.ClickEvent.AddClassHandler<MenuItem>(OnClick);
        MenuBase.OpenedEvent.AddClassHandler<ContextMenu>(OnOpened);
    }

    internal static void Initialize()
    {
    }

    private static void OnClick(MenuItem item, RoutedEventArgs e)
    {
        if (e.Source == item && !item.StaysOpenOnClick)
        {
            item.GetLogicalAncestors().OfType<ContextMenu>().FirstOrDefault()?.Close();
        }
    }

    private static void OnOpened(ContextMenu menu, RoutedEventArgs e)
    {
        if (_open.TryGetTarget(out ContextMenu? previous) && previous != menu)
        {
            previous.Close();
        }
        _open.SetTarget(menu);
        ((ILogical)menu).NotifyResourcesChanged(ResourcesChangedEventArgs.Create());
    }
}
