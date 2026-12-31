#nullable enable
using System;
using System.IO;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace XGoodFit.Testing;

/// <summary>Saves pictures of windows to <c>artifacts/screenshots</c> (git-ignored), for a person to look at.</summary>
internal static class Screenshots
{
    /// <summary>The first folder above the test binaries that holds XGoodFit.slnx.</summary>
    public static string RepositoryRoot
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "XGoodFit.slnx"))) return directory.FullName;
            }
            throw new DirectoryNotFoundException("Could not find the repository root (XGoodFit.slnx).");
        }
    }

    /// <summary>Lets layout run and animations finish: the headless render timer uses real time.</summary>
    public static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        Thread.Sleep(300);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Saves a picture of a window, or of a popup's root, under a file name.</summary>
    public static void Save(TopLevel topLevel, string file)
    {
        Settle();
        using var frame = topLevel.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame was rendered.");
        string path = Path.Combine(RepositoryRoot, "artifacts", "screenshots", file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        frame.Save(path, new PngBitmapEncoderOptions());
    }
}
