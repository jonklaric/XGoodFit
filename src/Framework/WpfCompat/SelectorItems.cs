using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WpfCompat;

/// <summary>
/// WPF's <c>selector.ItemsSource = items</c>: the selector keeps its <c>SelectedValue</c> and selects the item
/// that matches it, or none.
/// </summary>
/// <remarks>
/// XGoodFit addition. Avalonia's selectors clear <c>SelectedValue</c> when their items are replaced, so a
/// two-way binding writes null back to its source, where WPF's write nothing; InputData's setter, for one, then
/// clears its processed data. So the selector has no data context, which is its selection binding's source,
/// while the items change. Given it back (its own, or the inherited one), the binding shows the value again,
/// which selects the matching item or none and keeps the value.
/// </remarks>
public static class SelectorItems
{
    extension(SelectingItemsControl selector)
    {
        /// <summary>Gives the selector new items as WPF does, keeping its selected value (see <see cref="SelectorItems"/>).</summary>
        /// <param name="items">The new items.</param>
        public void SetItemsSourceKeepingSelection(IEnumerable? items)
        {
            bool isOwn = selector.IsSet(StyledElement.DataContextProperty);
            object? dataContext = selector.DataContext;
            selector.DataContext = null;
            try
            {
                selector.ItemsSource = items;
            }
            finally
            {
                if (isOwn)
                    selector.DataContext = dataContext;
                else
                    selector.ClearValue(StyledElement.DataContextProperty);
            }
        }
    }

    /// <summary>
    /// Reconciles a properties panel's source lists for a new element with the source selectors' data context gone,
    /// so that the previous element, which their two-way bindings still have as their source until the Element
    /// change reaches them, isn't written. When the reconciliation takes the previous project's selected source
    /// from a list, Avalonia's selector writes the changed selection back into the previous element (clearing a
    /// time series analysis's fit); WPF's binding writes nothing into a source its path has left.
    /// </summary>
    /// <param name="previous">The previous element; without one, no binding has a stale source.</param>
    /// <param name="reconcile">The reconciliation.</param>
    /// <param name="selectors">The selectors whose selection is bound to the element's sources.</param>
    public static void ReconcileWithoutPreviousElement(object? previous, Action reconcile, params ComboBox[] selectors)
    {
        if (previous == null)
        {
            reconcile();
            return;
        }
        foreach (ComboBox selector in selectors) selector.DataContext = null;
        try
        {
            reconcile();
        }
        finally
        {
            foreach (ComboBox selector in selectors) selector.ClearValue(StyledElement.DataContextProperty);
        }
    }
}
