using Avalonia.Input;
using Avalonia.Interactivity;
using GenericControls;

namespace FrameworkUI
{
    /// <summary>
    /// Makes a <see cref="CopyPasteDataGrid"/> stand in for a plain WPF DataGrid.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition; MessageWindowControl.axaml says why the shell's plain grids are CopyPasteDataGrids.
    /// </remarks>
    internal static class PlainDataGrid
    {
        /// <summary>Keeps <paramref name="grid"/>'s context menus from opening.</summary>
        internal static void SuppressContextMenus(CopyPasteDataGrid grid) =>
            grid.AddHandler(InputElement.ContextRequestedEvent, (sender, e) => e.Handled = true, RoutingStrategies.Tunnel);
    }
}
