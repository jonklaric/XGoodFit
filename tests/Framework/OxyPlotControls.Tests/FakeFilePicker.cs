#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Platform.Storage;

namespace OxyPlotControls.Tests;

/// <summary>
/// Answers the file pickers behind WpfCompat's file dialogs, as a user would: in the save picker, types
/// <see cref="SavePath"/> (or cancels when it's null) and picks <see cref="SaveType"/>; in the open picker, browses
/// to <see cref="OpenPath"/>. It records the options the save picker was shown with, and returns what Avalonia's
/// Linux pickers make of the name.
/// </summary>
/// <remarks>
/// A window's <c>StorageProvider</c> asks Avalonia's locator for an <see cref="IStorageProviderFactory"/>
/// before it falls back to the platform's (the headless platform's picks nothing). The locator isn't in
/// Avalonia's reference assemblies, and its storage interfaces can't be implemented in user code, so the
/// factory is registered through reflection and the provider and file are dispatch proxies. A window
/// keeps the provider it gets first, so the picker must be registered before the window's first file dialog.
/// </remarks>
internal sealed class FakeFilePicker : IStorageProviderFactory
{
    private static FakeFilePicker? _instance;
    private readonly IStorageProvider _provider;

    private FakeFilePicker()
    {
        _provider = DispatchProxy.Create<IStorageProvider, Proxy>();
        ((Proxy)(object)_provider).Handler = HandleProvider;
    }

    /// <summary>The picker, registered with Avalonia's locator on first use.</summary>
    public static FakeFilePicker Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new FakeFilePicker();
                object locator = typeof(AvaloniaLocator).GetProperty("CurrentMutable", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
                object helper = locator.GetType().GetMethod("Bind")!.MakeGenericMethod(typeof(IStorageProviderFactory)).Invoke(locator, null)!;
                helper.GetType().GetMethod("ToConstant")!.MakeGenericMethod(typeof(FakeFilePicker)).Invoke(helper, [_instance]);
            }
            return _instance;
        }
    }

    /// <summary>The path typed in the next save picker; null cancels it, and the ones after it are cancelled.</summary>
    public string? SavePath { get; set; }

    /// <summary>The file type picked in the next save picker, counting from 0.</summary>
    public int SaveType { get; set; }

    /// <summary>The file the open pickers return; null cancels them.</summary>
    public string? OpenPath { get; set; }

    /// <summary>The options the last save picker was shown with.</summary>
    public FilePickerSaveOptions? LastSaveOptions { get; private set; }

    /// <inheritdoc/>
    public IStorageProvider CreateProvider(TopLevel topLevel) => _provider;

    private object? HandleProvider(MethodInfo method, object?[] args)
    {
        switch (method.Name)
        {
            case "get_CanOpen":
            case "get_CanSave":
            case "get_CanPickFolder":
                return true;
            case "SaveFilePickerWithResultAsync":
                LastSaveOptions = (FilePickerSaveOptions)args[0]!;
                FilePickerFileType type = LastSaveOptions.FileTypeChoices![SaveType];
                IStorageFile? file = SavePath == null ? null : File(WithExtension(SavePath, LastSaveOptions.DefaultExtension, type));
                SavePath = null;
                return Task.FromResult(new SaveFilePickerResult { File = file, SelectedFileType = type });
            case "OpenFilePickerAsync":
                IReadOnlyList<IStorageFile> files = OpenPath == null ? [] : [File(OpenPath)];
                return Task.FromResult(files);
            case "TryGetFolderFromPathAsync":
            case "TryGetWellKnownFolderAsync":
                return Task.FromResult<IStorageFolder?>(null);
            case "TryGetFileFromPathAsync":
                return Task.FromResult<IStorageFile?>(null);
            default:
                throw new NotSupportedException("The fake file picker doesn't support " + method.Name);
        }
    }

    // What Avalonia's Linux pickers do to the typed name once the dialog has closed.
    private static string WithExtension(string path, string? defaultExtension, FilePickerFileType type) =>
        (string)typeof(IStorageProvider).Assembly.GetType("Avalonia.Platform.Storage.FileIO.StorageProviderHelpers", throwOnError: true)!
            .GetMethod("NameWithExtension", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [path, defaultExtension, type])!;

    // A file that is only its path, which WpfCompat's dialogs read (TryGetLocalPath).
    private static IStorageFile File(string path)
    {
        var file = DispatchProxy.Create<IStorageFile, Proxy>();
        ((Proxy)(object)file).Handler = (method, _) => method.Name switch
        {
            "get_Path" => new Uri(Path.GetFullPath(path)),
            "get_Name" => Path.GetFileName(path),
            "get_CanBookmark" => false,
            "Dispose" => null,
            _ => throw new NotSupportedException("The fake file doesn't support " + method.Name),
        };
        return file;
    }

    /// <summary>A dispatch proxy that hands its calls to <see cref="Handler"/>.</summary>
    public class Proxy : DispatchProxy
    {
        /// <summary>Answers the proxy's calls.</summary>
        public Func<MethodInfo, object?[], object?> Handler { get; set; } = null!;

        /// <inheritdoc/>
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args ?? []);
    }
}
