using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace WpfCompat.Data;

/// <summary>
/// WPF's <c>BindingOperations.SetBinding</c>, <c>GetBinding</c> and <c>ClearBinding</c> for a one-way
/// binding that upstream copies to another object, or that an edit of the target detaches.
/// </summary>
/// <remarks>
/// <para>
/// Setting a property clears its one-way binding in WPF. Avalonia keeps the binding, which overwrites
/// the value at the source's next change. It doesn't give back the <see cref="Binding"/> behind a bound
/// property either. So this keeps each binding it sets, until anything else changes the property: from
/// then on the binding gives it no more values, and <see cref="GetBinding"/> returns null. (Avalonia's
/// own binding stays, because disposing it would reset the value.) One difference remains: setting the
/// property to the value it already has raises no change, so it doesn't clear the binding.
/// </para>
/// <para>XGoodFit addition, for the plot axes' titles, which are bound to data labels.</para>
/// </remarks>
public static class WpfBindingOperations
{
    private static readonly ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, Expression>> Expressions = new();

    /// <summary>Binds a property, replacing its binding.</summary>
    /// <param name="target">The object whose property is bound.</param>
    /// <param name="property">The property.</param>
    /// <param name="binding">
    /// A one-way binding, of which the path, <c>Source</c> and <c>StringFormat</c> are used. It can be set
    /// on several objects.
    /// </param>
    public static void SetBinding(AvaloniaObject target, AvaloniaProperty property, Binding binding)
    {
        Find(target, property)?.Release();
        var expression = new Expression(target, property, binding);
        target.Bind(property, new Binding(binding.Path) { Source = binding.Source, Mode = BindingMode.OneWay, Converter = expression });
        expression.Attach();
    }

    /// <summary>Returns the binding <see cref="SetBinding"/> gave a property, or null when it has none or has been set since.</summary>
    /// <param name="target">The object whose property may be bound.</param>
    /// <param name="property">The property.</param>
    public static Binding? GetBinding(AvaloniaObject target, AvaloniaProperty property) => Find(target, property)?.Binding;

    /// <summary>Removes the binding <see cref="GetBinding"/> returns, if any, and the value it gave the property.</summary>
    /// <param name="target">The object whose property may be bound.</param>
    /// <param name="property">The property.</param>
    public static void ClearBinding(AvaloniaObject target, AvaloniaProperty property)
    {
        if (Find(target, property) is not { } expression) return;
        expression.Release();
        BindingOperations.GetBindingExpressionBase(target, property)?.Dispose();
    }

    private static Expression? Find(AvaloniaObject target, AvaloniaProperty property) =>
        Expressions.TryGetValue(target, out var expressions) ? expressions.GetValueOrDefault(property) : null;

    // A binding set on a property. As the converter of Avalonia's binding it notes each value it gives the
    // property, which tells its changes from others.
    private sealed class Expression(AvaloniaObject target, AvaloniaProperty property, Binding binding) : IValueConverter
    {
        private bool _expectingValue;
        private object? _expectedValue;

        /// <summary>Null once released: Avalonia's binding keeps this converter, which mustn't keep the source.</summary>
        public Binding? Binding { get; private set; } = binding;

        public void Attach()
        {
            Expressions.GetOrCreateValue(target)[property] = this;
            target.PropertyChanged += Target_PropertyChanged;
        }

        public void Release()
        {
            Binding = null;
            Expressions.GetOrCreateValue(target).Remove(property);
            target.PropertyChanged -= Target_PropertyChanged;
        }

        private void Target_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != property) return;
            if (_expectingValue && Equals(e.NewValue, _expectedValue))
            {
                _expectingValue = false;
                return;
            }
            Release();
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (Binding == null) return BindingOperations.DoNothing;
            _expectedValue = string.IsNullOrEmpty(Binding.StringFormat) ? value : string.Format(culture, Binding.StringFormat, value);
            _expectingValue = true;
            return _expectedValue;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
    }
}
