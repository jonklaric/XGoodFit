using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace GenericControls
{
    /// <summary>
    /// Binds the element a bound column shows in a cell one way, as WPF's in effect is: it never writes to the
    /// row's data. The column's editor keeps the column's two-way binding.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition. ProDataGrid gives a cell's text block the column's own two-way binding, and Avalonia's
    /// writes the shown text back when a row is recycled or refreshed: scrolling or sorting a grid would round its
    /// data to what it shows (<c>{0:0.####}</c>). So the text block takes a one-way copy, unless the binding names
    /// an element, whose name scope can't be copied. The copy leaves out the converter to text that ProDataGrid
    /// adds, which would keep a StringFormat set later from formatting the value.
    /// </remarks>
    internal static class DataGridDisplayBinding
    {
        static DataGridDisplayBinding()
        {
            // A cell's content is the element its column created for it, or the column's editor while the cell is
            // edited (ProDataGrid marks the cell :edited first).
            ContentControl.ContentProperty.Changed.AddClassHandler<DataGridCell>((cell, _) => Apply(cell));
        }

        /// <summary>Makes sure the grid's cells are handled (runs the static constructor).</summary>
        internal static void Register()
        {
        }

        private static void Apply(DataGridCell cell)
        {
            if (cell.Classes.Contains(":edited")
                || cell.Content is not TextBlock text
                || cell.OwningColumn is not DataGridBoundColumn { Binding: ReflectionBinding binding }
                || binding.Mode is not BindingMode.TwoWay
                || binding.ElementName != null)
            {
                return;
            }
            text.Bind(TextBlock.TextProperty, new ReflectionBinding(binding.Path)
            {
                Mode = BindingMode.OneWay,
                Converter = FormatsTheValue(binding) ? null : binding.Converter,
                ConverterCulture = binding.ConverterCulture,
                ConverterParameter = binding.ConverterParameter,
                StringFormat = binding.StringFormat,
                FallbackValue = binding.FallbackValue,
                TargetNullValue = binding.TargetNullValue,
                Source = binding.Source,
                RelativeSource = binding.RelativeSource,
                TypeResolver = binding.TypeResolver,
                Priority = binding.Priority,
                Delay = binding.Delay,
            });
        }

        // Whether the binding has a StringFormat and the converter ProDataGrid gave it, which it had no format for.
        private static bool FormatsTheValue(ReflectionBinding binding) =>
            !string.IsNullOrEmpty(binding.StringFormat)
            && binding.Converter?.GetType().FullName == "Avalonia.Controls.DataGridValueConverter";
    }
}
