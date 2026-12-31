using System.Reflection;
using Avalonia;
using Avalonia.Input.Platform;

namespace WpfCompat.Tests;

/// <summary>
/// Records the calls made to Avalonia's clipboard. The locator that holds it isn't in Avalonia's reference
/// assemblies, and user code can't implement <see cref="IClipboard"/>, hence the reflection and the proxy.
/// </summary>
public class RecordingClipboard : DispatchProxy
{
    private readonly List<string> _calls = [];
    private IClipboard _clipboard = null!;

    /// <summary>Runs <paramref name="action"/> and returns the names of the clipboard methods it called, in order.</summary>
    public static List<string> Record(Action action)
    {
        object locator = typeof(AvaloniaLocator).GetProperty("CurrentMutable")!.GetValue(null)!;
        void Bind(IClipboard clipboard)
        {
            object helper = locator.GetType().GetMethod("Bind")!.MakeGenericMethod(typeof(IClipboard)).Invoke(locator, null)!;
            helper.GetType().GetMethod("ToConstant")!.MakeGenericMethod(typeof(IClipboard)).Invoke(helper, [clipboard]);
        }

        var recorder = (RecordingClipboard)(object)Create<IClipboard, RecordingClipboard>();
        recorder._clipboard = (IClipboard)locator.GetType().GetMethod("GetService")!.Invoke(locator, [typeof(IClipboard)])!;
        Bind((IClipboard)(object)recorder);
        try
        {
            action();
        }
        finally
        {
            Bind(recorder._clipboard);
        }
        return recorder._calls;
    }

    /// <inheritdoc/>
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        _calls.Add(targetMethod!.Name);
        return targetMethod.Invoke(_clipboard, args);
    }
}
