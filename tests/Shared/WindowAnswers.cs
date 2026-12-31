#nullable enable
using System;
using Avalonia.Controls;
using Avalonia.Threading;

namespace XGoodFit.Testing;

/// <summary>Answers the modal windows a test opens, which wait for the user as WPF's do.</summary>
internal static class WindowAnswers
{
    /// <summary>Runs <paramref name="answer"/> on the next window of type T that opens, once it's ready.</summary>
    public static IDisposable WhenOpened<T>(Action<T> answer) where T : Window
    {
        IDisposable? handler = null;
        handler = Window.WindowOpenedEvent.AddClassHandler<T>((window, _) =>
        {
            handler?.Dispose();
            Dispatcher.UIThread.Post(() => answer(window), DispatcherPriority.Background);
        });
        return handler;
    }
}
